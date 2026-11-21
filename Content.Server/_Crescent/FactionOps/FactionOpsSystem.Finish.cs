using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Content.Server._Crescent.Territory;
using Content.Server.GameTicking;
using Content.Shared._Crescent.Diplomacy;
using Content.Shared._Crescent.Economy;
using Content.Shared._Crescent.FactionOps;
using Content.Shared._Crescent.Factions;
using Content.Shared._Crescent.Mainframe;
using Content.Shared._Crescent.Territory;
using Content.Shared._Crescent.Warfront;
using Content.Shared.Bank.Components;
using Content.Shared.Physics;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Content.Shared.Shipyard.Prototypes;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;

namespace Content.Server._Crescent.FactionOps;

public sealed partial class FactionOpsSystem
{
    private const float PodSpacing = 0.6f;
    private const int SupplyDelay = 300;

    private bool _wait;
    private bool _calledOff;

    private static readonly EntProtoId OreCrate = "CrateFactionOreShipment";
    private static readonly EntProtoId ArmsCrate = "CrateFactionArms";

    // false = can't land yet, comes round again in a bit
    private bool Finish(OpRecord op)
    {
        if (!_proto.TryIndex<FactionOperationPrototype>(op.Proto, out var proto))
        {
            RefundLent(op);
            _retinue.ReturnLent(op.Lent, false, true);
            return true;
        }

        var lands = proto.Kind is FactionOpKind.Reinforce or FactionOpKind.Arms or FactionOpKind.Personnel
            or FactionOpKind.Naval or FactionOpKind.Assault or FactionOpKind.SabotageWorks
            or FactionOpKind.SabotageDefences or FactionOpKind.OreShipment;

        if (lands && _ticker.RunLevel == GameRunLevel.PostRound)
            return false;

        // in the lobby the target ground isnt loaded yet, it would get called off for nothing
        if (lands && op.Target != null && op.Target != FactionOpsShared.Home &&
            _ticker.RunLevel != GameRunLevel.InRound && !TryGetTargetGrid(op, out _, out _))
        {
            return false;
        }

        var success = _random.Prob(ChanceOf(op, proto));
        var log = true;
        string line;

        switch (proto.Kind)
        {
            case FactionOpKind.Trade:
                line = FinishTrade(op, proto, ref success);
                break;
            case FactionOpKind.Intel:
                line = FinishIntel(op, ref success);
                break;
            case FactionOpKind.Embezzle:
                line = FinishEmbezzle(op, proto, ref success);
                break;
            case FactionOpKind.SabotageWorks:
            case FactionOpKind.SabotageDefences:
                line = FinishSabotage(op, proto, ref success);
                break;
            case FactionOpKind.SabotageSupply:
                line = FinishSupplyRaid(op, proto, ref success);
                break;
            case FactionOpKind.Assault:
                line = FinishAssault(op, proto, ref success);
                break;
            case FactionOpKind.Reinforce:
                line = FinishReinforce(op, proto, ref success);
                break;
            case FactionOpKind.Personnel:
                line = FinishPersonnel(op, proto, ref success);
                break;
            case FactionOpKind.Arms:
                line = FinishArms(op, proto, ref success);
                break;
            case FactionOpKind.Naval:
                line = FinishNaval(op, proto, ref success);
                break;
            case FactionOpKind.Funding:
                _treasury.Add(op.Faction, proto.Amount);
                line = Loc.GetString("faction-ops-result-funding", ("amount", proto.Amount));
                break;
            case FactionOpKind.OreShipment:
                line = FinishOre(op, proto, ref success);
                break;
            case FactionOpKind.Offensive:
                line = FinishOffensive(op, proto, ref success);
                log = false;
                break;
            case FactionOpKind.Infiltrate:
                line = FinishInfiltrate(op, proto, ref success);
                break;
            case FactionOpKind.ShipDeployment:
                line = FinishDeployment(op, proto, ref success);
                break;
            default:
                line = Loc.GetString("faction-ops-result-called-off", ("operation", Loc.GetString(proto.Name)));
                break;
        }

        var calledOff = _calledOff;
        _calledOff = false;

        if (_wait)
        {
            _wait = false;
            return false;
        }

        if (log)
            AddLog(op.Faction, line);

        Notify(op.Faction, line);

        // nothing happened, so nobody earned the reward
        if (calledOff)
            RefundLent(op);

        _retinue.ReturnLent(op.Lent, success, calledOff);

        if (success)
        {
            _duties.Advance(op.Faction, FactionDutyKind.Operations,
                Guid.TryParse(op.LeaderUser, out var leader) ? new NetUserId(leader) : null);
        }

        return true;
    }

