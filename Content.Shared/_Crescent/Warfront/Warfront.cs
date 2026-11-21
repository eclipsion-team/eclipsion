using System.Linq;
using System.Numerics;
using Content.Shared._Crescent.FactionOps;
using Content.Shared._Crescent.Territory;
using Content.Shared.Shipyard.Prototypes;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._Crescent.Warfront;

[Serializable, NetSerializable]
public enum WarSectorKind : byte
{
    Plain,
    Fortress,
    Mine,
    Trade,
    Shipyard,
    Bank,
    Barracks,
    Institute,
    Logistics,
}

// a group of sectors that pays extra to whoever holds all of it
[Prototype("warRegion")]
public sealed partial class WarRegionPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public LocId Name;

    [DataField]
    public int Credits;

    [DataField]
    public int Supply;

    // where the title goes on the map, middle of the sectors if not set
    [DataField]
    public Vector2? Label;
}

[Prototype("warSector")]
public sealed partial class WarSectorPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public LocId Name;

    [DataField]
    public Vector2 Position;

    [DataField]
    public List<ProtoId<WarSectorPrototype>> Links = new();

    // who starts with it, nobody = local militia
    [DataField]
    public string? Owner;

    // supply per turn
    [DataField]
    public int Value = 1;

    [DataField]
    public bool Capital;

    // on the map but nobody marches on it. with an owner it's that faction's own home outside the war
    [DataField]
    public bool Locked;

    // a long empty lane, counts as this many jumps more out from Crescent
    [DataField]
    public int Remote;

    [DataField]
    public ProtoId<WarRegionPrototype>? Region;

    [DataField]
    public WarSectorKind Kind;

    // into the holder's treasury every turn
    [DataField]
    public int Credits;

    // into the holder's ore stock every turn
    [DataField]
    public int Ore;

    [DataField]
    public float Defence = 1.2f;

    // won battles it takes before it changes hands
    [DataField]
    public int Hold = 3;

    [DataField]
    public Dictionary<ProtoId<WarUnitPrototype>, int> Garrison = new();

    // warships it starts with in orbit
    [DataField]
    public Dictionary<ProtoId<VesselPrototype>, int> Fleet = new();
}

[Prototype("warUnit")]
public sealed partial class WarUnitPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public LocId Name;

    [DataField]
    public LocId? Equipment;

    [DataField]
    public int Power = 10;

    [DataField]
    public int Soldiers;

    [DataField]
    public int Ships;

    // supply to raise one, 0 = can't be raised
    [DataField]
    public int Price;
}

[Serializable, NetSerializable]
public enum WarOutcome : byte
{
    DecisiveVictory,
    CloseVictory,
    CloseDefeat,
    DecisiveDefeat,
}

[Serializable, NetSerializable]
public sealed class WarUnitInfo
{
    public int Id;
    public string Type = string.Empty;
    public string Name = string.Empty;
    public int Strength;
    public int Veterancy;
}

[Serializable, NetSerializable]
public sealed class WarSectorInfo
{
    public string Id = string.Empty;
    public string? Owner;
    public List<WarUnitInfo> Units = new();

    // warships in orbit, Type is the vessel prototype
    public List<WarUnitInfo> Ships = new();

    // how many ships, -1 when the viewer doesn't know
    public int ShipCount = -1;

    // battles it can still lose before it falls
    public int Hold;

    public int LastAttack;

    // false = the viewer has nobody in there, units and hold are left out
    public bool Known = true;

    // how much of it the viewer knows, 0 to WarMath.MaxIntel. see WarMath for what each step shows
    public int Intel = WarMath.MaxIntel;

    // false = in the fog, the flag over it isn't known either
    public bool OwnerKnown = true;

    // how many units stand there, -1 when the viewer doesn't know
    public int UnitCount = -1;

    // turns the report on it is still good for, 0 = no clock on it
    public int IntelTurns;

    // what sending agents in would take, for sectors that are not the viewer's
    public int InfiltrateSeconds;
    public int InfiltrateChance;

