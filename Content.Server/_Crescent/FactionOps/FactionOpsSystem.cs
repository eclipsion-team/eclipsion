using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Text.Json;
using Content.Server._Crescent.Diplomacy;
using Content.Server._Crescent.Economy;
using Content.Server._Crescent.Retinue;
using Content.Server._Crescent.Taxation;
using Content.Server._Crescent.Territory;
using Content.Server._Crescent.Warfront;
using Content.Server.Administration.Logs;
using Content.Server.Bank;
using Content.Server.Chat.Managers;
using Content.Server.GameTicking;
using Content.Server.Popups;
using Content.Server.Shipyard;
using Content.Server.Station.Systems;
using Content.Shared._Crescent;
using Content.Shared._Crescent.Diplomacy;
using Content.Shared._Crescent.Economy;
using Content.Shared._Crescent.FactionOps;
using Content.Shared._Crescent.Factions;
using Content.Shared._Crescent.Retinue;
using Content.Shared._Crescent.Territory;
using Content.Shared.Shipyard.Prototypes;
using Content.Shared._Crescent.Warfront;
using Content.Shared.Chat;
using Content.Shared.Database;
using Content.Shared.GameTicking;
using Content.Shared.Maps;
using Content.Shared.Popups;
using Robust.Server.GameObjects;
using Robust.Server.Player;
using Robust.Shared.ContentPack;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using Robust.Shared.Timing;
using Robust.Shared.Utility;

namespace Content.Server._Crescent.FactionOps;

// faction missions: corporate ops and the support the military factions call in from outside the sector
public sealed partial class FactionOpsSystem : EntitySystem
{
    [Dependency] private readonly IAdminLogManager _adminLog = default!;
    [Dependency] private readonly IChatManager _chat = default!;
    [Dependency] private readonly IGameTiming _timing = default!;
    [Dependency] private readonly IPlayerManager _players = default!;
    [Dependency] private readonly IPrototypeManager _proto = default!;
    [Dependency] private readonly IResourceManager _res = default!;
    [Dependency] private readonly IRobustRandom _random = default!;
    [Dependency] private readonly BankSystem _bank = default!;
    [Dependency] private readonly CampaignClockSystem _clock = default!;
    [Dependency] private readonly FactionDutySystem _duties = default!;
    [Dependency] private readonly FactionTreasurySystem _treasury = default!;
    [Dependency] private readonly GameTicker _ticker = default!;
    [Dependency] private readonly OfflineFactionProtectionSystem _offline = default!;
    [Dependency] private readonly PersistentCaptureRegionSystem _regions = default!;
    [Dependency] private readonly PersistentPoiProgressionSystem _progression = default!;
    [Dependency] private readonly PopupSystem _popup = default!;
    [Dependency] private readonly RatDiplomacySystem _diplomacy = default!;
    [Dependency] private readonly RetinueSystem _retinue = default!;
    [Dependency] private readonly SharedMapSystem _map = default!;
    [Dependency] private readonly TerritoryConsoleSystem _consoles = default!;
    [Dependency] private readonly TerritoryDefenceSystem _defence = default!;
    [Dependency] private readonly TerritoryDronePicketSystem _pickets = default!;
    [Dependency] private readonly TerritoryDropPodSystem _pods = default!;
    [Dependency] private readonly TerritoryGarrisonSystem _garrison = default!;
    [Dependency] private readonly TerritoryPaymentSystem _payment = default!;
    [Dependency] private readonly TerritorySensorArraySystem _sensors = default!;
    [Dependency] private readonly TurfSystem _turf = default!;
    [Dependency] private readonly UserInterfaceSystem _ui = default!;
    [Dependency] private readonly WarfrontSystem _warfront = default!;
    [Dependency] private readonly WarshipCrewSystem _warshipCrew = default!;
    [Dependency] private readonly ShipyardSystem _shipyard = default!;
    [Dependency] private readonly StationSystem _station = default!;

    private static readonly ResPath SavePath = new("/faction_ops.json");
    private static readonly JsonSerializerOptions Json = new() { IncludeFields = true };

    public static readonly ProtoId<FactionOperationPrototype> OffensiveOp = "Offensive";
    public static readonly ProtoId<FactionOperationPrototype> InfiltrateOp = "Infiltrate";
    public static readonly ProtoId<FactionOperationPrototype> NetworkInfiltrateOp = "NetworkInfiltrate";
    public static readonly ProtoId<FactionOperationPrototype> ShipDeploymentOp = "ShipDeployment";

    // a warship takes this much longer for every jump between its sector and Taypan
    private const int DeploymentHopSeconds = 120;

    // how long a leader waits for members to send people
    public const int MusterSeconds = 300;

    public const int MaxIntel = 5;
    private const float TreasuryShare = 0.25f;
    private const int KeptLog = 25;
    private const int KeptReports = 6;
    private const float MaxLentBonus = 0.25f;
    private const string NoticeSound = "/Audio/Misc/notice1.ogg";

    private OpsSave _save = new();
    private float _accumulator;

    public override void Initialize()
    {
        base.Initialize();

        Subs.BuiEvents<FactionOpsConsoleComponent>(FactionOpsUiKey.Key, subs =>
        {
            subs.Event<BoundUIOpenedEvent>(OnOpened);
            subs.Event<ViewerUiRefreshMessage>(OnRefresh);
            subs.Event<FactionOpStartMessage>(OnStart);
            subs.Event<FactionOpLaunchMessage>(OnLaunch);
            subs.Event<FactionOpInviteMessage>(OnInvite);
        });

        SubscribeLocalEvent<RoundRestartCleanupEvent>(_ =>
        {
            _warshipsThisRound.Clear();
            Save();
        });

        Load();
    }

