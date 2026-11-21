using Content.Shared._Crescent.Territory;
using Content.Shared._Crescent.Warfront;
using Content.Shared.CartridgeLoader;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._Crescent.Retinue;

[Serializable, NetSerializable]
public enum RetinueKind : byte
{
    House,
    Party,
    Network,
}

[Serializable, NetSerializable]
public enum RetinueMissionCategory : byte
{
    Combat,
    Covert,
    Commerce,
}

[Serializable, NetSerializable]
public enum RetinueStatus : byte
{
    Idle,
    Mission,
    Deployed,
    Recovering,
    Lent,
}

[Prototype("retinueRole")]
public sealed partial class RetinueRolePrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public LocId Name;

    [DataField]
    public LocId? Description;

    [DataField]
    public int Price = 5000;

    // the body it comes down in, none = never leaves the office
    [DataField]
    public ProtoId<TerritorySoldierRolePrototype>? Soldier;

    [DataField]
    public float Combat = 1f;

    [DataField]
    public float Covert = 1f;

    [DataField]
    public float Commerce = 1f;

    public float Aptitude(RetinueMissionCategory category)
    {
        return category switch
        {
            RetinueMissionCategory.Combat => Combat,
            RetinueMissionCategory.Covert => Covert,
            _ => Commerce,
        };
    }
}

[Prototype("retinueMission")]
public sealed partial class RetinueMissionPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public LocId Name;

    [DataField]
    public LocId? Description;

    [DataField]
    public RetinueMissionCategory Category;

    // seconds
    [DataField]
    public float Duration = 600f;

    [DataField]
    public int Difficulty = 1;

    [DataField]
    public int Xp = 50;

    [DataField]
    public int Reward;

    // chance to come back hurt when it goes wrong
    [DataField]
    public float Risk = 0.3f;

    [DataField]
    public int MinLevel = 1;

    // which sectors of the outer map it can be sent to, None = stays home
    [DataField]
    public RetinueMissionSite Site;

    // only sectors of these kinds, empty = any kind
    [DataField]
    public List<WarSectorKind> Kinds = new();

    // chance a wounded one does not make it at all
    [DataField]
    public float Lethality = 0.1f;
}

[Serializable, NetSerializable]
public enum RetinueMissionSite : byte
{
    None,
    // any sector
    Any,
    // ours
    Own,
    // ours or militia
    Friendly,
    // not ours
    Foreign,
    // held by another faction
    Enemy,
}

[Serializable, NetSerializable]
public enum PersonalOpKind : byte
{
    Dossier,
    Theft,
    Smear,
    Assassination,
}

// a player's own business against another player, done by one of their people
[Prototype("personalOperation")]
public sealed partial class PersonalOperationPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public LocId Name;

    [DataField]
    public LocId? Description;

    [DataField(required: true)]
    public PersonalOpKind Kind;

    // out of the player's own account up front, win or lose
    [DataField]
    public int Price;

    // seconds
    [DataField]
    public float Duration = 600f;

    [DataField]
    public float Cooldown = 1800f;

    [DataField]
    public int MinLevel = 1;

    // standing with the faction it takes before anybody lets you do this
    [DataField]
    public int MinRank;

    [DataField]
    public float Chance = 0.5f;

    [DataField]
    public int Difficulty;

    [DataField]
    public int Xp = 50;

    [DataField]
    public float Risk = 0.3f;

    [DataField]
    public float Lethality = 0.1f;

    // chance the target finds out who sent them, when the agent is caught and when it went fine
    [DataField]
    public float Exposure = 0.5f;

    [DataField]
    public float ExposureSuccess;

    // percent taken, units of poison, by kind
    [DataField]
    public int Amount;

    [DataField]
    public int Cap;

    // seconds nobody can try this kind on the same person again
    [DataField]
    public float Shield = 2700f;
}

[Serializable, NetSerializable]
public sealed class PersonalTargetInfo
{
    public string User = string.Empty;
    public string Name = string.Empty;
    public string? Faction;

