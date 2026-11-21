using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._Crescent.FactionOps;

[Serializable, NetSerializable]
public enum FactionDutyKind : byte
{
    Hunt,
    Capture,
    RepelRaid,
    Operations,
    Trade,
    DepotSales,
}

// a goal the whole faction works on in the round, anybody of theirs can add to it
[Prototype("factionDuty")]
public sealed partial class FactionDutyPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public LocId Name;

    [DataField(required: true)]
    public FactionDutyKind Kind;

    [DataField]
    public int Goal = 1;

    // split between everybody who helped, by how much they did
    [DataField]
    public int Reward;

    // war factions only
    [DataField]
    public int Supply;

    [DataField]
    public int Treasury;
}

[Serializable, NetSerializable]
public sealed class FactionDutyInfo
{
    public string Proto = string.Empty;
    public int Progress;
    public int Goal;
    public int Reward;
    public int Supply;
    public int Treasury;
    public int SecondsLeft;

    // how much of the progress is the viewer's
    public int Mine;
}