    private string FinishTrade(OpRecord op, FactionOperationPrototype proto, ref bool success)
    {
        var partner = op.Target ?? FactionOpsShared.Independents;
        var isFaction = partner != FactionOpsShared.Independents;

        // a deal on paper already makes the run safer
        if (!success && isFaction &&
            _diplomacy.GetRelation(op.Faction, partner) is FactionRelation.Trade or FactionRelation.Alliance)
        {
            success = _random.Prob(0.4f);
        }

        if (!success)
        {
            var saved = (int) (op.Paid * _random.NextFloat(0f, 0.6f));
            PayOut(op, saved);
            return Loc.GetString("faction-ops-result-trade-bad", ("partner", op.TargetName), ("lost", op.Paid - saved));
        }

        var payout = (int) (op.Paid * _random.NextFloat(proto.MinReturn, proto.MaxReturn));
        PayOut(op, payout);

        if (isFaction)
            _treasury.Add(partner, op.Paid / 20);

        return Loc.GetString("faction-ops-result-trade-good", ("partner", op.TargetName), ("profit", payout - op.Paid));
    }

    private string FinishIntel(OpRecord op, ref bool success)
    {
        if (op.Target is not { } target)
        {
            success = false;
            return CalledOff(op);
        }

        if (!success)
        {
            Expose(op.Faction, target);
            return Loc.GetString("faction-ops-result-intel-bad", ("target", op.TargetName));
        }

        SetIntel(op.Faction, target, GetIntel(op.Faction, target) + (_random.Prob(0.3f) ? 2 : 1));
        AddReport(op.Faction, BuildReport(target));
        return Loc.GetString("faction-ops-result-intel-good", ("target", op.TargetName), ("intel", GetIntel(op.Faction, target)));
    }

    private string BuildReport(string target)
    {
        var held = _regions.GetRegions()
            .Where(region => region.Owner == target)
            .Select(region => Loc.GetString("faction-ops-report-territory",
                ("name", TerritoryName(region)), ("level", _progression.GetLevel(region.RegionId))))
            .ToList();

        return Loc.GetString("faction-ops-report",
            ("faction", FactionDisplay.Abbreviation(target)),
            ("treasury", _treasury.Get(target)),
            ("members", MembersOnline(target)),
            ("territories", held.Count == 0 ? Loc.GetString("faction-ops-report-none") : string.Join(", ", held)),
            ("operations", _save.Ops.Count(other => other.Faction == target)),
            ("supply", _warfront.GetSupply(target)));
    }

    private string FinishEmbezzle(OpRecord op, FactionOperationPrototype proto, ref bool success)
    {
        if (op.Target is not { } target || _offline.IsProtected(target))
        {
            success = false;
            return CalledOff(op);
        }

        if (!success)
        {
            Expose(op.Faction, target);
            return Loc.GetString("faction-ops-result-sabotage-bad", ("operation", Loc.GetString(proto.Name)), ("target", op.TargetName));
        }

        var taken = _treasury.TryWithdraw(target, Math.Min(proto.Amount, _treasury.Get(target) / 10));
        _treasury.Add(op.Faction, taken);
        if (taken > 0)
            Notify(target, Loc.GetString("faction-ops-notify-embezzled", ("amount", taken)));

        return Loc.GetString("faction-ops-result-embezzle-good", ("target", op.TargetName), ("amount", taken));
    }

