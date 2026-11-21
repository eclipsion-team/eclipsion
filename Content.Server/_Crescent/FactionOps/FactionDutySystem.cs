using System.Linq;
using Content.Server._Crescent.Diplomacy;
using Content.Server._Crescent.Retinue;
using Content.Server._Crescent.Taxation;
using Content.Server._Crescent.Territory;
using Content.Server._Crescent.Warfront;
using Content.Server.Bank;
using Content.Server.Chat.Managers;
using Content.Server.GameTicking;
using Content.Server.NPC.HTN;
using Content.Shared._Crescent.Diplomacy;
using Content.Shared._Crescent.FactionOps;
using Content.Shared._Crescent.Territory;
using Content.Shared.Bank.Components;
using Content.Shared.GameTicking;
using Content.Shared.Mobs;
using Content.Shared.NPC.Components;
using Content.Shared.NPC.Prototypes;
using Robust.Server.Player;
using Robust.Shared.Network;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Server._Crescent.FactionOps;

[ByRefEvent]
public readonly record struct TerritoryCapturedEvent(EntityUid User, string Team, string RegionId);

[ByRefEvent]
public readonly record struct TradeGoodSoldEvent(EntityUid User, int Amount);

[ByRefEvent]
public readonly record struct TerritoryRaidRepelledEvent(EntityUid Grid, string Holder);

public sealed class FactionDutySystem : EntitySystem
{
    [Dependency] private readonly IChatManager _chat = default!;
    [Dependency] private readonly IGameTiming _timing = default!;
    [Dependency] private readonly IPlayerManager _players = default!;
    [Dependency] private readonly IPrototypeManager _proto = default!;
    [Dependency] private readonly IRobustRandom _random = default!;
    [Dependency] private readonly BankSystem _bank = default!;
    [Dependency] private readonly FactionOpsSystem _ops = default!;
    [Dependency] private readonly FactionTreasurySystem _treasury = default!;
    [Dependency] private readonly RatDiplomacySystem _diplomacy = default!;
    [Dependency] private readonly RetinueSystem _retinue = default!;
    [Dependency] private readonly WarfrontSystem _warfront = default!;

    private const int Slots = 3;

    // one nobody can do goes away by itself
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(45);

    private readonly Dictionary<string, List<Duty>> _duties = new();

    // for the round end screen
    private readonly Dictionary<string, int> _done = new();
    private readonly Dictionary<(string Name, string Faction), int> _earned = new();

    // territories a faction held or took this round, retaking those is no capture
    private readonly HashSet<(string Faction, string Region)> _held = new();

