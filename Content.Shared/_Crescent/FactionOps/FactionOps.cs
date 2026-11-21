using Content.Shared._Crescent.Economy;
using Content.Shared._Crescent.Retinue;
using Content.Shared._Crescent.Territory;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._Crescent.FactionOps;

[Serializable, NetSerializable]
public enum FactionDoctrine : byte
{
    Military,
    Corporate,
}

// what a faction can do from the operations tab and what its members keep on their PDA
[Prototype("factionDoctrine")]
public sealed partial class FactionDoctrinePrototype : IPrototype
{
    // the faction id
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField]
    public FactionDoctrine Doctrine;

    [DataField]
    public RetinueKind Retinue;

    [DataField]
    public List<ProtoId<FactionOperationPrototype>> Operations = new();

    [DataField]
    public List<ProtoId<RetinueRolePrototype>> Roles = new();

    [DataField]
    public List<ProtoId<RetinueMissionPrototype>> Missions = new();

    // what the arms shipment can be filled with
    [DataField]
    public List<ProtoId<FactionArmsPrototype>> Arms = new();
}

// one gun on the arms shipment list, it comes with spare magazines
[Prototype("factionArms")]
public sealed partial class FactionArmsPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public EntProtoId Weapon;

    [DataField(required: true)]
    public EntProtoId Ammo;

    [DataField]
    public int AmmoCount = 2;

    [DataField]
    public int Price;

    [DataField]
    public string Caliber = string.Empty;

    // seconds on top of the shipment's own time, heavier guns take longer to source
    [DataField]
    public int Delay;
}

[Serializable, NetSerializable]
public enum FactionOpKind : byte
{
    Trade,
    Intel,
    Embezzle,
    SabotageWorks,
    SabotageDefences,
    SabotageSupply,
    Assault,
    Reinforce,
    Arms,
    Personnel,
    Naval,
    Funding,
    Offensive,
    OreShipment,
    Infiltrate,
    ShipDeployment,
}

[Serializable, NetSerializable]
public enum FactionOpTarget : byte
{
    None,
    Faction,
    EnemyTerritory,
    OwnTerritory,
    Partner,
}

[Prototype("factionOperation")]
public sealed partial class FactionOperationPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public LocId Name;

    [DataField]
    public LocId? Description;

    [DataField(required: true)]
    public FactionOpKind Kind;

    [DataField]
    public FactionOpTarget Target;

    [DataField]
    public int Price;

    // war supply, military only
    [DataField]
    public int Supply;

    // intel on the target it uses up
    [DataField]
    public int Intel;

    // seconds until it lands
    [DataField]
    public float Duration = 300f;

    [DataField]
    public float Cooldown = 600f;

    [DataField]
    public float Chance = 1f;

    // soldiers, drones, credits or minutes, by kind
    [DataField]
    public int Amount;

    // trade payout as a multiple of the price
    [DataField]
    public float MinReturn = 1f;

    [DataField]
    public float MaxReturn = 1f;

    // leader may ask members for their people
    [DataField]
    public bool Personnel;

    // started from somewhere else than the operations list
    [DataField]
    public bool Hidden;
}

[Serializable, NetSerializable]
public sealed class FactionOpTargetInfo
{
    public string Id = string.Empty;
    public string Name = string.Empty;
    public int Intel;

    // loc id of why it can't be picked
    public string? Blocked;
}

[Serializable, NetSerializable]
public sealed class FactionOpOffer
{
    public string Id = string.Empty;
    public int CooldownLeft;

    // seconds it takes from here, the map decides
    public int Duration;
    public List<FactionOpTargetInfo> Targets = new();
}

[Serializable, NetSerializable]
public sealed class FactionOpActive
{
    public int Id;
    public string Proto = string.Empty;
    public string? Target;
    public bool Mustering;
    public int SecondsLeft;
    public string Leader = string.Empty;
    public int Slots;
    public int WantLevel;
    public int Reward;
    public int Chance;
    public List<string> Lent = new();
    public List<string> Invited = new();

    // user ids of the invited, and whether the viewer is the one who ordered it
    public List<string> InvitedUsers = new();
    public bool Mine;
}

// somebody of the faction on shift, for asking them for people
[Serializable, NetSerializable]
public sealed class FactionMemberInfo
{
    public string User = string.Empty;
    public string Name = string.Empty;

    // best level among their people that are free right now, 0 = nobody free
    public int BestLevel;
    public int Free;
}

[Serializable, NetSerializable]
public sealed class FactionOpsState : BoundUserInterfaceState
{
    public List<FactionMemberInfo> Members = new();
    public string? Faction;
    public FactionDoctrine Doctrine;
    public bool CanCommand;
    public int Supply;
    public int SupplyCap;
    public int Ore;
    public int OreCap;
    public List<FactionOpOffer> Offers = new();
    public List<FactionOpActive> Active = new();
    public List<string> Log = new();
    public List<string> Reports = new();
    public TerritoryPaymentState? Payment;
}

[Serializable, NetSerializable]
public sealed class FactionOpStartMessage(
    string operation,
    string? target,
    PaymentSource source,
    int slots,
    int wantLevel,
    int reward,
    List<string> invite,
    List<string>? arms = null) : BoundUserInterfaceMessage
{
    // guns picked for an arms shipment, the same id twice is two of them
    public List<string> Arms { get; private set; } = arms ?? new();

    public string Operation { get; private set; } = operation;
    public string? Target { get; private set; } = target;
    public PaymentSource Source { get; private set; } = source;
    public int Slots { get; private set; } = slots;
    public int WantLevel { get; private set; } = wantLevel;
    public int Reward { get; private set; } = reward;
    public List<string> Invite { get; private set; } = invite;
}

// stop waiting for people and go
[Serializable, NetSerializable]
public sealed class FactionOpLaunchMessage(int id) : BoundUserInterfaceMessage
{
    public int Id { get; private set; } = id;
}

// ask one more member to send people to an operation still mustering
[Serializable, NetSerializable]
public sealed class FactionOpInviteMessage(int id, string user) : BoundUserInterfaceMessage
{
    public int Id { get; private set; } = id;
    public string User { get; private set; } = user;
}

[Serializable, NetSerializable]
public enum FactionOpsUiKey : byte
{
    Key,
}

public static class FactionOpsShared
{
    public const string Home = "HOME";
    public const string Independents = "IND";

    public const int MaxSlots = 3;
    public const int MaxReward = 3000;
    public const int OrePerCrate = 30;
    public const int MaxArms = 3;

    public static int ArmsPrice(IPrototypeManager proto, IEnumerable<string> arms)
    {
        var price = 0;
        foreach (var id in arms)
        {
            if (proto.TryIndex<FactionArmsPrototype>(id, out var gun))
                price += gun.Price;
        }

        return price;
    }

    // crates an ore shipment brings with this much ore in stock
    public static int MaxOreCrates(FactionOperationPrototype proto, int ore)
    {
        return proto.Kind == FactionOpKind.OreShipment ? Math.Clamp(ore / OrePerCrate, 0, proto.Amount) : 0;
    }

    // the whole crate waits for its slowest gun
    public static int ArmsDelay(IPrototypeManager proto, IEnumerable<string> arms)
    {
        var delay = 0;
        foreach (var id in arms)
        {
            if (proto.TryIndex<FactionArmsPrototype>(id, out var gun))
                delay = Math.Max(delay, gun.Delay);
        }

        return delay;
    }

    public static readonly int[] RewardSteps = { 0, 500, 1000, 2000, 3000 };
    public static readonly int[] LevelSteps = { 1, 3, 5, 7 };
}
