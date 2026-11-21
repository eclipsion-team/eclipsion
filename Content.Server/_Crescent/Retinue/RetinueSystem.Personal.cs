using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Content.Server.Administration.Logs;
using Content.Server.Body.Systems;
using Content.Server._Crescent.PoliticalMap;
using Content.Shared._Crescent.Retinue;
using Content.Shared._Crescent.Territory;
using Content.Shared.Bank.Components;
using Content.Shared.Chemistry.Components;
using Content.Shared.Database;
using Content.Shared.FixedPoint;
using Content.Server.GameTicking;
using Content.Shared.Popups;
using Robust.Shared.Player;
using Robust.Shared.Random;
using Robust.Shared.Utility;

namespace Content.Server._Crescent.Retinue;

// a player's own people sent after another player: a file on them, their account, their name, their life
public sealed partial class RetinueSystem
{
    [Dependency] private readonly IAdminLogManager _adminLog = default!;
    [Dependency] private readonly BloodstreamSystem _bloodstream = default!;

    private const int DossierSeconds = 3600;
    private const int DossierBonus = 3;
    private const string Poison = "Tetrodotoxin";

    private bool TryPersonal(
        EntityUid actor,
        string key,
        string faction,
        RetinueData data,
        RetinueNpcData npc,
        string? opId,
        string? targetUser,
        [NotNullWhen(false)] out string? error)
    {
        error = null;
        if (npc.Status != RetinueStatus.Idle)
        {
            error = "retinue-error-busy";
            return false;
        }

        if (opId == null || !_proto.TryIndex<PersonalOperationPrototype>(opId, out var op))
        {
            error = "retinue-error-unknown";
            return false;
        }

        if (npc.Level < op.MinLevel)
        {
            error = "retinue-error-level";
            return false;
        }

        if (RetinueShared.RankOf(data.Merit) < op.MinRank)
        {
            error = "retinue-error-personal-rank";
            return false;
        }

        if (_ticker.RunLevel == GameRunLevel.PostRound)
        {
            error = "retinue-error-personal-round";
            return false;
        }

        var now = _clock.Now;
        if (data.Cooldowns.GetValueOrDefault(op.ID) > now)
        {
            error = "retinue-error-personal-cooldown";
            return false;
        }

        var self = CompOrNull<ActorComponent>(actor)?.PlayerSession.UserId.ToString();
        if (targetUser == null || targetUser == self || FindTarget(targetUser) is not { } target)
        {
            error = "retinue-error-personal-target";
            return false;
        }

        if (Blocked(op, targetUser, target, now) is { } blocked)
        {
            error = blocked;
            return false;
        }

        if (!HasComp<BankAccountComponent>(actor) || !_bank.TryBankWithdraw(actor, op.Price))
        {
            error = "retinue-error-funds";
            return false;
        }

        npc.Status = RetinueStatus.Mission;
        npc.Mission = op.ID;
        npc.Sector = null;
        npc.Target = targetUser;
        npc.TargetName = Name(target);
        npc.OrderedBy = Name(actor);
        npc.Until = now + (long) op.Duration;
        data.Cooldowns[op.ID] = now + (long) op.Cooldown;

        _adminLog.Add(LogType.Action, op.Kind == PersonalOpKind.Assassination ? LogImpact.High : LogImpact.Medium,
            $"{ToPrettyString(actor):player} sent retinue npc {npc.Name} ({key}) on personal operation {op.ID} against {ToPrettyString(target):target}");
        return true;
    }