    public override void Shutdown()
    {
        base.Shutdown();
        Save();
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        _accumulator += frameTime;
        if (_accumulator < 1f)
            return;

        _accumulator = 0f;
        EndSabotage();
        PayOwed();

        var now = _clock.Now;
        var changed = new HashSet<string>();

        foreach (var op in _save.Ops.ToList())
        {
            if (op.LaunchAt > 0)
            {
                if (now < op.LaunchAt)
                    continue;

                Launch(op);
                changed.Add(op.Faction);
                continue;
            }

            if (now < op.DoneAt)
                continue;

            if (!Finish(op))
            {
                op.DoneAt = now + 30;
                continue;
            }

            _save.Ops.Remove(op);
            changed.Add(op.Faction);
        }

        if (changed.Count == 0)
            return;

        Save();
        foreach (var faction in changed)
        {
            UpdateFaction(faction);
        }
    }

    public bool TryGetDoctrine(string? faction, [NotNullWhen(true)] out FactionDoctrinePrototype? doctrine)
    {
        doctrine = null;
        return faction != null && _proto.TryIndex<FactionDoctrinePrototype>(faction, out doctrine);
    }

    public int GetIntel(string faction, string target)
    {
        return _save.Intel.TryGetValue(faction, out var known) ? known.GetValueOrDefault(target) : 0;
    }

    public void SetIntel(string faction, string target, int amount)
    {
        _save.Intel.GetOrNew(faction)[target] = Math.Clamp(amount, 0, MaxIntel);
    }

    private void OnOpened(Entity<FactionOpsConsoleComponent> machine, ref BoundUIOpenedEvent args)
    {
        if (!TryComp<TerritoryConsoleComponent>(machine, out var console))
            return;

        var ent = new Entity<TerritoryConsoleComponent>(machine.Owner, console);
        UpdateUi(ent);
    }

    private void OnRefresh(Entity<FactionOpsConsoleComponent> machine, ref ViewerUiRefreshMessage args)
    {
        if (TryComp<TerritoryConsoleComponent>(machine, out var console))
            UpdateUi((machine.Owner, console));
    }

    private void OnStart(Entity<FactionOpsConsoleComponent> machine, ref FactionOpStartMessage args)
    {
        if (!TryComp<TerritoryConsoleComponent>(machine, out var console))
            return;

        var ent = new Entity<TerritoryConsoleComponent>(machine.Owner, console);
        if (!TryStart(ent, args.Actor, args.Operation, args.Target, args.Source, args.Slots, args.WantLevel, args.Reward,
                out var error, args.Invite, args.Arms))
        {
            _popup.PopupEntity(Loc.GetString(error), ent, args.Actor, PopupType.SmallCaution);
        }

        UpdateUi(ent);
    }

    private void OnLaunch(Entity<FactionOpsConsoleComponent> machine, ref FactionOpLaunchMessage args)
    {
        if (!TryComp<TerritoryConsoleComponent>(machine, out var console))
            return;

        var ent = new Entity<TerritoryConsoleComponent>(machine.Owner, console);
        var id = args.Id;
        var op = _save.Ops.FirstOrDefault(o => o.Id == id);
        if (op == null || op.Faction != ent.Comp.Faction || op.LaunchAt == 0 || !_consoles.CanCommand(ent, args.Actor))
            return;

        Launch(op);
        Save();
        UpdateFaction(op.Faction);
    }

    private void OnInvite(Entity<FactionOpsConsoleComponent> machine, ref FactionOpInviteMessage args)
    {
        if (!TryComp<TerritoryConsoleComponent>(machine, out var console))
            return;

        var ent = new Entity<TerritoryConsoleComponent>(machine.Owner, console);
        var id = args.Id;
        var op = _save.Ops.FirstOrDefault(o => o.Id == id);
        if (op == null || op.Faction != ent.Comp.Faction || op.LaunchAt == 0 || !_consoles.CanCommand(ent, args.Actor))
            return;

        // only whoever ordered it asks people in, or another commander could open seats and pay himself
        if (!TryComp<ActorComponent>(args.Actor, out var actor) || actor.PlayerSession.UserId.ToString() != op.LeaderUser)
        {
            _popup.PopupEntity(Loc.GetString("faction-ops-error-invite-leader"), ent, args.Actor, PopupType.SmallCaution);
            return;
        }

        if (!Invite(op, args.User))
        {
            _popup.PopupEntity(Loc.GetString("faction-ops-error-invite"), ent, args.Actor, PopupType.SmallCaution);
            return;
        }

        Save();
        UpdateFaction(op.Faction);
        _retinue.RefreshOpen();
    }

    // the player has to be on shift with the faction. they get a ping of their own
    private bool Invite(OpRecord op, string user)
    {
        // no more names than seats, and no pinging people into a full op
        if (op.Invited.Contains(user) || op.LeaderUser == user ||
            op.Invited.Count >= op.Slots || op.Lent.Count >= op.Slots)
        {
            return false;
        }

        var session = _players.Sessions.FirstOrDefault(s => s.UserId.ToString() == user);
        if (session?.AttachedEntity is not { } mob ||
            !string.Equals(PersistentTerritoryFactions.GetTeam(EntityManager, mob), op.Faction, StringComparison.Ordinal))
        {
            return false;
        }

        op.Invited.Add(user);
        op.InvitedNames.Add(Name(mob));

        var message = Loc.GetString("faction-ops-notify-invite", ("leader", op.Leader), ("operation", OpName(op)),
            ("level", op.WantLevel), ("reward", op.Reward));
        var wrapped = Loc.GetString("chat-manager-sender-announcement-wrap-message",
            ("sender", Loc.GetString("faction-ops-announcer")),
            ("message", FormattedMessage.EscapeText(message)));

        _chat.ChatMessageToManyFiltered(Filter.SinglePlayer(session), ChatChannel.Radio, message, wrapped, EntityUid.Invalid,
            false, true, Color.Gold, NoticeSound, -2f);
        _popup.PopupEntity(Loc.GetString("faction-ops-popup-invite"), mob, mob, PopupType.Medium);
        return true;
    }

