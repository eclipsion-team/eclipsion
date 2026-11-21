using Content.Server._Crescent.Taxation;
using Content.Server.GameTicking;
using Content.Shared._Crescent.Territory;
using Content.Shared.CCVar;
using Content.Shared.GameTicking;
using Content.Shared.Maps;
using Content.Shared.Mobs.Systems;
using Content.Shared.Physics;
using Robust.Shared.Configuration;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Server._Crescent.Territory;

[RegisterComponent]
public sealed partial class TerritoryRaiderComponent : Component
{
    [DataField]
    public string RegionId = string.Empty;
}

// derelict hunters drop on held territories now and then, killing them pays the holder
public sealed class TerritoryRaidSystem : EntitySystem
{
    [Dependency] private readonly IConfigurationManager _cfg = default!;
    [Dependency] private readonly IGameTiming _timing = default!;
    [Dependency] private readonly IRobustRandom _random = default!;
    [Dependency] private readonly ISharedPlayerManager _players = default!;
    [Dependency] private readonly FactionTreasurySystem _treasury = default!;
    [Dependency] private readonly GameTicker _ticker = default!;
    [Dependency] private readonly MobStateSystem _mobState = default!;
    [Dependency] private readonly PersistentCaptureRegionSystem _regions = default!;
    [Dependency] private readonly SharedMapSystem _map = default!;
    [Dependency] private readonly TerritoryDropPodSystem _pods = default!;
    [Dependency] private readonly TurfSystem _turf = default!;

    private static readonly EntProtoId[] Raiders =
    [
        "MobSoldierAIDerelictHunter",
        "MobSoldierAIDerelictHunterShock",
        "MobSoldierAIDerelictHunterShotgunner",
        "MobSoldierAIDerelictHunterMarksman",
        "MobSoldierAIDerelictHunterGunner",
    ];

    private const float CheckInterval = 60f;

    // the pods take this long to come down, time for the holder to get there
    public const float FallDelay = 20f;

    private const int MinLandingDistance = 8;

    public const int BountyPerRaider = 1000;

    private float _accumulator;

    private readonly Dictionary<EntityUid, TimeSpan> _nextRaid = new();
    private readonly Dictionary<EntityUid, Raid> _active = new();

