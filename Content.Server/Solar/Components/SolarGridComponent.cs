namespace Content.Server.Solar.Components;

// Eclipsion - panel angle per grid, so one faction's console doesn't turn every panel in the sector
[RegisterComponent, UnsavedComponent]
public sealed partial class SolarGridComponent : Component
{
    [ViewVariables]
    public Angle TargetRotation = Angle.Zero;

    [ViewVariables]
    public Angle TargetVelocity = Angle.Zero;

    [ViewVariables]
    public float TotalPower;

    // set while an anchored tracker stands on the grid
    [ViewVariables]
    public bool Tracking;
}
