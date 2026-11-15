using Robust.Shared.Prototypes;
using Content.Shared.Localizations;

namespace Content.Shared.Salvage.Expeditions.Modifiers;

[Prototype("salvageLightMod")]
public sealed partial class SalvageLightMod : IPrototype, IBiomeSpecificMod
{
    [IdDataField] public string ID { get; private set; } = default!;

    [DataField("desc")] private string _description = string.Empty;

    public string Description
    {
        get => ProtoLoc.Get("salvageLightMod", ID, "desc", _description);
        private set => _description = value;
    }

    /// <inheritdoc/>
    [DataField("cost")]
    public float Cost { get; private set; } = 0f;

    /// <inheritdoc/>
    [DataField("biomes")]
    public List<ProtoId<SalvageBiomeModPrototype>>? Biomes { get; private set; } = null;

    [DataField("color", required: true)] public Color? Color;
}
