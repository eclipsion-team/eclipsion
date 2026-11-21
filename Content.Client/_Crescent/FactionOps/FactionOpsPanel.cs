using System.Linq;
using System.Numerics;
using Content.Client._Crescent.UI;
using Content.Shared._Crescent.Economy;
using Content.Shared._Crescent.FactionOps;
using Content.Shared._Crescent.Factions;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Prototypes;

namespace Content.Client._Crescent.FactionOps;

public sealed class FactionOpsPanel : BoxContainer
{
    [Dependency] private readonly IPrototypeManager _proto = default!;

    public event Action<string, string?, PaymentSource, int, int, int, List<string>, List<string>>? OnStart;
    public event Action<int>? OnLaunch;
    public event Action<int, string>? OnInvite;

    private FactionOpsState? _state;
    private string? _op;
    private string? _target;
    private PaymentSource _source = PaymentSource.Faction;
    private readonly PersonnelPicker _picker = new();

    // guns picked for an arms shipment
    private readonly List<string> _arms = new();

    private readonly WrapLabel _header;
    private readonly BoxContainer _offers;
    private readonly BoxContainer _detail;
    private readonly BoxContainer _active;
    private readonly BoxContainer _reports;
    private readonly BoxContainer _log;

    private const int ColumnGap = 8;
    private readonly BoxContainer _left;
    private readonly BoxContainer _middle;
    private readonly BoxContainer _right;

