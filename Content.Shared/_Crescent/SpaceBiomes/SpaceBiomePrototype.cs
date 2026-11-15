using Robust.Shared.Prototypes;
using Content.Shared.Localizations;

namespace Content.Shared._Crescent.SpaceBiomes;

[Prototype("crescentFactionBiome")]
public sealed partial class SpaceBiomePrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)] //can't be automatically validated since parallax prototype is available only for clients
    public string Parallax = "";

    [DataField("name", required: true)]
    private string _name = "";

    public string Name
    {
        get => ProtoLoc.Get("crescentFactionBiome", ID, "name", _name);
        set => _name = value;
    }

    [DataField("description", required: false)]
    private string _description = "";

    public string Description
    {
        get => ProtoLoc.Get("crescentFactionBiome", ID, "description", _description);
        set => _description = value;
    }

    /// <summary>
    /// Time of interpolation between current parallax and a new one in seconds
    /// Does not include time to load new parallax textures
    /// </summary>
    [DataField(required: true)]
    public int SwapDuration;
}