    private void FinishPersonal(string key, RetinueData data, RetinueNpcData npc, PersonalOperationPrototype op)
    {
        var targetUser = npc.Target;
        var targetName = npc.TargetName ?? string.Empty;
        var orderedBy = npc.OrderedBy ?? string.Empty;
        SetIdle(npc);

        var now = _clock.Now;
        var opName = Loc.GetString(op.Name);
        string line;

        // gone home, dead already or the shift is over: the agent comes back and the money with them
        if (targetUser == null || _ticker.RunLevel == GameRunLevel.PostRound || FindTarget(targetUser) is not { } target)
        {
            data.Coffers += op.Price;
            line = Loc.GetString("retinue-log-personal-cold", ("name", npc.Name), ("operation", opName), ("target", targetName));
            AddLog(data, line);
            Tell(key, line);
            return;
        }

        var chance = RetinueShared.PersonalChance(op, npc.Level, CovertOf(npc), npc.Kit, Guard(key, data, targetUser, target, now));

        // tried is tried, nobody gets a second go at them straight away
        _save.Shields.GetOrNew(targetUser)[op.Kind.ToString()] = now + (long) op.Shield;

        if (_random.Prob(chance))
        {
            AddXp(npc, op.Xp);
            line = Succeed(data, npc, op, target, targetUser, targetName);

            if (op.ExposureSuccess > 0f && _random.Prob(op.ExposureSuccess))
                TellTarget(target, Loc.GetString("retinue-personal-exposed", ("name", orderedBy)));

            _adminLog.Add(LogType.Action, op.Kind == PersonalOpKind.Assassination ? LogImpact.High : LogImpact.Medium,
                $"Personal operation {op.ID} by {orderedBy} ({key}) against {ToPrettyString(target):target} succeeded");
        }
        else
        {
            AddXp(npc, op.Xp / 4);

            // caught at it. the target hears about it, maybe with a name
            TellTarget(target, Loc.GetString($"retinue-personal-caught-{op.Kind.ToString().ToLowerInvariant()}"));
            if (_random.Prob(op.Exposure))
                TellTarget(target, Loc.GetString("retinue-personal-exposed", ("name", orderedBy)));

            var hurt = _random.Prob(op.Risk * (1f - 0.2f * npc.Armor));
            if (hurt && Dies(npc, op.Lethality))
            {
                data.Npcs.Remove(npc);
                line = Loc.GetString("retinue-log-personal-dead", ("name", npc.Name), ("operation", opName), ("target", targetName));
            }
            else if (hurt)
            {
                npc.Status = RetinueStatus.Recovering;
                npc.Until = now + WoundSeconds;
                line = Loc.GetString("retinue-log-personal-hurt", ("name", npc.Name), ("operation", opName), ("target", targetName));
            }
            else
            {
                line = Loc.GetString("retinue-log-personal-bad", ("name", npc.Name), ("operation", opName), ("target", targetName));
            }

            _adminLog.Add(LogType.Action, LogImpact.Low,
                $"Personal operation {op.ID} by {orderedBy} ({key}) against {ToPrettyString(target):target} failed");
        }

        _dirty = true;
        AddLog(data, line);
        Tell(key, line);
    }

    private string Succeed(RetinueData data, RetinueNpcData npc, PersonalOperationPrototype op, EntityUid target, string targetUser,
        string targetName)
    {
        var now = _clock.Now;
        switch (op.Kind)
        {
            case PersonalOpKind.Dossier:
            {
                data.Dossiers[targetUser] = now + DossierSeconds;

                var faction = PersistentTerritoryFactions.GetTeam(EntityManager, target);
                var people = 0;
                var best = 0;
                if (faction != null && _save.Retinues.TryGetValue($"{targetUser}|{faction}", out var theirs) && theirs.Npcs.Count > 0)
                {
                    people = theirs.Npcs.Count;
                    best = theirs.Npcs.Max(n => n.Level);
                }

                var place = Transform(target).GridUid is { } grid ? Name(grid) : Loc.GetString("retinue-personal-open-space");
                return Loc.GetString("retinue-log-personal-dossier", ("name", npc.Name), ("target", targetName),
                    ("faction", faction ?? Loc.GetString("retinue-personal-no-faction")),
                    ("balance", CompOrNull<BankAccountComponent>(target)?.Balance ?? 0),
                    ("people", people), ("level", best), ("place", place));
            }

            case PersonalOpKind.Theft:
            {
                var balance = CompOrNull<BankAccountComponent>(target)?.Balance ?? 0;
                var amount = (int) Math.Min(op.Cap, balance * op.Amount / 100);
                if (amount <= 0 || !_bank.TryBankWithdraw(target, amount))
                    return Loc.GetString("retinue-log-personal-theft-empty", ("name", npc.Name), ("target", targetName));

                data.Coffers += amount;
                TellTarget(target, Loc.GetString("retinue-personal-victim-theft", ("amount", amount)));
                return Loc.GetString("retinue-log-personal-theft", ("name", npc.Name), ("target", targetName), ("amount", amount));
            }

            case PersonalOpKind.Smear:
            {
                var faction = PersistentTerritoryFactions.GetTeam(EntityManager, target);
                var theirs = _save.Retinues.GetOrNew($"{targetUser}|{faction}");
                var loss = Math.Min(theirs.Merit, Math.Max(op.Cap, theirs.Merit * op.Amount / 100));
                theirs.Merit -= loss;

                var before = RetinueShared.RankOf(theirs.Merit + loss);
                var rank = RetinueShared.RankOf(theirs.Merit);
                TellTarget(target, Loc.GetString("retinue-personal-victim-smear", ("loss", loss)));
                if (rank < before)
                    AddLog(theirs, Loc.GetString("retinue-log-standing-lost", ("rank", rank)));

                return Loc.GetString("retinue-log-personal-smear", ("name", npc.Name), ("target", targetName), ("loss", loss));
            }

            case PersonalOpKind.Assassination:
            {
                // slow enough that a medic with dylovene can still pull them through
                var dose = new Solution(Poison, FixedPoint2.New(op.Amount));
                _bloodstream.TryAddToChemicals(target, dose);
                _popup.PopupEntity(Loc.GetString("retinue-personal-victim-poison"), target, target, PopupType.MediumCaution);
                return Loc.GetString("retinue-log-personal-poison", ("name", npc.Name), ("target", targetName));
            }
        }

        return string.Empty;
    }

