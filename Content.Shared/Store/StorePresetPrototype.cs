using Content.Shared.StoreDiscount;
using Robust.Shared.Prototypes;
using Content.Shared.FixedPoint;
using Content.Shared.Localizations;

namespace Content.Shared.Store;

/// <summary>
///     Specifies generic info for initializing a store.
/// </summary>
[Prototype("storePreset")]
[DataDefinition]
public sealed partial class StorePresetPrototype : IPrototype
{
    [ViewVariables] [IdDataField] public string ID { get; private set; } = default!;

    /// <summary>
    /// The name displayed at the top of the store window
    /// </summary>
    [DataField("storeName", required: true)]
    private string _storeName = string.Empty;

    public string StoreName
    {
        get => ProtoLoc.Get("storePreset", ID, "storeName", _storeName);
        private set => _storeName = value;
    }

    /// <summary>
    /// The categories that this store can access
    /// </summary>
    [DataField("categories")]
    public HashSet<ProtoId<StoreCategoryPrototype>> Categories { get; private set; } = new();

    /// <summary>
    /// The inital balance that the store initializes with.
    /// </summary>
    [DataField("initialBalance")]
    public Dictionary<ProtoId<CurrencyPrototype>, FixedPoint2>? InitialBalance { get; private set; }

    /// <summary>
    /// The currencies that are accepted in the store
    /// </summary>
    [DataField("currencyWhitelist")]
    public HashSet<ProtoId<CurrencyPrototype>> CurrencyWhitelist { get; private set; } = new();

    [DataField]
    public SalesSpecifier Sales { get; private set; } = new();
}