    // everybody of the faction on shift but the one asking, and what they could send right now
    public List<FactionMemberInfo> Members(string faction, EntityUid? viewer)
    {
        var members = new List<FactionMemberInfo>();
        foreach (var session in _players.Sessions)
        {
            if (session.AttachedEntity is not { } mob || mob == viewer ||
                !string.Equals(PersistentTerritoryFactions.GetTeam(EntityManager, mob), faction, StringComparison.Ordinal))
            {
                continue;
            }

            var (best, free) = _retinue.FreePeople($"{session.UserId}|{faction}");
            members.Add(new FactionMemberInfo
            {
                User = session.UserId.ToString(),
                Name = Name(mob),
                BestLevel = best,
                Free = free,
            });
        }

        return members.OrderByDescending(m => m.BestLevel).ThenBy(m => m.Name).ToList();
    }

    public bool TryStart(
        Entity<TerritoryConsoleComponent> console,
        EntityUid actor,
        string operation,
        string? target,
        PaymentSource source,
        int slots,
        int wantLevel,
        int reward,
        [NotNullWhen(false)] out string? error,
        List<string>? invite = null,
        List<string>? arms = null)
    {
        if (console.Comp.Faction is not { } faction ||
            !TryGetDoctrine(faction, out var doctrine) ||
            !_proto.TryIndex<FactionOperationPrototype>(operation, out var proto) ||
            proto.Hidden ||
            !doctrine.Operations.Contains(proto.ID))
        {
            error = "faction-ops-error-unknown";
            return false;
        }

        FactionOpTargetInfo? picked = null;
        if (proto.Target != FactionOpTarget.None)
        {
            picked = BuildTargets(faction, proto).FirstOrDefault(t => t.Id == target);
            if (picked == null)
            {
                error = "faction-ops-error-no-target";
                return false;
            }

            if (picked.Blocked != null)
            {
                error = picked.Blocked;
                return false;
            }
        }

        if (proto.Kind != FactionOpKind.Arms)
        {
            return TryCreate(console, actor, faction, proto, picked?.Id, null, picked?.Name ?? string.Empty, source, slots,
                wantLevel, reward, out error, invite);
        }

        if (arms == null || arms.Count == 0)
        {
            error = "faction-ops-error-arms-none";
            return false;
        }

        if (arms.Count > FactionOpsShared.MaxArms)
        {
            error = "faction-ops-error-arms-many";
            return false;
        }

        if (arms.Any(id => !doctrine.Arms.Contains(id) || !_proto.HasIndex<FactionArmsPrototype>(id)))
        {
            error = "faction-ops-error-unknown";
            return false;
        }

        if (!TryCreate(console, actor, faction, proto, null, null, string.Empty, source, 0, 1, 0, out error, null,
                FactionOpsShared.ArmsPrice(_proto, arms)))
        {
            return false;
        }

        _save.Ops[^1].Arms = arms.ToList();
        _save.Ops[^1].DoneAt += FactionOpsShared.ArmsDelay(_proto, arms);
        Save();
        return true;
    }

    public bool TryStartOffensive(
        Entity<TerritoryConsoleComponent> console,
        EntityUid actor,
        string from,
        string to,
        int slots,
        int wantLevel,
        int reward,
        [NotNullWhen(false)] out string? error,
        List<string>? invite = null)
    {
        if (console.Comp.Faction is not { } faction || !_proto.TryIndex(OffensiveOp, out var proto))
        {
            error = "faction-ops-error-unknown";
            return false;
        }

        if (_save.Ops.Any(op => op.Faction == faction && op.Proto == proto.ID && op.From == from))
        {
            error = "warfront-error-already-ordered";
            return false;
        }

        return TryCreate(console, actor, faction, proto, to, from, _warfront.SectorName(to), PaymentSource.Faction, slots,
            wantLevel, reward, out error, invite);
    }

    // a warship off the front with the crew the leader picked. the crew is what costs credits
    public bool TryStartDeployment(
        Entity<TerritoryConsoleComponent> console,
        EntityUid actor,
        string sector,
        int ship,
        List<ShipCrewPick> crew,
        PaymentSource source,
        [NotNullWhen(false)] out string? error)
    {
        if (console.Comp.Faction is not { } faction || !_proto.TryIndex(ShipDeploymentOp, out var proto) ||
            _warfront.GetShip(faction, sector, ship) is not { } info ||
            !_proto.TryIndex<VesselPrototype>(info.Type, out var hull))
        {
            error = "warfront-error-no-ship";
            return false;
        }

        if (crew.Count != WarMath.CrewSeats(hull))
        {
            error = "warfront-error-crew";
            return false;
        }

        var price = 0;
        foreach (var pick in crew)
        {
            if (!_proto.TryIndex<TerritorySoldierRolePrototype>(pick.Role, out var role) ||
                !role.Soldiers.ContainsKey(faction) ||
                !_proto.TryIndex<ShipCrewTierPrototype>(pick.Tier, out var tier))
            {
                error = "warfront-error-crew";
                return false;
            }

            price += WarshipCrew.Price(role, tier);
        }

        if (_warfront.SoldiersAt(faction, sector) < crew.Count)
        {
            error = "warfront-error-no-crew";
            return false;
        }

        if (WarshipsLeft(faction) <= 0)
        {
            error = "warfront-error-warship-limit";
            return false;
        }

        if (!TryCreate(console, actor, faction, proto, FactionOpsShared.Home, sector, info.Name, source, 0, 1, 0, out error,
                null, price))
        {
            return false;
        }

        // just made, last in the list
        var op = _save.Ops[^1];
        _warfront.TakeShip(faction, sector, ship, out var taken);
        _warfront.TakeCrew(faction, sector, crew.Count);
        op.Ship = taken;
        op.Crew = crew.Select(pick => new ShipCrewPick { Role = pick.Role, Tier = pick.Tier }).ToList();
        Save();
        return true;
    }

