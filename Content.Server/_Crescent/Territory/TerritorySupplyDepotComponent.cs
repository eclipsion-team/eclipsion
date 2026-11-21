namespace Content.Server._Crescent.Territory;

[RegisterComponent]
public sealed partial class TerritorySupplyDepotComponent : Component
{
    // share of every sale that goes to the holder's treasury
    [DataField]
    public float TreasuryShare = 1f;
}
