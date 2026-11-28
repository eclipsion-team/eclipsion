using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Text.Json;
using Content.Server._Crescent.FactionOps;
using Content.Server._Crescent.Taxation;
using Content.Server._Crescent.Territory;
using Content.Server.Popups;
using Content.Shared._Crescent;
using Content.Shared._Crescent.FactionOps;
using Content.Shared._Crescent.Factions;
using Content.Shared._Crescent.Territory;
using Content.Shared._Crescent.Warfront;
using Content.Shared.GameTicking;
using Content.Shared.Popups;
using Content.Shared.Roles;
using Content.Shared.Shipyard.Prototypes;
using Robust.Server.GameObjects;
using Robust.Shared.ContentPack;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using Robust.Shared.Utility;

namespace Content.Server._Crescent.Warfront;

// the war outside the sector. npc armies only, every fight is worked out on paper
public sealed class WarfrontSystem : EntitySystem
{
    [Dependency] private readonly IPrototypeManager _proto = default!;
    [Dependency] private readonly IRobustRandom _random = default!;
    [Dependency] private readonly IResourceManager _res = default!;
    [Dependency] private readonly CampaignClockSystem _clock = default!;
    [Dependency] private readonly FactionOpsSystem _ops = default!;
    [Dependency] private readonly FactionTreasurySystem _treasury = default!;
    [Dependency] private readonly PopupSystem _popup = default!;
    [Dependency] private readonly TerritoryConsoleSystem _consoles = default!;
    [Dependency] private readonly TerritoryPaymentSystem _payment = default!;
    [Dependency] private readonly UserInterfaceSystem _ui = default!;

    private static readonly ResPath SavePath = new("/warfront.json");
    private static readonly JsonSerializerOptions Json = new() { IncludeFields = true };

    public const int TurnSeconds = 1200;
    public const int SupplyCap = 300;
    public const int OreCap = 240;

    // seconds an army needs per map unit of road
    private const int MarchSeconds = 300;

    // how often high command feels like attacking at all
    private const float AiAttackChance = 0.4f;
    private const float SiegeAttackChance = 0.85f;

    // how often high command lays down a new hull when it can afford one
    private const float AiBuildChance = 0.3f;

    // same share of the vault a leader may spend on operations
    private const float DeployTreasuryShare = 0.25f;

    // sectors away the front counts as when the faction holds nothing near the sector
    private const int FarAway = 6;

    // turns played at once after the server was down
    private const int MaxCatchUp = 6;

    // high command leaves this much for the people in the sector
    private const int AiReserve = 80;

    private const int BaseIncome = 6;
    private const int IncomePerValue = 3;
    private const int KeptBattles = 20;
    private const int CampaignPrize = 150000;

    // agents need this long for every sector between ours and the one they go into
    private const int InfiltrateHopSeconds = 120;

    private static readonly ProtoId<FactionOperationPrototype> InfiltrateOp = "Infiltrate";

    private WarfrontSave _save = new();
    private readonly List<string> _factions = new();

    // corporations with a headquarters out on the map, they work it with agents only
    private readonly Dictionary<string, string> _headquarters = new();
    private float _accumulator;

    public string? Hub { get; private set; }

    public override void Initialize()
    {
        base.Initialize();

        Subs.BuiEvents<WarfrontConsoleComponent>(WarfrontUiKey.Key, subs =>
        {
            subs.Event<BoundUIOpenedEvent>(OnOpened);
            subs.Event<ViewerUiRefreshMessage>(OnRefresh);
            subs.Event<WarfrontOffensiveMessage>(OnOffensive);
            subs.Event<WarfrontInfiltrateMessage>(OnInfiltrate);
            subs.Event<WarfrontRaiseMessage>(OnRaise);
            subs.Event<WarfrontBuildShipMessage>(OnBuildShip);
            subs.Event<WarfrontDeployMessage>(OnDeploy);
        });

        SubscribeLocalEvent<RoundRestartCleanupEvent>(_ => Save());

        foreach (var sector in _proto.EnumeratePrototypes<WarSectorPrototype>())
        {
            // a headquarters out on its own lane doesn't put its owner into the war
            if (!sector.Locked && sector.Owner is { } owner && !_factions.Contains(owner))
                _factions.Add(owner);

            if (WarMath.IsHeadquarters(sector))
                _headquarters[sector.Owner!] = sector.ID;

            if (WarMath.IsHub(sector))
                Hub = sector.ID;
        }

        _factions.Sort(StringComparer.Ordinal);
        Load();
    }

    public override void Shutdown()
    {
        base.Shutdown();
        Save();
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        _accumulator += frameTime;
        if (_accumulator < 1f)
            return;

        _accumulator = 0f;

        if (_factions.Count == 0)
            return;

        var now = _clock.Now;
        var played = 0;
        while (now - _save.LastTurn >= TurnSeconds && played < MaxCatchUp)
        {
            _save.LastTurn += TurnSeconds;
            PlayTurn();
            played++;
        }

        if (played == 0)
            return;

        if (now - _save.LastTurn >= TurnSeconds)
            _save.LastTurn = now;

        Save();
        UpdateAll();
    }

    public bool IsWarFaction(string? faction)
    {
        return faction != null && _factions.Contains(faction);
    }

    public string? Headquarters(string? faction)
    {
        return faction == null ? null : _headquarters.GetValueOrDefault(faction);
    }

    // a corporation with a headquarters out here can send agents, the others only look
    public bool IsCorporate(string? faction)
    {
        return !IsWarFaction(faction) && Headquarters(faction) != null;
    }

    public bool CanUseWarfront(string? faction)
    {
        return IsWarFaction(faction) || IsCorporate(faction);
    }

    public List<string> Cells(string faction)
    {
        return _save.Cells.GetValueOrDefault(faction) ?? new List<string>();
    }

    public bool HasCell(string faction, string id)
    {
        return _save.Cells.TryGetValue(faction, out var cells) && cells.Contains(id);
    }

    // a corporation's agents only reach what borders the headquarters or a network they already run
    public bool InReach(string faction, string id)
    {
        if (!IsCorporate(faction))
            return true;

        if (HasCell(faction, id) || !_proto.TryIndex<WarSectorPrototype>(id, out var proto))
            return true;

        return Neighbours(proto).Any(link => link == Headquarters(faction) || HasCell(faction, link));
    }

    public int CellIncome(string faction)
    {
        var credits = 0f;
        foreach (var id in Cells(faction))
        {
            if (_proto.TryIndex<WarSectorPrototype>(id, out var proto))
                credits += proto.Credits * WarMath.CellSkim;
        }

        return (int) credits;
    }

    // where our things set out from towards Taypan: the headquarters, or the held sector closest in
    public string? HomeFor(string faction)
    {
        if (Headquarters(faction) is { } hq)
            return hq;

        if (Hub == null)
            return null;

        return NearestOf(Hub, id => _save.Sectors.TryGetValue(id, out var sector) && sector.Owner == faction).Id;
    }

    // closest place agents can set out from: held ground, the headquarters or a network
    public string? NearestBase(string faction, string to)
    {
        return NearestOf(to, id => id != to && (SectorOwner(id) == faction || HasCell(faction, id))).Id;
    }

    private (string? Id, int Hops) NearestOf(string start, Func<string, bool> match)
    {
        var seen = new HashSet<string> { start };
        var queue = new Queue<(string Id, int Hops)>();
        queue.Enqueue((start, 0));

        while (queue.TryDequeue(out var next))
        {
            if (match(next.Id))
                return next;

            if (!_proto.TryIndex<WarSectorPrototype>(next.Id, out var proto))
                continue;

            // nobody travels through a headquarters
            if (next.Id != start && WarMath.IsHeadquarters(proto))
                continue;

            foreach (var link in Neighbours(proto))
            {
                if (seen.Add(link))
                    queue.Enqueue((link, next.Hops + 1));
            }
        }

        return (null, FarAway);
    }

    public int GetSupply(string faction)
    {
        return _save.Supply.GetValueOrDefault(faction);
    }