    // ships that came in this round plus the ones still flying in
    private readonly Dictionary<string, int> _warshipsThisRound = new();

    public int WarshipsLeft(string faction)
    {
        var flying = _save.Ops.Count(op => op.Faction == faction && op.Proto == ShipDeploymentOp.Id);
        return Math.Max(0, WarMath.MaxWarshipsPerRound - _warshipsThisRound.GetValueOrDefault(faction) - flying);
    }

    public int DeployCooldown(string faction)
    {
        return CooldownLeft(faction, ShipDeploymentOp.Id, _clock.Now);
    }

    // war factions pay in supply, a corporation pays its agents in credits
    public FactionOperationPrototype? InfiltrationFor(string faction)
    {
        var id = _warfront.IsWarFaction(faction) ? InfiltrateOp : NetworkInfiltrateOp;
        return _proto.TryIndex(id, out var proto) ? proto : null;
    }

    private static bool IsInfiltration(OpRecord op)
    {
        return op.Proto == InfiltrateOp.Id || op.Proto == NetworkInfiltrateOp.Id;
    }

    public bool TryStartInfiltration(
        Entity<TerritoryConsoleComponent> console,
        EntityUid actor,
        string to,
        int slots,
        int wantLevel,
        int reward,
        [NotNullWhen(false)] out string? error,
        List<string>? invite = null)
    {
        if (console.Comp.Faction is not { } faction || InfiltrationFor(faction) is not { } proto)
        {
            error = "faction-ops-error-unknown";
            return false;
        }

        if (_save.Ops.Any(op => op.Faction == faction && IsInfiltration(op) && op.Target == to))
        {
            error = "warfront-error-already-infiltrating";
            return false;
        }

        return TryCreate(console, actor, faction, proto, to, _warfront.NearestBase(faction, to), _warfront.SectorName(to),
            PaymentSource.Faction, slots, wantLevel, reward, out error, invite);
    }

    private bool TryCreate(
        Entity<TerritoryConsoleComponent> console,
        EntityUid actor,
        string faction,
        FactionOperationPrototype proto,
        string? target,
        string? from,
        string targetName,
        PaymentSource source,
        int slots,
        int wantLevel,
        int reward,
        [NotNullWhen(false)] out string? error,
        List<string>? invite,
        int? priceOverride = null)
    {
        if (!_consoles.CanCommand(console, actor))
        {
            error = "territory-console-command-denied";
            return false;
        }

        if (_ticker.RunLevel == GameRunLevel.PostRound)
        {
            error = "faction-ops-error-round";
            return false;
        }

        var now = _clock.Now;
        if (CooldownLeft(faction, proto.ID, now) > 0)
        {
            error = "faction-ops-error-cooldown";
            return false;
        }

        var subject = target == null ? null : IntelSubject(proto, target);
        if (proto.Intel > 0 && (subject == null || GetIntel(faction, subject) < proto.Intel))
        {
            error = "faction-ops-error-intel";
            return false;
        }

        var ore = 0;
        if (proto.Kind == FactionOpKind.OreShipment)
        {
            ore = FactionOpsShared.MaxOreCrates(proto, _warfront.GetOre(faction)) * FactionOpsShared.OrePerCrate;
            if (ore <= 0)
            {
                error = "faction-ops-error-ore";
                return false;
            }
        }

        if (!_warfront.TrySpendSupply(faction, proto.Supply))
        {
            error = "faction-ops-error-supply";
            return false;
        }

        var price = priceOverride ?? proto.Price;
        if (!_payment.TryCharge(actor, faction, source, price, TreasuryShare,
                $"faction operation {proto.ID}" + (target == null ? string.Empty : $" against {target}"), out error))
        {
            _warfront.AddSupply(faction, proto.Supply);
            return false;
        }

        _warfront.AddOre(faction, -ore);

        var intel = 0;
        if (proto.Intel > 0 && subject != null)
        {
            intel = proto.Intel;
            SetIntel(faction, subject, GetIntel(faction, subject) - intel);
        }

        var op = new OpRecord
        {
            Id = _save.NextId++,
            Faction = faction,
            Proto = proto.ID,
            Target = target,
            From = from,
            TargetName = targetName,
            Leader = Name(actor),
            LeaderUser = TryComp<ActorComponent>(actor, out var session) ? session.PlayerSession.UserId.ToString() : null,
            Paid = price,
            Ore = ore,
            Source = source,
            IntelOn = intel > 0 ? subject : null,
            IntelSpent = intel,
        };

        // naming people asks for at least that many
        var asked = invite?.Distinct().Take(FactionOpsShared.MaxSlots).ToList() ?? new List<string>();
        if (proto.Personnel && asked.Count > 0)
            slots = Math.Max(slots, asked.Count);

        if (proto.Personnel && slots > 0)
        {
            op.Slots = Math.Clamp(slots, 1, FactionOpsShared.MaxSlots);
            op.WantLevel = Math.Clamp(wantLevel, 1, RetinueShared.MaxLevel);
            op.Reward = Math.Clamp(reward, 0, FactionOpsShared.MaxReward);
            op.LaunchAt = now + MusterSeconds;
        }
        else
        {
            op.StartedAt = now;
            op.DoneAt = now + DurationOf(faction, proto, from, target);
        }

        _save.Ops.Add(op);
        _save.Cooldowns.GetOrNew(faction)[proto.ID] = now + (long) proto.Cooldown;

        _adminLog.Add(LogType.Action, LogImpact.Medium,
            $"{ToPrettyString(actor):player} started faction operation {proto.ID} for {faction}, target {target ?? "none"}");
        AddLog(faction, Loc.GetString(op.LaunchAt > 0 ? "faction-ops-log-mustering" : "faction-ops-log-started",
            ("operation", OpName(op)), ("leader", op.Leader)));

        if (op.LaunchAt > 0)
        {
            Notify(faction, Loc.GetString("faction-ops-notify-request",
                ("leader", op.Leader), ("operation", OpName(op)), ("level", op.WantLevel),
                ("reward", op.Reward)));

            foreach (var user in asked)
            {
                Invite(op, user);
            }
        }

        Save();
        UpdateFaction(faction);
        if (op.LaunchAt > 0)
            _retinue.RefreshOpen();

        error = null;
        return true;
    }

