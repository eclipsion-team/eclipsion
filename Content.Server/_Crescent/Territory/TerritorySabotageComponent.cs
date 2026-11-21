namespace Content.Server._Crescent.Territory;

// on a territory grid somebody got an agent into
// times are campaign clock seconds and saved with the grid, CurTime would be wrong after a restart
[RegisterComponent]
public sealed partial class TerritorySabotageComponent : Component
{
    [DataField]
    public long WorksUntil;

    [DataField]
    public long DefencesUntil;

    // what the holder had on before the agent switched it off
    [DataField]
    public bool RestoreAutoDefense;

    [DataField]
    public bool RestoreTurrets;
}
