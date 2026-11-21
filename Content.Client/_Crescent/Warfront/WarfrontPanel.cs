using System.Linq;
using System.Text;
using Content.Client._Crescent.FactionOps;
using Content.Client._Crescent.UI;
using Content.Shared._Crescent.Economy;
using Content.Shared._Crescent.FactionOps;
using Content.Shared._Crescent.Territory;
using Content.Shared._Crescent.Factions;
using Content.Shared._Crescent.Warfront;
using Content.Shared.Shipyard.Prototypes;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Client._Crescent.Warfront;

public sealed class WarfrontPanel : BoxContainer
{
    [Dependency] private readonly IPrototypeManager _proto = default!;

    public event Action<string, string, int, int, int, List<string>>? OnOffensive;
    public event Action<string>? OnRaise;
    public event Action<string, string>? OnBuildShip;
    public event Action<string, int, List<ShipCrewPick>, PaymentSource>? OnDeploy;
    public event Action<string, int, int, int, List<string>>? OnInfiltrate;

    private static readonly Color CardBack = Color.FromHex("#161a22");
    private static readonly Color CardEdge = Color.FromHex("#2a2f3b");
    private static readonly Color DefaultAccent = Color.FromHex("#5a7fb8");
    private static readonly Color FogAccent = Color.FromHex("#3a3f4c");
    private static readonly Color HubAccent = Color.FromHex("#d9c05a");

    // shown battles when the list is open, the rest is old news
    private const int ShownBattles = 6;

    private WarfrontState? _state;
    private string? _from;
    private string? _raise;
    private string? _yard;
    private string? _hull;
    private int? _deployShip;
    private readonly List<ShipCrewPick> _crew = new();
    private PaymentSource _deploySource = PaymentSource.Faction;
    private int? _battle;
    private bool _battlesOpen;
    private bool _unitsOpen;

    private readonly WarfrontMapControl _map;
    private readonly PersonnelPicker _picker = new();

    private readonly Card _overview;
    private readonly CountdownLabel _turn;
    private readonly BoxContainer _overviewBody;

    private readonly Card _selected;
    private readonly BoxContainer _sector;
    private readonly BoxContainer _orders;

    private readonly Card _battlesCard;
    private readonly Button _battlesToggle;
    private readonly BoxContainer _battles;
    private readonly RichTextLabel _battleDetail;

    public WarfrontPanel()
    {
        IoCManager.InjectDependencies(this);

        Orientation = LayoutOrientation.Horizontal;
        SeparationOverride = 6;
        HorizontalExpand = true;
        VerticalExpand = true;

        _map = new WarfrontMapControl { HorizontalExpand = true, VerticalExpand = true, MinSize = new(300, 300) };
        _map.OnSelected += Select;

        // the hint gets its own strip under the map, on the map it ended up under sector names
        var mapColumn = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 2, HorizontalExpand = true, VerticalExpand = true };
        mapColumn.AddChild(_map);
        mapColumn.AddChild(new Label
        {
            Text = Loc.GetString("warfront-ui-map-hint"),
            StyleClasses = { "LabelSecondaryColor" },
            ClipText = true,
            Margin = new Thickness(4, 0),
        });

        _turn = new CountdownLabel { StyleClasses = { "LabelSecondaryColor" }, HorizontalAlignment = HAlignment.Right };
        _overview = new Card(Loc.GetString("warfront-ui-overview"), _turn);
        _overviewBody = _overview.Body;

