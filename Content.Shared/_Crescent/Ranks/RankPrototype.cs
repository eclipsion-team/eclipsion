using Content.Shared.Roles;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom.Prototype.Array;
using Content.Shared.Localizations;

namespace Content.Shared._Crescent.Ranks;

/// <summary>
///     Used for cosmetic ranks.
/// </summary>
[Prototype]
public sealed partial class RankPrototype : IPrototype, IInheritingPrototype
{
    [ParentDataField(typeof(AbstractPrototypeIdArraySerializer<RankPrototype>))]
    public string[]? Parents { get; private set; }

    [NeverPushInheritance]
    [AbstractDataField]
    public bool Abstract { get; private set; }

    [ViewVariables]
    [IdDataField]
    public string ID { get; private set; } = default!;

    /// <summary>
    ///     The name of the rank.
    /// </summary>
    [AlwaysPushInheritance]
    [DataField("name", required: true)]
    private string _name = default!;

    public string Name
    {
        get => ProtoLoc.Get("rank", ID, "name", _name);
        set => _name = value;
    }

    /// <summary>
    ///     The shortened version of the rank.
    /// </summary>
    [AlwaysPushInheritance]
    [DataField("prefix", required: true)]
    private string _prefix = default!;

    public string Prefix
    {
        get => ProtoLoc.Get("rank", ID, "prefix", _prefix);
        set => _prefix = value;
    }

    [AlwaysPushInheritance]
    [DataField]
    public string? MalePrefix { get; set; }

    [AlwaysPushInheritance]
    [DataField]
    public string? FemalePrefix { get; set; }

    [AlwaysPushInheritance]
    [DataField]
    public string? Paygrade { get; set; }
}