    private sealed class Raid
    {
        public string RegionId = string.Empty;
        public string Holder = string.Empty;
        public int Raiders;
    }

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<RoundRestartCleanupEvent>(OnCleanup);
    }

    private void OnCleanup(RoundRestartCleanupEvent ev)
    {
        _nextRaid.Clear();
        _active.Clear();
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        _accumulator += frameTime;
        if (_accumulator < CheckInterval)
            return;

        _accumulator = 0f;

        if (_ticker.RunLevel != GameRunLevel.InRound)
            return;

        CheckActive();

        if (!_cfg.GetCVar(CCVars.TerritoryRaidsEnabled) ||
            _ticker.RoundDuration() < TimeSpan.FromMinutes(_cfg.GetCVar(CCVars.TerritoryRaidGrace)))
        {
            return;
        }

        var now = _timing.CurTime;
        var query = EntityQueryEnumerator<PersistentPoiGridComponent>();
        while (query.MoveNext(out var grid, out var territory))
        {
            if (territory.Owner is not { } owner || _active.ContainsKey(grid))
                continue;

            if (!_nextRaid.TryGetValue(grid, out var next))
            {
                _nextRaid[grid] = now + RollInterval();
                continue;
            }

            if (now < next)
                continue;

            // nobody of theirs on to answer it, try again a bit later
            if (!HolderOnline(owner))
            {
                _nextRaid[grid] = now + TimeSpan.FromMinutes(5);
                continue;
            }

            _nextRaid[grid] = now + RollInterval();
            TryStartRaid(grid);
        }
    }

    private TimeSpan RollInterval()
    {
        var min = _cfg.GetCVar(CCVars.TerritoryRaidIntervalMin);
        var max = MathF.Max(min, _cfg.GetCVar(CCVars.TerritoryRaidIntervalMax));
        return TimeSpan.FromMinutes(_random.NextFloat(min, max));
    }

    private bool HolderOnline(string owner)
    {
        foreach (var session in _players.Sessions)
        {
            if (session.AttachedEntity is { } mob &&
                string.Equals(PersistentTerritoryFactions.GetTeam(EntityManager, mob), owner, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    public bool IsRaided(EntityUid grid)
    {
        return _active.ContainsKey(grid);
    }

    // 2 hunters at level 1, +1 per level
    public int TryStartRaid(EntityUid grid)
    {
        if (_active.ContainsKey(grid) ||
            !TryComp<PersistentPoiGridComponent>(grid, out var territory) ||
            territory.Owner is not { } owner ||
            !TryComp<MapGridComponent>(grid, out var gridComp) ||
            !TryGetStandard(grid, out var standard))
        {
            return 0;
        }

        var center = _map.LocalToTile(grid, gridComp, Transform(standard).Coordinates);
        var spots = FindLanding(grid, gridComp, center);
        if (spots.Count == 0)
            return 0;

        var count = 1 + Math.Clamp(territory.Level, 1, 3);
        for (var i = 0; i < count; i++)
        {
            _pods.LaunchRaider(_map.GridTileToLocal(grid, gridComp, spots[i % spots.Count]),
                _random.Pick(Raiders),
                territory.RegionId,
                FallDelay + i * 0.6f);
        }

        _active[grid] = new Raid { RegionId = territory.RegionId, Holder = owner, Raiders = count };

        _regions.RadioHolder(standard, owner, Loc.GetString("territory-raid-alert",
            ("region", _regions.DisplayName((standard, Comp<PersistentCaptureRegionComponent>(standard)))),
            ("count", count),
            ("seconds", (int) FallDelay)));

        Log.Info($"Raid of {count} dropped on {ToPrettyString(grid)} held by {owner}");
        return count;
    }

    public void CheckActive()
    {
        List<EntityUid>? done = null;
        foreach (var (grid, raid) in _active)
        {
            if (TerminatingOrDeleted(grid))
            {
                (done ??= new()).Add(grid);
                continue;
            }

            if (CountRaiders(raid.RegionId, grid) > 0)
                continue;

            (done ??= new()).Add(grid);
            Repelled(grid, raid);
        }

        if (done == null)
            return;

        foreach (var grid in done)
        {
            _active.Remove(grid);
        }
    }

    // with a grid, one that got blown off into space no longer counts, or the raid never ends
    public int CountRaiders(string regionId, EntityUid? grid = null)
    {
        var count = 0;
        var raiders = EntityQueryEnumerator<TerritoryRaiderComponent, TransformComponent>();
        while (raiders.MoveNext(out var uid, out var raider, out var xform))
        {
            if (raider.RegionId == regionId && !_mobState.IsDead(uid) && (grid == null || xform.GridUid == grid))
                count++;
        }

        var pods = EntityQueryEnumerator<TerritoryDropPodPayloadComponent>();
        while (pods.MoveNext(out _, out var payload))
        {
            if (payload.Raider && payload.RegionId == regionId)
                count++;
        }

        return count;
    }

    private void Repelled(EntityUid grid, Raid raid)
    {
        if (!TryGetStandard(grid, out var standard))
            return;

        var region = _regions.DisplayName((standard, Comp<PersistentCaptureRegionComponent>(standard)));

        // the ground changed hands mid-raid, the new holder gets nothing for it
        if (CompOrNull<PersistentPoiGridComponent>(grid)?.Owner != raid.Holder)
            return;

        var ev = new FactionOps.TerritoryRaidRepelledEvent(grid, raid.Holder);
        RaiseLocalEvent(ref ev);

        if (PersistentTerritoryFactions.IsIndependent(raid.Holder))
        {
            _regions.RadioHolder(standard, raid.Holder, Loc.GetString("territory-raid-repelled", ("region", region)));
            return;
        }

        var bounty = raid.Raiders * BountyPerRaider;
        _treasury.Add(raid.Holder, bounty);
        _regions.RadioHolder(standard, raid.Holder, Loc.GetString("territory-raid-repelled-bounty",
            ("region", region),
            ("amount", bounty)));
    }

    // the standard of the territory on this grid
    private bool TryGetStandard(EntityUid grid, out EntityUid standard)
    {
        var query = EntityQueryEnumerator<PersistentCaptureRegionComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var region, out var xform))
        {
            if (region.ValidRegion && xform.GridUid == grid)
            {
                standard = uid;
                return true;
            }
        }

        standard = default;
        return false;
    }

    // a free spot away from the standard, with room for the pods around it
    private List<Vector2i> FindLanding(EntityUid grid, MapGridComponent gridComp, Vector2i center)
    {
        var far = new List<Vector2i>();
        var any = new List<Vector2i>();
        var tiles = _map.GetAllTilesEnumerator(grid, gridComp);
        while (tiles.MoveNext(out var tile))
        {
            var indices = tile.Value.GridIndices;
            if (tile.Value.Tile.IsEmpty || _turf.IsTileBlocked(grid, indices, CollisionGroup.MobMask, gridComp))
                continue;

            any.Add(indices);
            if (DistanceSquared(indices, center) >= MinLandingDistance * MinLandingDistance)
                far.Add(indices);
        }

        var pool = far.Count > 0 ? far : any;
        if (pool.Count == 0)
            return pool;

        var landing = _random.Pick(pool);
        var spots = new List<Vector2i>();
        foreach (var indices in pool)
        {
            if (DistanceSquared(indices, landing) <= 4)
                spots.Add(indices);
        }

        _random.Shuffle(spots);
        return spots;
    }

    private static int DistanceSquared(Vector2i a, Vector2i b)
    {
        var d = a - b;
        return d.X * d.X + d.Y * d.Y;
    }
}
