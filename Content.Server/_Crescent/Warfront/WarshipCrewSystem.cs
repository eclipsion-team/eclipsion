using System.Linq;
using Content.Server._Crescent.DynamicAcces;
using Content.Server._Crescent.NpcSquad;
using Content.Server.EUI;
using Content.Server.Ghost.Roles.Components;
using Content.Server.Mind;
using Content.Server.Popups;
using Content.Server.Shuttles.Components;
using Content.Shared._Crescent;
using Content.Shared._Crescent.Territory;
using Content.Shared._Crescent.Warfront;
using Content.Shared.Access.Systems;
using Content.Shared.Actions;
using Content.Shared.Bed.Sleep;
using Content.Shared.Clothing.Components;
using Content.Shared.Clothing.EntitySystems;
using Content.Shared.Eui;
using Content.Shared.Inventory;
using Content.Shared.Maps;
using Content.Shared.Mind.Components;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Systems;
using Content.Shared.Physics;
using Content.Shared.Popups;
using Content.Shared.Roles;
using Content.Shared.Storage.EntitySystems;
using Robust.Server.Player;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Server._Crescent.Warfront;

// somebody of a warship brought in off the outer war, still waiting for a player to take them over
[RegisterComponent]
public sealed partial class WarshipCrewComponent : Component
{
    // user id of whoever brought the ship in
    [DataField]
    public string Leader = string.Empty;

    [DataField]
    public string Ship = string.Empty;

    // offered to the leader first
    [DataField]
    public bool Captain;

    [DataField]
    public TimeSpan Until;
}

// the body a leader took command of, and the one they left asleep
[RegisterComponent]
public sealed partial class WarshipCaptainComponent : Component
{
    [DataField]
    public EntityUid Body;

    [DataField]
    public EntityUid? Action;
}

public sealed class WarshipCrewSystem : EntitySystem
{
    [Dependency] private readonly IGameTiming _timing = default!;
    [Dependency] private readonly IPlayerManager _players = default!;
    [Dependency] private readonly IPrototypeManager _proto = default!;
    [Dependency] private readonly IRobustRandom _random = default!;
    [Dependency] private readonly EuiManager _eui = default!;
    [Dependency] private readonly InventorySystem _inventory = default!;
    [Dependency] private readonly MindSystem _mind = default!;
    [Dependency] private readonly MobStateSystem _mobState = default!;
    [Dependency] private readonly NpcSquadSystem _squad = default!;
    [Dependency] private readonly PopupSystem _popup = default!;
    [Dependency] private readonly SharedActionsSystem _actions = default!;
    [Dependency] private readonly SharedMapSystem _map = default!;
    [Dependency] private readonly SleepingSystem _sleeping = default!;
    [Dependency] private readonly SharedStorageSystem _storage = default!;
    [Dependency] private readonly TurfSystem _turf = default!;
    [Dependency] private readonly SharedIdCardSystem _idCard = default!;
    [Dependency] private readonly DynamicCodeSystem _codes = default!;

    private const string ReturnAction = "ActionWarshipReturn";

    // how long the leader has to answer, and the ghosts to take the others
    private static readonly TimeSpan OfferTime = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan GhostTime = TimeSpan.FromSeconds(150);