    private string FinishSabotage(OpRecord op, FactionOperationPrototype proto, ref bool success)
    {
        if (!TryGetTargetGrid(op, out var grid, out var territory) ||
            territory.Owner is not { } owner || owner == op.Faction || _offline.IsProtected(owner))
        {
            success = false;
            return CalledOff(op);
        }

        if (!success)
        {
            Expose(op.Faction, owner);
            return Loc.GetString("faction-ops-result-sabotage-bad", ("operation", Loc.GetString(proto.Name)), ("target", op.TargetName));
        }

        var sabotage = EnsureComp<TerritorySabotageComponent>(grid);
        var until = _clock.Now + proto.Amount * 60L;

        if (proto.Kind == FactionOpKind.SabotageWorks)
        {
            sabotage.WorksUntil = until;
            Notify(owner, Loc.GetString("faction-ops-notify-works", ("territory", op.TargetName), ("minutes", proto.Amount)));
        }
        else
        {
            // a second hit while it's already down would remember "off"
            if (sabotage.DefencesUntil == 0)
            {
                sabotage.RestoreAutoDefense = territory.AutoDefense;
                sabotage.RestoreTurrets = territory.TurretsArmed;
            }

            sabotage.DefencesUntil = until;
            _defence.SetOrder(grid, territory, TerritoryDefenceOrder.AutoDefense, false);
            _defence.SetOrder(grid, territory, TerritoryDefenceOrder.TurretsArmed, false);
            Notify(owner, Loc.GetString("faction-ops-notify-defences", ("territory", op.TargetName), ("minutes", proto.Amount)));
        }

        return Loc.GetString("faction-ops-result-sabotage-good", ("operation", Loc.GetString(proto.Name)),
            ("target", op.TargetName), ("minutes", proto.Amount));
    }

    private string FinishSupplyRaid(OpRecord op, FactionOperationPrototype proto, ref bool success)
    {
        if (op.Target is not { } target || _offline.IsProtected(target))
        {
            success = false;
            return CalledOff(op);
        }

        if (!success)
        {
            Expose(op.Faction, target);
            return Loc.GetString("faction-ops-result-sabotage-bad", ("operation", Loc.GetString(proto.Name)), ("target", op.TargetName));
        }

        var taken = _warfront.DrainSupply(target, proto.Amount);
        foreach (var other in _save.Ops)
        {
            if (other.Faction == target && other.LaunchAt == 0)
                other.DoneAt += SupplyDelay;
        }

        Notify(target, Loc.GetString("faction-ops-notify-supply", ("amount", taken)));
        UpdateFaction(target);
        return Loc.GetString("faction-ops-result-supply-good", ("target", op.TargetName), ("amount", taken));
    }

    private string FinishAssault(OpRecord op, FactionOperationPrototype proto, ref bool success)
    {
        var soldiers = SoldiersOf(op.Faction);
        if (soldiers.Count == 0 ||
            !TryGetTargetGrid(op, out var grid, out var territory) ||
            territory.Owner is not { } owner || owner == op.Faction ||
            _diplomacy.GetRelation(op.Faction, owner) != FactionRelation.War ||
            _offline.IsProtected(owner) ||
            !_garrison.TryGetStandard(grid, out var standard) ||
            !TryComp<MapGridComponent>(grid, out var gridComp))
        {
            success = false;
            return CalledOff(op);
        }

        var posts = FindPosts(grid, gridComp, _map.LocalToTile(grid, gridComp, Transform(standard.Value).Coordinates), 8);
        if (posts.Count == 0)
        {
            success = false;
            return CalledOff(op);
        }

        _random.Shuffle(posts);
        for (var i = 0; i < proto.Amount; i++)
        {
            _pods.LaunchAssault(_map.GridTileToLocal(grid, gridComp, posts[i % posts.Count]), _random.Pick(soldiers),
                op.Faction, i * PodSpacing);
        }

        success = true;
        Notify(owner, Loc.GetString("faction-ops-notify-assault", ("territory", op.TargetName)));
        return Loc.GetString("faction-ops-result-assault", ("count", proto.Amount), ("target", op.TargetName));
    }