    public void AddSupply(string faction, int amount)
    {
        if (!IsWarFaction(faction))
            return;

        _save.Supply[faction] = Math.Clamp(GetSupply(faction) + amount, 0, SupplyCap);
    }

    public bool TrySpendSupply(string faction, int amount)
    {
        if (amount <= 0)
            return true;

        if (GetSupply(faction) < amount)
            return false;

        _save.Supply[faction] = GetSupply(faction) - amount;
        return true;
    }

    // takes what there is, up to amount
    public int DrainSupply(string faction, int amount)
    {
        var taken = Math.Min(GetSupply(faction), amount);
        if (taken > 0)
            _save.Supply[faction] = GetSupply(faction) - taken;

        return taken;
    }

    public int GetOre(string faction)
    {
        return _save.Ore.GetValueOrDefault(faction);
    }

    public void AddOre(string faction, int amount)
    {
        if (IsWarFaction(faction))
            _save.Ore[faction] = Math.Clamp(GetOre(faction) + amount, 0, OreCap);
    }

    public int SectorsHeld(string faction)
    {
        return _save.Sectors.Values.Count(sector => sector.Owner == faction);
    }

    // how many sectors lie between the home sector and the nearest one the faction holds, 1 = next door
    public int HopsFromHome(string faction)
    {
        if (Hub == null)
            return FarAway;

        return NearestOf(Hub, id => _save.Sectors.TryGetValue(id, out var sector) && sector.Owner == faction).Hops;
    }

    public int MarchTime(string faction, string from, string to)
    {
        if (!_proto.TryIndex<WarSectorPrototype>(from, out var a) || !_proto.TryIndex<WarSectorPrototype>(to, out var b))
            return 0;

        return (int) ((a.Position - b.Position).Length() * MarchSeconds * LogisticsFactor(faction));
    }

    // holding a logistics hub speeds everything up
    public float LogisticsFactor(string faction)
    {
        return HoldsKind(faction, WarSectorKind.Logistics) ? WarMath.LogisticsSpeed : 1f;
    }

    // what holding the map pays a faction each turn
    public void GetIncome(string faction, out int credits, out int ore, out int supply)
    {
        credits = 0;
        ore = 0;
        supply = BaseIncome;

        foreach (var (id, sector) in _save.Sectors)
        {
            if (sector.Owner != faction || !_proto.TryIndex<WarSectorPrototype>(id, out var proto))
                continue;

            credits += proto.Credits;
            ore += proto.Ore;
            supply += proto.Value * IncomePerValue;
        }

        foreach (var region in _proto.EnumeratePrototypes<WarRegionPrototype>())
        {
            if (RegionHolder(region.ID) != faction)
                continue;

            credits += region.Credits;
            supply += region.Supply;
        }
    }

    // whoever holds every sector of the region, if anybody
    public string? RegionHolder(string region)
    {
        string? holder = null;
        var any = false;
        foreach (var proto in _proto.EnumeratePrototypes<WarSectorPrototype>())
        {
            if (proto.Region?.Id != region)
                continue;

            var owner = _save.Sectors.GetValueOrDefault(proto.ID)?.Owner;
            if (owner == null || any && owner != holder)
                return null;

            holder = owner;
            any = true;
        }

        return holder;
    }

    public string SectorName(string id)
    {
        return _proto.TryIndex<WarSectorPrototype>(id, out var proto) ? Loc.GetString(proto.Name) : id;
    }

    public string? SectorOwner(string id)
    {
        return _save.Sectors.GetValueOrDefault(id)?.Owner;
    }

    // a faction only sees all of its own sectors, the rest takes agents
    public bool IsKnown(string faction, string id)
    {
        return IntelLevel(faction, id) >= WarMath.MaxIntel;
    }

    // how much of a sector this faction knows right now, see WarMath.MaxIntel
    public int IntelLevel(string faction, string id)
    {
        if (!_save.Sectors.TryGetValue(id, out var sector) || !_proto.TryIndex<WarSectorPrototype>(id, out var proto))
            return 0;

        if (sector.Owner == faction || proto.Locked)
            return WarMath.MaxIntel;

        // our own people living there keep an eye on the place all the time
        var level = HasCell(faction, id) ? WarMath.IntelWorks : 0;
        if (IntelLeft(faction, id) > 0)
        {
            // reports from before intel came in pieces count as one piece
            level = Math.Max(level, _save.IntelLevel.TryGetValue(faction, out var levels) && levels.TryGetValue(id, out var stored)
                ? stored
                : WarMath.IntelFlag);
        }

        // the scouts next door see whose flag flies there, and how dug in the militia is
        if (Neighbours(proto).Any(link => _save.Sectors.TryGetValue(link, out var other) && other.Owner == faction))
            level = Math.Max(level, sector.Owner == null ? WarMath.IntelWorks : WarMath.IntelFlag);

        return Math.Clamp(level, 0, WarMath.MaxIntel);
    }

    private int IntelLeft(string faction, string id)
    {
        if (!_save.Intel.TryGetValue(faction, out var known) || !known.TryGetValue(id, out var until))
            return 0;

        return Math.Max(0, until - _save.Turn + 1);
    }

    public void Reveal(string faction, string id, int turns, int level = WarMath.MaxIntel)
    {
        var stored = IntelLeft(faction, id) > 0
            ? _save.IntelLevel.GetValueOrDefault(faction)?.GetValueOrDefault(id, WarMath.IntelFlag) ?? WarMath.IntelFlag
            : 0;

        var known = _save.Intel.GetOrNew(faction);
        known[id] = Math.Max(known.GetValueOrDefault(id), _save.Turn + turns - 1);
        _save.IntelLevel.GetOrNew(faction)[id] = Math.Clamp(Math.Max(stored, level), 0, WarMath.MaxIntel);
    }

    public bool CanInfiltrate(string faction, string to, [NotNullWhen(false)] out string? error)
    {
        error = null;
        if (!_save.Sectors.TryGetValue(to, out var target) || !_proto.TryIndex<WarSectorPrototype>(to, out var proto))
        {
            error = "warfront-error-unknown";
            return false;
        }

        if (target.Owner == faction || proto.Locked)
        {
            error = "warfront-error-bad-target";
            return false;
        }

        if (!InReach(faction, to))
        {
            error = "warfront-error-out-of-network";
            return false;
        }

        return true;
    }

    // known = false: the fog hides who holds it, so the odds must not give that away either
    public int InfiltrateSeconds(string faction, string to, bool known = true)
    {
        var duration = _proto.TryIndex(InfiltrateOp, out var op) ? (int) op.Duration : 0;
        var hops = NearestOf(to, id => id != to && (SectorOwner(id) == faction || HasCell(faction, id))).Hops;
        var seconds = duration + Math.Max(0, hops - 1) * InfiltrateHopSeconds;

        // getting in close to somebody's home takes a lot longer
        if (known && _proto.TryIndex<WarSectorPrototype>(to, out var proto) && WarMath.IsHomeGround(proto, SectorOwner(to)))
            seconds = (int) (seconds * (proto.Capital ? 2f : 1.5f));

        return seconds;
    }

    // forts keep a closer watch, a faction's own home ground and above all its capital a very close one, militia barely any
    public float InfiltrateChance(string to, bool known = true)
    {
        var chance = _proto.TryIndex(InfiltrateOp, out var op) ? op.Chance : 0.5f;
        if (!_proto.TryIndex<WarSectorPrototype>(to, out var proto))
            return chance;

        var owner = known ? SectorOwner(to) : WarMath.UnknownOwner;
        if (known && proto.Kind == WarSectorKind.Fortress)
            chance -= 0.1f;

        if (proto.Capital)
            chance -= 0.5f;

        if (WarMath.IsHomeGround(proto, owner))
            chance -= 0.25f;

        if (owner == null)
            chance += 0.15f;

        return Math.Clamp(chance, 0.05f, 0.95f);
    }