    private void Launch(OpRecord op)
    {
        op.LaunchAt = 0;
        var duration = _proto.TryIndex<FactionOperationPrototype>(op.Proto, out var proto)
            ? DurationOf(op.Faction, proto, op.From, op.Target)
            : 0;
        op.StartedAt = _clock.Now;
        op.DoneAt = _clock.Now + duration;

        if (proto != null && Watched(op, proto) && TryGetTargetGrid(op, out _, out var territory) &&
            territory.Owner is { } owner && owner != op.Faction)
        {
            Notify(owner, Loc.GetString("faction-ops-notify-sensors",
                ("territory", op.TargetName),
                ("minutes", Math.Max(1, (int) MathF.Round(duration / 60f)))));
        }
    }

    // a working sensor array on the ground sees agents and pods coming
    private const float SensorPenalty = 0.15f;

    private bool Watched(OpRecord op, FactionOperationPrototype proto)
    {
        return proto.Kind is FactionOpKind.SabotageWorks or FactionOpKind.SabotageDefences or FactionOpKind.Assault &&
               TryGetTargetGrid(op, out var grid, out _) &&
               _sensors.HasWorkingSensor(grid);
    }

    // an army has to march, and support comes in from the nearest sector the faction still holds
    private long DurationOf(string faction, FactionOperationPrototype proto, string? from, string? to)
    {
        if (proto.Kind == FactionOpKind.Offensive && from != null && to != null)
            return (long) proto.Duration + _warfront.MarchTime(faction, from, to);

        if (proto.Kind == FactionOpKind.Infiltrate && to != null)
            return _warfront.InfiltrateSeconds(faction, to);

        // a warship flies in from the sector it was over, the further out the longer
        if (proto.Kind == FactionOpKind.ShipDeployment && from != null)
            return (long) ((proto.Duration + DeploymentHopSeconds * Math.Max(0, WarMath.HopsFromCrescent(_proto, from))) *
                           _warfront.LogisticsFactor(faction));

        if (proto.Supply > 0 || proto.Kind == FactionOpKind.OreShipment)
            return (long) (proto.Duration * (1f + 0.35f * Math.Max(0, _warfront.HopsFromHome(faction) - 1)) *
                           _warfront.LogisticsFactor(faction));

        return (long) proto.Duration;
    }

    private int CooldownLeft(string faction, string operation, long now)
    {
        if (!_save.Cooldowns.TryGetValue(faction, out var cooldowns) || !cooldowns.TryGetValue(operation, out var until))
            return 0;

        return (int) Math.Max(0, until - now);
    }

    // whose secrets an operation needs
    private string? IntelSubject(FactionOperationPrototype proto, string target)
    {
        if (proto.Target == FactionOpTarget.Faction)
            return target;

        if (proto.Target == FactionOpTarget.EnemyTerritory)
            return _regions.GetRegions().FirstOrDefault(r => r.RegionId == target).Owner;

        return null;
    }

    private float LentBonus(OpRecord op)
    {
        return MathF.Min(MaxLentBonus, op.Lent.Sum(npc => npc.Level) * 0.02f);
    }

    private float ChanceOf(OpRecord op, FactionOperationPrototype proto)
    {
        var chance = proto.Chance;
        if (proto.Kind == FactionOpKind.Infiltrate && op.Target != null)
            chance = _warfront.InfiltrateChance(op.Target);

        if (chance < 1f && Watched(op, proto))
            chance -= SensorPenalty;

        return chance >= 1f ? 1f : Math.Clamp(chance + LentBonus(op), 0.05f, 0.95f);
    }

    private static bool IsHostile(FactionOpKind kind)
    {
        return kind is FactionOpKind.Embezzle or FactionOpKind.SabotageWorks or FactionOpKind.SabotageDefences
            or FactionOpKind.SabotageSupply or FactionOpKind.Assault;
    }

