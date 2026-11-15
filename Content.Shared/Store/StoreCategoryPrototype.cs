using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Content.Shared.Localizations;

namespace Content.Shared.Store;

/// <summary>
///     Used to define different categories for a store.
/// </summary>
[Prototype("storeCategory")]
[Serializable, NetSerializable, DataDefinition]
public sealed partial class StoreCategoryPrototype : IPrototype
{
    private string _name = string.Empty;

    [ViewVariables]
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField("name")]
    private string _rawName = "";

    public string Name
    {
        get => ProtoLoc.Get("storeCategory", ID, "name", _rawName);
        private set => _rawName = value;
    }

    [DataField("priority")]
    public int Priority { get; private set; } = 0;
}