    // a covert retinue job somewhere picks up a piece of what stands there, but not as easily at home or the capital
    public float ScoutChance(string id)
    {
        if (!_proto.TryIndex<WarSectorPrototype>(id, out var proto))
            return 1f;

        if (proto.Capital && SectorOwner(id) != null)
            return 0.15f;

        return WarMath.IsHomeGround(proto, SectorOwner(id)) ? 0.5f : 1f;
    }

    // one more piece of what stands there, returns how much is known now
    public int Infiltrated(string faction, string to, int turns = WarMath.IntelTurns)
    {
        var level = Math.Min(WarMath.MaxIntel, IntelLevel(faction, to) + 1);
        Reveal(faction, to, turns, level);

        // a corporation's agents stay on and the network grows from there
        if (IsCorporate(faction) && !HasCell(faction, to) && Cells(faction).Count < WarMath.MaxCells)
        {
            _save.Cells.GetOrNew(faction).Add(to);
            level = IntelLevel(faction, to);
        }

        Save();
        UpdateAll();
        return level;
    }

    // whose flag is where, as far as this faction knows. "?" for sectors in the fog
    public Dictionary<string, string> SectorOwners(string faction)
    {
        return _save.Sectors.ToDictionary(entry => entry.Key,
            entry => IntelLevel(faction, entry.Key) >= WarMath.IntelFlag ? entry.Value.Owner ?? string.Empty : WarMath.UnknownOwner);
    }

    public bool HoldsKind(string faction, WarSectorKind kind)
    {
        return _save.Sectors.Any(entry => entry.Value.Owner == faction &&
                                          _proto.TryIndex<WarSectorPrototype>(entry.Key, out var proto) &&
                                          proto.Kind == kind);
    }

    // what the agents wrote down, for the intelligence list. only the pieces they have so far
    public string DescribeSector(string id, int level = WarMath.MaxIntel)
    {
        if (!_save.Sectors.TryGetValue(id, out var sector) || !_proto.TryIndex<WarSectorPrototype>(id, out var proto))
            return id;

        var soldiers = 0;
        var ships = 0;
        foreach (var unit in sector.Units)
        {
            if (!_proto.TryIndex<WarUnitPrototype>(unit.Type, out var type))
                continue;

            soldiers += WarMath.Soldiers(type, unit.Strength);
            ships += WarMath.Ships(type, unit.Strength);
        }

        var key = level switch
        {
            >= WarMath.MaxIntel => "warfront-report-sector",
            WarMath.IntelCount => "warfront-report-sector-count",
            WarMath.IntelWorks => "warfront-report-sector-works",
            _ => "warfront-report-sector-flag",
        };

        return Loc.GetString(key,
            ("sector", Loc.GetString(proto.Name)),
            ("owner", sector.Owner == null ? Loc.GetString("warfront-militia") : FactionDisplay.Abbreviation(sector.Owner)),
            ("kind", Loc.GetString($"warfront-kind-tag-{proto.Kind.ToString().ToLowerInvariant()}")),
            ("units", sector.Units.Count),
            ("soldiers", soldiers),
            ("ships", ships),
            ("hold", sector.Hold),
            ("max", WarMath.MaxHold(proto)),
            ("level", Math.Min(level, WarMath.MaxIntel)),
            ("top", WarMath.MaxIntel));
    }

    public bool CanAttack(string faction, string from, string to, [NotNullWhen(false)] out string? error)
    {
        error = null;
        if (!_save.Sectors.TryGetValue(from, out var source) ||
            !_save.Sectors.TryGetValue(to, out var target) ||
            !_proto.TryIndex<WarSectorPrototype>(from, out var sourceProto) ||
            !_proto.TryIndex<WarSectorPrototype>(to, out var targetProto))
        {
            error = "warfront-error-unknown";
            return false;
        }

        if (source.Owner != faction)
        {
            error = "warfront-error-not-ours";
            return false;
        }

        if (target.Owner == faction || targetProto.Locked)
        {
            error = "warfront-error-bad-target";
            return false;
        }

        if (!Linked(sourceProto, targetProto))
        {
            error = "warfront-error-not-linked";
            return false;
        }

        if (source.Units.Count == 0)
        {
            error = "warfront-error-no-units";
            return false;
        }

        return true;
    }

    // a player ordered attack, everything in the sector but its weakest unit goes
    public WarBattleInfo? Offensive(string faction, string from, string to, float bonus, int commanders)
    {
        if (!CanAttack(faction, from, to, out _))
            return null;

        var report = Fight(faction, from, to, PickAttackers(_save.Sectors[from]), bonus, commanders);
        CheckCampaign();
        Save();
        UpdateAll();
        return report;
    }

    public void ForceTurn()
    {
        PlayTurn();
        Save();
        UpdateAll();
    }

    public void ResetCampaign()
    {
        ResetMap();
        _save.Battles.Clear();
        _save.Intel.Clear();
        _save.IntelLevel.Clear();
        _save.Supply.Clear();
        _save.Ore.Clear();
        Save();
        UpdateAll();
    }

    private void PlayTurn()
    {
        _save.Turn++;

        var order = new List<string>(_factions);
        _random.Shuffle(order);

        foreach (var (id, sector) in _save.Sectors)
        {
            foreach (var unit in sector.Units.Concat(sector.Ships))
            {
                unit.Strength = Math.Min(100, unit.Strength + 8);
            }

            // left alone for a turn, the defenders dig back in
            if (sector.LastAttack < _save.Turn - 1 && _proto.TryIndex<WarSectorPrototype>(id, out var proto))
                sector.Hold = Math.Min(WarMath.MaxHold(proto), sector.Hold + 1);
        }

        foreach (var (faction, known) in _save.Intel)
        {
            foreach (var id in known.Where(entry => entry.Value < _save.Turn).Select(entry => entry.Key).ToList())
            {
                known.Remove(id);
                _save.IntelLevel.GetValueOrDefault(faction)?.Remove(id);
            }
        }

        foreach (var faction in order)
        {
            GetIncome(faction, out var credits, out var ore, out var supply);
            AddSupply(faction, supply);
            AddOre(faction, ore);

            // the money only reaches a treasury somebody is there to sign for, or it piles up all night
            if (_ops.MembersOnline(faction) > 0)
                _treasury.Add(faction, credits);
        }

        foreach (var corporation in _headquarters.Keys)
        {
            var skim = CellIncome(corporation);
            if (skim > 0 && _ops.MembersOnline(corporation) > 0)
                _treasury.Add(corporation, skim);
        }

        AdvanceYards();

        foreach (var faction in order)
        {
            if (SectorsHeld(faction) == 0)
                continue;

            AiRaise(faction);
            AiBuild(faction);

            // a siege that was started gets pressed, or the defenders dig back in and it was all for nothing
            var chance = Sieging(faction) ? SiegeAttackChance : AiAttackChance;
            if (!_random.Prob(chance) || !AiAttack(faction))
                Regroup(faction);

            if (CheckCampaign())
                break;
        }
    }

    private void AiRaise(string faction)
    {
        var raisable = _proto.EnumeratePrototypes<WarUnitPrototype>()
            .Where(unit => unit.Price > 0 && MusterPoint(faction, unit) != null)
            .ToList();

        if (raisable.Count == 0)
            return;

        var limit = 4 + SectorsHeld(faction) * 2;
        var barracks = HoldsKind(faction, WarSectorKind.Barracks);
        for (var i = 0; i < 3; i++)
        {
            var units = _save.Sectors.Values.Where(sector => sector.Owner == faction).Sum(sector => sector.Units.Count);
            var pick = _random.Pick(raisable);
            var price = WarMath.RaisePrice(pick, barracks);
            if (units >= limit || GetSupply(faction) - price < AiReserve || MusterPoint(faction, pick) is not { } muster)
                return;

            TrySpendSupply(faction, price);
            _save.Sectors[muster].Units.Add(NewUnit(pick.ID));
        }
    }