    private List<FactionOpTargetInfo> BuildTargets(string faction, FactionOperationPrototype proto)
    {
        var targets = new List<FactionOpTargetInfo>();
        switch (proto.Target)
        {
            case FactionOpTarget.Faction:
            case FactionOpTarget.Partner:
                foreach (var other in _proto.EnumeratePrototypes<FactionDoctrinePrototype>().OrderBy(d => d.ID))
                {
                    if (other.ID == faction)
                        continue;

                    var info = new FactionOpTargetInfo
                    {
                        Id = other.ID,
                        Name = FactionDisplay.Abbreviation(other.ID),
                        Intel = GetIntel(faction, other.ID),
                    };

                    var relation = _diplomacy.GetRelation(faction, other.ID);
                    if (proto.Target == FactionOpTarget.Partner)
                    {
                        if (relation == FactionRelation.War)
                            info.Blocked = "faction-ops-blocked-at-war";
                    }
                    else if (IsHostile(proto.Kind))
                    {
                        if (relation == FactionRelation.Alliance)
                            info.Blocked = "faction-ops-blocked-allied";
                        else if (proto.Kind == FactionOpKind.SabotageSupply && !_warfront.IsWarFaction(other.ID))
                            info.Blocked = "faction-ops-blocked-no-front";
                        else if (_offline.IsProtected(other.ID))
                            info.Blocked = "faction-ops-blocked-offline";
                    }

                    targets.Add(info);
                }

                if (proto.Target == FactionOpTarget.Partner)
                {
                    targets.Add(new FactionOpTargetInfo
                    {
                        Id = FactionOpsShared.Independents,
                        Name = Loc.GetString("faction-ops-target-independents"),
                    });
                }

                break;

            case FactionOpTarget.EnemyTerritory:
                foreach (var region in _regions.GetRegions())
                {
                    if (!region.Loaded || region.Owner is not { } owner || owner == faction ||
                        PersistentTerritoryFactions.IsIndependent(owner))
                    {
                        continue;
                    }

                    var info = new FactionOpTargetInfo
                    {
                        Id = region.RegionId,
                        Name = TerritoryName(region),
                        Intel = GetIntel(faction, owner),
                    };

                    var relation = _diplomacy.GetRelation(faction, owner);
                    if (relation == FactionRelation.Alliance)
                        info.Blocked = "faction-ops-blocked-allied";
                    else if (proto.Kind == FactionOpKind.Assault && relation != FactionRelation.War)
                        info.Blocked = "faction-ops-blocked-not-at-war";
                    else if (_offline.IsProtected(owner))
                        info.Blocked = "faction-ops-blocked-offline";

                    targets.Add(info);
                }

                break;

            case FactionOpTarget.OwnTerritory:
                if (proto.Kind != FactionOpKind.Naval)
                {
                    targets.Add(new FactionOpTargetInfo
                    {
                        Id = FactionOpsShared.Home,
                        Name = Loc.GetString("faction-ops-target-home"),
                    });
                }

                foreach (var region in _regions.GetRegions())
                {
                    if (region.Loaded && region.Owner == faction)
                        targets.Add(new FactionOpTargetInfo { Id = region.RegionId, Name = TerritoryName(region) });
                }

                break;
        }

        return targets;
    }

    private static string TerritoryName(TerritoryStatus region)
    {
        return region.CustomName != null ? region.Name : PersistentTerritoryFactions.StripOwnerPrefix(region.Name);
    }

    public List<string> PendingOffensives(string faction)
    {
        return _save.Ops
            .Where(op => op.Faction == faction && op.Proto == OffensiveOp.Id && op.Target != null)
            .Select(op => op.Target!)
            .ToList();
    }

    // same order as PendingOffensives, for the arrows on the map
    public List<string> PendingOffensiveSources(string faction)
    {
        return _save.Ops
            .Where(op => op.Faction == faction && op.Proto == OffensiveOp.Id && op.Target != null)
            .Select(op => op.From ?? string.Empty)
            .ToList();
    }

    // sectors a player ordered an attack out of, high command leaves those armies alone
    public HashSet<string> OffensiveSources(string faction)
    {
        return _save.Ops
            .Where(op => op.Faction == faction && op.Proto == OffensiveOp.Id && op.From != null)
            .Select(op => op.From!)
            .ToHashSet();
    }

    public List<string> PendingInfiltrations(string faction)
    {
        return _save.Ops
            .Where(op => op.Faction == faction && IsInfiltration(op) && op.Target != null)
            .Select(op => op.Target!)
            .ToList();
    }

    // what of ours is on the road outside the sector, for the map
    public List<WarMoveInfo> Moves(string faction)
    {
        var now = _clock.Now;
        var moves = new List<WarMoveInfo>();
        var home = _warfront.HomeFor(faction);

        foreach (var op in _save.Ops)
        {
            if (op.Faction != faction || !_proto.TryIndex<FactionOperationPrototype>(op.Proto, out var proto))
                continue;

            var move = new WarMoveInfo
            {
                Name = OpName(op),
                Mustering = op.LaunchAt > 0,
                SecondsLeft = (int) Math.Max(0, (op.LaunchAt > 0 ? op.LaunchAt : op.DoneAt) - now),
                Total = op.StartedAt > 0 ? (int) Math.Max(1, op.DoneAt - op.StartedAt) : 0,
            };

            switch (proto.Kind)
            {
                case FactionOpKind.Offensive:
                    move.Kind = WarMoveKind.Offensive;
                    move.From = op.From ?? string.Empty;
                    move.To = op.Target ?? string.Empty;
                    break;
                case FactionOpKind.Infiltrate:
                    move.Kind = WarMoveKind.Agents;
                    move.From = op.From ?? home ?? string.Empty;
                    move.To = op.Target ?? string.Empty;
                    break;
                case FactionOpKind.ShipDeployment:
                    move.Kind = WarMoveKind.Warship;
                    move.From = op.From ?? string.Empty;
                    move.To = _warfront.Hub ?? string.Empty;
                    break;
                case FactionOpKind.Trade:
                    move.Kind = WarMoveKind.Caravan;
                    move.From = home ?? string.Empty;
                    move.To = _warfront.Hub ?? string.Empty;
                    break;
                default:
                    // support and corporate jobs all end up in here, where the round is played
                    move.Kind = proto.Supply > 0 || proto.Kind == FactionOpKind.OreShipment ? WarMoveKind.Support : WarMoveKind.Agents;
                    move.From = home ?? string.Empty;
                    move.To = _warfront.Hub ?? string.Empty;
                    break;
            }

            if (move.From.Length == 0 || move.To.Length == 0 || move.From == move.To)
                continue;

            moves.Add(move);
        }

        return moves;
    }