    private string FinishReinforce(OpRecord op, FactionOperationPrototype proto, ref bool success)
    {
        if (op.Target != FactionOpsShared.Home)
        {
            // lost the ground while they were on the way, they don't get dumped at home instead
            if (!TryGetTargetGrid(op, out var grid, out var territory) ||
                territory.Owner != op.Faction ||
                !_garrison.TryGetStandard(grid, out var standard) ||
                _garrison.CallIn(standard.Value, TerritoryRecruitKind.Garrison, proto.Amount) <= 0)
            {
                return NoHome(op, proto, ref success);
            }

            return Loc.GetString("faction-ops-result-reinforce", ("count", proto.Amount), ("target", op.TargetName));
        }

        var soldiers = SoldiersOf(op.Faction);
        if (soldiers.Count == 0 || !TryGetHome(op.Faction, proto.Amount, out var posts))
            return NoHome(op, proto, ref success);

        for (var i = 0; i < posts.Count; i++)
        {
            _pods.Launch(posts[i], _random.Pick(soldiers), op.Faction, string.Empty, false, null, i * PodSpacing);
        }

        return Loc.GetString("faction-ops-result-reinforce", ("count", proto.Amount),
            ("target", Loc.GetString("faction-ops-target-home")));
    }

    private string FinishPersonnel(OpRecord op, FactionOperationPrototype proto, ref bool success)
    {
        var soldiers = SoldiersOf(op.Faction);
        if (soldiers.Count == 0 || !TryGetHome(op.Faction, proto.Amount, out var posts))
            return NoHome(op, proto, ref success);

        // they fall in behind whoever asked, if that one is still around
        EntityUid? leader = null;
        if (TryGetLeader(op, out var mob) &&
            string.Equals(PersistentTerritoryFactions.GetTeam(EntityManager, mob), op.Faction, StringComparison.Ordinal))
        {
            leader = mob;
        }

        for (var i = 0; i < posts.Count; i++)
        {
            _pods.Launch(posts[i], _random.Pick(soldiers), op.Faction, string.Empty, true, leader, i * PodSpacing);
        }

        return Loc.GetString("faction-ops-result-personnel", ("count", proto.Amount));
    }

    private string FinishArms(OpRecord op, FactionOperationPrototype proto, ref bool success)
    {
        // an order from before the guns could be picked has nothing in it
        if (op.Arms.Count == 0)
            return Undelivered(op, proto, ref success);

        if (!TryGetHome(op.Faction, 1, out var posts))
            return NoHome(op, proto, ref success);

        var contents = new List<EntProtoId>();
        foreach (var id in op.Arms)
        {
            if (!_proto.TryIndex<FactionArmsPrototype>(id, out var gun))
                continue;

            contents.Add(gun.Weapon);
            for (var i = 0; i < gun.AmmoCount; i++)
            {
                contents.Add(gun.Ammo);
            }
        }

        _pods.LaunchCargo(posts[0], ArmsCrate, 0f, contents);
        return Loc.GetString("faction-ops-result-arms", ("count", op.Arms.Count));
    }

    private string FinishOre(OpRecord op, FactionOperationPrototype proto, ref bool success)
    {
        var crates = op.Ore / FactionOpsShared.OrePerCrate;
        if (crates <= 0 || !TryGetHome(op.Faction, crates, out var posts))
            return NoHome(op, proto, ref success);

        for (var i = 0; i < posts.Count; i++)
        {
            _pods.LaunchCargo(posts[i], OreCrate, i * PodSpacing);
        }

        return Loc.GetString("faction-ops-result-ore", ("count", crates));
    }