    // a corporation's agent network sits in here
    public bool Cell;

    // a corporation can only send agents next to its headquarters or its network
    public bool InReach = true;
}

[Serializable, NetSerializable]
public enum WarMoveKind : byte
{
    Offensive,
    Agents,
    Support,
    Caravan,
    Warship,
}

// something of ours on the road, drawn moving along the lanes
[Serializable, NetSerializable]
public sealed class WarMoveInfo
{
    public WarMoveKind Kind;
    public string From = string.Empty;
    public string To = string.Empty;
    public string Name = string.Empty;
    public bool Mustering;
    public int SecondsLeft;
    public int Total;
}

[Serializable, NetSerializable]
public sealed class WarForceInfo
{
    public string Type = string.Empty;
    public string Name = string.Empty;
    public int Before;
    public int After;
    public int Veterancy;
}

[Serializable, NetSerializable]
public sealed class WarBattleInfo
{
    public int Id;
    public int Turn;
    public long Time;
    public int MinutesAgo;
    public string Sector = string.Empty;
    public string From = string.Empty;
    public string Attacker = string.Empty;
    public string? Defender;
    public WarOutcome Outcome;
    public int AttackerPower;
    public int DefenderPower;
    public bool Captured;
    public int HoldLeft;
    public int Commanders;

    // somebody else's fight, the viewer only heard how it ended
    public bool Hidden;

    public List<WarForceInfo> AttackerForces = new();
    public List<WarForceInfo> DefenderForces = new();

    // the fleets meet first. lose that and nobody lands
    public bool SpaceBattle;
    public bool SpaceWon;
    public List<WarForceInfo> AttackerShips = new();
    public List<WarForceInfo> DefenderShips = new();
}

[Serializable, NetSerializable]
public sealed class WarfrontState : BoundUserInterfaceState
{
    public string? Faction;
    public bool CanCommand;
    public int Supply;
    public int SupplyCap;
    public int Ore;
    public int OreCap;

    // what the viewer's faction gets every turn
    public int IncomeCredits;
    public int IncomeOre;
    public int IncomeSupply;

    public int Turn;
    public int NextTurnSeconds;
    public List<WarSectorInfo> Sectors = new();
    public List<WarBattleInfo> Battles = new();
    public Dictionary<string, int> Victories = new();
    public Dictionary<string, Color> Colors = new();

    // sectors our own offensives are already forming up against
    public List<string> Pending = new();

    // where each of those sets out from, same order as Pending
    public List<string> PendingFrom = new();

    // sectors every war faction holds, the map itself only shows what the viewer can see
    public Dictionary<string, int> Held = new();

    // sectors our agents are on their way into
    public List<string> Infiltrating = new();

    public List<WarMoveInfo> Moves = new();

    // a corporation with a headquarters out here: no armies, only agents
    public bool Corporate;
    public int Cells;
    public int CellIncome;

    // members on shift who can be asked for people
    public List<FactionMemberInfo> Members = new();

    // hulls our yards can lay down, and what is on the slips now
    public List<string> Fleet = new();
    public List<WarBuildInfo> Building = new();

    // bringing a ship into Taypan: how many more this round, seconds until the next may leave
    public int WarshipsLeft;
    public int DeployCooldown;

    // what the viewer could pay a warship crew with
    public TerritoryPaymentState? Payment;
}

[Serializable, NetSerializable]
public sealed class WarBuildInfo
{
    public int Id;
    public string Faction = string.Empty;
    public string Sector = string.Empty;
    public string Vessel = string.Empty;
    public int TurnsLeft;
}

[Serializable, NetSerializable]
public sealed class WarfrontBuildShipMessage(string sector, string vessel) : BoundUserInterfaceMessage
{
    public string Sector { get; private set; } = sector;
    public string Vessel { get; private set; } = vessel;
}

// the hulls a faction's yards build for the war, by faction id
[Prototype("warFleet")]
public sealed partial class WarFleetPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public List<ProtoId<VesselPrototype>> Vessels = new();
}

