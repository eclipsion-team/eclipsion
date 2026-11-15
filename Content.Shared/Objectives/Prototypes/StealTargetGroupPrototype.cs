using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Content.Shared.Localizations;

namespace Content.Shared.Objectives;

/// <summary>
/// General data about a group of items, such as icon, description, name. Used for Steal objective
/// </summary>
[Prototype("stealTargetGroup")]
public sealed partial class StealTargetGroupPrototype : IPrototype
{
    [IdDataField] public string ID { get; private set; } = default!;
    [DataField("name")] private string _name = string.Empty;

    public string Name
    {
        get => ProtoLoc.Get("stealTargetGroup", ID, "name", _name);
        private set => _name = value;
    }
    [DataField] public SpriteSpecifier Sprite { get; private set; } = SpriteSpecifier.Invalid;
}
