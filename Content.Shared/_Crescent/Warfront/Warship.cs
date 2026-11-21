using Content.Shared._Crescent.Economy;
using Content.Shared._Crescent.Territory;
using Content.Shared.Actions;
using Content.Shared.Eui;
using Content.Shared.Roles;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._Crescent.Warfront;

// how well kitted out the crew of a warship brought into Taypan is
[Prototype("shipCrewTier")]
public sealed partial class ShipCrewTierPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public LocId Name;

    // times the soldier role's own price
    [DataField]
    public float PriceMultiplier = 1f;

    [DataField]
    public int Order;

    // put on over the soldier's own kit, by faction. slots in it replace what was there
    [DataField]
    public Dictionary<string, ProtoId<StartingGearPrototype>> Gear = new();
}

[Serializable, NetSerializable]
public sealed class ShipCrewPick
{
    public string Role = string.Empty;
    public string Tier = string.Empty;
}

[Serializable, NetSerializable]
public sealed class WarfrontDeployMessage(string sector, int ship, List<ShipCrewPick> crew, PaymentSource source)
    : BoundUserInterfaceMessage
{
    public string Sector { get; private set; } = sector;
    public int Ship { get; private set; } = ship;
    public List<ShipCrewPick> Crew { get; private set; } = crew;
    public PaymentSource Source { get; private set; } = source;
}

// the "do you want to take command" window for whoever brought the ship in
[Serializable, NetSerializable]
public sealed class WarshipCommandEuiState(string ship, string body) : EuiStateBase
{
    public string Ship = ship;
    public string Body = body;
}

[Serializable, NetSerializable]
public sealed class WarshipCommandChoiceMessage(bool accept) : EuiMessageBase
{
    public bool Accept = accept;
}

public sealed partial class WarshipReturnActionEvent : InstantActionEvent;

public static class WarshipCrew
{
    public static int Price(TerritorySoldierRolePrototype role, ShipCrewTierPrototype tier)
    {
        return (int) MathF.Round(role.Price * tier.PriceMultiplier);
    }
}