    private string FinishNaval(OpRecord op, FactionOperationPrototype proto, ref bool success)
    {
        var launched = 0;
        if (TryGetTargetGrid(op, out var grid, out var territory) &&
            territory.Owner == op.Faction &&
            _garrison.TryGetStandard(grid, out var standard) &&
            TryComp<TerritoryDronePicketsComponent>(standard.Value, out var pickets) &&
            pickets.Drones.Count > 0)
        {
            for (var i = 0; i < proto.Amount; i++)
            {
                if (_pickets.TryLaunchBought((standard.Value.Owner, pickets), _random.Pick(pickets.Drones), op.Faction, out _))
                    launched++;
            }
        }

        if (launched == 0)
            return Undelivered(op, proto, ref success);

        return Loc.GetString("faction-ops-result-naval", ("count", launched), ("target", op.TargetName));
    }

    private string FinishOffensive(OpRecord op, FactionOperationPrototype proto, ref bool success)
    {
        var report = op.From == null || op.Target == null
            ? null
            : _warfront.Offensive(op.Faction, op.From, op.Target, LentBonus(op), op.Lent.Count);

        if (report == null)
            return Undelivered(op, proto, ref success);

        success = report.Captured;
        return Loc.GetString("warfront-result-offensive",
            ("sector", op.TargetName),
            ("outcome", Loc.GetString($"warfront-outcome-{report.Outcome.ToString().ToLowerInvariant()}")));
    }

    private string FinishInfiltrate(OpRecord op, FactionOperationPrototype proto, ref bool success)
    {
        // ours by now, nothing left to find out
        if (op.Target is not { } target || !_warfront.CanInfiltrate(op.Faction, target, out _))
            return Undelivered(op, proto, ref success);

        if (!success)
        {
            if (_warfront.SectorOwner(target) is { } owner && TryGetDoctrine(owner, out _))
            {
                var caught = _random.Prob(0.5f)
                    ? Loc.GetString("warfront-notify-agents-caught", ("sector", op.TargetName), ("faction", FactionDisplay.Abbreviation(op.Faction)))
                    : Loc.GetString("warfront-notify-agents-unknown", ("sector", op.TargetName));
                AddLog(owner, caught);
                Notify(owner, caught);
            }

            return Loc.GetString("warfront-result-infiltrate-bad", ("sector", op.TargetName));
        }

        var level = _warfront.Infiltrated(op.Faction, target);
        AddReport(op.Faction, _warfront.DescribeSector(target, level));
        return Loc.GetString("warfront-result-infiltrate-good", ("sector", op.TargetName), ("turns", WarMath.IntelTurns),
            ("level", level), ("top", WarMath.MaxIntel));
    }

    // comes out of FTL docked at the home station, crew at the helm
    private string FinishDeployment(OpRecord op, FactionOperationPrototype proto, ref bool success)
    {
        // ships only come in while there is a round to come into
        if (_ticker.RunLevel != GameRunLevel.InRound)
        {
            _wait = true;
            return string.Empty;
        }

        if (op.Ship is not { } ship || !_proto.TryIndex<VesselPrototype>(ship.Type, out var hull) ||
            HomeStation(op.Faction) is not { } station)
        {
            return Undelivered(op, proto, ref success);
        }

        if (!_shipyard.TryDeliverWarship(station, hull, op.Faction, ship.Name, out var grid))
            return Undelivered(op, proto, ref success);

        op.Ship = null;
        _warshipsThisRound[op.Faction] = _warshipsThisRound.GetValueOrDefault(op.Faction) + 1;
        var crew = _warshipCrew.SpawnCrew(grid.Value, op.Faction, op.LeaderUser, op.Crew, ship.Name);
        success = true;
        return Loc.GetString("faction-ops-result-ship", ("ship", ship.Name), ("count", crew.Count), ("leader", op.Leader));
    }

    private EntityUid? HomeStation(string faction)
    {
        var query = EntityQueryEnumerator<MainframeConsoleComponent, TerritoryConsoleComponent, TransformComponent>();
        while (query.MoveNext(out _, out _, out var console, out var xform))
        {
            if (console.Faction == faction && xform.GridUid is { } grid && _station.GetOwningStation(grid) is { } station)
                return station;
        }

        return null;
    }