    // added to the difficulty: their own people, bodyguards, home ground, minus our file on them
    public int Guard;

    // seconds our file on them stays good
    public int Dossier;

    // operation id -> loc id of why it can't be done to them right now
    public Dictionary<string, string> Blocked = new();
}

// what a mission comes to once the place is picked
public struct RetinueMissionPlan
{
    public int Seconds;
    public int Xp;
    public int Reward;
    public int Difficulty;
    public float Risk;
    public float Lethality;
    public int Hops;
}

[Serializable, NetSerializable]
public sealed class RetinueNpcInfo
{
    public int Id;
    public string Name = string.Empty;
    public string Role = string.Empty;
    public int Level;
    public int Xp;
    public int XpNext;
    public int Weapon;
    public int Armor;
    public int Kit;
    public RetinueStatus Status;
    public int SecondsLeft;
    public string? Mission;
    public string? Sector;

    // who a personal operation is aimed at
    public string? Target;
}

[Serializable, NetSerializable]
public sealed class RetinueRequestInfo
{
    public int OpId;
    public string Operation = string.Empty;
    public string Leader = string.Empty;
    public int WantLevel;
    public int Reward;
    public int SlotsLeft;
    public int SecondsLeft;

    // the leader asked this player by name
    public bool Invited;
}

[Serializable, NetSerializable]
public sealed class RetinueUiState : BoundUserInterfaceState
{
    public bool Available;
    public RetinueKind Kind;
    public string? Faction;
    public string Name = string.Empty;
    public int Coffers;
    public int Merit;
    public int Rank;
    public int MaxNpcs;
    public int MaxDeployed;
    public List<RetinueNpcInfo> Npcs = new();
    public List<string> Roles = new();
    public List<string> Missions = new();
    public List<RetinueRequestInfo> Requests = new();
    public List<FactionOps.FactionDutyInfo> Duties = new();
    public List<string> Log = new();
    public string? Notice;

    // who holds what on the outer map, "" = militia
    public Dictionary<string, string> Sectors = new();

    public List<string> PersonalOps = new();
    public List<PersonalTargetInfo> Targets = new();

    // operation id -> seconds until this player can order it again
    public Dictionary<string, int> PersonalCooldowns = new();
}

[Serializable, NetSerializable]
public enum RetinueAction : byte
{
    Recruit,
    Rename,
    Mission,
    UpgradeWeapon,
    UpgradeArmor,
    UpgradeKit,
    Summon,
    Recall,
    Dismiss,
    Collect,
    Lend,
    Personal,
}

[Serializable, NetSerializable]
public sealed class RetinueUiMessageEvent(RetinueAction action, int npc = 0, string? arg = null, int op = 0, string? sector = null,
    string? target = null)
    : CartridgeMessageEvent
{
    public readonly RetinueAction Action = action;
    public readonly int Npc = npc;
    public readonly string? Arg = arg;
    public readonly int Op = op;
    public readonly string? Sector = sector;

    // user id a personal operation goes after
    public readonly string? Target = target;
}

public static class RetinueShared
{
    public const int MaxLevel = 10;
    public const int MaxTier = 3;
    public const int MaxNameLength = 24;
    public const int TravelSeconds = 300;

    public static readonly int[] UpgradePrices = { 3000, 8000, 20000 };

    // merit a member needs for each standing, earned on field duties
    public static readonly int[] MeritRanks = { 0, 50, 150, 400, 1000 };

    public const float DiscountPerRank = 0.05f;

    public static int RankOf(int merit)
    {
        var rank = 0;
        for (var i = 1; i < MeritRanks.Length; i++)
        {
            if (merit >= MeritRanks[i])
                rank = i;
        }

        return rank;
    }

    public static int Price(int price, int rank)
    {
        return (int) MathF.Round(price * (1f - rank * DiscountPerRank));
    }

    // much harsher than missions: only a seasoned spy with good kit and some homework gets anywhere
    public static float PersonalChance(PersonalOperationPrototype op, int level, float covert, int kit, int guard)
    {
        var effective = level * covert + kit * 0.75f;
        return Math.Clamp(op.Chance + (effective - op.Difficulty - guard) * 0.06f, 0.02f, 0.9f);
    }