        _sector = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 3, HorizontalExpand = true };
        _orders = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 4, HorizontalExpand = true };
        _selected = new Card(Loc.GetString("warfront-ui-selected"), null);
        _selected.Body.AddChild(_sector);
        _selected.Body.AddChild(_orders);

        _battlesToggle = new Button { ToggleMode = true, Text = Loc.GetString("warfront-ui-battles-show"), HorizontalAlignment = HAlignment.Right };
        _battlesToggle.OnToggled += args =>
        {
            _battlesOpen = args.Pressed;
            RebuildBattles();
        };

        _battles = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 2, HorizontalExpand = true };
        _battleDetail = new RichTextLabel { HorizontalExpand = true };
        _battlesCard = new Card(Loc.GetString("warfront-ui-battles"), _battlesToggle);
        _battlesCard.Body.AddChild(_battles);
        _battlesCard.Body.AddChild(_battleDetail);

        var side = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 8, HorizontalExpand = true, Margin = new Thickness(4) };
        side.AddChild(_overview);
        side.AddChild(_selected);
        side.AddChild(_battlesCard);

        var scroll = new ScrollContainer { HScrollEnabled = false, VerticalExpand = true, HorizontalExpand = true, ReserveScrollbarSpace = true };
        scroll.AddChild(side);

        var panel = new PanelContainer
        {
            MinWidth = 380,
            SetWidth = 380,
            VerticalExpand = true,
            PanelOverride = new StyleBoxFlat { BackgroundColor = Color.FromHex("#0f1218") },
        };

        panel.AddChild(scroll);
        AddChild(mapColumn);
        AddChild(panel);
    }

    // a framed box with a coloured title strip, so it is clear which part of the column belongs to what
    private sealed class Card : PanelContainer
    {
        public readonly BoxContainer Body;
        public readonly Label Title;
        private readonly StyleBoxFlat _strip;
        private readonly StyleBoxFlat _frame;

        public Card(string title, Control? extra)
        {
            HorizontalExpand = true;
            _frame = new StyleBoxFlat { BackgroundColor = CardBack, BorderColor = CardEdge, BorderThickness = new Thickness(1) };
            PanelOverride = _frame;

            _strip = new StyleBoxFlat
            {
                BackgroundColor = DefaultAccent.WithAlpha(0.2f),
                BorderColor = DefaultAccent,
                BorderThickness = new Thickness(3, 0, 0, 0),
                ContentMarginLeftOverride = 8,
                ContentMarginRightOverride = 6,
                ContentMarginTopOverride = 3,
                ContentMarginBottomOverride = 3,
            };

            var header = new PanelContainer { PanelOverride = _strip, HorizontalExpand = true };
            var row = new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 6, HorizontalExpand = true };
            Title = new Label { Text = title, StyleClasses = { "LabelHeading" }, HorizontalExpand = true, ClipText = true };
            row.AddChild(Title);
            if (extra != null)
                row.AddChild(extra);

            header.AddChild(row);

            Body = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 3, HorizontalExpand = true, Margin = new Thickness(8, 6) };
            var all = new BoxContainer { Orientation = LayoutOrientation.Vertical, HorizontalExpand = true };
            all.AddChild(header);
            all.AddChild(Body);
            AddChild(all);
        }

        public void SetAccent(Color color)
        {
            _strip.BackgroundColor = color.WithAlpha(0.2f);
            _strip.BorderColor = color;
            _frame.BorderColor = Color.InterpolateBetween(CardEdge, color, 0.35f);
        }
    }

    public void UpdateState(WarfrontState state)
    {
        _state = state;
        _map.SetState(state);
        _picker.SetMembers(state.Members);

        if (_map.Selected == null)
        {
            _map.Selected = state.Sectors.FirstOrDefault(s => s.Owner == state.Faction && IsCapital(s.Id))?.Id
                            ?? state.Sectors.FirstOrDefault(s => s.Owner == state.Faction)?.Id;
        }

        _overview.SetAccent(Accent(state.Faction));
        _turn.Set(state.NextTurnSeconds, "warfront-ui-turn-short");

        RebuildOverview();
        RebuildSector();
        RebuildBattles();
    }

    // open the crew form for one of our ships
    public void Deploy(string sector, int ship)
    {
        _map.Selected = sector;
        _from = null;
        _unitsOpen = true;
        _deployShip = ship;
        _crew.Clear();
        RebuildSector();
    }

    public void Select(string id)
    {
        _map.Selected = id;
        _from = null;
        _unitsOpen = false;
        _deployShip = null;
        RebuildSector();
    }

    private Color Accent(string? owner)
    {
        return owner != null && _state != null && _state.Colors.TryGetValue(owner, out var color) ? color : DefaultAccent;
    }

    private bool IsCapital(string id)
    {
        return _proto.TryIndex<WarSectorPrototype>(id, out var proto) && proto.Capital;
    }

    private List<string> Neighbours(string id)
    {
        var found = new List<string>();
        foreach (var sector in _proto.EnumeratePrototypes<WarSectorPrototype>())
        {
            if (sector.ID == id)
            {
                foreach (var link in sector.Links)
                {
                    if (!found.Contains(link.Id))
                        found.Add(link.Id);
                }
            }
            else if (sector.Links.Any(link => link.Id == id) && !found.Contains(sector.ID))
            {
                found.Add(sector.ID);
            }
        }

        return found;
    }

    private string? RegionHolder(string region)
    {
        string? holder = null;
        var any = false;
        foreach (var sector in _proto.EnumeratePrototypes<WarSectorPrototype>())
        {
            if (sector.Region?.Id != region)
                continue;

            var info = _state?.Sectors.FirstOrDefault(s => s.Id == sector.ID);
            var owner = info?.Owner;
            if (owner == null || info?.OwnerKnown != true || any && owner != holder)
                return null;

            holder = owner;
            any = true;
        }

        return holder;
    }

    private string SectorName(string id)
    {
        return _proto.TryIndex<WarSectorPrototype>(id, out var proto) ? Loc.GetString(proto.Name) : id;
    }

    private string OwnerName(string? owner)
    {
        return owner == null ? Loc.GetString("warfront-militia") : FactionDisplay.Abbreviation(owner);
    }

    private static WrapLabel Line(string text, bool secondary = false, Color? color = null, string? tooltip = null)
    {
        var label = new WrapLabel { Text = text, FontColorOverride = color };
        if (secondary)
            label.AddStyleClass("LabelSecondaryColor");

        if (tooltip != null)
        {
            label.ToolTip = tooltip;
            label.MouseFilter = MouseFilterMode.Pass;
        }

        return label;
    }

    private static BoxContainer Row(params Control[] children)
    {
        var row = new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 4, HorizontalExpand = true };
        foreach (var child in children)
        {
            row.AddChild(child);
        }

        return row;
    }

    private static Control Bar(string name, int value, int max, Color color)
    {
        var bar = new ProgressBar
        {
            MinValue = 0,
            MaxValue = Math.Max(1, max),
            Value = value,
            MinHeight = 8,
            HorizontalExpand = true,
            VerticalAlignment = VAlignment.Center,
            ForegroundStyleBoxOverride = new StyleBoxFlat { BackgroundColor = color },
            BackgroundStyleBoxOverride = new StyleBoxFlat { BackgroundColor = Color.FromHex("#0b0d12") },
        };

        return Row(
            new Label { Text = name, MinWidth = 100 },
            bar,
            new Label { Text = $"{value}/{max}", MinWidth = 60, Align = Label.AlignMode.Right });
    }

    private static Control Divider()
    {
        return new PanelContainer { StyleClasses = { "LowDivider" }, HorizontalExpand = true, SetHeight = 1, Margin = new Thickness(0, 4) };
    }

    private void RebuildOverview()
    {
        _overviewBody.RemoveAllChildren();
        if (_state == null)
            return;

        var title = _state.Faction != null
            ? Loc.GetString("warfront-ui-overview-of", ("faction", FactionDisplay.Abbreviation(_state.Faction)))
            : Loc.GetString("warfront-ui-overview");
        _overview.Title.Text = title;

        if (_state.Corporate)
        {
            _overviewBody.AddChild(Bar(Loc.GetString("warfront-ui-network-bar"), _state.Cells, WarMath.MaxCells, Color.SkyBlue));
            _overviewBody.AddChild(Line(Loc.GetString("warfront-ui-network-income", ("credits", _state.CellIncome)), true,
                tooltip: Loc.GetString("warfront-ui-network-note", ("max", WarMath.MaxCells))));
        }
        else if (_state.IncomeSupply > 0)
        {
            _overviewBody.AddChild(Bar(Loc.GetString("warfront-ui-supply-bar"), _state.Supply, _state.SupplyCap, Accent(_state.Faction)));
            _overviewBody.AddChild(Bar(Loc.GetString("warfront-ui-ore-bar"), _state.Ore, _state.OreCap, Color.FromHex("#b08850")));
            _overviewBody.AddChild(Line(Loc.GetString("warfront-ui-income-short", ("credits", _state.IncomeCredits),
                ("ore", _state.IncomeOre), ("supply", _state.IncomeSupply)), true, tooltip: Loc.GetString("warfront-ui-income-note")));
        }

        // who holds how much, in their own colours
        var score = new StringBuilder();
        foreach (var faction in _state.Colors.Keys.OrderBy(f => f))
        {
            if (!_state.Held.ContainsKey(faction) && !_state.Victories.ContainsKey(faction))
                continue;

            if (score.Length > 0)
                score.Append("   ");

            score.Append($"[color={_state.Colors[faction].ToHexNoAlpha()}]{FormattedMessage.EscapeText(FactionDisplay.Abbreviation(faction))}[/color] ");
            score.Append(FormattedMessage.EscapeText(Loc.GetString("warfront-ui-score-short",
                ("sectors", _state.Held.GetValueOrDefault(faction)), ("wins", _state.Victories.GetValueOrDefault(faction)))));
        }

        if (score.Length > 0)
        {
            var scoreLabel = new RichTextLabel { HorizontalExpand = true, ToolTip = Loc.GetString("warfront-ui-score-note"), MouseFilter = MouseFilterMode.Pass };
            scoreLabel.SetMessage(FormattedMessage.FromMarkupPermissive(score.ToString()), defaultColor: ConsolePalette.Secondary);
            _overviewBody.AddChild(scoreLabel);
        }

        RebuildRaise();
    }

    private void RebuildSector()
    {
        _sector.RemoveAllChildren();
        _orders.RemoveAllChildren();
        _selected.SetAccent(DefaultAccent);
        _selected.Title.Text = Loc.GetString("warfront-ui-selected");

        if (_state == null || _map.Selected is not { } id || !_proto.TryIndex<WarSectorPrototype>(id, out var proto))
        {
            _sector.AddChild(Line(Loc.GetString("warfront-ui-select-hint"), true));
            return;
        }

        var info = _state.Sectors.FirstOrDefault(s => s.Id == id);
        _selected.Title.Text = Loc.GetString(proto.Name);
        var hops = WarMath.HopsFromCrescent(_proto, id);

        if (WarMath.IsHub(proto))
        {
            _selected.SetAccent(HubAccent);
            _sector.AddChild(Line(Loc.GetString("warfront-ui-locked"), true));
            return;
        }

        if (WarMath.IsHeadquarters(proto))
        {
            _selected.SetAccent(Accent(proto.Owner));
            _sector.AddChild(Line(Loc.GetString("warfront-ui-headquarters-of", ("owner", OwnerName(proto.Owner))), color: Accent(proto.Owner)));
            _sector.AddChild(Line(Loc.GetString("warfront-ui-headquarters"), true));
            return;
        }

        if (info == null)
            return;

        var ours = info.OwnerKnown && info.Owner != null && info.Owner == _state.Faction;
        var level = info.Intel;
        Color? ownerColor = info.OwnerKnown && info.Owner != null && _state.Colors.TryGetValue(info.Owner, out var c) ? c : null;
        _selected.SetAccent(!info.OwnerKnown ? FogAccent : ownerColor ?? ConsolePalette.Muted);

        // one line of what it is: whose, what kind, how far out
        var facts = new List<string>();
        facts.Add(info.OwnerKnown ? OwnerName(info.Owner) : Loc.GetString("warfront-ui-owner-unknown"));
        if (level >= WarMath.IntelFlag)
            facts.Add(Loc.GetString($"warfront-kind-tag-{proto.Kind.ToString().ToLowerInvariant()}"));
        if (proto.Capital)
            facts.Add(Loc.GetString("warfront-ui-capital"));
        facts.Add(Loc.GetString("warfront-ui-jumps", ("hops", hops)));
        _sector.AddChild(Line(string.Join("  ·  ", facts), color: ownerColor ?? ConsolePalette.Secondary));

        if (!ours)
            _sector.AddChild(IntelRow(info));

        if (level < WarMath.IntelFlag)
        {
            _sector.AddChild(Line(Loc.GetString("warfront-ui-fog-short"), true, tooltip: Loc.GetString("warfront-ui-fog")));
        }
        else
        {
            _sector.AddChild(Line(Loc.GetString("warfront-ui-yield-short", ("credits", proto.Credits), ("ore", proto.Ore),
                ("supply", proto.Value)), tooltip: Loc.GetString($"warfront-kind-{proto.Kind.ToString().ToLowerInvariant()}")));
        }

        if (level >= WarMath.IntelWorks)
        {
            _sector.AddChild(Line(Loc.GetString("warfront-ui-defence",
                ("defence", (int) MathF.Round(WarMath.DefenceOf(proto, info.Owner) * 100f)), ("hold", info.Hold), ("max", WarMath.MaxHold(proto)))));

            if (proto.Region is { } regionId && _proto.TryIndex(regionId, out var region))
            {
                var holder = RegionHolder(regionId.Id);
                _sector.AddChild(Line(Loc.GetString("warfront-ui-region-short", ("region", Loc.GetString(region.Name)),
                        ("owner", holder == null ? "-" : OwnerName(holder))), true,
                    tooltip: Loc.GetString(holder == null ? "warfront-ui-region-split" : "warfront-ui-region-held",
                        ("region", Loc.GetString(region.Name)), ("owner", OwnerName(holder)),
                        ("credits", region.Credits), ("supply", region.Supply))));
            }
        }

        if (level >= WarMath.MaxIntel)
        {
            Units(info);
            Fleet(info, ours);
        }
        else if (level >= WarMath.IntelCount && info.UnitCount >= 0)
        {
            _sector.AddChild(Line(Loc.GetString("warfront-ui-unit-count", ("units", info.UnitCount)),
                tooltip: Loc.GetString("warfront-ui-units-note", ("max", WarMath.StackLimit))));

            if (info.ShipCount > 0)
                _sector.AddChild(Line(Loc.GetString("warfront-ui-ship-count", ("ships", info.ShipCount))));
        }

        if (!_state.CanCommand || _state.Faction == null || ours)
            return;

        _orders.AddChild(Divider());
        RebuildAttack(id);
        RebuildInfiltrate(id, info);

        // only next to an order that can actually go out
        if (_orders.Children.Any(child => child is Button))
            _orders.AddChild(_picker);
    }

    // the pieces we have as little squares, the next one in the tooltip
    private Control IntelRow(WarSectorInfo info)
    {
        var row = Row();
        row.AddChild(new Label { Text = Loc.GetString("warfront-ui-intel-label"), StyleClasses = { "LabelSecondaryColor" } });

        var color = info.Intel >= WarMath.MaxIntel ? ConsolePalette.Good : info.Intel == 0 ? ConsolePalette.Bad : ConsolePalette.Warn;
        for (var i = 0; i < WarMath.MaxIntel; i++)
        {
            row.AddChild(new PanelContainer
            {
                SetSize = new(10, 10),
                VerticalAlignment = VAlignment.Center,
                PanelOverride = new StyleBoxFlat
                {
                    BackgroundColor = i < info.Intel ? color : Color.Transparent,
                    BorderColor = color,
                    BorderThickness = new Thickness(1),
                },
            });
        }

        var text = info.IntelTurns > 0
            ? Loc.GetString("warfront-ui-intel-turns-short", ("turns", info.IntelTurns))
            : info.Cell ? Loc.GetString("warfront-ui-intel-network") : string.Empty;
        row.AddChild(new Label { Text = text, StyleClasses = { "LabelSecondaryColor" }, ClipText = true, HorizontalExpand = true });

        if (info.Intel < WarMath.MaxIntel)
        {
            row.ToolTip = Loc.GetString($"warfront-ui-intel-next-{info.Intel + 1}");
            row.MouseFilter = MouseFilterMode.Pass;
        }

        return row;
    }

    // the warships over the sector, opened with the same button as the units
    private void Fleet(WarSectorInfo info, bool ours)
    {
        if (info.Ships.Count == 0)
            return;

        var power = 0;
        foreach (var ship in info.Ships)
        {
            if (_proto.TryIndex<VesselPrototype>(ship.Type, out var hull))
                power += WarMath.ShipPower(hull) * ship.Strength / 100;
        }

        _sector.AddChild(Line(Loc.GetString("warfront-ui-fleet", ("ships", info.Ships.Count), ("max", WarMath.MaxShips),
            ("power", power)), color: Color.FromHex("#8fb4e0"), tooltip: Loc.GetString("warfront-ui-fleet-note")));

        if (!_unitsOpen)
            return;

        foreach (var ship in info.Ships)
        {
            if (!_proto.TryIndex<VesselPrototype>(ship.Type, out var hull))
                continue;

            var line = Line(Loc.GetString("warfront-ui-ship", ("name", ship.Name), ("strength", ship.Strength),
                    ("veterancy", ship.Veterancy)), true,
                tooltip: Loc.GetString("warfront-ui-ship-detail", ("power", WarMath.ShipPower(hull)),
                    ("transport", WarMath.Transport(hull)), ("crew", WarMath.CrewSeats(hull))));

            if (!ours || !_state!.CanCommand || OnDeploy == null)
            {
                _sector.AddChild(line);
                continue;
            }

            var id = ship.Id;
            _sector.AddChild(line);

            if (_deployShip == id)
            {
                DeployForm(info.Id, ship, hull);
                continue;
            }

            // the button on its own line, a wrapped label next to a button draws past its box
            var bring = new Button
            {
                Text = Loc.GetString("warfront-ui-deploy"),
                ToolTip = Loc.GetString("warfront-ui-deploy-note"),
                HorizontalAlignment = HAlignment.Right,
            };
            var sectorId = info.Id;
            bring.OnPressed += _ => Deploy(sectorId, id);
            _sector.AddChild(bring);
        }
    }

    // who goes aboard: a soldier role and a tier for every seat, the first seat is offered to us as captain
    private void DeployForm(string sector, WarUnitInfo ship, VesselPrototype hull)
    {
        if (_state?.Faction is not { } faction)
            return;

        var roles = _proto.EnumeratePrototypes<TerritorySoldierRolePrototype>()
            .Where(role => role.Soldiers.ContainsKey(faction))
            .OrderBy(role => role.Price)
            .ToList();
        var tiers = _proto.EnumeratePrototypes<ShipCrewTierPrototype>()
            .Where(tier => tier.Gear.Count == 0 || tier.Gear.ContainsKey(faction))
            .OrderBy(tier => tier.Order)
            .ToList();

        if (roles.Count == 0 || tiers.Count == 0)
            return;

        var seats = WarMath.CrewSeats(hull);
        while (_crew.Count < seats)
        {
            _crew.Add(new ShipCrewPick { Role = roles[0].ID, Tier = tiers[0].ID });
        }

        if (_crew.Count > seats)
            _crew.RemoveRange(seats, _crew.Count - seats);

        var box = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 3, HorizontalExpand = true };
        box.AddChild(Line(Loc.GetString("warfront-ui-deploy-heading", ("ship", ship.Name), ("seats", seats)), color: ConsolePalette.Override));

        var total = 0;
        for (var i = 0; i < seats; i++)
        {
            var seat = i;
            var role = roles.FirstOrDefault(r => r.ID == _crew[seat].Role) ?? roles[0];
            var tier = tiers.FirstOrDefault(t => t.ID == _crew[seat].Tier) ?? tiers[0];
            total += WarshipCrew.Price(role, tier);

            box.AddChild(Line(Loc.GetString(seat == 0 ? "warfront-ui-seat-captain" : "warfront-ui-seat-crew",
                ("number", seat + 1), ("price", WarshipCrew.Price(role, tier))), true));

            var rolePick = new OptionButton { HorizontalExpand = true };
            for (var r = 0; r < roles.Count; r++)
            {
                rolePick.AddItem(Loc.GetString(roles[r].Name), r);
                if (roles[r] == role)
                    rolePick.SelectId(r);
            }

            rolePick.OnItemSelected += args =>
            {
                _crew[seat].Role = roles[args.Id].ID;
                RebuildSector();
            };

            var tierPick = new OptionButton { HorizontalExpand = true };
            for (var t = 0; t < tiers.Count; t++)
            {
                tierPick.AddItem(Loc.GetString(tiers[t].Name), t);
                if (tiers[t] == tier)
                    tierPick.SelectId(t);
            }

            tierPick.OnItemSelected += args =>
            {
                _crew[seat].Tier = tiers[args.Id].ID;
                RebuildSector();
            };

            box.AddChild(Row(rolePick, tierPick));
        }

        var soldiers = _state.Sectors.FirstOrDefault(s => s.Id == sector)?.Units.Sum(unit =>
            _proto.TryIndex<WarUnitPrototype>(unit.Type, out var type) ? WarMath.Soldiers(type, unit.Strength) : 0) ?? 0;

        box.AddChild(Line(Loc.GetString("warfront-ui-deploy-cost", ("price", total), ("seats", seats), ("soldiers", soldiers),
                ("supply", _proto.TryIndex<FactionOperationPrototype>("ShipDeployment", out var tripOp) ? tripOp.Supply : 0)),
            tooltip: Loc.GetString("warfront-ui-deploy-cost-note")));
        box.AddChild(Line(Loc.GetString("warfront-ui-deploy-limit", ("left", _state.WarshipsLeft), ("max", WarMath.MaxWarshipsPerRound)),
            true, tooltip: Loc.GetString("warfront-ui-deploy-limit-note", ("max", WarMath.MaxWarshipsPerRound),
                ("minutes", _proto.TryIndex<FactionOperationPrototype>("ShipDeployment", out var waitOp) ? (int) (waitOp.Cooldown / 60) : 0))));

        if (_state.Payment is { } payment)
        {
            if (!payment.HasTreasury && payment.HasPersonal)
                _deploySource = PaymentSource.Personal;

            var personal = new Button
            {
                Text = Loc.GetString("territory-payment-personal-button", ("balance", payment.PersonalBalance)),
                ToggleMode = true,
                Pressed = _deploySource == PaymentSource.Personal,
                Disabled = !payment.HasPersonal,
                HorizontalExpand = true,
                ClipText = true,
                StyleClasses = { "OpenRight" },
            };

            var treasury = new Button
            {
                Text = payment.HasTreasury
                    ? Loc.GetString("territory-payment-faction-button",
                        ("faction", FactionDisplay.Abbreviation(payment.Faction ?? string.Empty)),
                        ("allowance", payment.TreasuryAllowance))
                    : Loc.GetString("territory-payment-faction-none"),
                ToggleMode = true,
                Pressed = _deploySource == PaymentSource.Faction,
                Disabled = !payment.HasTreasury,
                HorizontalExpand = true,
                ClipText = true,
                StyleClasses = { "OpenLeft" },
            };

            personal.OnPressed += _ =>
            {
                _deploySource = PaymentSource.Personal;
                RebuildSector();
            };

            treasury.OnPressed += _ =>
            {
                _deploySource = PaymentSource.Faction;
                RebuildSector();
            };

            box.AddChild(Row(personal, treasury));
        }

        var send = new Button { Text = Loc.GetString("warfront-ui-deploy-send"), HorizontalExpand = true, MinHeight = 28 };
        string? reason = null;
        var supply = _proto.TryIndex<FactionOperationPrototype>("ShipDeployment", out var deployOp) ? deployOp.Supply : 0;
        if (_state.WarshipsLeft <= 0)
            reason = Loc.GetString("warfront-error-warship-limit");
        else if (_state.DeployCooldown > 0)
            reason = Loc.GetString("warfront-ui-deploy-wait", ("time", CountdownLabel.Format(_state.DeployCooldown)));
        else if (soldiers < seats)
            reason = Loc.GetString("warfront-error-no-crew");
        else if (_state.Supply < supply)
            reason = Loc.GetString("faction-ops-error-supply");
        else if (_state.Payment == null || !_state.Payment.CanAfford(_deploySource, total))
            reason = Loc.GetString("faction-ops-ui-no-funds");

        send.SetDisabled(reason != null, reason);
        var id = ship.Id;
        send.OnPressed += _ =>
        {
            OnDeploy?.Invoke(sector, id, _crew.Select(c => new ShipCrewPick { Role = c.Role, Tier = c.Tier }).ToList(), _deploySource);
            _deployShip = null;
            _crew.Clear();
            // a refused order sends no new state, the form would stay up with an empty crew behind it
            RebuildSector();
        };

        var cancel = new Button { Text = Loc.GetString("warfront-ui-deploy-cancel"), HorizontalExpand = true };
        cancel.OnPressed += _ =>
        {
            _deployShip = null;
            _crew.Clear();
            RebuildSector();
        };

        box.AddChild(Row(send, cancel));
        if (reason != null)
            box.AddChild(Line(reason, color: ConsolePalette.Warn));

        var frame = new PanelContainer
        {
            HorizontalExpand = true,
            PanelOverride = new StyleBoxFlat
            {
                BackgroundColor = Color.FromHex("#1b2130"),
                BorderColor = Color.FromHex("#8fb4e0"),
                BorderThickness = new Thickness(1),
                ContentMarginLeftOverride = 6,
                ContentMarginRightOverride = 6,
                ContentMarginTopOverride = 4,
                ContentMarginBottomOverride = 4,
            },
        };
        frame.AddChild(box);
        _sector.AddChild(frame);
    }

    private void Units(WarSectorInfo info)
    {
        var soldiers = 0;
        var ships = 0;
        foreach (var unit in info.Units)
        {
            if (!_proto.TryIndex<WarUnitPrototype>(unit.Type, out var type))
                continue;

            soldiers += WarMath.Soldiers(type, unit.Strength);
            ships += WarMath.Ships(type, unit.Strength);
        }

        if (info.Units.Count == 0 && info.Ships.Count == 0)
        {
            _sector.AddChild(Line(Loc.GetString("warfront-ui-empty")));
            return;
        }

        var toggle = new Button
        {
            Text = Loc.GetString(_unitsOpen ? "warfront-ui-units-hide" : "warfront-ui-units-show"),
            ToggleMode = true,
            Pressed = _unitsOpen,
        };
        toggle.OnToggled += args =>
        {
            _unitsOpen = args.Pressed;
            RebuildSector();
        };

        var total = new WrapLabel
        {
            Text = Loc.GetString("warfront-ui-total", ("units", info.Units.Count), ("soldiers", soldiers), ("ships", ships)),
            ToolTip = Loc.GetString("warfront-ui-units-note", ("max", WarMath.StackLimit)),
            MouseFilter = MouseFilterMode.Pass,
        };
        // a wrapped label next to a button squeezes the button, so one under the other
        toggle.HorizontalAlignment = HAlignment.Right;
        _sector.AddChild(total);
        _sector.AddChild(toggle);

        if (!_unitsOpen)
            return;

        foreach (var unit in info.Units)
        {
            if (!_proto.TryIndex<WarUnitPrototype>(unit.Type, out var type))
                continue;

            _sector.AddChild(Line(Loc.GetString("warfront-ui-unit",
                    ("name", unit.Name), ("strength", unit.Strength), ("veterancy", unit.Veterancy)), true,
                tooltip: Loc.GetString("warfront-ui-unit-detail",
                    ("soldiers", WarMath.Soldiers(type, unit.Strength)),
                    ("ships", WarMath.Ships(type, unit.Strength)),
                    ("equipment", type.Equipment is { } equipment ? Loc.GetString(equipment) : string.Empty))));
        }
    }

    private void RebuildInfiltrate(string target, WarSectorInfo info)
    {
        if (_state == null)
            return;

        if (_state.Infiltrating.Contains(target))
        {
            _orders.AddChild(Line(Loc.GetString("warfront-ui-infiltrating"), color: ConsolePalette.Warn));
            return;
        }

        if (!info.InReach)
        {
            _orders.AddChild(Line(Loc.GetString("warfront-ui-out-of-network"), true, tooltip: Loc.GetString("warfront-ui-network-note", ("max", WarMath.MaxCells))));
            return;
        }

        var op = _proto.TryIndex<FactionOperationPrototype>(_state.Corporate ? "NetworkInfiltrate" : "Infiltrate", out var found) ? found : null;
        var cost = _state.Corporate
            ? Loc.GetString("faction-ops-ui-cost-credits", ("amount", op?.Price ?? 0))
            : Loc.GetString("faction-ops-ui-cost-supply", ("amount", op?.Supply ?? 0));

        var send = new Button
        {
            Text = Loc.GetString("warfront-ui-infiltrate-short", ("cost", cost)),
            MinHeight = 28,
            HorizontalExpand = true,
            ClipText = true,
            ToolTip = Loc.GetString("warfront-ui-infiltrate-note", ("turns", WarMath.IntelTurns)),
        };

        if (!_state.Corporate)
            send.SetDisabled((op?.Supply ?? 0) > _state.Supply, Loc.GetString("faction-ops-error-supply"));
        // agents are paid out of the vault, and only up to the share this officer may draw
        else if (_state.Payment == null || !_state.Payment.CanAfford(PaymentSource.Faction, op?.Price ?? 0))
            send.SetDisabled(true, Loc.GetString("faction-ops-ui-no-funds"));

        send.OnPressed += _ => OnInfiltrate?.Invoke(target, _picker.Slots, _picker.Level, _picker.Reward, _picker.Invited);
        send.OnPressed += _ => _picker.Clear();
        _orders.AddChild(send);
        _orders.AddChild(Line(Loc.GetString("warfront-ui-infiltrate-odds", ("chance", info.InfiltrateChance),
            ("time", CountdownLabel.Format(info.InfiltrateSeconds))), true, tooltip: Loc.GetString("warfront-ui-infiltrate-note", ("turns", WarMath.IntelTurns))));
    }

    private void RebuildAttack(string target)
    {
        if (_state == null || _state.Corporate)
            return;

        if (_state.Pending.Contains(target))
        {
            _orders.AddChild(Line(Loc.GetString("warfront-ui-pending"), color: ConsolePalette.Warn));
            return;
        }

        var sources = Neighbours(target)
            .Where(n => _state.Sectors.Any(s => s.Id == n && s.Owner == _state.Faction && s.Units.Count > 0))
            .ToList();

        if (sources.Count == 0)
        {
            _orders.AddChild(Line(Loc.GetString("warfront-ui-out-of-reach"), true));
            return;
        }

        if (_from == null || !sources.Contains(_from))
            _from = sources[0];

        var picker = new OptionButton { HorizontalExpand = true };
        for (var i = 0; i < sources.Count; i++)
        {
            var units = _state.Sectors.First(s => s.Id == sources[i]).Units.Count;
            picker.AddItem(Loc.GetString("warfront-ui-from-option", ("sector", SectorName(sources[i])), ("units", units)), i);
            if (sources[i] == _from)
                picker.SelectId(i);
        }

        picker.OnItemSelected += args =>
        {
            picker.SelectId(args.Id);
            _from = sources[args.Id];
        };

        var cost = _proto.TryIndex<FactionOperationPrototype>("Offensive", out var op) ? op.Supply : 0;
        var attack = new Button
        {
            Text = Loc.GetString("warfront-ui-attack-short", ("supply", cost)),
            MinHeight = 28,
            HorizontalExpand = true,
            ToolTip = Loc.GetString("warfront-ui-attack-note"),
        };
        attack.SetDisabled(cost > _state.Supply, Loc.GetString("faction-ops-error-supply"));
        attack.OnPressed += _ =>
        {
            if (_from == null)
                return;

            OnOffensive?.Invoke(_from, target, _picker.Slots, _picker.Level, _picker.Reward, _picker.Invited);
            _picker.Clear();
        };

        _orders.AddChild(Line(Loc.GetString("warfront-ui-from"), true));
        // own lines, sector names in the picker get long
        _orders.AddChild(picker);
        _orders.AddChild(attack);
    }

    private void RebuildRaise()
    {
        if (_state == null || !_state.CanCommand || _state.Corporate)
            return;

        var units = _proto.EnumeratePrototypes<WarUnitPrototype>().Where(u => u.Price > 0).OrderBy(u => u.Price).ToList();
        if (units.Count == 0)
            return;

        if (_raise == null || units.All(u => u.ID != _raise))
            _raise = units[0].ID;

        var barracks = _state.Sectors.Any(s => s.Owner == _state.Faction &&
                                               _proto.TryIndex<WarSectorPrototype>(s.Id, out var held) &&
                                               held.Kind == WarSectorKind.Barracks);

        var picker = new OptionButton { HorizontalExpand = true };
        for (var i = 0; i < units.Count; i++)
        {
            picker.AddItem(Loc.GetString("warfront-ui-raise-option", ("unit", Loc.GetString(units[i].Name)),
                ("supply", WarMath.RaisePrice(units[i], barracks))), i);
            if (units[i].ID == _raise)
                picker.SelectId(i);
        }

        var raise = new Button { Text = Loc.GetString("warfront-ui-raise"), HorizontalExpand = true };
        picker.OnItemSelected += args =>
        {
            picker.SelectId(args.Id);
            _raise = units[args.Id].ID;
        };

        raise.OnPressed += _ =>
        {
            if (_raise != null)
                OnRaise?.Invoke(_raise);
        };

        _overviewBody.AddChild(Divider());
        _overviewBody.AddChild(Line(Loc.GetString("warfront-ui-raise-title"), true, tooltip: Loc.GetString("warfront-ui-raise-heading")));
        // own lines, unit names and the button text get long in some languages
        _overviewBody.AddChild(picker);
        _overviewBody.AddChild(raise);

        RebuildYards();
    }

    // lay down a warship at the capital or a shipyard we hold, and what is on the slips
    private void RebuildYards()
    {
        if (_state == null || _state.Fleet.Count == 0)
            return;

        var yards = _state.Sectors
            .Where(s => s.Owner == _state.Faction && _proto.TryIndex<WarSectorPrototype>(s.Id, out var proto) && WarMath.CanBuildAt(proto))
            .Select(s => s.Id)
            .ToList();

        var hulls = _state.Fleet
            .Select(id => _proto.TryIndex<VesselPrototype>(id, out var hull) ? hull : null)
            .OfType<VesselPrototype>()
            .OrderBy(hull => hull.Price)
            .ToList();

        _overviewBody.AddChild(Divider());
        _overviewBody.AddChild(Line(Loc.GetString("warfront-ui-yards-title"), true, tooltip: Loc.GetString("warfront-ui-yards-note")));

        foreach (var slip in _state.Building)
        {
            var name = _proto.TryIndex<VesselPrototype>(slip.Vessel, out var hull) ? hull.Name : slip.Vessel;
            _overviewBody.AddChild(Line(Loc.GetString("warfront-ui-slip", ("ship", name), ("sector", SectorName(slip.Sector)),
                ("turns", slip.TurnsLeft)), color: ConsolePalette.Override));
        }

        if (yards.Count == 0 || hulls.Count == 0)
        {
            _overviewBody.AddChild(Line(Loc.GetString("warfront-ui-no-yard"), true));
            return;
        }

        if (_yard == null || !yards.Contains(_yard))
            _yard = yards[0];

        if (_hull == null || hulls.All(h => h.ID != _hull))
            _hull = hulls[0].ID;

        var hullPick = new OptionButton { HorizontalExpand = true };
        for (var i = 0; i < hulls.Count; i++)
        {
            hullPick.AddItem(Loc.GetString(WarMath.IsFlagship(hulls[i]) ? "warfront-ui-hull-option-flagship" : "warfront-ui-hull-option", ("ship", hulls[i].Name),
                ("supply", WarMath.ShipSupply(hulls[i])), ("ore", WarMath.ShipOre(hulls[i])),
                ("turns", WarMath.BuildTurns(hulls[i]))), i);
            if (hulls[i].ID == _hull)
                hullPick.SelectId(i);
        }

        hullPick.OnItemSelected += args =>
        {
            hullPick.SelectId(args.Id);
            _hull = hulls[args.Id].ID;
        };

        var yardPick = new OptionButton { HorizontalExpand = true };
        for (var i = 0; i < yards.Count; i++)
        {
            yardPick.AddItem(Loc.GetString("warfront-ui-yard-option", ("sector", SectorName(yards[i]))), i);
            if (yards[i] == _yard)
                yardPick.SelectId(i);
        }

        yardPick.OnItemSelected += args =>
        {
            yardPick.SelectId(args.Id);
            _yard = yards[args.Id];
        };

        var build = new Button { Text = Loc.GetString("warfront-ui-build"), HorizontalExpand = true };
        build.SetDisabled(_state.Building.Count >= WarMath.MaxBuilds, Loc.GetString("warfront-error-slips-full"));
        build.OnPressed += _ =>
        {
            if (_yard != null && _hull != null)
                OnBuildShip?.Invoke(_yard, _hull);
        };

        _overviewBody.AddChild(hullPick);
        _overviewBody.AddChild(yardPick);
        _overviewBody.AddChild(build);
    }

    private void RebuildBattles()
    {
        _battles.RemoveAllChildren();
        _battleDetail.SetHint(string.Empty);
        if (_state == null)
            return;

        _battlesCard.Title.Text = Loc.GetString("warfront-ui-battles-count", ("count", _state.Battles.Count));
        _battlesToggle.Text = Loc.GetString(_battlesOpen ? "warfront-ui-battles-hide" : "warfront-ui-battles-show");
        _battlesToggle.Pressed = _battlesOpen;
        _battlesCard.Body.Visible = _battlesOpen;

        if (!_battlesOpen)
            return;

        if (_state.Battles.Count == 0)
        {
            _battles.AddChild(Line(Loc.GetString("warfront-ui-no-battles"), true));
            return;
        }

        var shown = _state.Battles.Take(ShownBattles).ToList();
        if (_battle == null || shown.All(b => b.Id != _battle))
            _battle = shown[0].Id;

        foreach (var battle in shown)
        {
            var id = battle.Id;
            var button = new Button
            {
                Text = Loc.GetString("warfront-ui-battle-row",
                    ("turn", battle.Turn),
                    ("attacker", OwnerName(battle.Attacker)),
                    ("sector", SectorName(battle.Sector)),
                    ("outcome", Loc.GetString(OutcomeLoc(battle.Outcome)))),
                ToggleMode = true,
                Pressed = id == _battle,
                HorizontalExpand = true,
                ClipText = true,
            };

            button.OnPressed += _ =>
            {
                _battle = id;
                RebuildBattles();
            };

            _battles.AddChild(button);
        }

        _battleDetail.SetHint(Describe(_state.Battles.First(b => b.Id == _battle)), ConsolePalette.Normal);
    }

    private static string OutcomeLoc(WarOutcome outcome)
    {
        return outcome switch
        {
            WarOutcome.DecisiveVictory => "warfront-outcome-decisivevictory",
            WarOutcome.CloseVictory => "warfront-outcome-closevictory",
            WarOutcome.CloseDefeat => "warfront-outcome-closedefeat",
            _ => "warfront-outcome-decisivedefeat",
        };
    }

    // short: who, where, how it went and what is left. the unit by unit losses only as one line a side
    private string Describe(WarBattleInfo battle)
    {
        var text = new StringBuilder();
        text.AppendLine(Loc.GetString("warfront-ui-battle-summary",
            ("attacker", OwnerName(battle.Attacker)),
            ("defender", OwnerName(battle.Defender)),
            ("sector", SectorName(battle.Sector)),
            ("from", SectorName(battle.From)),
            ("minutes", battle.MinutesAgo)));

        if (battle.SpaceBattle)
        {
            text.AppendLine(Loc.GetString(battle.Hidden
                    ? battle.SpaceWon ? "warfront-ui-space-won-hidden" : "warfront-ui-space-lost-hidden"
                    : battle.SpaceWon ? "warfront-ui-space-won" : "warfront-ui-space-lost",
                ("attackers", battle.AttackerShips.Count), ("defenders", battle.DefenderShips.Count)));
        }

        if (battle.Hidden)
        {
            text.AppendLine(Loc.GetString("warfront-ui-battle-result-hidden", ("outcome", Loc.GetString(OutcomeLoc(battle.Outcome)))));
            if (battle.Captured)
                text.AppendLine(Loc.GetString("warfront-ui-battle-captured"));
            return text.ToString();
        }

        // driven off in orbit, there was no landing to report on
        if (battle.SpaceBattle && !battle.SpaceWon)
            return text.ToString();

        text.AppendLine(Loc.GetString("warfront-ui-battle-result",
            ("outcome", Loc.GetString(OutcomeLoc(battle.Outcome))),
            ("attack", battle.AttackerPower),
            ("defence", battle.DefenderPower)));

        text.AppendLine(Loc.GetString(battle.Captured ? "warfront-ui-battle-captured" : "warfront-ui-battle-hold",
            ("hold", battle.HoldLeft)));

        text.AppendLine(Loc.GetString("warfront-ui-battle-losses",
            ("attackers", Losses(battle.AttackerForces)),
            ("defenders", Losses(battle.DefenderForces))));
        return text.ToString();
    }

    private string Losses(List<WarForceInfo> forces)
    {
        var before = 0;
        var after = 0;
        foreach (var force in forces)
        {
            if (!_proto.TryIndex<WarUnitPrototype>(force.Type, out var type))
                continue;

            before += WarMath.Soldiers(type, force.Before);
            after += WarMath.Soldiers(type, force.After);
        }

        return Loc.GetString("warfront-ui-battle-side", ("before", before), ("after", after), ("units", forces.Count));
    }
}