    // ships on the slips get a turn closer, finished ones join the fleet over their yard
    private void AdvanceYards()
    {
        foreach (var build in _save.Builds.ToList())
        {
            if (!_save.Sectors.TryGetValue(build.Sector, out var yard) || yard.Owner != build.Faction)
            {
                // the yard fell, whatever was on the slip is lost
                _save.Builds.Remove(build);
                continue;
            }

            if (build.TurnsLeft > 0)
                build.TurnsLeft--;

            if (build.TurnsLeft > 0 || yard.Ships.Count >= WarMath.MaxShips)
                continue;

            yard.Ships.Add(NewShip(build.Vessel));
            _save.Builds.Remove(build);
        }
    }

    // admin and tests: a warship over a sector, for whoever holds it
    public bool AddShip(string sector, string vessel)
    {
        if (!_save.Sectors.TryGetValue(sector, out var info) || !_proto.HasIndex<VesselPrototype>(vessel) ||
            info.Ships.Count >= WarMath.MaxShips)
        {
            return false;
        }

        info.Ships.Add(NewShip(vessel));
        Save();
        UpdateAll();
        return true;
    }

    public WarUnitInfo? GetShip(string faction, string sector, int ship)
    {
        return _save.Sectors.TryGetValue(sector, out var info) && info.Owner == faction
            ? info.Ships.FirstOrDefault(s => s.Id == ship)
            : null;
    }

    // off the front, for the trip into Taypan
    public bool TakeShip(string faction, string sector, int ship, [NotNullWhen(true)] out WarUnitInfo? taken)
    {
        taken = GetShip(faction, sector, ship);
        if (taken == null)
            return false;

        _save.Sectors[sector].Ships.Remove(taken);
        Save();
        UpdateAll();
        return true;
    }

    // the trip never happened, back into orbit if there is room
    public void ReturnShip(string faction, string sector, WarUnitInfo ship)
    {
        if (!_save.Sectors.TryGetValue(sector, out var info) || info.Owner != faction || info.Ships.Count >= WarMath.MaxShips)
            return;

        info.Ships.Add(ship);
        Save();
        UpdateAll();
    }

    // the crew comes out of the soldiers stationed there. false when there aren't enough
    public bool TakeCrew(string faction, string sector, int people)
    {
        if (!_save.Sectors.TryGetValue(sector, out var info) || info.Owner != faction)
            return false;

        var soldiers = info.Units.Sum(unit => _proto.TryIndex<WarUnitPrototype>(unit.Type, out var type)
            ? WarMath.Soldiers(type, unit.Strength)
            : 0);

        if (soldiers < people)
            return false;

        // thinned out from the strongest unit down
        var left = people;
        foreach (var unit in info.Units.OrderByDescending(unit => unit.Strength))
        {
            if (left <= 0 || !_proto.TryIndex<WarUnitPrototype>(unit.Type, out var type) || type.Soldiers <= 0)
                continue;

            var here = Math.Min(left, WarMath.Soldiers(type, unit.Strength));
            var stay = WarMath.Soldiers(type, unit.Strength) - here;
            unit.Strength = stay <= 0 ? 0 : (int) MathF.Ceiling(stay * 100f / type.Soldiers);
            left -= here;
        }

        info.Units.RemoveAll(unit => unit.Strength < 15);
        Save();
        UpdateAll();
        return true;
    }

    // the ship never flew, its crew goes back into the units there. no room left = they went home
    public void ReturnCrew(string faction, string sector, int people)
    {
        if (people <= 0 || !_save.Sectors.TryGetValue(sector, out var info) || info.Owner != faction)
            return;

        var left = people;
        foreach (var unit in info.Units.OrderBy(unit => unit.Strength))
        {
            if (left <= 0 || !_proto.TryIndex<WarUnitPrototype>(unit.Type, out var type) || type.Soldiers <= 0)
                continue;

            var have = WarMath.Soldiers(type, unit.Strength);
            var back = Math.Min(left, type.Soldiers - have);
            if (back <= 0)
                continue;

            unit.Strength = Math.Min(100, (int) MathF.Ceiling((have + back) * 100f / type.Soldiers));
            left -= back;
        }

        Save();
        UpdateAll();
    }

    public int SoldiersAt(string faction, string sector)
    {
        if (!_save.Sectors.TryGetValue(sector, out var info) || info.Owner != faction)
            return 0;

        return info.Units.Sum(unit => _proto.TryIndex<WarUnitPrototype>(unit.Type, out var type)
            ? WarMath.Soldiers(type, unit.Strength)
            : 0);
    }

    public List<string> FleetOf(string faction)
    {
        return _proto.TryIndex<WarFleetPrototype>(faction, out var fleet)
            ? fleet.Vessels.Select(vessel => vessel.Id).Where(id => _proto.HasIndex<VesselPrototype>(id)).ToList()
            : new List<string>();
    }

    public bool CanBuild(string faction, string sector, string vessel, [NotNullWhen(false)] out string? error)
    {
        error = null;
        if (!_save.Sectors.TryGetValue(sector, out var yard) || yard.Owner != faction ||
            !_proto.TryIndex<WarSectorPrototype>(sector, out var proto) || !WarMath.CanBuildAt(proto))
        {
            error = "warfront-error-no-yard";
            return false;
        }

        if (!FleetOf(faction).Contains(vessel) || !_proto.TryIndex<VesselPrototype>(vessel, out var hull))
        {
            error = "warfront-error-unknown-ship";
            return false;
        }

        if (_save.Builds.Count(build => build.Faction == faction) >= WarMath.MaxBuilds)
        {
            error = "warfront-error-slips-full";
            return false;
        }

        if (WarMath.IsFlagship(hull) && HasFlagship(faction))
        {
            error = "warfront-error-flagship";
            return false;
        }

        if (GetSupply(faction) < WarMath.ShipSupply(hull) || GetOre(faction) < WarMath.ShipOre(hull))
        {
            error = "warfront-error-no-supply";
            return false;
        }

        return true;
    }

    // one capital ship at a time, whether it is flying or still on the slip
    private bool HasFlagship(string faction)
    {
        bool Flagship(string vessel)
        {
            return _proto.TryIndex<VesselPrototype>(vessel, out var hull) && WarMath.IsFlagship(hull);
        }

        return _save.Builds.Any(build => build.Faction == faction && Flagship(build.Vessel)) ||
               _save.Sectors.Values.Any(sector => sector.Owner == faction && sector.Ships.Any(ship => Flagship(ship.Type)));
    }

    public bool TryBuild(string faction, string sector, string vessel, [NotNullWhen(false)] out string? error)
    {
        if (!CanBuild(faction, sector, vessel, out error))
            return false;

        var hull = _proto.Index<VesselPrototype>(vessel);
        TrySpendSupply(faction, WarMath.ShipSupply(hull));
        _save.Ore[faction] = GetOre(faction) - WarMath.ShipOre(hull);
        _save.Builds.Add(new WarBuildInfo
        {
            Id = _save.NextId++,
            Faction = faction,
            Sector = sector,
            Vessel = vessel,
            TurnsLeft = WarMath.BuildTurns(hull),
        });
        return true;
    }

    // high command lays down a hull now and then, mostly the cheap ones
    private void AiBuild(string faction)
    {
        if (!_random.Prob(AiBuildChance) || _save.Builds.Any(build => build.Faction == faction))
            return;

        var yards = _save.Sectors.Where(entry => entry.Value.Owner == faction &&
                                                 entry.Value.Ships.Count < WarMath.MaxShips &&
                                                 _proto.TryIndex<WarSectorPrototype>(entry.Key, out var proto) &&
                                                 WarMath.CanBuildAt(proto))
            .Select(entry => entry.Key)
            .ToList();

        if (yards.Count == 0)
            return;

        var hulls = FleetOf(faction)
            .Select(id => _proto.Index<VesselPrototype>(id))
            .Where(hull => GetSupply(faction) - WarMath.ShipSupply(hull) >= AiReserve && GetOre(faction) >= WarMath.ShipOre(hull))
            .Where(hull => !WarMath.IsFlagship(hull) || !HasFlagship(faction))
            .OrderBy(hull => hull.Price)
            .ToList();

        if (hulls.Count == 0)
            return;

        // the cheaper half most of the time
        var pick = _random.Prob(0.75f) ? hulls[_random.Next((hulls.Count + 1) / 2)] : _random.Pick(hulls);
        TryBuild(faction, _random.Pick(yards), pick.ID, out _);
    }