    // operations still waiting for members to send people
    public List<RetinueRequestInfo> GetRequests(string faction, string? user = null)
    {
        var now = _clock.Now;
        var requests = new List<RetinueRequestInfo>();
        foreach (var op in _save.Ops)
        {
            if (op.Faction != faction || op.LaunchAt == 0 || op.Lent.Count >= op.Slots ||
                !_proto.TryIndex<FactionOperationPrototype>(op.Proto, out var proto))
            {
                continue;
            }

            requests.Add(new RetinueRequestInfo
            {
                OpId = op.Id,
                Operation = string.IsNullOrEmpty(op.TargetName)
                    ? Loc.GetString(proto.Name)
                    : Loc.GetString("faction-ops-request-title", ("operation", Loc.GetString(proto.Name)), ("target", op.TargetName)),
                Leader = op.Leader,
                WantLevel = op.WantLevel,
                Reward = op.Reward,
                SlotsLeft = op.Slots - op.Lent.Count,
                SecondsLeft = (int) Math.Max(0, op.LaunchAt - now),
                Invited = user != null && op.Invited.Contains(user),
            });
        }

        return requests.OrderByDescending(r => r.Invited).ToList();
    }

    public bool IsLent(string owner, int npc)
    {
        return _save.Ops.Any(op => op.Lent.Any(lent => lent.Owner == owner && lent.Npc == npc));
    }

    public bool TryLend(int opId, string faction, string owner, int npc, string name, int level,
        [NotNullWhen(false)] out string? error)
    {
        var op = _save.Ops.FirstOrDefault(o => o.Id == opId);
        if (op == null || op.Faction != faction || op.LaunchAt == 0 || op.Lent.Count >= op.Slots)
        {
            error = "retinue-error-request-gone";
            return false;
        }

        if (level < op.WantLevel)
        {
            error = "retinue-error-request-level";
            return false;
        }

        // whoever ordered it doesn't get to pay their own people out of the treasury
        var reward = op.LeaderUser != null && owner.StartsWith(op.LeaderUser + "|") ? 0 : op.Reward;
        // and it comes out of the leader's own share of the vault, or a leader and a friend lending
        // to every request could empty it past the 25% cap
        if (reward > 0)
        {
            var paid = LeaderId(op) is { } leader
                ? _treasury.TryWithdrawCapped(faction, leader, reward, TreasuryShare)
                : _treasury.TryWithdraw(faction, reward);

            if (paid < reward)
            {
                RefundTreasury(op, paid);
                error = "retinue-error-request-unpaid";
                return false;
            }
        }

        op.Lent.Add(new LentNpc { Owner = owner, Npc = npc, Name = name, Level = level, Reward = reward });
        AddLog(faction, Loc.GetString("faction-ops-log-lent", ("name", name), ("level", level),
            ("operation", OpName(op))));
        Save();
        UpdateFaction(faction);
        error = null;
        return true;
    }

    private string OpName(OpRecord op)
    {
        var name = _proto.TryIndex<FactionOperationPrototype>(op.Proto, out var proto) ? Loc.GetString(proto.Name) : op.Proto;
        return string.IsNullOrEmpty(op.TargetName)
            ? name
            : Loc.GetString("faction-ops-request-title", ("operation", name), ("target", op.TargetName));
    }

    public void AddLog(string faction, string line)
    {
        var log = _save.Log.GetOrNew(faction);
        log.Insert(0, $"[{Stamp()}] {line}");
        if (log.Count > KeptLog)
            log.RemoveRange(KeptLog, log.Count - KeptLog);
    }

    private void AddReport(string faction, string report)
    {
        var reports = _save.Reports.GetOrNew(faction);
        reports.Insert(0, $"[{Stamp()}] {report}");
        if (reports.Count > KeptReports)
            reports.RemoveRange(KeptReports, reports.Count - KeptReports);
    }

    private string Stamp()
    {
        return DateTimeOffset.FromUnixTimeSeconds(_clock.Now).ToString("MM-dd HH:mm");
    }

    // radio style notice to everyone of the faction on shift
    public void Notify(string faction, string message)
    {
        var wrapped = Loc.GetString("chat-manager-sender-announcement-wrap-message",
            ("sender", Loc.GetString("faction-ops-announcer")),
            ("message", FormattedMessage.EscapeText(message)));

        var filter = Filter.Empty().AddWhere(session =>
            session.AttachedEntity is { } mob &&
            string.Equals(PersistentTerritoryFactions.GetTeam(EntityManager, mob), faction, StringComparison.Ordinal));

        _chat.ChatMessageToManyFiltered(filter, ChatChannel.Radio, message, wrapped, EntityUid.Invalid, false, true,
            Color.LightSkyBlue, NoticeSound, -2f);
    }

    public int MembersOnline(string faction)
    {
        var count = 0;
        foreach (var session in _players.Sessions)
        {
            if (session.AttachedEntity is { } mob &&
                string.Equals(PersistentTerritoryFactions.GetTeam(EntityManager, mob), faction, StringComparison.Ordinal))
            {
                count++;
            }
        }

        return count;
    }

    public void OnBattle(WarBattleInfo battle)
    {
        var line = Loc.GetString("warfront-log-battle",
            ("attacker", FactionDisplay.Abbreviation(battle.Attacker)),
            ("defender", battle.Defender == null ? Loc.GetString("warfront-militia") : FactionDisplay.Abbreviation(battle.Defender)),
            ("sector", _warfront.SectorName(battle.Sector)),
            ("outcome", Loc.GetString($"warfront-outcome-{battle.Outcome.ToString().ToLowerInvariant()}")));

        AddLog(battle.Attacker, line);
        if (battle.Defender is { } defender && TryGetDoctrine(defender, out _))
            AddLog(defender, line);
    }

    public void OnCampaignWon(string winner, List<string> losers, int prize)
    {
        var line = Loc.GetString("warfront-campaign-won", ("faction", FactionDisplay.Abbreviation(winner)), ("prize", prize));
        AddLog(winner, line);
        Notify(winner, line);
        foreach (var loser in losers)
        {
            AddLog(loser, line);
            Notify(loser, line);
        }
    }

