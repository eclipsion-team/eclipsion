namespace Content.Server._Crescent.Retinue;

[RegisterComponent]
public sealed partial class RetinueCartridgeComponent : Component
{
    [ViewVariables]
    public EntityUid? Loader;
}

// somebody's own npc walking around in the round
[RegisterComponent]
public sealed partial class RetinueCompanionComponent : Component
{
    [ViewVariables]
    public string OwnerKey = string.Empty;

    [ViewVariables]
    public int Npc;
}