    private float _accumulator;
    private readonly Dictionary<EntityUid, WarshipCommandEui> _offers = new();

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<WarshipCaptainComponent, WarshipReturnActionEvent>(OnReturn);
        SubscribeLocalEvent<WarshipCaptainComponent, MobStateChangedEvent>(OnCaptainState);
    }

    // everybody aboard, next to the helm. the first one is offered to whoever brought it in
    public List<EntityUid> SpawnCrew(EntityUid grid, string faction, string? leader, List<ShipCrewPick> crew, string ship)
    {
        var bodies = new List<EntityUid>();
        if (!TryComp<MapGridComponent>(grid, out var gridComp))
            return bodies;

        var posts = Posts(grid, gridComp);
        if (posts.Count == 0)
            return bodies;

        _random.Shuffle(posts);
        for (var i = 0; i < crew.Count; i++)
        {
            if (!_proto.TryIndex<TerritorySoldierRolePrototype>(crew[i].Role, out var role) ||
                !role.Soldiers.TryGetValue(faction, out var soldier))
            {
                continue;
            }

            var body = Spawn(soldier, _map.GridTileToLocal(grid, gridComp, posts[i % posts.Count]));
            if (_proto.TryIndex<ShipCrewTierPrototype>(crew[i].Tier, out var tier) && tier.Gear.TryGetValue(faction, out var gear))
                Kit(body, gear);

            HandKeys(grid, body);

            var member = EnsureComp<WarshipCrewComponent>(body);
            member.Leader = leader ?? string.Empty;
            member.Ship = ship;
            bodies.Add(body);

            if (bodies.Count == 1 && OfferCommand(body, member))
                continue;

            OpenToGhosts(body, member);
        }

        // whoever brought it in gets the keys on their own card too, like a bought ship
        if (Guid.TryParse(leader, out var guid) &&
            _players.TryGetSessionById(new Robust.Shared.Network.NetUserId(guid), out var session) &&
            session.AttachedEntity is { } mob && !HasComp<WarshipCrewComponent>(mob))
        {
            HandKeys(grid, mob);
        }

        return bodies;
    }

    // there is no deed, so the helm and the doors only answer to cards that were given the ship's codes
    private void HandKeys(EntityUid grid, EntityUid mob)
    {
        if (!TryComp<DynamicCodeHolderComponent>(grid, out var gridCodes) || !_idCard.TryFindIdCard(mob, out var card))
            return;

        var holder = EnsureComp<DynamicCodeHolderComponent>(card);
        _codes.AddKeyToComponent(holder, gridCodes.codes, null);
        Dirty(card, holder);
    }

    // swaps the slots the tier gear names, keeps the rest of the soldier's kit
    private void Kit(EntityUid body, ProtoId<StartingGearPrototype> gearId)
    {
        if (!_proto.TryIndex(gearId, out var gear))
            return;

        // the air jetpack hangs off the hardsuit, take it off first or it drops when the suit is swapped
        EntityUid? jetpack = null;
        if (gear.Equipment.ContainsKey("outerClothing") &&
            _inventory.TryUnequip(body, "suitstorage", out var stored, silent: true, force: true))
        {
            jetpack = stored;
        }

        foreach (var (slot, item) in gear.Equipment)
        {
            if (_inventory.TryUnequip(body, slot, out var old, silent: true, force: true))
                Del(old.Value);

            _inventory.SpawnItemInSlot(body, slot, item, silent: true, force: true);
        }

        if (jetpack != null && !_inventory.TryEquip(body, jetpack.Value, "suitstorage", silent: true, force: true))
            _inventory.TryEquip(body, jetpack.Value, "back", silent: true, force: true);

        // the hardsuit's own helmet goes up in place of whatever they had on
        if (_inventory.TryGetSlotEntity(body, "outerClothing", out var suit) &&
            TryComp<ToggleableClothingComponent>(suit, out var toggle) && toggle.ClothingUids.Count > 0)
        {
            if (_inventory.TryUnequip(body, "head", out var hat, silent: true, force: true))
                Del(hat.Value);

            RaiseLocalEvent(suit.Value, new ToggleClothingEvent { Performer = body });
        }

        foreach (var (slot, items) in gear.Storage)
        {
            if (!_inventory.TryGetSlotEntity(body, slot, out var bag))
                continue;

            // what doesnt fit stays on the floor next to them
            foreach (var item in items)
            {
                var spawned = Spawn(item, Transform(body).Coordinates);
                _storage.Insert(bag.Value, spawned, out _, playSound: false);
            }
        }
    }

    private bool OfferCommand(EntityUid body, WarshipCrewComponent member)
    {
        if (!Guid.TryParse(member.Leader, out var guid) ||
            !_players.TryGetSessionById(new Robust.Shared.Network.NetUserId(guid), out var session) ||
            session.AttachedEntity is not { } mob ||
            !_mobState.IsAlive(mob))
        {
            return false;
        }

        member.Captain = true;
        member.Until = _timing.CurTime + OfferTime;
        var eui = new WarshipCommandEui(this, body, member.Ship, MetaData(body).EntityName);
        _offers[body] = eui;
        _eui.OpenEui(eui, session);
        return true;
    }

    private void OpenToGhosts(EntityUid body, WarshipCrewComponent member)
    {
        member.Captain = false;

        // too late to answer, the window goes away
        if (_offers.Remove(body, out var eui) && !eui.IsShutDown)
            eui.Close();

        member.Until = _timing.CurTime + GhostTime;

        var role = EnsureComp<GhostRoleComponent>(body);
        EnsureComp<GhostTakeoverAvailableComponent>(body);
        role.RoleName = Loc.GetString("warship-crew-role-name", ("ship", member.Ship));
        role.RoleDescription = Loc.GetString("warship-crew-role-desc", ("ship", member.Ship), ("name", MetaData(body).EntityName));
        role.RoleRules = Loc.GetString("warship-crew-role-rules");
    }

    public void Answer(EntityUid body, bool accept, ICommonSession session)
    {
        _offers.Remove(body);
        if (!TryComp<WarshipCrewComponent>(body, out var member) || !member.Captain)
            return;

        if (!accept || session.UserId.ToString() != member.Leader || !TakeCommand(session, body))
            OpenToGhosts(body, member);
    }

    // the leader's mind goes into the captain, their own body sleeps where it stands
    private bool TakeCommand(ICommonSession session, EntityUid captain)
    {
        if (session.AttachedEntity is not { } body || !_mobState.IsAlive(body) || !_mobState.IsAlive(captain) ||
            !_mind.TryGetMind(body, out var mindId, out _))
        {
            return false;
        }

        RemComp<WarshipCrewComponent>(captain);
        _mind.TransferTo(mindId, captain);
        _sleeping.TrySleeping(body);

        var comp = EnsureComp<WarshipCaptainComponent>(captain);
        comp.Body = body;
        _actions.AddAction(captain, ref comp.Action, ReturnAction);
        _popup.PopupEntity(Loc.GetString("warship-command-taken"), captain, captain, PopupType.Medium);

        return true;
    }

    private void OnReturn(Entity<WarshipCaptainComponent> ent, ref WarshipReturnActionEvent args)
    {
        if (args.Handled)
            return;

        args.Handled = true;
        GoBack(ent);
    }

    // a dead captain wakes up back home
    private void OnCaptainState(Entity<WarshipCaptainComponent> ent, ref MobStateChangedEvent args)
    {
        if (args.NewMobState == MobState.Dead)
            GoBack(ent);
    }

    private void GoBack(Entity<WarshipCaptainComponent> ent)
    {
        var body = ent.Comp.Body;
        if (TerminatingOrDeleted(body) || _mobState.IsDead(body) || !_mind.TryGetMind(ent, out var mindId, out _))
        {
            _popup.PopupEntity(Loc.GetString("warship-command-no-body"), ent, ent, PopupType.SmallCaution);
            return;
        }

        _actions.RemoveAction(ent.Comp.Action);
        RemComp<WarshipCaptainComponent>(ent);
        _mind.TransferTo(mindId, body);
        if (TryComp<SleepingComponent>(body, out var sleeping))
            _sleeping.TryWaking((body, sleeping), force: true);

        // the captain's squad and the captain himself follow the leader's own body now
        var members = CompOrNull<NpcSquadLeaderComponent>(ent)?.Members.ToList() ?? new List<EntityUid>();
        foreach (var member in members)
        {
            _squad.Dismiss(member);
            _squad.TryRecruit(body, member, true);
        }

        if (_mobState.IsAlive(ent))
            _squad.TryRecruit(body, ent, true);

        _popup.PopupEntity(Loc.GetString("warship-command-back"), body, body, PopupType.Medium);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        _accumulator += frameTime;
        if (_accumulator < 1f)
            return;

        _accumulator = 0f;
        var now = _timing.CurTime;
        var query = EntityQueryEnumerator<WarshipCrewComponent>();
        while (query.MoveNext(out var uid, out var member))
        {
            // a ghost took this one
            if (TryComp<MindContainerComponent>(uid, out var mind) && mind.HasMind)
            {
                RemCompDeferred<WarshipCrewComponent>(uid);
                continue;
            }

            if (now < member.Until)
                continue;

            if (member.Captain && _mobState.IsAlive(uid))
            {
                OpenToGhosts(uid, member);
                continue;
            }

            // nobody came, they serve as npcs in whoever brought them's squad
            member.Captain = false;
            if (_offers.Remove(uid, out var offer) && !offer.IsShutDown)
                offer.Close();

            RemComp<GhostTakeoverAvailableComponent>(uid);
            RemComp<GhostRoleComponent>(uid);
            RemCompDeferred<WarshipCrewComponent>(uid);

            if (_mobState.IsAlive(uid) && Guid.TryParse(member.Leader, out var guid) &&
                _players.TryGetSessionById(new Robust.Shared.Network.NetUserId(guid), out var session) &&
                session.AttachedEntity is { } leader && _mobState.IsAlive(leader))
            {
                _squad.TryRecruit(leader, uid, true);
            }
        }
    }

    // free tiles round the helm, or anywhere aboard if it has none
    private List<Vector2i> Posts(EntityUid grid, MapGridComponent gridComp)
    {
        var center = Vector2i.Zero;
        var consoles = EntityQueryEnumerator<ShuttleConsoleComponent, TransformComponent>();
        var found = false;
        while (consoles.MoveNext(out _, out _, out var xform))
        {
            if (xform.GridUid != grid)
                continue;

            center = _map.LocalToTile(grid, gridComp, xform.Coordinates);
            found = true;
            break;
        }

        var radius = 4;
        if (!found)
        {
            center = _map.LocalToTile(grid, gridComp, new EntityCoordinates(grid, gridComp.LocalAABB.Center));
            radius = 10;
        }

        var posts = new List<Vector2i>();
        for (var x = -radius; x <= radius; x++)
        {
            for (var y = -radius; y <= radius; y++)
            {
                var indices = center + new Vector2i(x, y);
                if (!_map.TryGetTileRef(grid, gridComp, indices, out var tile) || tile.Tile.IsEmpty ||
                    _turf.IsTileBlocked(grid, indices, CollisionGroup.MobMask, gridComp))
                {
                    continue;
                }

                posts.Add(indices);
            }
        }

        return posts.OrderBy(tile => (tile.X - center.X) * (tile.X - center.X) + (tile.Y - center.Y) * (tile.Y - center.Y))
            .Take(12)
            .ToList();
    }
}

public sealed class WarshipCommandEui(WarshipCrewSystem crew, EntityUid body, string ship, string name) : BaseEui
{
    private bool _answered;

    public override EuiStateBase GetNewState()
    {
        return new WarshipCommandEuiState(ship, name);
    }

    public override void HandleMessage(EuiMessageBase msg)
    {
        base.HandleMessage(msg);

        if (msg is not WarshipCommandChoiceMessage choice || _answered)
            return;

        _answered = true;
        crew.Answer(body, choice.Accept, Player);
        Close();
    }

    public override void Closed()
    {
        base.Closed();

        // closing the window is a no
        if (!_answered)
        {
            _answered = true;
            crew.Answer(body, false, Player);
        }
    }
}