    // what stands between our agent and them. negative when we have done our homework
    private int Guard(string key, RetinueData data, string targetUser, EntityUid target, long now)
    {
        var guard = 0;
        var faction = PersistentTerritoryFactions.GetTeam(EntityManager, target);
        if (faction != null && _save.Retinues.TryGetValue($"{targetUser}|{faction}", out var theirs))
        {
            var home = theirs.Npcs.Where(n => n.Status == RetinueStatus.Idle).Select(n => n.Level).DefaultIfEmpty(0).Max();
            guard += home / 2;
            guard += 2 * theirs.Npcs.Count(n => n.Status == RetinueStatus.Deployed);
        }

        if (faction != null && Transform(target).GridUid is { } grid &&
            TryComp<PoliticalMapStationComponent>(grid, out var station) && station.Faction == faction)
        {
            guard += 2;
        }

        if (data.Dossiers.GetValueOrDefault(targetUser) > now)
            guard -= DossierBonus;

        return guard;
    }

    private string? Blocked(PersonalOperationPrototype op, string targetUser, EntityUid target, long now)
    {
        if (_save.Shields.TryGetValue(targetUser, out var shields) && shields.GetValueOrDefault(op.Kind.ToString()) > now)
            return "retinue-error-personal-shielded";

        switch (op.Kind)
        {
            case PersonalOpKind.Theft when !HasComp<BankAccountComponent>(target):
                return "retinue-error-personal-no-account";
            case PersonalOpKind.Smear when PersistentTerritoryFactions.GetTeam(EntityManager, target) is not { } faction ||
                                           !_ops.TryGetDoctrine(faction, out _):
                return "retinue-error-personal-no-standing";
        }

        return null;
    }

    private float CovertOf(RetinueNpcData npc)
    {
        return _proto.TryIndex<RetinueRolePrototype>(npc.Role, out var role) ? role.Covert : 1f;
    }

    // somebody on shift with a living body
    private EntityUid? FindTarget(string user)
    {
        var session = _players.Sessions.FirstOrDefault(s => s.UserId.ToString() == user);
        if (session?.AttachedEntity is not { } mob || !_mobState.IsAlive(mob))
            return null;

        return mob;
    }

    private void TellTarget(EntityUid target, string line)
    {
        if (!TryComp<ActorComponent>(target, out var actor))
            return;

        _chat.DispatchServerMessage(actor.PlayerSession, line);
        _popup.PopupEntity(line, target, target, PopupType.Medium);
    }

    private List<PersonalTargetInfo> Targets(string key, RetinueData? data, EntityUid viewer)
    {
        var targets = new List<PersonalTargetInfo>();
        var now = _clock.Now;
        var self = CompOrNull<ActorComponent>(viewer)?.PlayerSession.UserId.ToString();

        foreach (var session in _players.Sessions)
        {
            var user = session.UserId.ToString();
            if (user == self || session.AttachedEntity is not { } mob || !_mobState.IsAlive(mob) ||
                !HasComp<BankAccountComponent>(mob))
            {
                continue;
            }

            var info = new PersonalTargetInfo
            {
                User = user,
                Name = Name(mob),
                Faction = PersistentTerritoryFactions.GetTeam(EntityManager, mob),
                Guard = Guard(key, data ?? new RetinueData(), user, mob, now),
                Dossier = data == null ? 0 : (int) Math.Max(0, data.Dossiers.GetValueOrDefault(user) - now),
            };

            foreach (var op in _proto.EnumeratePrototypes<PersonalOperationPrototype>())
            {
                if (Blocked(op, user, mob, now) is { } blocked)
                    info.Blocked[op.ID] = blocked;
            }

            targets.Add(info);
        }

        return targets.OrderBy(t => t.Name).ToList();
    }
}
