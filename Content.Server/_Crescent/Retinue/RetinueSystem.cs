using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Text.Json;
using Content.Server._Crescent.FactionOps;
using Content.Server._Crescent.NPC;
using Content.Server._Crescent.NpcSquad;
using Content.Server._Crescent.PoliticalMap;
using Content.Server._Crescent.Territory;
using Content.Server._Crescent.Warfront;
using Content.Server.Bank;
using Content.Server.CartridgeLoader;
using Content.Server.Chat.Managers;
using Content.Server.GameTicking;
using Content.Server.Popups;
using Content.Shared._Crescent.FactionOps;
using Content.Shared._Crescent.Retinue;
using Content.Shared._Crescent.Territory;
using Content.Shared._Crescent.Warfront;
using Content.Shared.Bank.Components;
using Content.Shared.CartridgeLoader;
using Content.Shared.GameTicking;
using Content.Shared.Humanoid;
using Content.Shared.Maps;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.PDA;
using Content.Shared.Physics;
using Robust.Server.GameObjects;
using Robust.Server.Player;
using Robust.Shared.ContentPack;
using Robust.Shared.Enums;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Network;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using Robust.Shared.Utility;

namespace Content.Server._Crescent.Retinue;

// a player's own people: noble house, party cell or corporate network. kept between rounds
public sealed partial class RetinueSystem : EntitySystem
{
    [Dependency] private readonly IChatManager _chat = default!;
    [Dependency] private readonly IPlayerManager _players = default!;
    [Dependency] private readonly IPrototypeManager _proto = default!;
    [Dependency] private readonly IResourceManager _res = default!;
    [Dependency] private readonly IRobustRandom _random = default!;
    [Dependency] private readonly BankSystem _bank = default!;
    [Dependency] private readonly CampaignClockSystem _clock = default!;
    [Dependency] private readonly CartridgeLoaderSystem _loader = default!;
    [Dependency] private readonly FactionOpsSystem _ops = default!;
    [Dependency] private readonly FactionDutySystem _duties = default!;
    [Dependency] private readonly GameTicker _ticker = default!;
    [Dependency] private readonly MetaDataSystem _meta = default!;
    [Dependency] private readonly MobStateSystem _mobState = default!;
    [Dependency] private readonly MobThresholdSystem _thresholds = default!;
    [Dependency] private readonly NamingSystem _naming = default!;
    [Dependency] private readonly NpcAimSystem _aim = default!;
    [Dependency] private readonly PopupSystem _popup = default!;
    [Dependency] private readonly SharedMapSystem _map = default!;
    [Dependency] private readonly TerritoryDropPodSystem _pods = default!;
    [Dependency] private readonly NpcSquadSystem _squad = default!;
    [Dependency] private readonly TurfSystem _turf = default!;
    [Dependency] private readonly UserInterfaceSystem _ui = default!;
    [Dependency] private readonly WarfrontSystem _warfront = default!;

    private static readonly ResPath SavePath = new("/retinues.json");
    private static readonly JsonSerializerOptions Json = new() { IncludeFields = true };

    public const int MaxNpcs = 2;
    public const int MaxDeployed = 2;

    private const int WoundSeconds = 1800;
    private const int DownSeconds = 7200;
    private const int RestSeconds = 300;
    private const int LentXp = 80;

    // turns a covert mission's report on a sector stays good
    private const int ScoutTurns = 3;
    private const int KeptLog = 12;

    // chance somebody is lost for good: wounded while lent out, or killed in the round
    private const float LentLethality = 0.15f;
    private const float RoundLethality = 0.2f;

    private RetinueSave _save = new();
    private bool _dirty;
    private float _sinceSave;
    private float _sinceTick;
    private float _sinceUi;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<RetinueCartridgeComponent, CartridgeUiReadyEvent>(OnUiReady);
        SubscribeLocalEvent<RetinueCartridgeComponent, CartridgeMessageEvent>(OnUiMessage);
        SubscribeLocalEvent<RetinueCompanionComponent, MobStateChangedEvent>(OnCompanionState);
        SubscribeLocalEvent<RetinueCompanionComponent, ComponentShutdown>(OnCompanionGone);
        SubscribeLocalEvent<RetinueCompanionLandedEvent>(OnCompanionLanded);
        SubscribeLocalEvent<RoundRestartCleanupEvent>(OnRoundRestart);

