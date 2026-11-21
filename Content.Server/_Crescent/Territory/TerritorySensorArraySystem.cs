using Content.Server._Crescent.Diplomacy;
using Content.Server._Crescent.PoliticalMap;
using Content.Server.Power.Components;
using Content.Server.Power.EntitySystems;
using Content.Server.Shuttles.Components;
using Content.Server.Worldgen.Components.Debris;
using Content.Shared._Crescent.Diplomacy;
using Content.Shared._Crescent.PoliticalMap;
using Content.Shared._Crescent.Territory;
using Content.Shared.Shuttles.Components;
using Robust.Shared.Map.Components;
using Robust.Shared.Player;

namespace Content.Server._Crescent.Territory;

[RegisterComponent]
public sealed partial class TerritorySensorArrayComponent : Component;

// powered sensor array shows the holder foreign ships in its hex on the political map
public sealed class TerritorySensorArraySystem : EntitySystem
{
    [Dependency] private readonly DiplomacySystem _diplomacy = default!;
    [Dependency] private readonly ISharedPlayerManager _players = default!;
    [Dependency] private readonly PoliticalMapSystem _politicalMap = default!;
    [Dependency] private readonly PowerReceiverSystem _power = default!;
    [Dependency] private readonly RatDiplomacySystem _factionDiplomacy = default!;
    [Dependency] private readonly SharedTransformSystem _transform = default!;

    private static readonly TimeSpan RefreshInterval = TimeSpan.FromSeconds(3);

    private TimeSpan _sinceRefresh;

    // players who got contacts last time. per player, not per faction, so somebody who switches
    // faction or ghosts gets an empty list instead of keeping the old side's picture
    private readonly HashSet<ICommonSession> _watching = new();
    private readonly HashSet<ICommonSession> _watchingNow = new();

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        _sinceRefresh += TimeSpan.FromSeconds(frameTime);
        if (_sinceRefresh < RefreshInterval)
            return;

        _sinceRefresh = TimeSpan.Zero;

        var contacts = Scan();
        var empty = new List<PoliticalMapContact>();
        _watchingNow.Clear();

        foreach (var session in _players.Sessions)
        {
            var faction = session.AttachedEntity is { } mob ? PersistentTerritoryFactions.GetTeam(EntityManager, mob) : null;
            if (faction != null && contacts.TryGetValue(faction, out var list))
            {
                _watchingNow.Add(session);
                RaiseNetworkEvent(new PoliticalMapContactsEvent(list), session);
            }
            else if (_watching.Contains(session))
            {
                RaiseNetworkEvent(new PoliticalMapContactsEvent(empty), session);
            }
        }

        _watching.Clear();
        _watching.UnionWith(_watchingNow);
    }

    private readonly Dictionary<string, HashSet<(int, int)>> _coverage = new();

    public bool HasWorkingSensor(EntityUid grid)
    {
        var sensors = EntityQueryEnumerator<TerritorySensorArrayComponent, TransformComponent>();
        while (sensors.MoveNext(out var uid, out _, out var xform))
        {
            if (xform.Anchored && xform.GridUid == grid &&
                (!TryComp<ApcPowerReceiverComponent>(uid, out var receiver) || _power.IsPowered(uid, receiver)))
            {
                return true;
            }
        }

        return false;
    }

    public Dictionary<string, List<PoliticalMapContact>> Scan()
    {
        var result = new Dictionary<string, List<PoliticalMapContact>>();
        var layout = _politicalMap.GetData().Layout;

        _coverage.Clear();
        var sensors = EntityQueryEnumerator<TerritorySensorArrayComponent, TransformComponent>();
        while (sensors.MoveNext(out var uid, out _, out var xform))
        {
            if (!xform.Anchored ||
                xform.GridUid is not { } grid ||
                !TryComp<PersistentPoiGridComponent>(grid, out var territory) ||
                territory.Owner is not { } owner ||
                TryComp<ApcPowerReceiverComponent>(uid, out var receiver) && !_power.IsPowered(uid, receiver))
            {
                continue;
            }

            if (!_coverage.TryGetValue(owner, out var cells))
                _coverage[owner] = cells = new HashSet<(int, int)>();

            cells.Add(layout.CellAt(_transform.GetWorldPosition(xform)));
            result.TryAdd(owner, new List<PoliticalMapContact>());
        }

        if (_coverage.Count == 0)
            return result;

        var ships = EntityQueryEnumerator<ShuttleComponent, MapGridComponent, TransformComponent>();
        while (ships.MoveNext(out var uid, out var shuttle, out _, out var xform))
        {
            if (!IsShip(uid, shuttle))
                continue;

            var position = _transform.GetWorldPosition(xform);
            var cell = layout.CellAt(position);
            var shipFaction = _diplomacy.GetGridFaction(uid);

            foreach (var (faction, cells) in _coverage)
            {
                if (!cells.Contains(cell))
                    continue;

                if (shipFaction != null && _factionDiplomacy.GetRelation(faction, shipFaction) == FactionRelation.Alliance)
                    continue;

                result[faction].Add(new PoliticalMapContact
                {
                    Name = Name(uid),
                    Position = position,
                    Faction = shipFaction,
                });
            }
        }

        return result;
    }

    private bool IsShip(EntityUid uid, ShuttleComponent shuttle)
    {
        if (HasComp<PersistentPoiGridComponent>(uid) ||
            HasComp<PoliticalMapStationComponent>(uid) ||
            HasComp<OwnedDebrisComponent>(uid) ||
            HasComp<PreventPilotComponent>(uid))
        {
            return false;
        }

        // hidden ships stay hidden
        if (TryComp<IFFComponent>(uid, out var iff) && (iff.Flags & IFFFlags.Hide) != 0)
            return false;

        // asteroids and dead hulls have no thrust
        return shuttle.Enabled &&
               (shuttle.ThrustDirections != DirectionFlag.None || shuttle.AngularThrust > 0f);
    }
}