    private WarUnitInfo NewShip(string vessel)
    {
        var id = _save.NextId++;
        var name = _proto.TryIndex<VesselPrototype>(vessel, out var hull) ? hull.Name : vessel;
        return new WarUnitInfo
        {
            Id = id,
            Type = vessel,
            Name = Loc.GetString("warfront-ship-name", ("ship", name), ("number", id)),
            Strength = 100,
        };
    }

    private float ShipPower(IEnumerable<WarUnitInfo> ships)
    {
        var total = 0f;
        foreach (var ship in ships)
        {
            if (_proto.TryIndex<VesselPrototype>(ship.Type, out var hull))
                total += WarMath.ShipPower(hull) * ship.Strength / 100f * (1f + 0.1f * ship.Veterancy);
        }

        return total;
    }

    // ground units the ships over a sector can carry into the next one
    private int TransportOf(WarSectorInfo sector)
    {
        var lift = WarMath.BaseTransport;
        foreach (var ship in sector.Ships)
        {
            if (ship.Strength >= 50 && _proto.TryIndex<VesselPrototype>(ship.Type, out var hull))
                lift += WarMath.Transport(hull);
        }

        return lift;
    }

    // won a battle last turn somewhere that hasnt fallen yet
    private bool Sieging(string faction)
    {
        return _save.Battles.Any(battle => battle.Attacker == faction && battle.Turn >= _save.Turn - 1 && !battle.Captured &&
                                           battle.Outcome is WarOutcome.DecisiveVictory or WarOutcome.CloseVictory &&
                                           SectorOwner(battle.Sector) != faction);
    }

    private bool AiAttack(string faction)
    {
        var wanted = _random.NextFloat(1.2f, 1.7f);
        string? bestFrom = null;
        string? bestTo = null;
        var best = 0f;
        var ordered = _ops.OffensiveSources(faction);

        foreach (var (id, sector) in _save.Sectors)
        {
            if (sector.Owner != faction || sector.Units.Count == 0 || ordered.Contains(id) ||
                !_proto.TryIndex<WarSectorPrototype>(id, out var proto))
            {
                continue;
            }

            var attack = Power(PickAttackers(sector));
            foreach (var link in Neighbours(proto))
            {
                if (!_save.Sectors.TryGetValue(link, out var target) || target.Owner == faction ||
                    _proto.Index<WarSectorPrototype>(link).Locked)
                {
                    continue;
                }

                // no point landing under a stronger fleet
                if (target.Ships.Count > 0 && ShipPower(sector.Ships) < ShipPower(target.Ships) * 1.1f)
                    continue;

                var ratio = attack / MathF.Max(1f, Power(target.Units) * DefenceBonus(link));
                if (ratio < wanted)
                    continue;

                // finish what is already worn down before starting somewhere new
                var score = ratio * (target.Hold < WarMath.MaxHold(_proto.Index<WarSectorPrototype>(link)) ? 2f : 1f);
                if (score <= best)
                    continue;

                best = score;
                bestFrom = id;
                bestTo = link;
            }
        }

        if (bestFrom == null || bestTo == null)
            return false;

        Fight(faction, bestFrom, bestTo, PickAttackers(_save.Sectors[bestFrom]), 0f, 0);
        return true;
    }

    // rear units walk one sector towards the front
    private void Regroup(string faction)
    {
        var distance = new Dictionary<string, int>();
        var queue = new Queue<string>();

        foreach (var (id, sector) in _save.Sectors)
        {
            if (sector.Owner != faction || !_proto.TryIndex<WarSectorPrototype>(id, out var proto))
                continue;

            if (Neighbours(proto).Any(link => _save.Sectors.TryGetValue(link, out var other) && other.Owner != faction &&
                                              !_proto.Index<WarSectorPrototype>(link).Locked))
            {
                distance[id] = 0;
                queue.Enqueue(id);
            }
        }

        while (queue.TryDequeue(out var id))
        {
            foreach (var link in Neighbours(_proto.Index<WarSectorPrototype>(id)))
            {
                if (distance.ContainsKey(link) || !_save.Sectors.TryGetValue(link, out var other) || other.Owner != faction)
                    continue;

                distance[link] = distance[id] + 1;
                queue.Enqueue(link);
            }
        }

        var ordered = _ops.OffensiveSources(faction);
        var moves = new List<(string From, string To, List<WarUnitInfo> Units)>();
        foreach (var (id, far) in distance)
        {
            if (far == 0 || ordered.Contains(id))
                continue;

            var proto = _proto.Index<WarSectorPrototype>(id);
            var units = _save.Sectors[id].Units;
            var keep = proto.Capital ? 1 : 0;
            if (units.Count <= keep)
                continue;

            var next = Neighbours(proto).FirstOrDefault(link => distance.GetValueOrDefault(link, int.MaxValue) < far);
            if (next == null)
                continue;

            moves.Add((id, next, units.Skip(keep).ToList()));
        }

        foreach (var (from, to, units) in moves)
        {
            var room = WarMath.StackLimit - _save.Sectors[to].Units.Count;
            if (room <= 0)
                continue;

            var going = units.Take(room).ToList();
            _save.Sectors[from].Units.RemoveAll(going.Contains);
            _save.Sectors[to].Units.AddRange(going);
        }

        // the fleets head for the front too, the yards keep building behind them
        foreach (var (id, far) in distance)
        {
            if (far == 0 || ordered.Contains(id) || _save.Sectors[id].Ships.Count == 0)
                continue;

            var next = Neighbours(_proto.Index<WarSectorPrototype>(id))
                .FirstOrDefault(link => distance.GetValueOrDefault(link, int.MaxValue) < far);
            if (next == null)
                continue;

            var room = WarMath.MaxShips - _save.Sectors[next].Ships.Count;
            var going = _save.Sectors[id].Ships.Take(Math.Max(0, room)).ToList();
            _save.Sectors[id].Ships.RemoveAll(going.Contains);
            _save.Sectors[next].Ships.AddRange(going);
        }
    }