    private sealed class Duty
    {
        public string Proto = string.Empty;
        public int Progress;
        public TimeSpan Until;
        public Dictionary<NetUserId, int> Shares = new();
    }

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<MobStateChangedEvent>(OnMobState);
        SubscribeLocalEvent<TerritoryCapturedEvent>(OnCaptured);
        SubscribeLocalEvent<PersistentRegionNeutralizedEvent>(OnNeutralized);
        SubscribeLocalEvent<TerritoryRaidRepelledEvent>(OnRepelled);
        SubscribeLocalEvent<TradeGoodSoldEvent>(OnSold);
        SubscribeLocalEvent<RoundEndTextAppendEvent>(OnRoundEnd);
        SubscribeLocalEvent<RoundRestartCleanupEvent>(OnCleanup);
    }

    private void OnCleanup(RoundRestartCleanupEvent ev)
    {
        _duties.Clear();
        _done.Clear();
        _earned.Clear();
        _held.Clear();
    }

    private void OnMobState(MobStateChangedEvent args)
    {
        if (args.NewMobState != MobState.Dead ||
            args.Origin is not { } killer ||
            HasComp<ActorComponent>(args.Target) ||
            !HasComp<HTNComponent>(args.Target) ||
            !TryComp<NpcFactionMemberComponent>(args.Target, out var member) ||
            member.Factions.Count == 0 ||
            !IsEnemy(killer, member))
        {
            return;
        }

        if (TryComp<ActorComponent>(killer, out var actor))
        {
            if (PersistentTerritoryFactions.GetTeam(EntityManager, killer) is { } faction)
                Advance(faction, FactionDutyKind.Hunt, actor.PlayerSession.UserId);

            return;
        }

        // their retinue's kills are theirs
        if (!TryComp<RetinueCompanionComponent>(killer, out var companion))
            return;

        var key = companion.OwnerKey.Split('|');
        if (key.Length == 2 && Guid.TryParse(key[0], out var owner))
            Advance(key[1], FactionDutyKind.Hunt, new NetUserId(owner));
    }

    // mice and chickens dont count, only things that would shoot back. allies neither
    private bool IsEnemy(EntityUid killer, NpcFactionMemberComponent target)
    {
        if (!TryComp<NpcFactionMemberComponent>(killer, out var own) ||
            !Hates(target.Factions, own.Factions) && !Hates(own.Factions, target.Factions))
        {
            return false;
        }

        var team = PersistentTerritoryFactions.GetTeam(EntityManager, killer);
        if (TryComp<RetinueCompanionComponent>(killer, out var companion))
            team = companion.OwnerKey[(companion.OwnerKey.IndexOf('|') + 1)..];

        if (team == null)
            return true;

        foreach (var faction in target.Factions)
        {
            if (_diplomacy.GetRelation(team, faction) == FactionRelation.Alliance)
                return false;
        }

        return true;
    }

    private bool Hates(HashSet<ProtoId<NpcFactionPrototype>> who, HashSet<ProtoId<NpcFactionPrototype>> whom)
    {
        foreach (var faction in who)
        {
            if (_proto.TryIndex(faction, out var proto) && proto.Hostile.Any(whom.Contains))
                return true;
        }

        return false;
    }

    private void OnSold(ref TradeGoodSoldEvent args)
    {
        if (args.Amount > 0 &&
            TryComp<ActorComponent>(args.User, out var actor) &&
            PersistentTerritoryFactions.GetTeam(EntityManager, args.User) is { } faction)
        {
            Advance(faction, FactionDutyKind.Trade, actor.PlayerSession.UserId, args.Amount);
        }
    }

    private void OnRoundEnd(RoundEndTextAppendEvent ev)
    {
        if (_done.Count == 0)
            return;

        ev.AddLine(Loc.GetString("faction-duty-roundend-header"));
        foreach (var (faction, count) in _done.OrderByDescending(pair => pair.Value))
        {
            ev.AddLine(Loc.GetString("faction-duty-roundend-faction", ("faction", faction), ("count", count)));
        }

        foreach (var (who, amount) in _earned.OrderByDescending(pair => pair.Value).Take(5))
        {
            ev.AddLine(Loc.GetString("faction-duty-roundend-top", ("name", who.Name), ("faction", who.Faction),
                ("amount", amount)));
        }
    }

    private void OnCaptured(ref TerritoryCapturedEvent args)
    {
        // only new ground. abandoning a level 1 territory and raising the flag again, or swapping one
        // back and forth with a friend, would pay out every time the duty came up
        if (!_held.Add((args.Team, args.RegionId)))
            return;

        Advance(args.Team, FactionDutyKind.Capture, CompOrNull<ActorComponent>(args.User)?.PlayerSession.UserId);
    }

    private void OnNeutralized(ref PersistentRegionNeutralizedEvent args)
    {
        _held.Add((args.PreviousOwner, args.RegionId));
    }

    private void OnRepelled(ref TerritoryRaidRepelledEvent args)
    {
        // everybody of theirs who stood on the ground gets a share
        var there = new List<NetUserId>();
        foreach (var session in _players.Sessions)
        {
            if (session.AttachedEntity is { } mob &&
                Transform(mob).GridUid == args.Grid &&
                PersistentTerritoryFactions.GetTeam(EntityManager, mob) == args.Holder)
            {
                there.Add(session.UserId);
            }
        }

        Advance(args.Holder, FactionDutyKind.RepelRaid, there);
    }

    public void Advance(string faction, FactionDutyKind kind, NetUserId? user, int amount = 1)
    {
        Advance(faction, kind, user is { } who ? new List<NetUserId> { who } : new List<NetUserId>(), amount);
    }

    private void Advance(string faction, FactionDutyKind kind, List<NetUserId> users, int amount = 1)
    {
        if (!Fill(faction, out var duties))
            return;

        var changed = false;
        string? done = null;
        foreach (var duty in duties.ToArray())
        {
            if (!_proto.TryIndex<FactionDutyPrototype>(duty.Proto, out var proto) || proto.Kind != kind)
                continue;

            duty.Progress = Math.Min(proto.Goal, duty.Progress + amount);
            foreach (var user in users)
            {
                duty.Shares[user] = duty.Shares.GetValueOrDefault(user) + amount;
            }

            changed = true;
            if (duty.Progress < proto.Goal)
                continue;

            duties.Remove(duty);
            done = proto.ID;
            Complete(faction, duty, proto);
        }

        if (!changed)
            return;

        Fill(faction, out _, done);
        _retinue.RefreshOpen();
    }

    private void Complete(string faction, Duty duty, FactionDutyPrototype proto)
    {
        var total = duty.Shares.Values.Sum();
        var paid = 0;
        var people = 0;

        foreach (var (user, share) in duty.Shares)
        {
            var amount = (int) ((long) proto.Reward * share / total);
            if (amount <= 0 ||
                !_players.TryGetSessionById(user, out var session) ||
                session.AttachedEntity is not { } mob ||
                !HasComp<BankAccountComponent>(mob) ||
                !_bank.TryBankDeposit(mob, amount))
            {
                continue;
            }

            paid += amount;
            people++;
            _retinue.AddMerit(user, faction, amount);
            var who = (Name(mob), faction);
            _earned[who] = _earned.GetValueOrDefault(who) + amount;
            _chat.DispatchServerMessage(session, Loc.GetString("faction-duty-paid",
                ("duty", Loc.GetString(proto.Name)), ("amount", amount)));
        }

        // whatever found nobody to take it goes to the faction
        var treasury = proto.Treasury + proto.Reward - paid;
        if (treasury > 0)
            _treasury.Add(faction, treasury);

        var supply = _warfront.IsWarFaction(faction) ? proto.Supply : 0;
        if (supply > 0)
            _warfront.AddSupply(faction, supply);

        _done[faction] = _done.GetValueOrDefault(faction) + 1;

        var line = Loc.GetString("faction-duty-done", ("duty", Loc.GetString(proto.Name)), ("paid", paid),
            ("people", people), ("treasury", treasury), ("supply", supply));
        _ops.AddLog(faction, line);
        _ops.Notify(faction, line);
        _ops.UpdateFaction(faction);
    }

    private bool Holds(string faction)
    {
        var query = EntityQueryEnumerator<PersistentPoiGridComponent>();
        while (query.MoveNext(out _, out var territory))
        {
            if (territory.Owner == faction)
                return true;
        }

        return false;
    }

    // drops the stale ones and tops the list up
    private bool Fill(string faction, out List<Duty> duties, string? skip = null)
    {
        duties = default!;
        if (!_ops.TryGetDoctrine(faction, out _))
            return false;

        if (!_duties.TryGetValue(faction, out duties!))
            _duties[faction] = duties = new List<Duty>();

        var now = _timing.CurTime;
        duties.RemoveAll(duty => now >= duty.Until || !_proto.HasIndex<FactionDutyPrototype>(duty.Proto));

        if (duties.Count >= Slots)
            return true;

        var holds = Holds(faction);
        var taken = duties.Select(duty => duty.Proto).ToHashSet();
        var pool = new List<FactionDutyPrototype>();
        foreach (var proto in _proto.EnumeratePrototypes<FactionDutyPrototype>())
        {
            // nothing of theirs to raid
            if (proto.Kind is FactionDutyKind.RepelRaid or FactionDutyKind.DepotSales && !holds)
                continue;

            // the one just done does not come straight back
            if (proto.ID != skip && !taken.Contains(proto.ID))
                pool.Add(proto);
        }

        pool.Sort((a, b) => string.CompareOrdinal(a.ID, b.ID));
        while (duties.Count < Slots && pool.Count > 0)
        {
            var proto = _random.PickAndTake(pool);
            duties.Add(new Duty { Proto = proto.ID, Until = now + Lifetime });
        }

        return true;
    }

    // admin: puts a duty on a faction's list now, in place of the oldest when the list is full
    public bool Assign(string faction, string proto)
    {
        if (!_proto.HasIndex<FactionDutyPrototype>(proto) || !Fill(faction, out var duties))
            return false;

        duties.RemoveAll(duty => duty.Proto == proto);
        if (duties.Count >= Slots)
            duties.RemoveAt(0);

        duties.Add(new Duty { Proto = proto, Until = _timing.CurTime + Lifetime });
        _retinue.RefreshOpen();
        return true;
    }

    public List<FactionDutyInfo> GetDuties(string faction, NetUserId? viewer)
    {
        var result = new List<FactionDutyInfo>();
        if (!Fill(faction, out var duties))
            return result;

        var now = _timing.CurTime;
        foreach (var duty in duties)
        {
            var proto = _proto.Index<FactionDutyPrototype>(duty.Proto);
            result.Add(new FactionDutyInfo
            {
                Proto = proto.ID,
                Progress = duty.Progress,
                Goal = proto.Goal,
                Reward = proto.Reward,
                Supply = _warfront.IsWarFaction(faction) ? proto.Supply : 0,
                Treasury = proto.Treasury,
                SecondsLeft = (int) (duty.Until - now).TotalSeconds,
                Mine = viewer is { } who ? duty.Shares.GetValueOrDefault(who) : 0,
            });
        }

        return result;
    }
}