        Load();
    }

    public override void Shutdown()
    {
        base.Shutdown();
        _dirty = true;
        Save();
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        _sinceTick += frameTime;
        if (_sinceTick >= 2f)
        {
            _sinceTick = 0f;
            Tick();
        }

        _sinceUi += frameTime;
        if (_sinceUi >= 5f)
        {
            _sinceUi = 0f;
            RefreshOpen();
        }

        if (!_dirty)
            return;

        _sinceSave += frameTime;
        if (_sinceSave >= 30f)
            Save();
    }

    private void Tick()
    {
        var now = _clock.Now;
        foreach (var (key, data) in _save.Retinues)
        {
            foreach (var npc in data.Npcs.ToList())
            {
                // the operation is gone (lost save, reset), otherwise they'd be away for ever
                if (npc.Status == RetinueStatus.Lent)
                {
                    if (!_ops.IsLent(key, npc.Id))
                        SetIdle(npc);

                    continue;
                }

                if (npc.Until > now)
                    continue;

                if (npc.Status == RetinueStatus.Mission)
                    FinishMission(key, data, npc);
                else if (npc.Status == RetinueStatus.Recovering)
                    SetIdle(npc);
            }
        }
    }

    private void FinishMission(string key, RetinueData data, RetinueNpcData npc)
    {
        var missionId = npc.Mission;
        if (missionId != null && _proto.TryIndex<PersonalOperationPrototype>(missionId, out var personal))
        {
            FinishPersonal(key, data, npc, personal);
            return;
        }

        var site = npc.Sector;
        SetIdle(npc);

        if (missionId == null ||
            !_proto.TryIndex<RetinueMissionPrototype>(missionId, out var mission) ||
            !_proto.TryIndex<RetinueRolePrototype>(npc.Role, out var role))
        {
            return;
        }

        var plan = RetinueShared.Plan(_proto, mission, site);
        var gear = mission.Category == RetinueMissionCategory.Combat ? npc.Weapon : npc.Kit;
        var chance = RetinueShared.Chance(npc.Level, role.Aptitude(mission.Category), gear, plan.Difficulty);
        var name = site == null
            ? Loc.GetString(mission.Name)
            : Loc.GetString("retinue-mission-at", ("mission", Loc.GetString(mission.Name)), ("sector", _warfront.SectorName(site)));
        string line;

        if (_random.Prob(chance))
        {
            AddXp(npc, plan.Xp);
            data.Coffers += plan.Reward;
            line = Loc.GetString("retinue-log-mission-good", ("name", npc.Name), ("mission", name), ("reward", plan.Reward));

            // a covert job behind their lines brings back what stands there
            var faction = key[(key.IndexOf('|') + 1)..];
            if (site != null && mission.Category == RetinueMissionCategory.Covert &&
                _warfront.IsWarFaction(faction) && _warfront.SectorOwner(site) != faction &&
                _random.Prob(_warfront.ScoutChance(site)))
            {
                _warfront.Infiltrated(faction, site, ScoutTurns);
                _ops.AddLog(faction, Loc.GetString("retinue-log-scouted", ("name", npc.Name), ("sector", _warfront.SectorName(site))));
            }
        }
        else
        {
            AddXp(npc, plan.Xp / 4);
            var hurt = _random.Prob(plan.Risk * (1f - 0.2f * npc.Armor));
            if (hurt && Dies(npc, plan.Lethality))
            {
                data.Npcs.Remove(npc);
                line = Loc.GetString("retinue-log-mission-dead", ("name", npc.Name), ("mission", name));
            }
            else if (hurt)
            {
                npc.Status = RetinueStatus.Recovering;
                npc.Until = _clock.Now + WoundSeconds;
                line = Loc.GetString("retinue-log-mission-hurt", ("name", npc.Name), ("mission", name));
            }
            else
            {
                line = Loc.GetString("retinue-log-mission-bad", ("name", npc.Name), ("mission", name));
            }
        }

        AddLog(data, line);
        Tell(key, line);
    }

    // people a leader borrowed come home
    public void ReturnLent(List<LentNpc> lent, bool success, bool calledOff = false)
    {
        foreach (var entry in lent)
        {
            if (!_save.Retinues.TryGetValue(entry.Owner, out var data))
                continue;

            data.Coffers += entry.Reward;
            _dirty = true;

            var npc = data.Npcs.FirstOrDefault(n => n.Id == entry.Npc);
            if (npc == null || npc.Status != RetinueStatus.Lent)
                continue;

            SetIdle(npc);

            // never went anywhere, no xp and no wounds
            if (calledOff)
            {
                var back = Loc.GetString("retinue-log-lent-called-off", ("name", npc.Name));
                AddLog(data, back);
                Tell(entry.Owner, back);
                continue;
            }

            AddXp(npc, success ? LentXp : LentXp / 2);

            string line;
            var hurt = !success && _random.Prob(0.25f * (1f - 0.2f * npc.Armor));
            if (hurt && Dies(npc, LentLethality))
            {
                data.Npcs.Remove(npc);
                line = Loc.GetString("retinue-log-lent-dead", ("name", npc.Name));
            }
            else if (hurt)
            {
                npc.Status = RetinueStatus.Recovering;
                npc.Until = _clock.Now + WoundSeconds;
                line = Loc.GetString("retinue-log-lent-hurt", ("name", npc.Name));
            }
            else
            {
                line = Loc.GetString(success ? "retinue-log-lent-good" : "retinue-log-lent-bad", ("name", npc.Name),
                    ("reward", entry.Reward));
            }

            AddLog(data, line);
            Tell(entry.Owner, line);
        }
    }

    private void OnUiReady(Entity<RetinueCartridgeComponent> ent, ref CartridgeUiReadyEvent args)
    {
        ent.Comp.Loader = args.Loader;
        UpdateUi(args.Loader, GetLoaderMob(args.Loader), null);
    }

    private void OnUiMessage(Entity<RetinueCartridgeComponent> ent, ref CartridgeMessageEvent args)
    {
        if (args is not RetinueUiMessageEvent message)
            return;

        var loader = GetEntity(args.LoaderUid);
        ent.Comp.Loader = loader;

        string? notice = null;
        if (!Act(args.Actor, message, out var error))
            notice = Loc.GetString(error);

        UpdateUi(loader, args.Actor, notice);
    }

    public bool Act(EntityUid actor, RetinueUiMessageEvent message, [NotNullWhen(false)] out string? error)
    {
        if (!TryGetOwner(actor, out var key, out var faction, out var doctrine))
        {
            error = "retinue-ui-unavailable";
            return false;
        }

        _dirty = true;
        return Handle(actor, key, faction, doctrine, _save.Retinues.GetOrNew(key), message, out error);
    }

    private bool Handle(
        EntityUid actor,
        string key,
        string faction,
        FactionDoctrinePrototype doctrine,
        RetinueData data,
        RetinueUiMessageEvent message,
        [NotNullWhen(false)] out string? error)
    {
        error = null;
        var npc = data.Npcs.FirstOrDefault(n => n.Id == message.Npc);

        switch (message.Action)
        {
            case RetinueAction.Rename:
                return TryRename(actor, data, message.Arg, out error);

            case RetinueAction.Collect:
                if (data.Coffers <= 0 || !_bank.TryBankDeposit(actor, data.Coffers))
                {
                    error = "retinue-error-collect";
                    return false;
                }

                data.Coffers = 0;
                return true;

            case RetinueAction.Recruit:
                return TryRecruit(actor, doctrine, data, message.Arg, out error);
        }

        if (npc == null)
        {
            error = "retinue-error-unknown";
            return false;
        }

        switch (message.Action)
        {
            case RetinueAction.Mission:
                if (npc.Status != RetinueStatus.Idle)
                {
                    error = "retinue-error-busy";
                    return false;
                }

                if (message.Arg == null || !doctrine.Missions.Contains(message.Arg) ||
                    !_proto.TryIndex<RetinueMissionPrototype>(message.Arg, out var mission))
                {
                    error = "retinue-error-unknown";
                    return false;
                }

                if (npc.Level < mission.MinLevel)
                {
                    error = "retinue-error-level";
                    return false;
                }

                string? site = null;
                if (mission.Site != RetinueMissionSite.None)
                {
                    if (message.Sector is not { } sectorId ||
                        !_proto.TryIndex<WarSectorPrototype>(sectorId, out var sector) ||
                        !RetinueShared.SiteFits(mission, sector, _warfront.SectorOwner(sectorId) ?? string.Empty, faction))
                    {
                        error = "retinue-error-site";
                        return false;
                    }

                    site = sector.ID;
                }

                npc.Status = RetinueStatus.Mission;
                npc.Mission = mission.ID;
                npc.Sector = site;
                npc.Until = _clock.Now + RetinueShared.Plan(_proto, mission, site).Seconds;
                return true;

            case RetinueAction.UpgradeWeapon:
            case RetinueAction.UpgradeArmor:
            case RetinueAction.UpgradeKit:
                return TryUpgrade(actor, data, npc, message.Action, out error);

            case RetinueAction.Summon:
                return TrySummon(actor, key, faction, data, npc, out error);

            case RetinueAction.Recall:
                return TryRecall(key, npc, out error);

            case RetinueAction.Dismiss:
                if (npc.Status != RetinueStatus.Idle && npc.Status != RetinueStatus.Recovering)
                {
                    error = "retinue-error-busy";
                    return false;
                }

                data.Npcs.Remove(npc);
                return true;

            case RetinueAction.Lend:
                if (npc.Status != RetinueStatus.Idle)
                {
                    error = "retinue-error-busy";
                    return false;
                }

                if (!_ops.TryLend(message.Op, faction, key, npc.Id, npc.Name, npc.Level, out error))
                    return false;

                npc.Status = RetinueStatus.Lent;
                npc.Until = long.MaxValue;
                return true;

            case RetinueAction.Personal:
                return TryPersonal(actor, key, faction, data, npc, message.Arg, message.Target, out error);
        }

        error = "retinue-error-unknown";
        return false;
    }

    private bool TryRename(EntityUid actor, RetinueData data, string? name, [NotNullWhen(false)] out string? error)
    {
        error = null;
        name = name?.Trim() ?? string.Empty;

        if (name.Length == 0 || name.Length > RetinueShared.MaxNameLength ||
            !name.All(c => char.IsLetterOrDigit(c) || c is ' ' or '-' or '\''))
        {
            error = "retinue-error-name";
            return false;
        }

        if (TryComp<ActorComponent>(actor, out var session) && _chat.IsMessageFiltered(session.PlayerSession, name, "retinue name"))
        {
            error = "retinue-error-name";
            return false;
        }

        data.Name = name;
        return true;
    }

    private bool TryRecruit(EntityUid actor, FactionDoctrinePrototype doctrine, RetinueData data, string? roleId,
        [NotNullWhen(false)] out string? error)
    {
        error = null;
        if (roleId == null || !doctrine.Roles.Contains(roleId) || !_proto.TryIndex<RetinueRolePrototype>(roleId, out var role))
        {
            error = "retinue-error-unknown";
            return false;
        }

        var rank = RetinueShared.RankOf(data.Merit);
        if (data.Npcs.Count >= MaxNpcs)
        {
            error = "retinue-error-full";
            return false;
        }

        if (!HasComp<BankAccountComponent>(actor) || !_bank.TryBankWithdraw(actor, RetinueShared.Price(role.Price, rank)))
        {
            error = "retinue-error-funds";
            return false;
        }

        var npc = new RetinueNpcData
        {
            Id = data.NextId++,
            Name = _naming.GetName("Human", _random.Prob(0.5f) ? Gender.Male : Gender.Female),
            Role = role.ID,
        };

        data.Npcs.Add(npc);
        AddLog(data, Loc.GetString("retinue-log-recruited", ("name", npc.Name), ("role", Loc.GetString(role.Name))));
        return true;
    }

    private bool TryUpgrade(EntityUid actor, RetinueData data, RetinueNpcData npc, RetinueAction action, [NotNullWhen(false)] out string? error)
    {
        error = null;
        if (npc.Status == RetinueStatus.Deployed)
        {
            error = "retinue-error-busy";
            return false;
        }

        var tier = action switch
        {
            RetinueAction.UpgradeWeapon => npc.Weapon,
            RetinueAction.UpgradeArmor => npc.Armor,
            _ => npc.Kit,
        };

        if (tier >= RetinueShared.MaxTier)
        {
            error = "retinue-error-maxed";
            return false;
        }

        if (!HasComp<BankAccountComponent>(actor) || !_bank.TryBankWithdraw(actor, RetinueShared.Price(RetinueShared.UpgradePrices[tier], RetinueShared.RankOf(data.Merit))))
        {
            error = "retinue-error-funds";
            return false;
        }

        if (action == RetinueAction.UpgradeWeapon)
            npc.Weapon++;
        else if (action == RetinueAction.UpgradeArmor)
            npc.Armor++;
        else
            npc.Kit++;

        return true;
    }

    private bool TrySummon(EntityUid actor, string key, string faction, RetinueData data, RetinueNpcData npc,
        [NotNullWhen(false)] out string? error)
    {
        error = null;
        if (npc.Status != RetinueStatus.Idle)
        {
            error = "retinue-error-busy";
            return false;
        }

        if (!_proto.TryIndex<RetinueRolePrototype>(npc.Role, out var role) ||
            role.Soldier is not { } soldierRole ||
            !_proto.TryIndex(soldierRole, out var soldiers) ||
            !soldiers.Soldiers.TryGetValue(faction, out var body))
        {
            error = "retinue-error-no-body";
            return false;
        }

        if (data.Npcs.Count(n => n.Status == RetinueStatus.Deployed) >= MaxDeployed)
        {
            error = "retinue-error-deployed";
            return false;
        }

        // escorts and picked up soldiers share the same two places
        if (_squad.Room(actor) <= 0)
        {
            error = "retinue-error-squad-full";
            return false;
        }

        if (_ticker.RunLevel == GameRunLevel.PostRound || !_mobState.IsAlive(actor))
        {
            error = "retinue-error-busy";
            return false;
        }

        // only where the faction's pods can reach: its own station or ground it holds
        var xform = Transform(actor);
        if (xform.GridUid is not { } grid || !TryComp<MapGridComponent>(grid, out var gridComp) || !IsFriendlyGround(grid, faction))
        {
            error = "retinue-error-ground";
            return false;
        }

        var posts = FindPosts(grid, gridComp, _map.LocalToTile(grid, gridComp, xform.Coordinates), 2);
        if (posts.Count == 0)
        {
            error = "retinue-error-ground";
            return false;
        }

        _pods.LaunchCompanion(_map.GridTileToLocal(grid, gridComp, _random.Pick(posts)), body, faction, actor, key, npc.Id);
        npc.Status = RetinueStatus.Deployed;
        npc.Until = long.MaxValue;
        npc.Since = _clock.Now;
        return true;
    }

    private bool IsFriendlyGround(EntityUid grid, string faction)
    {
        if (TryComp<PersistentPoiGridComponent>(grid, out var territory) && territory.Owner == faction)
            return true;

        return TryComp<PoliticalMapStationComponent>(grid, out var station) && station.Faction == faction;
    }

    private bool TryRecall(string key, RetinueNpcData npc, [NotNullWhen(false)] out string? error)
    {
        error = null;
        if (npc.Status != RetinueStatus.Deployed)
        {
            error = "retinue-error-not-deployed";
            return false;
        }

        if (TryGetCompanion(key, npc.Id, out var body))
        {
            if (!_mobState.IsAlive(body))
            {
                error = "retinue-error-down";
                return false;
            }

            Spawn("EffectSparks", Transform(body).Coordinates);
            Del(body);
        }

        // Del already sent it home through the shutdown, unless the pod never landed
        if (npc.Status == RetinueStatus.Deployed)
            ComeHome(npc);

        return true;
    }

    private bool TryGetCompanion(string key, int npc, out EntityUid body)
    {
        var query = EntityQueryEnumerator<RetinueCompanionComponent>();
        while (query.MoveNext(out var uid, out var companion))
        {
            if (companion.OwnerKey != key || companion.Npc != npc)
                continue;

            body = uid;
            return true;
        }

        body = default;
        return false;
    }

    private void OnCompanionLanded(ref RetinueCompanionLandedEvent args)
    {
        if (!TryGetNpc(args.Owner, args.Npc, out var data, out var npc) || npc.Status != RetinueStatus.Deployed)
        {
            Del(args.Soldier);
            return;
        }

        var companion = EnsureComp<RetinueCompanionComponent>(args.Soldier);
        companion.OwnerKey = args.Owner;
        companion.Npc = args.Npc;

        _meta.SetEntityName(args.Soldier, string.IsNullOrEmpty(data.Name)
            ? npc.Name
            : Loc.GetString("retinue-companion-name", ("name", npc.Name), ("house", data.Name)));

        var health = 1f + 0.04f * (npc.Level - 1) + 0.1f * npc.Armor;
        foreach (var state in new[] { MobState.Dead, MobState.Critical })
        {
            if (_thresholds.TryGetThresholdForState(args.Soldier, state, out var threshold))
                _thresholds.SetMobStateThreshold(args.Soldier, threshold.Value * health, state);
        }

        _aim.Sharpen(args.Soldier, MathF.Max(0.45f, 1f - 0.03f * (npc.Level - 1) - 0.08f * npc.Weapon));
    }

    private void OnCompanionState(Entity<RetinueCompanionComponent> ent, ref MobStateChangedEvent args)
    {
        if (args.NewMobState != MobState.Dead)
            return;

        // the corpse isnt theirs anymore, otherwise deleting it later sends a resummoned npc home
        RemCompDeferred<RetinueCompanionComponent>(ent);

        if (!TryGetNpc(ent.Comp.OwnerKey, ent.Comp.Npc, out var data, out var npc) ||
            npc.Status != RetinueStatus.Deployed)
        {
            return;
        }

        _dirty = true;
        if (Dies(npc, RoundLethality))
        {
            data.Npcs.Remove(npc);
            var dead = Loc.GetString("retinue-log-killed", ("name", npc.Name));
            AddLog(data, dead);
            Tell(ent.Comp.OwnerKey, dead);
            return;
        }

        // carried off and patched up, out for a good while
        npc.Status = RetinueStatus.Recovering;
        npc.Until = _clock.Now + DownSeconds;
        npc.Xp /= 2;
        _dirty = true;

        var line = Loc.GetString("retinue-log-fallen", ("name", npc.Name));
        AddLog(data, line);
        Tell(ent.Comp.OwnerKey, line);
    }

    private void OnCompanionGone(Entity<RetinueCompanionComponent> ent, ref ComponentShutdown args)
    {
        if (TryGetNpc(ent.Comp.OwnerKey, ent.Comp.Npc, out _, out var npc) && npc.Status == RetinueStatus.Deployed)
            ComeHome(npc);
    }

    private void ComeHome(RetinueNpcData npc)
    {
        var minutes = (int) Math.Clamp((_clock.Now - npc.Since) / 60, 0, 60);
        AddXp(npc, minutes * 2);
        npc.Status = RetinueStatus.Recovering;
        npc.Until = _clock.Now + RestSeconds;
        npc.Mission = null;
        _dirty = true;
    }

    private void OnRoundRestart(RoundRestartCleanupEvent ev)
    {
        foreach (var data in _save.Retinues.Values)
        {
            foreach (var npc in data.Npcs)
            {
                if (npc.Status == RetinueStatus.Deployed)
                    ComeHome(npc);
            }
        }

        _dirty = true;
        Save();
    }

    // armor keeps people alive
    private bool Dies(RetinueNpcData npc, float chance)
    {
        return _random.Prob(Math.Clamp(chance * (1f - 0.2f * npc.Armor), 0f, 1f));
    }

    private void SetIdle(RetinueNpcData npc)
    {
        npc.Status = RetinueStatus.Idle;
        npc.Until = 0;
        npc.Mission = null;
        npc.Sector = null;
        npc.Target = null;
        npc.TargetName = null;
        npc.OrderedBy = null;
        _dirty = true;
    }

    private void AddXp(RetinueNpcData npc, int amount)
    {
        npc.Xp += Math.Max(0, amount);
        while (npc.Level < RetinueShared.MaxLevel && npc.Xp >= RetinueShared.XpForNext(npc.Level))
        {
            npc.Xp -= RetinueShared.XpForNext(npc.Level);
            npc.Level++;
        }

        if (npc.Level >= RetinueShared.MaxLevel)
            npc.Xp = 0;

        _dirty = true;
    }

    private static void AddLog(RetinueData data, string line)
    {
        data.Log.Insert(0, line);
        if (data.Log.Count > KeptLog)
            data.Log.RemoveRange(KeptLog, data.Log.Count - KeptLog);
    }

    // popup for the owner if they are on
    private void Tell(string key, string line)
    {
        var split = key.IndexOf('|');
        if (split <= 0 ||
            !Guid.TryParse(key[..split], out var guid) ||
            !_players.TryGetSessionById(new NetUserId(guid), out var session) ||
            session.AttachedEntity is not { } mob)
        {
            return;
        }

        _popup.PopupEntity(line, mob, mob);
    }

    private bool TryGetNpc(string key, int id, [NotNullWhen(true)] out RetinueData? data, [NotNullWhen(true)] out RetinueNpcData? npc)
    {
        npc = null;
        if (!_save.Retinues.TryGetValue(key, out data))
            return false;

        npc = data.Npcs.FirstOrDefault(n => n.Id == id);
        return npc != null;
    }

    public bool TryGetOwner(
        EntityUid actor,
        [NotNullWhen(true)] out string? key,
        [NotNullWhen(true)] out string? faction,
        [NotNullWhen(true)] out FactionDoctrinePrototype? doctrine)
    {
        key = null;
        doctrine = null;
        faction = PersistentTerritoryFactions.GetTeam(EntityManager, actor);

        if (faction == null ||
            !TryComp<ActorComponent>(actor, out var session) ||
            !_ops.TryGetDoctrine(faction, out doctrine))
        {
            return false;
        }

        key = $"{session.PlayerSession.UserId}|{faction}";
        return true;
    }

    public void RefreshOpen()
    {
        var query = EntityQueryEnumerator<RetinueCartridgeComponent>();
        while (query.MoveNext(out var uid, out var cartridge))
        {
            if (cartridge.Loader is not { } loader ||
                !TryComp<CartridgeLoaderComponent>(loader, out var comp) ||
                comp.ActiveProgram != uid ||
                !_ui.IsUiOpen(loader, PdaUiKey.Key))
            {
                continue;
            }

            UpdateUi(loader, GetLoaderMob(loader), null);
        }
    }

    private void UpdateUi(EntityUid loader, EntityUid? user, string? notice)
    {
        var state = new RetinueUiState
        {
            MaxNpcs = MaxNpcs,
            MaxDeployed = MaxDeployed,
            Notice = notice,
        };

        if (user != null && TryGetOwner(user.Value, out var key, out var faction, out var doctrine))
        {
            var now = _clock.Now;
            state.Available = true;
            state.Kind = doctrine.Retinue;
            state.Faction = faction;
            state.Roles = doctrine.Roles.Select(role => role.Id).ToList();
            state.Missions = doctrine.Missions.Select(mission => mission.Id).ToList();
            state.Requests = _ops.GetRequests(faction, CompOrNull<ActorComponent>(user.Value)?.PlayerSession.UserId.ToString());
            state.Duties = _duties.GetDuties(faction, CompOrNull<ActorComponent>(user.Value)?.PlayerSession.UserId);
            state.Sectors = _warfront.SectorOwners(faction);
            state.PersonalOps = _proto.EnumeratePrototypes<PersonalOperationPrototype>()
                .OrderBy(op => op.MinLevel)
                .Select(op => op.ID)
                .ToList();

            var data = _save.Retinues.GetValueOrDefault(key);
            state.Targets = Targets(key, data, user.Value);

            if (data != null)
            {
                state.Name = data.Name;
                state.Coffers = data.Coffers;
                state.Merit = data.Merit;
                state.Rank = RetinueShared.RankOf(data.Merit);
                state.Log = data.Log.ToList();

                foreach (var (op, until) in data.Cooldowns)
                {
                    if (until > now)
                        state.PersonalCooldowns[op] = (int) (until - now);
                }

                foreach (var npc in data.Npcs)
                {
                    state.Npcs.Add(new RetinueNpcInfo
                    {
                        Id = npc.Id,
                        Name = npc.Name,
                        Role = npc.Role,
                        Level = npc.Level,
                        Xp = npc.Xp,
                        XpNext = RetinueShared.XpForNext(npc.Level),
                        Weapon = npc.Weapon,
                        Armor = npc.Armor,
                        Kit = npc.Kit,
                        Status = npc.Status,
                        SecondsLeft = npc.Status is RetinueStatus.Mission or RetinueStatus.Recovering
                            ? (int) Math.Max(0, npc.Until - now)
                            : 0,
                        Mission = npc.Mission,
                        Sector = npc.Sector,
                        Target = npc.TargetName,
                    });
                }
            }
        }

        _loader.UpdateCartridgeUiState(loader, state);
    }

    private EntityUid? GetLoaderMob(EntityUid loader)
    {
        var uid = loader;
        for (var i = 0; i < 32; i++)
        {
            if (TryComp<ActorComponent>(uid, out var actor) && actor.PlayerSession.AttachedEntity == uid &&
                HasComp<MobStateComponent>(uid))
            {
                return uid;
            }

            var parent = Transform(uid).ParentUid;
            if (!parent.IsValid())
                break;

            uid = parent;
        }

        return null;
    }

    private List<Vector2i> FindPosts(EntityUid grid, MapGridComponent gridComp, Vector2i center, int radius)
    {
        var posts = new List<Vector2i>();
        for (var x = -radius; x <= radius; x++)
        {
            for (var y = -radius; y <= radius; y++)
            {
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

    // standing with the faction, from what field duties paid them
    public void AddMerit(NetUserId user, string faction, int credits)
    {
        var key = $"{user}|{faction}";
        if (!_save.Retinues.TryGetValue(key, out var data))
            _save.Retinues[key] = data = new RetinueData();

        var before = RetinueShared.RankOf(data.Merit);
        data.Merit += Math.Max(1, credits / 100);
        _dirty = true;

        var rank = RetinueShared.RankOf(data.Merit);
        if (rank > before)
            AddLog(data, Loc.GetString("retinue-log-standing", ("rank", rank)));
    }

    // people at home that could be lent right now, and the best level among them
    public (int Best, int Free) FreePeople(string key)
    {
        if (!_save.Retinues.TryGetValue(key, out var data))
            return (0, 0);

        var free = data.Npcs.Where(npc => npc.Status == RetinueStatus.Idle).ToList();
        return (free.Count == 0 ? 0 : free.Max(npc => npc.Level), free.Count);
    }

    // admin: straight into somebody's roster
    public RetinueData? GetData(string key)
    {
        return _save.Retinues.GetValueOrDefault(key);
    }

    private void Load()
    {
        try
        {
            if (_res.UserData.TryReadAllText(SavePath, out var json) &&
                JsonSerializer.Deserialize<RetinueSave>(json, Json) is { Version: 1 } saved)
            {
                _save = saved;
            }
        }
        catch (Exception e)
        {
            Log.Error($"Failed to load retinues: {e}");
        }

        // nobody is walking around after a restart
        foreach (var data in _save.Retinues.Values)
        {
            foreach (var npc in data.Npcs)
            {
                if (npc.Status == RetinueStatus.Deployed)
                    SetIdle(npc);
            }

            // rosters from when six were allowed: the two best stay, the rest are paid off
            if (data.Npcs.Count <= MaxNpcs)
                continue;

            foreach (var npc in data.Npcs.OrderByDescending(n => n.Level).ThenByDescending(n => n.Xp).Skip(MaxNpcs).ToList())
            {
                data.Npcs.Remove(npc);
                if (_proto.TryIndex<RetinueRolePrototype>(npc.Role, out var role))
                    data.Coffers += role.Price;

                AddLog(data, Loc.GetString("retinue-log-roster-cut", ("name", npc.Name)));
            }

            _dirty = true;
        }
    }

    private void Save()
    {
        _sinceSave = 0f;
        if (!_dirty)
            return;

        try
        {
            _res.UserData.WriteAllText(SavePath, JsonSerializer.Serialize(_save, Json));
            _dirty = false;
        }
        catch (Exception e)
        {
            Log.Error($"Failed to save retinues: {e}");
        }
    }

    private sealed class RetinueSave
    {
        public int Version = 1;
        public Dictionary<string, RetinueData> Retinues = new();

        // user id -> personal operation kind -> when somebody may try it on them again
        public Dictionary<string, Dictionary<string, long>> Shields = new();
    }
}

public sealed class RetinueData
{
    public string Name = string.Empty;
    public int Merit;
    public int NextId = 1;

    // what missions and loans brought in, waiting to be collected
    public int Coffers;

    public List<RetinueNpcData> Npcs = new();
    public List<string> Log = new();

    // personal operation id -> when it can be ordered again
    public Dictionary<string, long> Cooldowns = new();

    // user id -> when our file on them goes stale
    public Dictionary<string, long> Dossiers = new();
}

public sealed class RetinueNpcData
{
    public int Id;
    public string Name = string.Empty;
    public string Role = string.Empty;
    public int Level = 1;
    public int Xp;
    public int Weapon;
    public int Armor;
    public int Kit;
    public RetinueStatus Status;
    public long Until;
    public long Since;
    public string? Mission;
    public string? Sector;

    // a personal operation: who after, what they are called, and who sent them
    public string? Target;
    public string? TargetName;
    public string? OrderedBy;
}