    public void UpdateFaction(string faction)
    {
        var consoles = EntityQueryEnumerator<TerritoryConsoleComponent>();
        while (consoles.MoveNext(out var uid, out var console))
        {
            if (console.Faction == faction && _ui.IsUiOpen(uid, FactionOpsUiKey.Key))
                UpdateUi((uid, console));
        }
    }

    private void UpdateUi(Entity<TerritoryConsoleComponent> ent)
    {
        foreach (var viewer in _ui.GetActors(ent.Owner, FactionOpsUiKey.Key).ToArray())
        {
            _ui.ServerSendUiMessage(ent.Owner, FactionOpsUiKey.Key, new ViewerUiStateMessage(BuildState(ent, viewer)), viewer);
        }
    }

    public FactionOpsState BuildState(Entity<TerritoryConsoleComponent> console, EntityUid? viewer)
    {
        var state = new FactionOpsState { Faction = console.Comp.Faction };
        if (console.Comp.Faction is not { } faction || !TryGetDoctrine(faction, out var doctrine))
            return state;

        var now = _clock.Now;
        state.Doctrine = doctrine.Doctrine;
        state.CanCommand = viewer != null && _consoles.CanCommand(console, viewer.Value);
        state.Supply = _warfront.GetSupply(faction);
        state.SupplyCap = WarfrontSystem.SupplyCap;
        state.Ore = _warfront.GetOre(faction);
        state.OreCap = WarfrontSystem.OreCap;

        foreach (var id in doctrine.Operations)
        {
            if (!_proto.TryIndex(id, out var proto) || proto.Hidden)
                continue;

            state.Offers.Add(new FactionOpOffer
            {
                Id = proto.ID,
                CooldownLeft = CooldownLeft(faction, proto.ID, now),
                Duration = (int) DurationOf(faction, proto, null, null),
                Targets = BuildTargets(faction, proto),
            });
        }

        foreach (var op in _save.Ops)
        {
            if (op.Faction != faction || !_proto.TryIndex<FactionOperationPrototype>(op.Proto, out var proto))
                continue;

            state.Active.Add(new FactionOpActive
            {
                Id = op.Id,
                Proto = op.Proto,
                Target = string.IsNullOrEmpty(op.TargetName) ? null : op.TargetName,
                Mustering = op.LaunchAt > 0,
                SecondsLeft = (int) Math.Max(0, (op.LaunchAt > 0 ? op.LaunchAt : op.DoneAt) - now),
                Leader = op.Leader,
                Slots = op.Slots,
                WantLevel = op.WantLevel,
                Reward = op.Reward,
                Chance = (int) MathF.Round(ChanceOf(op, proto) * 100f),
                Lent = op.Lent.Select(npc => Loc.GetString("faction-ops-lent-entry", ("name", npc.Name), ("level", npc.Level))).ToList(),
                Invited = op.InvitedNames.ToList(),
                InvitedUsers = op.Invited.ToList(),
                Mine = viewer != null && TryComp<ActorComponent>(viewer.Value, out var me) &&
                       me.PlayerSession.UserId.ToString() == op.LeaderUser,
            });
        }

        state.Members = Members(faction, viewer);

        if (_save.Log.TryGetValue(faction, out var log))
            state.Log = log.ToList();

        if (_save.Reports.TryGetValue(faction, out var reports))
            state.Reports = reports.ToList();

        if (viewer != null)
            state.Payment = _payment.GetState(viewer.Value, faction, TreasuryShare);

        return state;
    }

    private void Load()
    {
        try
        {
            if (_res.UserData.TryReadAllText(SavePath, out var json) &&
                JsonSerializer.Deserialize<OpsSave>(json, Json) is { Version: 1 } saved)
            {
                _save = saved;
            }
        }
        catch (Exception e)
        {
            Log.Error($"Failed to load faction operations: {e}");
        }
    }

    private void Save()
    {
        try
        {
            _res.UserData.WriteAllText(SavePath, JsonSerializer.Serialize(_save, Json));
        }
        catch (Exception e)
        {
            Log.Error($"Failed to save faction operations: {e}");
        }
    }

    private sealed class OpsSave
    {
        public int Version = 1;
        public int NextId = 1;
        public List<OpRecord> Ops = new();
        public Dictionary<string, Dictionary<string, int>> Intel = new();
        public Dictionary<string, Dictionary<string, long>> Cooldowns = new();
        public Dictionary<string, List<string>> Log = new();
        public Dictionary<string, List<string>> Reports = new();

        // personal payouts for leaders who weren't around to take them, by user id
        public Dictionary<string, long> Owed = new();
    }
}

public sealed class OpRecord
{
    public int Id;
    public string Faction = string.Empty;
    public string Proto = string.Empty;
    public string? Target;

    // the sector an offensive sets out from
    public string? From;

    public string TargetName = string.Empty;

    // above zero while it still waits for people
    public long LaunchAt;

    public long StartedAt;
    public long DoneAt;
    public string Leader = string.Empty;
    public string? LeaderUser;
    public int Paid;
    public int Ore;

    // intel it used up and on whom, handed back if it never happens
    public string? IntelOn;
    public int IntelSpent;

    public PaymentSource Source;
    public int Slots;
    public int WantLevel;
    public int Reward;
    public List<LentNpc> Lent = new();

    // user ids the leader asked by name, and what they were called
    public List<string> Invited = new();
    public List<string> InvitedNames = new();

    // a warship on its way into Taypan and who is aboard
    public WarUnitInfo? Ship;
    public List<ShipCrewPick> Crew = new();

    // guns ordered on an arms shipment
    public List<string> Arms = new();
}

public sealed class LentNpc
{
    public string Owner = string.Empty;
    public int Npc;
    public string Name = string.Empty;
    public int Level;
    public int Reward;
}