    private void RefundLent(OpRecord op)
    {
        foreach (var lent in op.Lent)
        {
            RefundTreasury(op, lent.Reward);
            lent.Reward = 0;
        }
    }

    private static NetUserId? LeaderId(OpRecord op)
    {
        return Guid.TryParse(op.LeaderUser, out var guid) ? new NetUserId(guid) : null;
    }

    // back into the vault, and back into the leader's withdraw share it was taken from
    private void RefundTreasury(OpRecord op, int amount)
    {
        if (amount <= 0)
            return;

        if (LeaderId(op) is { } leader)
            _treasury.RefundCapped(op.Faction, leader, amount);
        else
            _treasury.Add(op.Faction, amount);
    }

    // gives the money back
    private string CalledOff(OpRecord op)
    {
        _calledOff = true;
        if (op.Source == PaymentSource.Personal)
            PayOut(op, op.Paid);
        else
            RefundTreasury(op, op.Paid);
        _warfront.AddOre(op.Faction, op.Ore);

        if (op.IntelSpent > 0 && op.IntelOn != null)
            SetIntel(op.Faction, op.IntelOn, GetIntel(op.Faction, op.IntelOn) + op.IntelSpent);

        // the warship never left, back over its sector if there is still room
        if (op.Ship != null && op.From != null)
        {
            _warfront.ReturnShip(op.Faction, op.From, op.Ship);
            _warfront.ReturnCrew(op.Faction, op.From, op.Crew.Count);
            op.Ship = null;
        }

        return Loc.GetString("faction-ops-result-called-off", ("operation", OpName(op)));
    }

    private string Undelivered(OpRecord op, FactionOperationPrototype proto, ref bool success)
    {
        success = false;
        _warfront.AddSupply(op.Faction, proto.Supply);

        // the ship never got here, no reason to make them wait for the next one
        if (proto.Kind == FactionOpKind.ShipDeployment && _save.Cooldowns.TryGetValue(op.Faction, out var cooldowns))
            cooldowns.Remove(proto.ID);

        return CalledOff(op);
    }

    // no mainframe to drop it at. between rounds that just means wait
    private string NoHome(OpRecord op, FactionOperationPrototype proto, ref bool success)
    {
        if (_ticker.RunLevel == GameRunLevel.InRound)
            return Undelivered(op, proto, ref success);

        _wait = true;
        return string.Empty;
    }

    private void PayOut(OpRecord op, int amount)
    {
        if (amount <= 0)
            return;

        if (op.Source != PaymentSource.Personal || op.LeaderUser == null)
        {
            _treasury.Add(op.Faction, amount);
            return;
        }

        if (TryGetLeader(op, out var mob) &&
            HasComp<BankAccountComponent>(mob) &&
            _bank.TryBankDeposit(mob, amount))
        {
            return;
        }

        // their own money, it waits for them instead of going to the faction
        _save.Owed[op.LeaderUser] = _save.Owed.GetValueOrDefault(op.LeaderUser) + amount;
    }

    private void PayOwed()
    {
        if (_save.Owed.Count == 0)
            return;

        foreach (var (user, amount) in _save.Owed.ToList())
        {
            if (!Guid.TryParse(user, out var guid) ||
                !_players.TryGetSessionById(new NetUserId(guid), out var session) ||
                session.AttachedEntity is not { } mob ||
                !HasComp<BankAccountComponent>(mob) ||
                !_bank.TryBankDeposit(mob, amount))
            {
                continue;
            }

            _save.Owed.Remove(user);
            _chat.DispatchServerMessage(session, Loc.GetString("faction-ops-owed-paid", ("amount", amount)));
            Save();
        }
    }

    private bool TryGetLeader(OpRecord op, out EntityUid mob)
    {
        mob = default;
        if (op.LeaderUser == null ||
            !Guid.TryParse(op.LeaderUser, out var guid) ||
            !_players.TryGetSessionById(new NetUserId(guid), out var session) ||
            session.AttachedEntity is not { } attached)
        {
            return false;
        }

        mob = attached;
        return true;
    }

