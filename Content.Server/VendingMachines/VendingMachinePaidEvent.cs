namespace Content.Server.VendingMachines;

// Eclipsion - raised on the vendor after a buyer paid for something
[ByRefEvent]
public readonly record struct VendingMachinePaidEvent(EntityUid Buyer, int Price);