    private WarBattleInfo Fight(string faction, string fromId, string toId, List<WarUnitInfo> attackers, float bonus,
        int commanders)
    {
        var from = _save.Sectors[fromId];
        var to = _save.Sectors[toId];
        var defenders = to.Units.ToList();

        var attack = Power(attackers) * _random.NextFloat(0.85f, 1.15f) * (1f + bonus);
        var defence = Power(defenders) * _random.NextFloat(0.85f, 1.15f) * DefenceBonus(toId);

        var report = new WarBattleInfo
        {
            Id = _save.NextId++,
            Turn = _save.Turn,
            Time = _clock.Now,
            Sector = toId,
            From = fromId,
            Attacker = faction,
            Defender = to.Owner,
            AttackerPower = (int) attack,
            DefenderPower = (int) defence,
            Commanders = commanders,
        };

        // the fleets fight it out first. whoever loses orbit can't land, or can't stop the landing
        if (to.Ships.Count > 0)
        {
            report.SpaceBattle = true;
            var spaceAttack = ShipPower(from.Ships) * _random.NextFloat(0.85f, 1.15f) * (1f + bonus);
            var spaceDefence = ShipPower(to.Ships) * _random.NextFloat(0.85f, 1.15f);
            var spaceRatio = spaceAttack / MathF.Max(1f, spaceDefence);
            report.SpaceWon = from.Ships.Count > 0 && spaceRatio >= 1f;

            var decisive = spaceRatio >= 1.6f || spaceRatio < 0.65f;
            var winnerLoss = decisive ? 0.1f : 0.3f;
            var loserLoss = decisive ? 0.7f : 0.45f;
            TakeLosses(from.Ships, report.SpaceWon ? winnerLoss : loserLoss, report.SpaceWon, report.AttackerShips);
            TakeLosses(to.Ships, report.SpaceWon ? loserLoss : winnerLoss, !report.SpaceWon, report.DefenderShips);
            from.Ships.RemoveAll(ship => ship.Strength <= 0);
            to.Ships.RemoveAll(ship => ship.Strength <= 0);

            if (!report.SpaceWon)
            {
                report.Outcome = spaceRatio < 0.65f ? WarOutcome.DecisiveDefeat : WarOutcome.CloseDefeat;
                to.LastAttack = _save.Turn;
                Reveal(faction, toId, 2);
                report.HoldLeft = Math.Max(0, to.Hold);
                return Record(report);
            }

            // beaten off, what is left of their fleet pulls back
            RetreatShips(toId, to);
        }

        // nobody left up there to stop the landing craft
        if (from.Ships.Count > 0)
            attack *= 1f + WarMath.OrbitBonus;

        report.AttackerPower = (int) attack;

        float attackLoss;
        float defenceLoss;
        if (defenders.Count == 0 || defence <= 0f)
        {
            report.Outcome = WarOutcome.DecisiveVictory;
            attackLoss = 0f;
            defenceLoss = 0f;
        }
        else
        {
            var ratio = attack / defence;
            report.Outcome = ratio >= 1.6f ? WarOutcome.DecisiveVictory
                : ratio >= 1f ? WarOutcome.CloseVictory
                : ratio >= 0.65f ? WarOutcome.CloseDefeat
                : WarOutcome.DecisiveDefeat;

            (attackLoss, defenceLoss) = report.Outcome switch
            {
                WarOutcome.DecisiveVictory => (0.1f, 0.7f),
                WarOutcome.CloseVictory => (0.3f, 0.5f),
                WarOutcome.CloseDefeat => (0.45f, 0.25f),
                _ => (0.7f, 0.1f),
            };
        }

        var won = report.Outcome is WarOutcome.DecisiveVictory or WarOutcome.CloseVictory;
        TakeLosses(attackers, attackLoss, won, report.AttackerForces);
        TakeLosses(defenders, defenceLoss, !won, report.DefenderForces);

        from.Units.RemoveAll(unit => unit.Strength <= 0);
        to.Units.RemoveAll(unit => unit.Strength <= 0);
        attackers.RemoveAll(unit => unit.Strength <= 0);

        to.LastAttack = _save.Turn;

        // whoever fought there saw what was there
        Reveal(faction, toId, 2);

        // every side gets worn down one won battle at a time, even by a rout
        if (won)
            to.Hold -= 1;

        // one won battle rarely takes a sector, the defenders have to be worn down first.
        // with nobody left in it there is nothing to hold it though
        if (won && (to.Hold <= 0 || to.Units.Count == 0))
        {
            Retreat(toId, to);
            RetreatShips(toId, to);
            from.Units.RemoveAll(attackers.Contains);
            to.Units.AddRange(attackers);
            to.Owner = faction;
            // a fresh holder is not dug in yet, but one quick counterattack should not undo it
            to.Hold = Math.Max(2, WarMath.MaxHold(_proto.Index<WarSectorPrototype>(toId)) / 2);
            report.Captured = true;
        }

        report.HoldLeft = Math.Max(0, to.Hold);
        return Record(report);
    }

    private WarBattleInfo Record(WarBattleInfo report)
    {
        _save.Battles.Insert(0, report);
        if (_save.Battles.Count > KeptBattles)
            _save.Battles.RemoveRange(KeptBattles, _save.Battles.Count - KeptBattles);

        _ops.OnBattle(report);
        return report;
    }

    // a beaten fleet falls back over a neighbour of its own, or is lost
    private void RetreatShips(string id, WarSectorInfo sector)
    {
        var survivors = sector.Ships.ToList();
        sector.Ships.Clear();

        if (sector.Owner is not { } owner || survivors.Count == 0)
            return;

        var havens = Neighbours(_proto.Index<WarSectorPrototype>(id))
            .Where(link => _save.Sectors.TryGetValue(link, out var other) && other.Owner == owner)
            .ToList();

        if (havens.Count == 0)
            return;

        var haven = _save.Sectors[havens.MinBy(link => _save.Sectors[link].Ships.Count)!];
        var room = Math.Max(0, WarMath.MaxShips - haven.Ships.Count);
        haven.Ships.AddRange(survivors.OrderByDescending(ship => ship.Strength).Take(room));
    }

    private void TakeLosses(List<WarUnitInfo> units, float loss, bool won, List<WarForceInfo> forces)
    {
        foreach (var unit in units)
        {
            var before = unit.Strength;
            var lost = (int) MathF.Round(unit.Strength * loss * _random.NextFloat(0.7f, 1.3f));
            unit.Strength = Math.Max(0, unit.Strength - lost);

            // too few left to count as a unit
            if (unit.Strength < 15)
                unit.Strength = 0;

            forces.Add(new WarForceInfo
            {
                Type = unit.Type,
                Name = unit.Name,
                Before = before,
                After = unit.Strength,
                Veterancy = unit.Veterancy,
            });

            // nobody stood against them, nothing learned
            if (won && unit.Strength > 0 && loss > 0f)
                unit.Veterancy = Math.Min(3, unit.Veterancy + 1);
        }
    }

    // the beaten side falls back to a neighbour of its own, or is lost
    private void Retreat(string id, WarSectorInfo sector)
    {
        var survivors = sector.Units.ToList();
        sector.Units.Clear();

        if (sector.Owner is not { } owner || survivors.Count == 0)
            return;

        var havens = Neighbours(_proto.Index<WarSectorPrototype>(id))
            .Where(link => _save.Sectors.TryGetValue(link, out var other) && other.Owner == owner)
            .ToList();

        // a beaten army falls back where there is room, whatever doesnt fit scatters
        if (havens.Count == 0)
            return;

        var haven = _save.Sectors[havens.MinBy(link => _save.Sectors[link].Units.Count)!];
        var room = Math.Max(0, WarMath.StackLimit - haven.Units.Count);
        haven.Units.AddRange(survivors.OrderByDescending(unit => unit.Strength).Take(room));
    }

    private bool CheckCampaign()
    {
        var standing = _factions.Where(faction => SectorsHeld(faction) > 0).ToList();
        if (standing.Count != 1 || _factions.Count < 2)
            return false;

        var winner = standing[0];
        _save.Victories[winner] = _save.Victories.GetValueOrDefault(winner) + 1;
        _treasury.Add(winner, CampaignPrize);
        _ops.OnCampaignWon(winner, _factions.Where(faction => faction != winner).ToList(), CampaignPrize);
        ResetMap();
        return true;
    }

    private void ResetMap()
    {
        _save.Sectors.Clear();
        _save.Cells.Clear();
        // the old war's slips go with the old map
        _save.Builds.Clear();
        foreach (var proto in _proto.EnumeratePrototypes<WarSectorPrototype>())
        {
            var sector = new WarSectorInfo { Id = proto.ID, Owner = proto.Owner, Hold = WarMath.MaxHold(proto) };
            foreach (var (unit, count) in proto.Garrison)
            {
                for (var i = 0; i < count; i++)
                {
                    sector.Units.Add(NewUnit(unit));
                }
            }

            foreach (var (vessel, count) in proto.Fleet)
            {
                for (var i = 0; i < count; i++)
                {
                    sector.Ships.Add(NewShip(vessel));
                }
            }

            _save.Sectors[proto.ID] = sector;
        }

        _save.LastTurn = _clock.Now;
    }

    private WarUnitInfo NewUnit(string type)
    {
        var id = _save.NextId++;
        var name = _proto.TryIndex<WarUnitPrototype>(type, out var proto) ? Loc.GetString(proto.Name) : type;
        return new WarUnitInfo
        {
            Id = id,
            Type = type,
            Name = Loc.GetString("warfront-unit-name", ("unit", name), ("number", id)),
            Strength = 100,
        };
    }