    // half the time the mark learns who sent the agent
    private void Expose(string faction, string target)
    {
        Notify(target, _random.Prob(0.5f)
            ? Loc.GetString("faction-ops-notify-agent-caught", ("faction", FactionDisplay.Abbreviation(faction)))
            : Loc.GetString("faction-ops-notify-agent-unknown"));
    }

    private bool TryGetTargetGrid(OpRecord op, out EntityUid grid, [NotNullWhen(true)] out PersistentPoiGridComponent? territory)
    {
        grid = default;
        territory = null;

        if (op.Target == null ||
            !_regions.TryGetLiveRegion(op.Target, out var region) ||
            Transform(region).GridUid is not { } regionGrid ||
            !TryComp(regionGrid, out territory))
        {
            return false;
        }

        grid = regionGrid;
        return true;
    }

    private List<EntProtoId> SoldiersOf(string faction)
    {
        var soldiers = new List<EntProtoId>();
        foreach (var role in _proto.EnumeratePrototypes<TerritorySoldierRolePrototype>())
        {
            if (role.Soldiers.TryGetValue(faction, out var soldier))
                soldiers.Add(soldier);
        }

        return soldiers;
    }

    // free floor next to the faction's own mainframe
    private bool TryGetHome(string faction, int count, out List<EntityCoordinates> posts)
    {
        posts = new List<EntityCoordinates>();

        var query = EntityQueryEnumerator<MainframeConsoleComponent, TerritoryConsoleComponent, TransformComponent>();
        while (query.MoveNext(out _, out _, out var console, out var xform))
        {
            if (console.Faction != faction ||
                xform.GridUid is not { } grid ||
                !TryComp<MapGridComponent>(grid, out var gridComp))
            {
                continue;
            }

            var tiles = FindPosts(grid, gridComp, _map.LocalToTile(grid, gridComp, xform.Coordinates), 4);
            if (tiles.Count == 0)
                continue;

            _random.Shuffle(tiles);
            for (var i = 0; i < count; i++)
            {
                posts.Add(_map.GridTileToLocal(grid, gridComp, tiles[i % tiles.Count]));
            }

            return true;
        }

        return false;
    }

    private List<Vector2i> FindPosts(EntityUid grid, MapGridComponent gridComp, Vector2i center, int radius)
    {
        var posts = new List<Vector2i>();
        for (var x = -radius; x <= radius; x++)
        {
            for (var y = -radius; y <= radius; y++)
            {
                if (x * x + y * y > radius * radius)
                    continue;

                var indices = center + new Vector2i(x, y);
                if (!_map.TryGetTileRef(grid, gridComp, indices, out var tile) ||
                    tile.Tile.IsEmpty ||
                    _turf.IsTileBlocked(grid, indices, CollisionGroup.MobMask, gridComp))
                {
                    continue;
                }

                posts.Add(indices);
            }
        }

        return posts;
    }

    private void EndSabotage()
    {
        var now = _clock.Now;
        var query = EntityQueryEnumerator<TerritorySabotageComponent, PersistentPoiGridComponent>();
        while (query.MoveNext(out var uid, out var sabotage, out var territory))
        {
            if (sabotage.DefencesUntil != 0 && now >= sabotage.DefencesUntil)
            {
                sabotage.DefencesUntil = 0;
                if (sabotage.RestoreAutoDefense)
                    _defence.SetOrder(uid, territory, TerritoryDefenceOrder.AutoDefense, true);
                if (sabotage.RestoreTurrets)
                    _defence.SetOrder(uid, territory, TerritoryDefenceOrder.TurretsArmed, true);
            }

            if (sabotage.DefencesUntil == 0 && now >= sabotage.WorksUntil)
                RemCompDeferred<TerritorySabotageComponent>(uid);
        }
    }
}