    public FactionOpsPanel()
    {
        IoCManager.InjectDependencies(this);

        Orientation = LayoutOrientation.Horizontal;
        SeparationOverride = ColumnGap;
        HorizontalExpand = true;
        VerticalExpand = true;

        _header = new WrapLabel { StyleClasses = { "LabelHeading" } };
        _offers = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 2, HorizontalExpand = true };
        _detail = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 4, HorizontalExpand = true };
        _active = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 4, HorizontalExpand = true };
        _reports = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 6, HorizontalExpand = true };
        _log = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 2, HorizontalExpand = true };

        var left = _left = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 4, MinWidth = 250, SetWidth = 250 };
        left.AddChild(_header);
        left.AddChild(Scroll(_offers));

        // the detail box has to sit in a scroll too, otherwise the description gets measured at the full window
        // width and runs as one line over the reports column
        var detailScroll = Scroll(Framed(_detail));
        detailScroll.SizeFlagsStretchRatio = 1.5f;

        var middle = _middle = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 6, HorizontalExpand = true };
        middle.AddChild(detailScroll);
        middle.AddChild(new Label { Text = Loc.GetString("faction-ops-ui-underway"), StyleClasses = { "LabelHeading" } });
        middle.AddChild(Scroll(_active));

        var right = _right = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 4, MinWidth = 340, SetWidth = 340 };
        right.AddChild(new Label { Text = Loc.GetString("faction-ops-ui-reports"), StyleClasses = { "LabelHeading" } });
        right.AddChild(Scroll(_reports));
        right.AddChild(new Label { Text = Loc.GetString("faction-ops-ui-log"), StyleClasses = { "LabelHeading" } });
        right.AddChild(Scroll(_log));

        AddChild(left);
        AddChild(middle);
        AddChild(right);
    }

    // the box measures the middle column before it gets to the right one, so the middle got measured as if
    // the right column wasnt there. text wrapped for that width then got drawn narrower and ran into the
    // next line, like the arms description over the order heading
    protected override Vector2 MeasureOverride(Vector2 availableSize)
    {
        _left.Measure(availableSize);
        _right.Measure(availableSize);

        var width = Math.Max(0, availableSize.X - _left.DesiredSize.X - _right.DesiredSize.X - ColumnGap * 2);
        _middle.Measure(new Vector2(width, availableSize.Y));

        return new Vector2(
            _left.DesiredSize.X + _middle.DesiredSize.X + _right.DesiredSize.X + ColumnGap * 2,
            Math.Max(_left.DesiredSize.Y, Math.Max(_middle.DesiredSize.Y, _right.DesiredSize.Y)));
    }

    private static ScrollContainer Scroll(Control child)
    {
        var scroll = new ScrollContainer { HScrollEnabled = false, VerticalExpand = true, HorizontalExpand = true, ReserveScrollbarSpace = true };
        scroll.AddChild(child);
        return scroll;
    }

    private static PanelContainer Framed(Control child)
    {
        var panel = new PanelContainer
        {
            PanelOverride = new StyleBoxFlat
            {
                BackgroundColor = Color.FromHex("#15171c"),
                BorderColor = Color.FromHex("#4d4d55"),
                BorderThickness = new Thickness(1),
                ContentMarginLeftOverride = 8,
                ContentMarginRightOverride = 8,
                ContentMarginTopOverride = 6,
                ContentMarginBottomOverride = 6,
            },
            HorizontalExpand = true,
        };

        panel.AddChild(child);
        return panel;
    }

    public void UpdateState(FactionOpsState state)
    {
        _state = state;
        _picker.SetMembers(state.Members);

        var doctrine = Loc.GetString(state.Doctrine == FactionDoctrine.Military
            ? "faction-ops-ui-military"
            : "faction-ops-ui-corporate");
        _header.Text = state.Doctrine == FactionDoctrine.Military
            ? Loc.GetString("faction-ops-ui-header-supply", ("supply", state.Supply), ("cap", state.SupplyCap), ("ore", state.Ore), ("oreCap", state.OreCap))
            : doctrine;

        if (_op == null || state.Offers.All(offer => offer.Id != _op))
            _op = state.Offers.Count > 0 ? state.Offers[0].Id : null;

        if (state.Payment is { HasTreasury: false, HasPersonal: true })
            _source = PaymentSource.Personal;

        RebuildOffers();
        RebuildDetail();
        RebuildActive();
        RebuildLog();
    }

    // open one operation, for an arms shipment with guns already picked
    public void Select(string op, IEnumerable<string>? arms = null)
    {
        _op = op;
        _arms.Clear();
        if (arms != null)
            _arms.AddRange(arms);

        RebuildOffers();
        RebuildDetail();
    }

    private void RebuildOffers()
    {
        _offers.RemoveAllChildren();
        if (_state == null)
            return;

        foreach (var offer in _state.Offers)
        {
            if (!_proto.TryIndex<FactionOperationPrototype>(offer.Id, out var proto))
                continue;

            var id = offer.Id;
            var button = new Button
            {
                Text = Loc.GetString(proto.Name),
                ToggleMode = true,
                Pressed = id == _op,
                HorizontalExpand = true,
            };

            button.OnPressed += _ =>
            {
                _op = id;
                _target = null;
                RebuildOffers();
                RebuildDetail();
            };

            _offers.AddChild(button);
        }
    }

    private void RebuildDetail()
    {
        _detail.RemoveAllChildren();
        if (_state == null || _op == null || !_proto.TryIndex<FactionOperationPrototype>(_op, out var proto))
            return;

        var offer = _state.Offers.FirstOrDefault(o => o.Id == _op);
        if (offer == null)
            return;

        _detail.AddChild(new Label { Text = Loc.GetString(proto.Name), StyleClasses = { "LabelHeading" } });

        if (proto.Description is { } description)
        {
            var text = new RichTextLabel { HorizontalExpand = true };
            text.SetHint(Loc.GetString(description), ConsolePalette.Normal);
            _detail.AddChild(text);
        }

        var arms = proto.Kind == FactionOpKind.Arms;
        var price = arms ? FactionOpsShared.ArmsPrice(_proto, _arms) : proto.Price;

        if (arms)
            AddArmsPicker();

        var costs = new List<string>();
        if (price > 0)
            costs.Add(Loc.GetString("faction-ops-ui-cost-credits", ("amount", price)));
        if (proto.Supply > 0)
            costs.Add(Loc.GetString("faction-ops-ui-cost-supply", ("amount", proto.Supply)));
        if (proto.Intel > 0)
            costs.Add(Loc.GetString("faction-ops-ui-cost-intel", ("amount", proto.Intel)));

        _detail.AddChild(new WrapLabel
        {
            Text = Loc.GetString("faction-ops-ui-cost", ("cost", costs.Count == 0 ? Loc.GetString("faction-ops-ui-free") : string.Join(", ", costs))),
        });

        var duration = offer.Duration > 0 ? offer.Duration : (int) proto.Duration;
        if (arms)
            duration += FactionOpsShared.ArmsDelay(_proto, _arms);

        _detail.AddChild(new WrapLabel
        {
            Text = Loc.GetString(arms ? "faction-ops-ui-time-arms" : "faction-ops-ui-time", ("time", CountdownLabel.Format(duration))),
        });

        if (proto.Chance < 1f)
        {
            _detail.AddChild(new WrapLabel
            {
                Text = Loc.GetString("faction-ops-ui-chance", ("chance", (int) MathF.Round(proto.Chance * 100f))),
            });
        }

        FactionOpTargetInfo? target = null;
        if (proto.Target != FactionOpTarget.None)
        {
            target = offer.Targets.FirstOrDefault(t => t.Id == _target)
                     ?? offer.Targets.FirstOrDefault(t => t.Blocked == null)
                     ?? offer.Targets.FirstOrDefault();
            _target = target?.Id;

            var picker = new OptionButton { HorizontalExpand = true };
            for (var i = 0; i < offer.Targets.Count; i++)
            {
                var option = offer.Targets[i];
                var name = option.Name;
                if (proto.Intel > 0 || proto.Kind == FactionOpKind.Intel)
                    name = Loc.GetString("faction-ops-ui-target-intel", ("name", name), ("intel", option.Intel));
                if (option.Blocked != null)
                    name = Loc.GetString("faction-ops-ui-target-blocked", ("name", name), ("reason", Loc.GetString(option.Blocked)));

                picker.AddItem(name, i);
                if (option.Id == _target)
                    picker.SelectId(i);
            }

            picker.Disabled = offer.Targets.Count == 0;
            picker.OnItemSelected += args =>
            {
                _target = offer.Targets[args.Id].Id;
                RebuildDetail();
            };

            _detail.AddChild(Row(new Label { Text = Loc.GetString("faction-ops-ui-target") }, picker));
        }

        if ((price > 0 || arms) && _state.Payment is { } payment)
        {
            var personal = new Button
            {
                Text = Loc.GetString("territory-payment-personal-button", ("balance", payment.PersonalBalance)),
                ToggleMode = true,
                Pressed = _source == PaymentSource.Personal,
                Disabled = !payment.HasPersonal,
                HorizontalExpand = true,
            };

            var treasury = new Button
            {
                Text = payment.HasTreasury
                    ? Loc.GetString("territory-payment-faction-button",
                        ("faction", FactionDisplay.Abbreviation(payment.Faction ?? string.Empty)),
                        ("allowance", payment.TreasuryAllowance))
                    : Loc.GetString("territory-payment-faction-none"),
                ToggleMode = true,
                Pressed = _source == PaymentSource.Faction,
                Disabled = !payment.HasTreasury,
                HorizontalExpand = true,
            };

            personal.OnPressed += _ =>
            {
                _source = PaymentSource.Personal;
                RebuildDetail();
            };

            treasury.OnPressed += _ =>
            {
                _source = PaymentSource.Faction;
                RebuildDetail();
            };

            // one under the other, side by side they do not fit the middle column
            _detail.AddChild(personal);
            _detail.AddChild(treasury);
        }

        // what comes back for it, with the numbers
        _detail.AddChild(new WrapLabel
        {
            Text = Loc.GetString($"faction-ops-deliver-{proto.Kind.ToString().ToLowerInvariant()}",
                ("amount", proto.Amount),
                ("price", price),
                ("low", (int) (price * proto.MinReturn)),
                ("high", (int) (price * proto.MaxReturn)),
                ("guns", _arms.Count),
                ("crates", FactionOpsShared.MaxOreCrates(proto, _state.Ore))),
            FontColorOverride = ConsolePalette.Override,
        });

        if (proto.Personnel)
            _detail.AddChild(_picker);

        var launch = new Button { Text = Loc.GetString("faction-ops-ui-launch"), MinHeight = 32, HorizontalExpand = true };
        string? reason = null;

        if (!_state.CanCommand)
            reason = Loc.GetString("faction-ops-ui-no-command");
        else if (offer.CooldownLeft > 0)
            reason = Loc.GetString("faction-ops-ui-cooling");
        else if (proto.Target != FactionOpTarget.None && target == null)
            reason = Loc.GetString("faction-ops-error-no-target");
        else if (target?.Blocked != null)
            reason = Loc.GetString(target.Blocked);
        else if (proto.Intel > 0 && (target == null || target.Intel < proto.Intel))
            reason = Loc.GetString("faction-ops-error-intel");
        else if (proto.Supply > _state.Supply)
            reason = Loc.GetString("faction-ops-error-supply");
        else if (arms && _arms.Count == 0)
            reason = Loc.GetString("faction-ops-error-arms-none");
        else if (price > 0 && (_state.Payment == null || !_state.Payment.CanAfford(_source, price)))
            reason = Loc.GetString("faction-ops-ui-no-funds");

        launch.SetDisabled(reason != null, reason);
        launch.OnPressed += _ => OnStart?.Invoke(proto.ID, _target, _source, proto.Personnel ? _picker.Slots : 0, _picker.Level, _picker.Reward,
            proto.Personnel ? _picker.Invited : new List<string>(), arms ? _arms.ToList() : new List<string>());
        launch.OnPressed += _ =>
        {
            _picker.Clear();
            _arms.Clear();
        };
        _detail.AddChild(launch);

        if (offer.CooldownLeft > 0)
        {
            var cooldown = new CountdownLabel { StyleClasses = { "LabelSecondaryColor" } };
            cooldown.Set(offer.CooldownLeft, "faction-ops-ui-cooldown");
            _detail.AddChild(cooldown);
        }
        else if (reason != null)
        {
            _detail.AddChild(new WrapLabel { Text = reason, FontColorOverride = ConsolePalette.Warn });
        }
    }

    // up to three guns off the faction's list, each with its spare magazines
    private void AddArmsPicker()
    {
        if (_state?.Faction is not { } faction || !_proto.TryIndex<FactionDoctrinePrototype>(faction, out var doctrine))
            return;

        _detail.AddChild(new Label
        {
            Text = Loc.GetString("faction-ops-ui-arms-order", ("count", _arms.Count), ("max", FactionOpsShared.MaxArms)),
            StyleClasses = { "LabelHeading" },
        });

        foreach (var id in doctrine.Arms)
        {
            if (!_proto.TryIndex(id, out var gun) || !_proto.TryIndex(gun.Weapon, out var weapon))
                continue;

            var picked = _arms.Count(a => a == gun.ID);
            var info = new BoxContainer { Orientation = LayoutOrientation.Vertical, HorizontalExpand = true };
            info.AddChild(new WrapLabel { Text = weapon.Name });
            info.AddChild(new WrapLabel
            {
                Text = Loc.GetString("faction-ops-ui-arms-line", ("caliber", gun.Caliber), ("ammo", gun.AmmoCount), ("price", gun.Price)),
                StyleClasses = { "LabelSecondaryColor" },
            });

            var less = new Button { Text = "-", MinWidth = 28, Disabled = picked == 0 };
            var more = new Button { Text = "+", MinWidth = 28, Disabled = _arms.Count >= FactionOpsShared.MaxArms };
            var count = new Label { Text = picked.ToString(), MinWidth = 20, Align = Label.AlignMode.Center };

            var gunId = gun.ID;
            less.OnPressed += _ =>
            {
                _arms.Remove(gunId);
                RebuildDetail();
            };

            more.OnPressed += _ =>
            {
                if (_arms.Count >= FactionOpsShared.MaxArms)
                    return;

                _arms.Add(gunId);
                RebuildDetail();
            };

            // the middle column gets narrow, so the counter goes under the text instead of beside it
            info.AddChild(new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 4, Children = { less, count, more } });
            _detail.AddChild(info);
        }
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

    private void RebuildActive()
    {
        _active.RemoveAllChildren();
        if (_state == null)
            return;

        // inside the scroll, out there it gets measured at the full window width
        _active.AddChild(new WrapLabel { Text = Loc.GetString("faction-ops-ui-flow"), StyleClasses = { "LabelSecondaryColor" } });

        if (_state.Active.Count == 0)
        {
            _active.AddChild(new WrapLabel { Text = Loc.GetString("faction-ops-ui-none-underway"), StyleClasses = { "LabelSecondaryColor" } });
            return;
        }

        foreach (var op in _state.Active)
        {
            var name = _proto.TryIndex<FactionOperationPrototype>(op.Proto, out var proto) ? Loc.GetString(proto.Name) : op.Proto;
            if (op.Target != null)
                name = Loc.GetString("faction-ops-request-title", ("operation", name), ("target", op.Target));

            var box = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 2, HorizontalExpand = true };

            var timer = new CountdownLabel();
            timer.Set(op.SecondsLeft, op.Mustering ? "faction-ops-ui-mustering" : "faction-ops-ui-arrives");

            box.AddChild(new WrapLabel { Text = name });
            var top = Row(timer);
            if (op.Mustering && _state.CanCommand)
            {
                var id = op.Id;
                var go = new Button { Text = Loc.GetString("faction-ops-ui-launch-now") };
                go.OnPressed += _ => OnLaunch?.Invoke(id);
                top.AddChild(go);
            }

            box.AddChild(top);

            var notes = new List<string> { Loc.GetString("faction-ops-ui-ordered-by", ("leader", op.Leader)) };
            if (op.Chance < 100)
                notes.Add(Loc.GetString("faction-ops-ui-chance-now", ("chance", op.Chance)));
            if (op.Slots > 0)
            {
                notes.Add(Loc.GetString("faction-ops-ui-lent", ("count", op.Lent.Count), ("slots", op.Slots),
                    ("names", op.Lent.Count == 0 ? Loc.GetString("faction-ops-ui-nobody") : string.Join(", ", op.Lent))));
            }

            if (op.Invited.Count > 0)
                notes.Add(Loc.GetString("faction-ops-ui-invited", ("names", string.Join(", ", op.Invited))));

            var noteText = new RichTextLabel { HorizontalExpand = true };
            noteText.SetHint(string.Join(" | ", notes));
            box.AddChild(noteText);

            if (op.Mustering && op.Mine && op.InvitedUsers.Count < op.Slots)
                AddInviteRow(box, op);

            _active.AddChild(Framed(box));
        }
    }

    private void RebuildLog()
    {
        _reports.RemoveAllChildren();
        _log.RemoveAllChildren();
        if (_state == null)
            return;

        if (_state.Reports.Count == 0)
        {
            _reports.AddChild(new WrapLabel
            {
                Text = Loc.GetString(_state.Doctrine == FactionDoctrine.Military ? "faction-ops-ui-no-reports-military" : "faction-ops-ui-no-reports"),
                StyleClasses = { "LabelSecondaryColor" },
            });
        }

        foreach (var report in _state.Reports)
        {
            var text = new RichTextLabel { HorizontalExpand = true };
            text.SetHint(report, ConsolePalette.Normal);
            _reports.AddChild(text);
        }

        foreach (var line in _state.Log)
        {
            var text = new RichTextLabel { HorizontalExpand = true };
            text.SetHint(line);
            _log.AddChild(text);
        }
    }

    // ask one more member by name while it still waits for people
    private void AddInviteRow(BoxContainer box, FactionOpActive op)
    {
        if (_state == null)
            return;

        var free = _state.Members.Where(m => !op.InvitedUsers.Contains(m.User)).ToList();
        if (free.Count == 0)
            return;

        var picker = new OptionButton { HorizontalExpand = true };
        for (var i = 0; i < free.Count; i++)
        {
            picker.AddItem(free[i].Free > 0
                ? Loc.GetString("faction-ops-ui-member", ("name", free[i].Name), ("level", free[i].BestLevel), ("free", free[i].Free))
                : Loc.GetString("faction-ops-ui-member-busy", ("name", free[i].Name)), i);
        }

        var picked = 0;
        picker.OnItemSelected += args =>
        {
            picker.SelectId(args.Id);
            picked = args.Id;
        };

        var id = op.Id;
        var invite = new Button { Text = Loc.GetString("faction-ops-ui-invite") };
        invite.OnPressed += _ => OnInvite?.Invoke(id, free[picked].User);
        box.AddChild(Row(picker, invite));
    }
}