    // where a new unit forms up: the capital, or the best sector left. ships only come out of a shipyard
    private string? MusterPoint(string faction, WarUnitPrototype unit)
    {
        string? best = null;
        var bestValue = -1;
        foreach (var (id, sector) in _save.Sectors)
        {
            if (sector.Owner != faction || !_proto.TryIndex<WarSectorPrototype>(id, out var proto))
                continue;

            if (unit.Ships > 0 && proto.Kind != WarSectorKind.Shipyard || sector.Units.Count >= WarMath.StackLimit)
                continue;

            // foot soldiers form up at a barracks first
            var value = proto.Value + (proto.Capital && proto.Owner == faction ? 100 : 0) +
                        (unit.Ships <= 0 && proto.Kind == WarSectorKind.Barracks ? 200 : 0);
            if (value <= bestValue)
                continue;

            best = id;
            bestValue = value;
        }

        return best;
    }

    // everything but the weakest unit goes, as far as there are ships to carry them
    private List<WarUnitInfo> PickAttackers(WarSectorInfo sector)
    {
        var units = sector.Units.OrderByDescending(unit => unit.Strength).ToList();
        if (units.Count > 1)
            units.RemoveAt(units.Count - 1);

        return units.Take(TransportOf(sector)).ToList();
    }

    private float Power(IEnumerable<WarUnitInfo> units)
    {
        var total = 0f;
        foreach (var unit in units)
        {
            if (_proto.TryIndex<WarUnitPrototype>(unit.Type, out var proto))
                total += proto.Power * unit.Strength / 100f * (1f + 0.1f * unit.Veterancy);
        }

        return total;
    }

    private float DefenceBonus(string id)
    {
        return _proto.TryIndex<WarSectorPrototype>(id, out var proto)
            ? WarMath.DefenceOf(proto, _save.Sectors.GetValueOrDefault(id)?.Owner)
            : 1f;
    }

    // links are written on either end
    private IEnumerable<string> Neighbours(WarSectorPrototype sector)
    {
        foreach (var link in sector.Links)
        {
            yield return link.Id;
        }

        foreach (var other in _proto.EnumeratePrototypes<WarSectorPrototype>())
        {
            if (other.ID != sector.ID && other.Links.Any(link => link.Id == sector.ID) &&
                sector.Links.All(link => link.Id != other.ID))
            {
                yield return other.ID;
            }
        }
    }

    private bool Linked(WarSectorPrototype a, WarSectorPrototype b)
    {
        return Neighbours(a).Contains(b.ID);
    }

    private void OnOpened(Entity<WarfrontConsoleComponent> machine, ref BoundUIOpenedEvent args)
    {
        if (!TryComp<TerritoryConsoleComponent>(machine, out var console))
            return;

        var ent = new Entity<TerritoryConsoleComponent>(machine.Owner, console);
        UpdateUi(ent);
    }

    private void OnRefresh(Entity<WarfrontConsoleComponent> machine, ref ViewerUiRefreshMessage args)
    {
        if (TryComp<TerritoryConsoleComponent>(machine, out var console))
            UpdateUi((machine.Owner, console));
    }

    private void OnOffensive(Entity<WarfrontConsoleComponent> machine, ref WarfrontOffensiveMessage args)
    {
        if (!TryComp<TerritoryConsoleComponent>(machine, out var console))
            return;

        var ent = new Entity<TerritoryConsoleComponent>(machine.Owner, console);
        if (ent.Comp.Faction is not { } faction || !IsWarFaction(faction))
            return;

        if (!_consoles.CanCommand(ent, args.Actor))
        {
            Deny(ent, args.Actor, "territory-console-command-denied");
            return;
        }

        if (!CanAttack(faction, args.From, args.To, out var error) ||
            !_ops.TryStartOffensive(ent, args.Actor, args.From, args.To, args.Slots, args.WantLevel, args.Reward, out error,
                args.Invite))
        {
            Deny(ent, args.Actor, error);
        }

        UpdateAll();
    }

    private void OnInfiltrate(Entity<WarfrontConsoleComponent> machine, ref WarfrontInfiltrateMessage args)
    {
        if (!TryComp<TerritoryConsoleComponent>(machine, out var console))
            return;

        var ent = new Entity<TerritoryConsoleComponent>(machine.Owner, console);
        if (ent.Comp.Faction is not { } faction || !CanUseWarfront(faction))
            return;

        if (!_consoles.CanCommand(ent, args.Actor))
        {
            Deny(ent, args.Actor, "territory-console-command-denied");
            return;
        }

        if (!CanInfiltrate(faction, args.To, out var error) ||
            !_ops.TryStartInfiltration(ent, args.Actor, args.To, args.Slots, args.WantLevel, args.Reward, out error,
                args.Invite))
        {
            Deny(ent, args.Actor, error);
        }

        UpdateAll();
    }

    private void OnDeploy(Entity<WarfrontConsoleComponent> machine, ref WarfrontDeployMessage args)
    {
        if (!TryComp<TerritoryConsoleComponent>(machine, out var console))
            return;

        var ent = new Entity<TerritoryConsoleComponent>(machine.Owner, console);
        if (ent.Comp.Faction is not { } faction || !IsWarFaction(faction))
            return;

        if (!_consoles.CanCommand(ent, args.Actor))
        {
            Deny(ent, args.Actor, "territory-console-command-denied");
            return;
        }

        if (!_ops.TryStartDeployment(ent, args.Actor, args.Sector, args.Ship, args.Crew, args.Source, out var error))
        {
            Deny(ent, args.Actor, error);
            return;
        }

        UpdateAll();
    }

    private void OnBuildShip(Entity<WarfrontConsoleComponent> machine, ref WarfrontBuildShipMessage args)
    {
        if (!TryComp<TerritoryConsoleComponent>(machine, out var console))
            return;

        var ent = new Entity<TerritoryConsoleComponent>(machine.Owner, console);
        if (ent.Comp.Faction is not { } faction || !IsWarFaction(faction))
            return;

        if (!_consoles.CanCommand(ent, args.Actor))
        {
            Deny(ent, args.Actor, "territory-console-command-denied");
            return;
        }

        if (!TryBuild(faction, args.Sector, args.Vessel, out var error))
        {
            Deny(ent, args.Actor, error);
            return;
        }

        _popup.PopupEntity(Loc.GetString("warfront-ship-laid-down", ("ship", _proto.Index<VesselPrototype>(args.Vessel).Name),
            ("sector", SectorName(args.Sector))), ent, args.Actor);
        Save();
        UpdateAll();
    }

    private void OnRaise(Entity<WarfrontConsoleComponent> machine, ref WarfrontRaiseMessage args)
    {
        if (!TryComp<TerritoryConsoleComponent>(machine, out var console))
            return;

        var ent = new Entity<TerritoryConsoleComponent>(machine.Owner, console);
        if (ent.Comp.Faction is not { } faction || !IsWarFaction(faction))
            return;

        if (!_consoles.CanCommand(ent, args.Actor))
        {
            Deny(ent, args.Actor, "territory-console-command-denied");
            return;
        }

        if (!_proto.TryIndex<WarUnitPrototype>(args.Unit, out var unit) || unit.Price <= 0)
            return;

        if (MusterPoint(faction, unit) is not { } muster)
        {
            var yard = _save.Sectors.Any(entry => entry.Value.Owner == faction &&
                                                  _proto.TryIndex<WarSectorPrototype>(entry.Key, out var held) &&
                                                  held.Kind == WarSectorKind.Shipyard);
            Deny(ent, args.Actor, unit.Ships > 0 && !yard ? "warfront-error-no-shipyard" : "warfront-error-no-room");
            return;
        }

        if (!TrySpendSupply(faction, WarMath.RaisePrice(unit, HoldsKind(faction, WarSectorKind.Barracks))))
        {
            Deny(ent, args.Actor, "warfront-error-no-supply");
            return;
        }

        var raised = NewUnit(unit.ID);
        _save.Sectors[muster].Units.Add(raised);
        _popup.PopupEntity(Loc.GetString("warfront-raised", ("unit", raised.Name), ("sector", SectorName(muster))),
            ent, args.Actor);
        Save();
        UpdateAll();
    }

