using System.Linq;
using Content.Shared._Crescent.FactionOps;
using Robust.Client.UserInterface.Controls;

namespace Content.Client._Crescent.FactionOps;

// "ask members for people" with a list of who is on shift to ask by name. folded away until somebody wants it
public sealed class PersonnelPicker : BoxContainer
{
    public int Slots;
    public int Level = 1;
    public int Reward;
    public readonly HashSet<string> Invite = new();

    private readonly Button _toggle;
    private readonly BoxContainer _body;
    private readonly BoxContainer _members;
    private readonly OptionButton _slotPick;
    private List<FactionMemberInfo> _list = new();

    public PersonnelPicker()
    {
        Orientation = LayoutOrientation.Vertical;
        SeparationOverride = 3;
        HorizontalExpand = true;

        _toggle = new Button { ToggleMode = true, HorizontalExpand = true, ClipText = true };
        _body = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 3, HorizontalExpand = true, Visible = false };
        _members = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 1, HorizontalExpand = true };

        _toggle.OnToggled += args =>
        {
            _body.Visible = args.Pressed;
            UpdateToggle();
        };

        _slotPick = new OptionButton { HorizontalExpand = true };
        for (var i = 0; i <= FactionOpsShared.MaxSlots; i++)
        {
            _slotPick.AddItem(i == 0 ? Loc.GetString("faction-ops-ui-nobody") : Loc.GetString("faction-ops-ui-people", ("count", i)), i);
        }

        _slotPick.SelectId(0);
        _slotPick.OnItemSelected += args =>
        {
            _slotPick.SelectId(args.Id);
            Slots = args.Id;
            UpdateToggle();
        };

        var levelPick = new OptionButton { HorizontalExpand = true };
        for (var i = 0; i < FactionOpsShared.LevelSteps.Length; i++)
        {
            levelPick.AddItem(Loc.GetString("faction-ops-ui-min-level", ("level", FactionOpsShared.LevelSteps[i])), i);
        }

        levelPick.SelectId(0);
        levelPick.OnItemSelected += args =>
        {
            levelPick.SelectId(args.Id);
            Level = FactionOpsShared.LevelSteps[args.Id];
        };

        var rewardPick = new OptionButton { HorizontalExpand = true };
        for (var i = 0; i < FactionOpsShared.RewardSteps.Length; i++)
        {
            rewardPick.AddItem(Loc.GetString("faction-ops-ui-reward", ("reward", FactionOpsShared.RewardSteps[i])), i);
        }

        rewardPick.SelectId(0);
        rewardPick.OnItemSelected += args =>
        {
            rewardPick.SelectId(args.Id);
            Reward = FactionOpsShared.RewardSteps[args.Id];
        };

        var row = new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 4, HorizontalExpand = true };
        row.AddChild(_slotPick);
        row.AddChild(levelPick);

        _body.AddChild(new WrapLabel { Text = Loc.GetString("faction-ops-ui-personnel-hint"), StyleClasses = { "LabelSecondaryColor" } });
        _body.AddChild(row);
        _body.AddChild(rewardPick);
        _body.AddChild(new Label { Text = Loc.GetString("faction-ops-ui-invite-heading"), StyleClasses = { "LabelSecondaryColor" } });
        _body.AddChild(_members);

        AddChild(_toggle);
        AddChild(_body);
        UpdateToggle();
    }

    public List<string> Invited => Invite.ToList();

    // after an order went out, so the next one doesnt ask the same people again
    public void Clear()
    {
        Slots = 0;
        Invite.Clear();
        _slotPick.SelectId(0);
        RebuildMembers();
        UpdateToggle();
    }

    public bool Unfolded
    {
        get => _toggle.Pressed;
        set
        {
            _toggle.Pressed = value;
            _body.Visible = value;
            UpdateToggle();
        }
    }

    public void SetMembers(List<FactionMemberInfo> members)
    {
        _list = members;
        Invite.RemoveWhere(user => members.All(m => m.User != user));
        RebuildMembers();
        UpdateToggle();
    }

    private void RebuildMembers()
    {
        _members.RemoveAllChildren();
        if (_list.Count == 0)
        {
            _members.AddChild(new WrapLabel { Text = Loc.GetString("faction-ops-ui-invite-none"), StyleClasses = { "LabelSecondaryColor" } });
            return;
        }

        var full = Invite.Count >= FactionOpsShared.MaxSlots;
        foreach (var member in _list)
        {
            var user = member.User;
            var box = new CheckBox
            {
                Text = member.Free > 0
                    ? Loc.GetString("faction-ops-ui-member", ("name", member.Name), ("level", member.BestLevel), ("free", member.Free))
                    : Loc.GetString("faction-ops-ui-member-busy", ("name", member.Name)),
                Pressed = Invite.Contains(user),
                Disabled = full && !Invite.Contains(user),
                HorizontalExpand = true,
            };
            box.Label.ClipText = true;

            box.OnToggled += args =>
            {
                if (args.Pressed)
                    Invite.Add(user);
                else
                    Invite.Remove(user);

                // asking somebody by name means wanting at least that many
                if (Invite.Count > Slots)
                {
                    Slots = Math.Min(FactionOpsShared.MaxSlots, Invite.Count);
                    _slotPick.SelectId(Slots);
                }

                RebuildMembers();
                UpdateToggle();
            };

            _members.AddChild(box);
        }
    }

    private void UpdateToggle()
    {
        var arrow = _toggle.Pressed ? "-" : "+";
        _toggle.Text = Slots == 0 && Invite.Count == 0
            ? Loc.GetString("faction-ops-ui-personnel-closed", ("arrow", arrow))
            : Loc.GetString("faction-ops-ui-personnel-set", ("arrow", arrow), ("count", Slots), ("invited", Invite.Count));
    }
}