[Serializable, NetSerializable]
public sealed class WarfrontOffensiveMessage(string from, string to, int slots, int wantLevel, int reward, List<string> invite)
    : BoundUserInterfaceMessage
{
    public string From { get; private set; } = from;
    public string To { get; private set; } = to;
    public int Slots { get; private set; } = slots;
    public int WantLevel { get; private set; } = wantLevel;
    public int Reward { get; private set; } = reward;
    public List<string> Invite { get; private set; } = invite;
}

[Serializable, NetSerializable]
public sealed class WarfrontInfiltrateMessage(string to, int slots, int wantLevel, int reward, List<string> invite)
    : BoundUserInterfaceMessage
{
    public string To { get; private set; } = to;
    public int Slots { get; private set; } = slots;
    public int WantLevel { get; private set; } = wantLevel;
    public int Reward { get; private set; } = reward;
    public List<string> Invite { get; private set; } = invite;
}

[Serializable, NetSerializable]
public sealed class WarfrontRaiseMessage(string unit) : BoundUserInterfaceMessage
{
    public string Unit { get; private set; } = unit;
}

[Serializable, NetSerializable]
public enum WarfrontUiKey : byte
{
    Key,
}

public static class WarMath
{
    // ships one sector's orbit has room for
    public const int MaxShips = 6;

    // slips a faction can have going at once
    public const int MaxBuilds = 3;

    // warships one faction may bring into Taypan in a round, the ones still on the way count
    public const int MaxWarshipsPerRound = 2;

    // units that can cross to the next sector without any ship to carry them
    public const int BaseTransport = 2;

    // a fleet left alone over the target gives the landing some cover
    public const float OrbitBonus = 0.15f;

    public static bool CanBuildAt(WarSectorPrototype sector)
    {
        return !sector.Locked && (sector.Capital || sector.Kind == WarSectorKind.Shipyard);
    }

    private static int Size(VesselPrototype vessel)
    {
        return vessel.Category switch
        {
            "Large" => 2,
            "Medium" => 1,
            _ => 0,
        };
    }

    // what the war counts a hull as worth. nothing goes past a Suzerain, the Stern is fought and paid for like one
    private const int TopPrice = 226750;

    private static int WarPrice(VesselPrototype vessel)
    {
        return Math.Min(vessel.Price, TopPrice);
    }

    public static int ShipPower(VesselPrototype vessel)
    {
        return Math.Max(3, WarPrice(vessel) / 5000);
    }

    // the capital ships (Suzerain, Nemesis, Ivarod, Stern): one per side at a time, slips included
    public const int FlagshipPrice = 200000;

    public static bool IsFlagship(VesselPrototype vessel)
    {
        return vessel.Price >= FlagshipPrice;
    }

    // a big hull eats a lot more than its price says, a war is not paid for in credits
    private static float SizeCost(VesselPrototype vessel)
    {
        return vessel.Category == "Large" ? 1.5f : 1f;
    }

    public static int ShipSupply(VesselPrototype vessel)
    {
        return (int) ((25 + WarPrice(vessel) / 2000) * SizeCost(vessel));
    }

    public static int ShipOre(VesselPrototype vessel)
    {
        return (int) (Math.Max(10, WarPrice(vessel) / 2500) * SizeCost(vessel));
    }

    public static int BuildTurns(VesselPrototype vessel)
    {
        return IsFlagship(vessel) ? 6 : 1 + Size(vessel);
    }

    // ground units it carries into an attack
    public static int Transport(VesselPrototype vessel)
    {
        return Size(vessel);
    }

    // people aboard when it is brought into Taypan, the captain counts
    public static int CrewSeats(VesselPrototype vessel)
    {
        return 2 + Size(vessel);
    }

    // units one sector has room for
    public const int StackLimit = 4;

    // sectors dig in deeper than the prototype says, so nothing falls in an evening
    public const int ExtraHold = 2;

