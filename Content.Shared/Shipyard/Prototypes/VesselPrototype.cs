using Content.Shared.Whitelist;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Content.Shared.Localizations;

namespace Content.Shared.Shipyard.Prototypes;

[Prototype("vessel")]
public sealed partial class VesselPrototype : IPrototype
{
    [ViewVariables, IdDataField]
    public string ID { get; private set; } = default!;

    /// <summary>
    /// Already localized name of the vessel.
    /// </summary>
    [DataField("name", required: true)]
    private string _name = string.Empty;

    public string Name
    {
        get => ProtoLoc.Get("vessel", ID, "name", _name);
        set => _name = value;
    }

    /// <summary>
    /// Already localized short description of the vessel.
    /// </summary>
    [DataField("description", required: true)]
    private string _description = string.Empty;

    public string Description
    {
        get => ProtoLoc.Get("vessel", ID, "description", _description);
        set => _description = value;
    }

    /// <summary>
    /// How much the vessel costs to purchase.
    /// </summary>
    [DataField(required: true)]
    public int Price;

    /// <summary>
    /// Path to the shuttle yml to load, e.g. `/Maps/Shuttles/yourshittle.yml`
    /// </summary>
    [DataField(required: true)]
    public ResPath Path = default!;

    /// <summary>
    /// Categories that can be filtered in the UI.
    /// </summary>
    [DataField]
    public List<ProtoId<VesselCategoryPrototype>> Categories = new();

    /// <summary>
    /// If the console does not match this whitelist, the vessel is hidden and can't be bought.
    /// </summary>
    [DataField]
    public EntityWhitelist? Whitelist;

    /// <summary>
    ///     The category of the product. (e.g. Small, Medium, Large, Emergency, Special etc.)
    /// </summary>
    [DataField("category")]
    public string Category = string.Empty;

    /// <summary>
    ///     The group of the product. (e.g. Civilian, Syndicate, Contraband etc.)
    /// </summary>
    [DataField("group")]
    public string Group = string.Empty;
}