    private void Deny(EntityUid console, EntityUid actor, string message)
    {
        _popup.PopupEntity(Loc.GetString(message), console, actor, PopupType.SmallCaution);
    }

    public void UpdateAll()
    {
        var consoles = EntityQueryEnumerator<TerritoryConsoleComponent>();
        while (consoles.MoveNext(out var uid, out var console))
        {
            if (_ui.IsUiOpen(uid, WarfrontUiKey.Key))
                UpdateUi((uid, console));
        }
    }

    private void UpdateUi(Entity<TerritoryConsoleComponent> ent)
    {
        foreach (var viewer in _ui.GetActors(ent.Owner, WarfrontUiKey.Key).ToArray())
        {
            // factions outside the war only get to look
            var state = BuildState(ent.Comp.Faction, CanUseWarfront(ent.Comp.Faction) && _consoles.CanCommand(ent, viewer), viewer);
            _ui.ServerSendUiMessage(ent.Owner, WarfrontUiKey.Key, new ViewerUiStateMessage(state), viewer);
        }
    }

    public WarfrontState BuildState(string? faction, bool canCommand, EntityUid? viewer = null)
    {
        var now = _clock.Now;
        var state = new WarfrontState
        {
            Faction = faction,
            CanCommand = canCommand,
            Supply = faction == null ? 0 : GetSupply(faction),
            SupplyCap = SupplyCap,
            Ore = faction == null ? 0 : GetOre(faction),
            OreCap = OreCap,
            Turn = _save.Turn,
            NextTurnSeconds = (int) Math.Clamp(_save.LastTurn + TurnSeconds - now, 0, TurnSeconds),
            Victories = new Dictionary<string, int>(_save.Victories),
        };

        foreach (var sector in _save.Sectors.Values)
        {
            // what isn't known isn't sent at all, so it can't be dug out of the client either
            var level = faction == null ? WarMath.MaxIntel : IntelLevel(faction, sector.Id);
            var foreign = faction != null && sector.Owner != faction && !_proto.Index<WarSectorPrototype>(sector.Id).Locked;
            var ownerKnown = level >= WarMath.IntelFlag;
            state.Sectors.Add(new WarSectorInfo
            {
                Id = sector.Id,
                Owner = ownerKnown ? sector.Owner : null,
                OwnerKnown = ownerKnown,
                Units = level >= WarMath.MaxIntel ? sector.Units : new List<WarUnitInfo>(),
                Ships = level >= WarMath.MaxIntel ? sector.Ships : new List<WarUnitInfo>(),
                ShipCount = level >= WarMath.IntelCount ? sector.Ships.Count : -1,
                UnitCount = level >= WarMath.IntelCount ? sector.Units.Count : -1,
                Hold = level >= WarMath.IntelWorks ? sector.Hold : 0,
                LastAttack = ownerKnown ? sector.LastAttack : 0,
                Known = level >= WarMath.MaxIntel,
                Intel = level,
                IntelTurns = foreign ? IntelLeft(faction!, sector.Id) : 0,
                InfiltrateSeconds = foreign ? InfiltrateSeconds(faction!, sector.Id, ownerKnown) : 0,
                InfiltrateChance = foreign ? (int) MathF.Round(InfiltrateChance(sector.Id, ownerKnown) * 100f) : 0,
                Cell = faction != null && HasCell(faction, sector.Id),
                InReach = faction == null || InReach(faction, sector.Id),
            });
        }

        foreach (var sector in _save.Sectors.Values)
        {
            if (sector.Owner is { } holder && IsWarFaction(holder))
                state.Held[holder] = state.Held.GetValueOrDefault(holder) + 1;
        }

        foreach (var battle in _save.Battles)
        {
            battle.MinutesAgo = (int) Math.Max(0, (now - battle.Time) / 60);
            if (faction == null || battle.Attacker == faction || battle.Defender == faction)
            {
                state.Battles.Add(battle);
                continue;
            }

            // not our fight, only the news of it
            state.Battles.Add(new WarBattleInfo
            {
                Id = battle.Id,
                Turn = battle.Turn,
                Time = battle.Time,
                MinutesAgo = battle.MinutesAgo,
                Sector = battle.Sector,
                From = battle.From,
                Attacker = battle.Attacker,
                Defender = battle.Defender,
                Outcome = battle.Outcome,
                Captured = battle.Captured,
                SpaceBattle = battle.SpaceBattle,
                SpaceWon = battle.SpaceWon,
                Hidden = true,
            });
        }

        foreach (var sector in _save.Sectors.Values)
        {
            if (sector.Owner is { } id && !state.Colors.ContainsKey(id) && _proto.TryIndex<FactionPrototype>(id, out var proto))
                state.Colors[id] = proto.UiAccent ?? proto.Color;
        }

        if (faction != null)
        {
            state.Pending = _ops.PendingOffensives(faction);
            state.PendingFrom = _ops.PendingOffensiveSources(faction);
            state.Infiltrating = _ops.PendingInfiltrations(faction);
            state.Moves = _ops.Moves(faction);
            state.Fleet = FleetOf(faction);
            if (viewer != null)
                state.Payment = _payment.GetState(viewer.Value, faction, DeployTreasuryShare);
            state.Building = _save.Builds.Where(build => build.Faction == faction).ToList();
            state.WarshipsLeft = _ops.WarshipsLeft(faction);
            state.DeployCooldown = _ops.DeployCooldown(faction);
            state.Members = _ops.Members(faction, viewer);
            state.Corporate = IsCorporate(faction);
            state.Cells = Cells(faction).Count;
            state.CellIncome = CellIncome(faction);

            if (IsWarFaction(faction))
                GetIncome(faction, out state.IncomeCredits, out state.IncomeOre, out state.IncomeSupply);
        }

        return state;
    }

    private void Load()
    {
        try
        {
            if (_res.UserData.TryReadAllText(SavePath, out var json) &&
                JsonSerializer.Deserialize<WarfrontSave>(json, Json) is { Version: 2 } saved)
            {
                _save = saved;
            }
        }
        catch (Exception e)
        {
            Log.Error($"Failed to load the warfront: {e}");
        }

        // the map changed under the save, start it over
        var known = _proto.EnumeratePrototypes<WarSectorPrototype>().Select(proto => proto.ID).ToHashSet();
        if (!known.SetEquals(_save.Sectors.Keys))
        {
            ResetMap();
            _save.Battles.Clear();
            _save.Intel.Clear();
            _save.IntelLevel.Clear();
        }

        if (_save.LastTurn > _clock.Now)
            _save.LastTurn = _clock.Now;
    }

    private void Save()
    {
        try
        {
            _res.UserData.WriteAllText(SavePath, JsonSerializer.Serialize(_save, Json));
        }
        catch (Exception e)
        {
            Log.Error($"Failed to save the warfront: {e}");
        }
    }

    private sealed class WarfrontSave
    {
        public int Version = 2;
        public long LastTurn;
        public int Turn;
        public int NextId = 1;
        public Dictionary<string, WarSectorInfo> Sectors = new();
        public Dictionary<string, int> Supply = new();
        public Dictionary<string, int> Ore = new();
        public Dictionary<string, int> Victories = new();
        public List<WarBattleInfo> Battles = new();

        // faction, sector, last turn the report on it is good for
        public Dictionary<string, Dictionary<string, int>> Intel = new();

        // faction, sector, how many pieces of it they have
        public Dictionary<string, Dictionary<string, int>> IntelLevel = new();

        // corporation, sectors its agent networks sit in
        public Dictionary<string, List<string>> Cells = new();

        // ships on the slips, every faction
        public List<WarBuildInfo> Builds = new();
    }
}