    public static int MaxHold(WarSectorPrototype sector)
    {
        return sector.Hold + ExtraHold;
    }

    // turns a report from inside a sector stays good
    public const int IntelTurns = 6;

    // holding a barracks makes foot soldiers cheaper
    public const float BarracksDiscount = 0.8f;

    public static int RaisePrice(WarUnitPrototype unit, bool barracks)
    {
        return barracks && unit.Ships <= 0 ? (int) MathF.Round(unit.Price * BarracksDiscount) : unit.Price;
    }

    // holding one makes support from outside and armies on the march quicker
    public const float LogisticsSpeed = 0.75f;

    // locals know every rock out there, and a won battle only ever wears one hold off them
    public const float MilitiaDefence = 1.25f;

    public static float DefenceOf(WarSectorPrototype sector, string? owner)
    {
        return owner == null ? sector.Defence * MilitiaDefence : sector.Defence;
    }

    // intel comes in one piece at a time, every infiltration that works adds the next one:
    // 1 whose flag and what kind of place, 2 defence and hold, 3 how many units, 4 the full order of battle
    public const int MaxIntel = 4;
    public const int IntelFlag = 1;
    public const int IntelWorks = 2;
    public const int IntelCount = 3;

    // stands in for an owner nobody has seen
    public const string UnknownOwner = "?";

    // a faction's own starting ground, still in its hands. agents have a hard time there
    public static bool IsHomeGround(WarSectorPrototype sector, string? owner)
    {
        return !sector.Locked && sector.Owner != null && owner == sector.Owner;
    }

    // where the round is played: locked and nobody's
    public static bool IsHub(WarSectorPrototype sector)
    {
        return sector.Locked && sector.Owner == null;
    }

    // a corporate headquarters out on its own lanes. they lead out of it, nobody travels through it
    public static bool IsHeadquarters(WarSectorPrototype sector)
    {
        return sector.Locked && sector.Owner != null;
    }

    // agent networks a corporation can keep at once
    public const int MaxCells = 6;

    // share of a sector's credits a network skims off every turn
    public const float CellSkim = 0.1f;

    // jumps out from Crescent, 0 for Crescent itself, -1 if it can't be reached
    public static int HopsFromCrescent(IPrototypeManager proto, string id)
    {
        var hops = Hops(proto, id);
        return hops >= 0 && proto.TryIndex<WarSectorPrototype>(id, out var target) ? hops + target.Remote : hops;
    }

    private static int Hops(IPrototypeManager proto, string id)
    {
        var start = new List<string>();
        foreach (var sector in proto.EnumeratePrototypes<WarSectorPrototype>())
        {
            if (IsHub(sector))
                start.Add(sector.ID);
        }

        var seen = new HashSet<string>(start);
        var queue = new Queue<(string Id, int Hops)>();
        foreach (var s in start)
        {
            queue.Enqueue((s, 0));
        }

        while (queue.TryDequeue(out var next))
        {
            if (next.Id == id)
                return next.Hops;

            foreach (var sector in proto.EnumeratePrototypes<WarSectorPrototype>())
            {
                var linked = sector.ID == next.Id
                    ? sector.Links.Select(link => link.Id)
                    : sector.Links.Any(link => link.Id == next.Id) ? new[] { sector.ID } : Enumerable.Empty<string>();

                foreach (var link in linked)
                {
                    if (!seen.Add(link))
                        continue;

                    // no shortcuts through a headquarters
                    if (link != id && proto.TryIndex<WarSectorPrototype>(link, out var through) && IsHeadquarters(through))
                        continue;

                    queue.Enqueue((link, next.Hops + 1));
                }
            }
        }

        return -1;
    }

    public static int Soldiers(WarUnitPrototype unit, int strength)
    {
        return unit.Soldiers * strength / 100;
    }

    public static int Ships(WarUnitPrototype unit, int strength)
    {
        if (unit.Ships <= 0 || strength <= 0)
            return 0;

        return Math.Max(1, unit.Ships * strength / 100);
    }
}