    // can this mission be run there, owner "" = militia
    public static bool SiteFits(RetinueMissionPrototype mission, WarSectorPrototype sector, string owner, string faction)
    {
        // Crescent itself is home, a corporation's headquarters out on its own lane can still be visited
        if (WarMath.IsHub(sector) || mission.Site == RetinueMissionSite.None)
            return false;

        if (mission.Kinds.Count > 0 && !mission.Kinds.Contains(sector.Kind))
            return false;

        return mission.Site switch
        {
            RetinueMissionSite.Own => owner == faction,
            RetinueMissionSite.Friendly => owner == faction || owner == string.Empty,
            RetinueMissionSite.Foreign => owner != faction,
            RetinueMissionSite.Enemy => owner != faction && owner != string.Empty,
            _ => true,
        };
    }

    // the further from Crescent the longer, harder and better paid. a bank pays traders, a fort fights back
    public static RetinueMissionPlan Plan(IPrototypeManager proto, RetinueMissionPrototype mission, string? sectorId)
    {
        var plan = new RetinueMissionPlan
        {
            Seconds = (int) mission.Duration,
            Xp = mission.Xp,
            Reward = mission.Reward,
            Difficulty = mission.Difficulty,
            Risk = mission.Risk,
            Lethality = mission.Lethality,
        };

        if (sectorId == null || !proto.TryIndex<WarSectorPrototype>(sectorId, out var sector))
            return plan;

        var hops = Math.Max(1, WarMath.HopsFromCrescent(proto, sectorId));
        var far = hops - 1;
        var xp = 1f + 0.25f * far;
        var reward = 1f + 0.35f * far;
        var difficulty = far;

        switch (sector.Kind)
        {
            case WarSectorKind.Bank:
                reward *= mission.Category == RetinueMissionCategory.Combat ? 1.2f : 1.6f;
                difficulty += 1;
                break;
            case WarSectorKind.Trade:
                reward *= mission.Category == RetinueMissionCategory.Commerce ? 1.35f : 1.1f;
                break;
            case WarSectorKind.Mine:
                if (mission.Category == RetinueMissionCategory.Commerce)
                    reward *= 1.15f;
                break;
            case WarSectorKind.Fortress:
                reward *= 1.3f;
                xp *= 1.3f;
                difficulty += 2;
                break;
            case WarSectorKind.Barracks:
                if (mission.Category == RetinueMissionCategory.Combat)
                    xp *= 1.4f;
                difficulty += 1;
                break;
            case WarSectorKind.Shipyard:
                if (mission.Category == RetinueMissionCategory.Covert)
                    reward *= 1.25f;
                difficulty += 1;
                break;
            case WarSectorKind.Institute:
                xp *= 1.5f;
                break;
            case WarSectorKind.Logistics:
                if (mission.Category != RetinueMissionCategory.Combat)
                    reward *= 1.2f;
                break;
        }

        if (sector.Capital)
        {
            reward *= 1.5f;
            xp *= 1.2f;
            difficulty += 2;
        }

        plan.Hops = hops;
        plan.Seconds += hops * TravelSeconds;
        plan.Xp = (int) MathF.Round(mission.Xp * xp);
        plan.Reward = (int) MathF.Round(mission.Reward * reward / 50f) * 50;
        plan.Difficulty += difficulty;
        plan.Risk = Math.Min(0.9f, mission.Risk + 0.05f * far);
        plan.Lethality = Math.Min(0.5f, mission.Lethality + 0.03f * far);
        return plan;
    }

    public static int XpForNext(int level)
    {
        return level >= MaxLevel ? 0 : level * 100;
    }

    public static float Chance(int level, float aptitude, int gear, int difficulty)
    {
        var effective = level * aptitude + gear * 0.75f;
        return Math.Clamp(0.5f + (effective - difficulty) * 0.08f, 0.1f, 0.95f);
    }
}
