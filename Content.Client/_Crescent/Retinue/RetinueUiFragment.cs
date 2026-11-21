using System.Linq;
using System.Text;
using Content.Client._Crescent.FactionOps;
using Content.Shared._Crescent.FactionOps;
using Content.Client._Crescent.UI;
using Content.Shared._Crescent.Factions;
using Content.Shared._Crescent.Retinue;
using Content.Shared._Crescent.Warfront;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Prototypes;

namespace Content.Client._Crescent.Retinue;

public sealed class RetinueUiFragment : BoxContainer
{
    [Dependency] private readonly IPrototypeManager _proto = default!;
    [Dependency] private readonly ILocalizationManager _loc = default!;

    public event Action<RetinueAction, int, string?, int, string?>? OnAction;

    // agent, operation, target user
    public event Action<int, string, string>? OnPersonal;

    private RetinueUiState? _state;
    private string _signature = string.Empty;
    private string? _rolePick;
    private readonly Dictionary<int, string> _missionPick = new();
    private readonly Dictionary<int, int> _lendPick = new();
    private readonly Dictionary<int, string> _sitePick = new();

    private bool _personal;
    private string? _personalOp;
    private string? _personalTarget;
    private int? _personalAgent;

    private readonly Button _rosterTab;
    private readonly Button _personalTab;
    private readonly Label _title;
    private readonly LineEdit _name;
    private readonly Label _coffers;
    private readonly Button _collect;
    private readonly Label _notice;
    private readonly BoxContainer _top;
    private readonly BoxContainer _body;

    public RetinueUiFragment()
    {
        IoCManager.InjectDependencies(this);

        Orientation = LayoutOrientation.Vertical;
        SeparationOverride = 4;
        HorizontalExpand = true;
        VerticalExpand = true;
        Margin = new Thickness(6);

        _title = new Label { StyleClasses = { "LabelHeading" }, ClipText = true, HorizontalExpand = true };
        _name = new LineEdit { HorizontalExpand = true, PlaceHolder = Loc.GetString("retinue-ui-name-placeholder") };
        var rename = new Button { Text = Loc.GetString("retinue-ui-rename") };
        rename.OnPressed += _ => OnAction?.Invoke(RetinueAction.Rename, 0, _name.Text, 0, null);

        _coffers = new Label { HorizontalExpand = true };
        _collect = new Button { Text = Loc.GetString("retinue-ui-collect") };
        _collect.OnPressed += _ => OnAction?.Invoke(RetinueAction.Collect, 0, null, 0, null);

        _notice = new Label { FontColorOverride = ConsolePalette.Warn, Visible = false };
        _body = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 6, HorizontalExpand = true };

        _rosterTab = new Button { Text = Loc.GetString("retinue-ui-tab-roster"), ToggleMode = true, Pressed = true, HorizontalExpand = true, StyleClasses = { "OpenRight" } };
        _personalTab = new Button { Text = Loc.GetString("retinue-ui-tab-personal"), ToggleMode = true, HorizontalExpand = true, StyleClasses = { "OpenLeft" } };
        _rosterTab.OnPressed += _ => SwitchTab(false);
        _personalTab.OnPressed += _ => SwitchTab(true);

        _top = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 4, HorizontalExpand = true };
        _top.AddChild(Row(_rosterTab, _personalTab));
        _top.AddChild(Row(_name, rename));
        _top.AddChild(Row(_coffers, _collect));

        var scroll = new ScrollContainer { HScrollEnabled = false, VerticalExpand = true, HorizontalExpand = true, ReserveScrollbarSpace = true };
        scroll.AddChild(_body);

        AddChild(_title);
        AddChild(_top);
        AddChild(_notice);
        AddChild(scroll);
    }

    public void UpdateState(RetinueUiState state)
    {
        _state = state;
        _top.Visible = state.Available;
        _notice.Visible = state.Notice != null;
        _notice.Text = state.Notice ?? string.Empty;

        if (!state.Available)
        {
            _title.Text = Loc.GetString("retinue-ui-unavailable");
            _body.RemoveAllChildren();

            _signature = string.Empty;
            return;
        }

        var kind = KindText("retinue-ui-kind", state);
        _title.Text = string.IsNullOrEmpty(state.Name) ? kind : Loc.GetString("retinue-ui-title", ("kind", kind), ("name", state.Name));
        _coffers.Text = Loc.GetString("retinue-ui-coffers", ("amount", state.Coffers));
        _collect.Disabled = state.Coffers <= 0;

        // the server resends every few seconds, only rebuild when something really changed
        var signature = Sign(state);
        if (signature == _signature)
            return;

        _signature = signature;
        if (_personal)
            RebuildPersonal(state);
        else
            Rebuild(state);
    }

    public void SwitchTab(bool personal)
    {
        _personal = personal;
        _rosterTab.Pressed = !personal;
        _personalTab.Pressed = personal;
        _signature = string.Empty;

        if (_state is { Available: true } state)
            UpdateState(state);
    }

    private string Sign(RetinueUiState state)
    {
        var text = new StringBuilder();
        text.Append($"{_personal}|{state.Faction}|{state.Kind}|{state.Name}|{state.Npcs.Count}|{state.Merit}|{state.MaxNpcs}|{state.Requests.Count}|{state.Log.Count};");

        foreach (var npc in state.Npcs)
        {
            text.Append($"{npc.Id},{npc.Level},{npc.Xp},{npc.Weapon},{npc.Armor},{npc.Kit},{npc.Status},{npc.Mission},{npc.Sector},{npc.Target};");
        }

        // only what the personal tab shows, the roster would otherwise rebuild whenever somebody walks onto a station
        if (_personal)
        {
            foreach (var target in state.Targets)
            {
                text.Append($"{target.User},{target.Name},{target.Guard},{target.Dossier > 0},{string.Join(",", target.Blocked.Keys)};");
            }

            foreach (var op in state.PersonalCooldowns.Keys)
            {
                text.Append($"{op};");
            }
        }

        foreach (var request in state.Requests)
        {
            text.Append($"{request.OpId},{request.SlotsLeft},{request.Invited};");
        }

        foreach (var duty in state.Duties)
        {
            text.Append($"{duty.Proto},{duty.Progress},{duty.Mine};");
        }

        foreach (var (sector, owner) in state.Sectors)
        {
            text.Append($"{sector}={owner};");
        }

        if (state.Log.Count > 0)
            text.Append(state.Log[0]);

        return text.ToString();
    }

    private void Rebuild(RetinueUiState state)
    {
        _body.RemoveAllChildren();

        var next = state.Rank + 1 < RetinueShared.MeritRanks.Length ? RetinueShared.MeritRanks[state.Rank + 1] : 0;
        _body.AddChild(new WrapLabel
        {
            Text = Loc.GetString("retinue-ui-standing", ("rank", state.Rank), ("max", RetinueShared.MeritRanks.Length - 1),
                ("merit", state.Merit), ("next", next),
                ("discount", (int) MathF.Round(state.Rank * RetinueShared.DiscountPerRank * 100f))),
            StyleClasses = { "LabelSecondaryColor" },
        });

        if (state.Duties.Count > 0)
        {
            _body.AddChild(new Label { Text = Loc.GetString("retinue-ui-duties"), StyleClasses = { "LabelHeading" } });
            _body.AddChild(new WrapLabel
            {
                Text = Loc.GetString("retinue-ui-duties-hint"),
                StyleClasses = { "LabelSecondaryColor" },
            });
        }

        foreach (var duty in state.Duties)
        {
            if (!_proto.TryIndex<FactionDutyPrototype>(duty.Proto, out var proto))
                continue;

            var box = new BoxContainer { Orientation = LayoutOrientation.Vertical, HorizontalExpand = true };
            box.AddChild(new Label
            {
                Text = Loc.GetString("retinue-ui-duty-title", ("duty", Loc.GetString(proto.Name)),
                    ("progress", duty.Progress), ("goal", duty.Goal)),
                ClipText = true,
            });
            box.AddChild(new ProgressBar
            {
                MinValue = 0,
                MaxValue = Math.Max(1, duty.Goal),
                Value = duty.Progress,
                MinHeight = 6,
                HorizontalExpand = true,
            });
            box.AddChild(new WrapLabel
            {
                Text = Loc.GetString("retinue-ui-duty-reward", ("reward", duty.Reward), ("supply", duty.Supply),
                    ("treasury", duty.Treasury), ("mine", duty.Mine)),
                StyleClasses = { "LabelSecondaryColor" },
            });

            var left = new CountdownLabel { StyleClasses = { "LabelSecondaryColor" } };
            left.Set(duty.SecondsLeft, "retinue-ui-duty-leaves");
            box.AddChild(left);
            _body.AddChild(Framed(box));
        }

        _body.AddChild(new Label
        {
            Text = KindText("retinue-ui-roster", state, ("count", state.Npcs.Count), ("max", state.MaxNpcs)),
            StyleClasses = { "LabelHeading" },
        });

        foreach (var npc in state.Npcs)
        {
            _body.AddChild(Card(state, npc));
        }

        if (state.Npcs.Count < state.MaxNpcs)
            _body.AddChild(RecruitRow(state));

        _body.AddChild(new Label { Text = Loc.GetString("retinue-ui-requests"), StyleClasses = { "LabelHeading" } });
        if (state.Requests.Count == 0)
            _body.AddChild(new Label { Text = Loc.GetString("retinue-ui-no-requests"), StyleClasses = { "LabelSecondaryColor" } });

        foreach (var request in state.Requests)
        {
            var box = new BoxContainer { Orientation = LayoutOrientation.Vertical, HorizontalExpand = true };
            if (request.Invited)
                box.AddChild(new WrapLabel { Text = Loc.GetString("retinue-ui-request-invited", ("leader", request.Leader)), FontColorOverride = Color.Gold });

            box.AddChild(new Label { Text = request.Operation, ClipText = true });
            var detail = new RichTextLabel { HorizontalExpand = true };
            detail.SetHint(Loc.GetString("retinue-ui-request-detail", ("leader", request.Leader), ("level", request.WantLevel),
                    ("reward", request.Reward), ("slots", request.SlotsLeft)));
            box.AddChild(detail);

            var timer = new CountdownLabel { StyleClasses = { "LabelSecondaryColor" } };
            timer.Set(request.SecondsLeft, "retinue-ui-request-leaves");
            box.AddChild(timer);
            _body.AddChild(Framed(box));
        }

        if (state.Log.Count == 0)
            return;

        _body.AddChild(new Label { Text = Loc.GetString("retinue-ui-log"), StyleClasses = { "LabelHeading" } });
        foreach (var line in state.Log)
        {
            var text = new RichTextLabel { HorizontalExpand = true };
            text.SetHint(line);
            _body.AddChild(text);
        }
    }

    private void RebuildPersonal(RetinueUiState state)
    {
        _body.RemoveAllChildren();
        _body.AddChild(new Label { Text = Loc.GetString("retinue-ui-personal"), StyleClasses = { "LabelHeading" } });
        _body.AddChild(new WrapLabel { Text = Loc.GetString("retinue-ui-personal-hint"), StyleClasses = { "LabelSecondaryColor" } });

        var ops = state.PersonalOps
            .Select(id => _proto.TryIndex<PersonalOperationPrototype>(id, out var op) ? op : null)
            .OfType<PersonalOperationPrototype>()
            .ToList();
        if (ops.Count == 0)
            return;

        if (_personalOp == null || ops.All(o => o.ID != _personalOp))
            _personalOp = ops[0].ID;

        var picked = ops.First(o => o.ID == _personalOp);
        var opPicker = new OptionButton { HorizontalExpand = true };
        for (var i = 0; i < ops.Count; i++)
        {
            opPicker.AddItem(Loc.GetString("retinue-ui-personal-option", ("operation", Loc.GetString(ops[i].Name)), ("level", ops[i].MinLevel)), i);
            if (ops[i].ID == _personalOp)
                opPicker.SelectId(i);
        }

        opPicker.OnItemSelected += args =>
        {
            _personalOp = ops[args.Id].ID;
            RebuildPersonal(state);
        };

        var box = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 3, HorizontalExpand = true };
        box.AddChild(opPicker);
        if (picked.Description is { } description)
            box.AddChild(new WrapLabel { Text = Loc.GetString(description), StyleClasses = { "LabelSecondaryColor" } });

        box.AddChild(new WrapLabel
        {
            Text = Loc.GetString("retinue-ui-personal-needs", ("level", picked.MinLevel), ("rank", picked.MinRank), ("price", picked.Price),
                ("time", CountdownLabel.Format((int) picked.Duration))),
        });

        // who
        var target = state.Targets.FirstOrDefault(t => t.User == _personalTarget) ?? state.Targets.FirstOrDefault();
        _personalTarget = target?.User;

        var targetPicker = new OptionButton { HorizontalExpand = true, Disabled = state.Targets.Count == 0 };
        for (var i = 0; i < state.Targets.Count; i++)
        {
            var option = state.Targets[i];
            var name = Loc.GetString("retinue-ui-personal-target", ("name", Short(option.Name, 20)),
                ("faction", option.Faction == null ? "-" : FactionDisplay.Abbreviation(option.Faction)), ("guard", option.Guard));
            if (option.Dossier > 0)
                name = Loc.GetString("retinue-ui-personal-target-filed", ("target", name));

            targetPicker.AddItem(name, i);
            if (option.User == _personalTarget)
                targetPicker.SelectId(i);
        }

        targetPicker.OnItemSelected += args =>
        {
            _personalTarget = state.Targets[args.Id].User;
            RebuildPersonal(state);
        };

        box.AddChild(new Label { Text = Loc.GetString("retinue-ui-personal-who"), StyleClasses = { "LabelSecondaryColor" } });
        box.AddChild(targetPicker);

        // sent by
        var agents = state.Npcs.Where(n => n.Status == RetinueStatus.Idle).ToList();
        var agent = agents.FirstOrDefault(n => n.Id == _personalAgent)
                    ?? agents.Where(n => n.Level >= picked.MinLevel).OrderByDescending(n => n.Level).FirstOrDefault()
                    ?? agents.FirstOrDefault();
        _personalAgent = agent?.Id;

        var agentPicker = new OptionButton { HorizontalExpand = true, Disabled = agents.Count == 0 };
        for (var i = 0; i < agents.Count; i++)
        {
            var role = _proto.TryIndex<RetinueRolePrototype>(agents[i].Role, out var roleProto) ? Loc.GetString(roleProto.Name) : agents[i].Role;
            agentPicker.AddItem(Loc.GetString("retinue-ui-npc", ("name", Short(agents[i].Name, 20)), ("role", role), ("level", agents[i].Level)), i);
            if (agents[i].Id == _personalAgent)
                agentPicker.SelectId(i);
        }

        agentPicker.OnItemSelected += args =>
        {
            _personalAgent = agents[args.Id].Id;
            RebuildPersonal(state);
        };

        box.AddChild(new Label { Text = Loc.GetString("retinue-ui-personal-by"), StyleClasses = { "LabelSecondaryColor" } });
        box.AddChild(agentPicker);

        string? reason = null;
        if (agent == null)
            reason = Loc.GetString("retinue-ui-personal-nobody");
        else if (target == null)
            reason = Loc.GetString("retinue-ui-personal-no-targets");
        else if (agent.Level < picked.MinLevel)
            reason = Loc.GetString("retinue-error-level");
        else if (state.Rank < picked.MinRank)
            reason = Loc.GetString("retinue-error-personal-rank");
        else if (target.Blocked.TryGetValue(picked.ID, out var blocked))
            reason = Loc.GetString(blocked);

        if (agent != null && target != null)
        {
            var covert = _proto.TryIndex<RetinueRolePrototype>(agent.Role, out var agentRole) ? agentRole.Covert : 1f;
            var chance = RetinueShared.PersonalChance(picked, agent.Level, covert, agent.Kit, target.Guard);
            box.AddChild(new WrapLabel
            {
                Text = Loc.GetString("retinue-ui-personal-chance", ("chance", (int) MathF.Round(chance * 100f)),
                    ("risk", (int) MathF.Round(picked.Risk * 100f)), ("exposure", (int) MathF.Round(picked.Exposure * 100f))),
                FontColorOverride = chance < 0.2f ? ConsolePalette.Warn : ConsolePalette.Override,
            });
        }

        var send = new Button { Text = Loc.GetString("retinue-ui-personal-send"), HorizontalExpand = true };
        if (state.PersonalCooldowns.TryGetValue(picked.ID, out var cooldown))
        {
            var wait = new CountdownLabel { StyleClasses = { "LabelSecondaryColor" } };
            wait.Set(cooldown, "retinue-ui-personal-cooldown");
            box.AddChild(wait);
            reason ??= Loc.GetString("retinue-error-personal-cooldown");
        }

        send.SetDisabled(reason != null, reason);
        send.OnPressed += _ =>
        {
            if (_personalAgent is { } id && _personalTarget is { } who)
                OnPersonal?.Invoke(id, picked.ID, who);
        };

        box.AddChild(send);
        if (reason != null)
            box.AddChild(new WrapLabel { Text = reason, FontColorOverride = ConsolePalette.Warn });

        _body.AddChild(Framed(box));

        var away = state.Npcs.Where(n => n.Status == RetinueStatus.Mission && n.Target != null).ToList();
        if (away.Count > 0)
        {
            _body.AddChild(new Label { Text = Loc.GetString("retinue-ui-personal-underway"), StyleClasses = { "LabelHeading" } });
            foreach (var npc in away)
            {
                var name = npc.Mission != null && _proto.TryIndex<PersonalOperationPrototype>(npc.Mission, out var running)
                    ? Loc.GetString(running.Name)
                    : string.Empty;
                var line = new BoxContainer { Orientation = LayoutOrientation.Vertical, HorizontalExpand = true };
                line.AddChild(new WrapLabel
                {
                    Text = Loc.GetString("retinue-ui-personal-away", ("name", npc.Name),
                        ("operation", Loc.GetString("retinue-ui-personal-against", ("operation", name), ("target", npc.Target!)))),
                });
                var back = new CountdownLabel { StyleClasses = { "LabelSecondaryColor" } };
                back.Set(npc.SecondsLeft, "retinue-ui-back-in");
                line.AddChild(back);
                _body.AddChild(Framed(line));
            }
        }

        var files = state.Targets.Where(t => t.Dossier > 0).ToList();
        if (files.Count > 0)
        {
            _body.AddChild(new Label { Text = Loc.GetString("retinue-ui-personal-files"), StyleClasses = { "LabelHeading" } });
            foreach (var file in files)
            {
                var left = new CountdownLabel { StyleClasses = { "LabelSecondaryColor" } };
                left.Set(file.Dossier, "retinue-ui-personal-file-left");
                _body.AddChild(Row(new Label { Text = Short(file.Name), HorizontalExpand = true, ClipText = true }, left));
            }
        }

        if (state.Log.Count == 0)
            return;

        _body.AddChild(new Label { Text = Loc.GetString("retinue-ui-log"), StyleClasses = { "LabelHeading" } });
        foreach (var entry in state.Log)
        {
            var text = new RichTextLabel { HorizontalExpand = true };
            text.SetHint(entry);
            _body.AddChild(text);
        }
    }

    private Control Card(RetinueUiState state, RetinueNpcInfo npc)
    {
        var role = _proto.TryIndex<RetinueRolePrototype>(npc.Role, out var roleProto) ? roleProto : null;
        var box = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 3, HorizontalExpand = true };

        box.AddChild(new Label
        {
            Text = Loc.GetString("retinue-ui-npc", ("name", npc.Name),
                ("role", role == null ? npc.Role : Loc.GetString(role.Name)), ("level", npc.Level)),
            ClipText = true,
        });

        box.AddChild(new Label
        {
            Text = Loc.GetString(npc.XpNext > 0 ? "retinue-ui-npc-stats" : "retinue-ui-npc-stats-max",
                ("xp", npc.Xp), ("next", npc.XpNext), ("weapon", npc.Weapon), ("armor", npc.Armor), ("kit", npc.Kit)),
            StyleClasses = { "LabelSecondaryColor" },
        });

        var id = npc.Id;
        switch (npc.Status)
        {
            case RetinueStatus.Mission:
                var mission = npc.Mission != null && _proto.TryIndex<RetinueMissionPrototype>(npc.Mission, out var running)
                    ? Loc.GetString(running.Name)
                    : string.Empty;
                if (npc.Mission != null && _proto.TryIndex<PersonalOperationPrototype>(npc.Mission, out var personal))
                    mission = Loc.GetString("retinue-ui-personal-against", ("operation", Loc.GetString(personal.Name)), ("target", Short(npc.Target ?? string.Empty, 20)));
                else if (npc.Sector != null && _proto.TryIndex<WarSectorPrototype>(npc.Sector, out var at))
                    mission = Loc.GetString("retinue-mission-at", ("mission", mission), ("sector", Loc.GetString(at.Name)));

                box.AddChild(new Label { Text = Loc.GetString("retinue-ui-on-mission", ("mission", mission)), FontColorOverride = ConsolePalette.Override });
                var back = new CountdownLabel();
                back.Set(npc.SecondsLeft, "retinue-ui-back-in");
                box.AddChild(back);
                break;

            case RetinueStatus.Recovering:
                var rest = new CountdownLabel { FontColorOverride = ConsolePalette.Warn };
                rest.Set(npc.SecondsLeft, "retinue-ui-recovering");
                box.AddChild(rest);
                box.AddChild(UpgradeRow(npc));
                box.AddChild(DismissButton(id));
                break;

            case RetinueStatus.Lent:
                box.AddChild(new Label { Text = Loc.GetString("retinue-ui-lent"), FontColorOverride = ConsolePalette.Override });
                break;

            case RetinueStatus.Deployed:
                box.AddChild(new Label { Text = Loc.GetString("retinue-ui-deployed"), FontColorOverride = ConsolePalette.Good });
                var recall = new Button { Text = Loc.GetString("retinue-ui-recall") };
                recall.OnPressed += _ => OnAction?.Invoke(RetinueAction.Recall, id, null, 0, null);
                box.AddChild(recall);
                break;

            default:
                box.AddChild(new Label { Text = Loc.GetString("retinue-ui-ready"), FontColorOverride = ConsolePalette.Good });
                box.AddChild(MissionRow(state, npc, role));

                var summon = new Button { Text = Loc.GetString("retinue-ui-summon"), HorizontalExpand = true };
                summon.SetDisabled(role?.Soldier == null, Loc.GetString("retinue-error-no-body"));
                summon.OnPressed += _ => OnAction?.Invoke(RetinueAction.Summon, id, null, 0, null);
                box.AddChild(Row(summon, DismissButton(id)));

                box.AddChild(UpgradeRow(npc));
                if (state.Requests.Count > 0)
                    box.AddChild(LendRow(state, npc));
                break;
        }

        return Framed(box);
    }

    private Control MissionRow(RetinueUiState state, RetinueNpcInfo npc, RetinueRolePrototype? role)
    {
        var missions = new List<RetinueMissionPrototype>();
        foreach (var missionId in state.Missions)
        {
            if (_proto.TryIndex<RetinueMissionPrototype>(missionId, out var mission) && mission.MinLevel <= npc.Level)
                missions.Add(mission);
        }

        var box = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 2, HorizontalExpand = true };
        var picker = new OptionButton { HorizontalExpand = true };
        var send = new Button { Text = Loc.GetString("retinue-ui-send"), Disabled = missions.Count == 0 };
        if (missions.Count == 0)
        {
            box.AddChild(Row(picker, send));
            return box;
        }

        var id = npc.Id;
        if (!_missionPick.TryGetValue(id, out var picked) || missions.All(m => m.ID != picked))
            _missionPick[id] = missions[0].ID;

        for (var i = 0; i < missions.Count; i++)
        {
            picker.AddItem(Loc.GetString(missions[i].Name), i);
            if (missions[i].ID == _missionPick[id])
                picker.SelectId(i);
        }

        var sites = new OptionButton { HorizontalExpand = true };
        var detail = new Label { StyleClasses = { "LabelSecondaryColor" }, ClipText = true };
        var siteList = new List<string>();

        void Refresh()
        {
            var mission = missions.First(m => m.ID == _missionPick[id]);
            siteList.Clear();
            sites.Clear();

            if (mission.Site != RetinueMissionSite.None)
            {
                foreach (var sector in _proto.EnumeratePrototypes<WarSectorPrototype>()
                             .Where(s => RetinueShared.SiteFits(mission, s, state.Sectors.GetValueOrDefault(s.ID, string.Empty), state.Faction ?? string.Empty))
                             .OrderBy(s => WarMath.HopsFromCrescent(_proto, s.ID))
                             .ThenBy(s => Loc.GetString(s.Name)))
                {
                    siteList.Add(sector.ID);
                }

                if (!_sitePick.TryGetValue(id, out var site) || !siteList.Contains(site))
                    _sitePick[id] = siteList.FirstOrDefault() ?? string.Empty;

                for (var i = 0; i < siteList.Count; i++)
                {
                    var sector = _proto.Index<WarSectorPrototype>(siteList[i]);
                    var owner = state.Sectors.GetValueOrDefault(sector.ID, string.Empty);
                    sites.AddItem(Loc.GetString("retinue-ui-site-option",
                        ("sector", Loc.GetString(sector.Name)),
                        ("kind", Loc.GetString($"warfront-kind-tag-{sector.Kind.ToString().ToLowerInvariant()}")),
                        ("owner", owner == string.Empty ? Loc.GetString("warfront-militia")
                            : owner == WarMath.UnknownOwner ? Loc.GetString("warfront-owner-unknown")
                            : FactionDisplay.Abbreviation(owner)),
                        ("hops", WarMath.HopsFromCrescent(_proto, sector.ID))), i);

                    if (siteList[i] == _sitePick[id])
                        sites.SelectId(i);
                }
            }

            sites.Visible = mission.Site != RetinueMissionSite.None;
            var where = mission.Site == RetinueMissionSite.None ? null : _sitePick.GetValueOrDefault(id);
            if (mission.Site != RetinueMissionSite.None && string.IsNullOrEmpty(where))
            {
                detail.Text = Loc.GetString("retinue-ui-no-site");
                send.Disabled = true;
                return;
            }

            var plan = RetinueShared.Plan(_proto, mission, where);
            var gear = mission.Category == RetinueMissionCategory.Combat ? npc.Weapon : npc.Kit;
            var chance = RetinueShared.Chance(npc.Level, role?.Aptitude(mission.Category) ?? 1f, gear, plan.Difficulty);
            detail.Text = Loc.GetString("retinue-ui-mission-detail",
                ("time", CountdownLabel.Format(plan.Seconds)),
                ("chance", (int) MathF.Round(chance * 100f)),
                ("xp", plan.Xp),
                ("reward", plan.Reward));
            send.Disabled = false;
        }

        picker.OnItemSelected += args =>
        {
            picker.SelectId(args.Id);
            _missionPick[id] = missions[args.Id].ID;
            Refresh();
        };

        sites.OnItemSelected += args =>
        {
            sites.SelectId(args.Id);
            _sitePick[id] = siteList[args.Id];
            Refresh();
        };

        Refresh();

        send.OnPressed += _ =>
        {
            var mission = missions.First(m => m.ID == _missionPick[id]);
            var where = mission.Site == RetinueMissionSite.None ? null : _sitePick.GetValueOrDefault(id);
            OnAction?.Invoke(RetinueAction.Mission, id, _missionPick[id], 0, where);
        };

        box.AddChild(Row(picker, send));
        box.AddChild(sites);
        box.AddChild(detail);
        return box;
    }

    private Control UpgradeRow(RetinueNpcInfo npc)
    {
        return Row(
            UpgradeButton(npc.Id, RetinueAction.UpgradeWeapon, "retinue-ui-upgrade-weapon", npc.Weapon),
            UpgradeButton(npc.Id, RetinueAction.UpgradeArmor, "retinue-ui-upgrade-armor", npc.Armor),
            UpgradeButton(npc.Id, RetinueAction.UpgradeKit, "retinue-ui-upgrade-kit", npc.Kit));
    }

    private Button UpgradeButton(int npc, RetinueAction action, string loc, int tier)
    {
        var maxed = tier >= RetinueShared.MaxTier;
        var button = new Button
        {
            Text = maxed
                ? Loc.GetString("retinue-ui-upgrade-max", ("what", Loc.GetString(loc)))
                : Loc.GetString("retinue-ui-upgrade", ("what", Loc.GetString(loc)), ("price", RetinueShared.Price(RetinueShared.UpgradePrices[tier], _state?.Rank ?? 0))),
            Disabled = maxed,
            HorizontalExpand = true,
            ClipText = true,
        };

        button.OnPressed += _ => OnAction?.Invoke(action, npc, null, 0, null);
        return button;
    }

    private Button DismissButton(int npc)
    {
        var dismiss = new Button { Text = Loc.GetString("retinue-ui-dismiss") };
        dismiss.OnPressed += _ => OnAction?.Invoke(RetinueAction.Dismiss, npc, null, 0, null);
        return dismiss;
    }

    private Control LendRow(RetinueUiState state, RetinueNpcInfo npc)
    {
        var id = npc.Id;
        var requests = state.Requests;
        if (!_lendPick.TryGetValue(id, out var picked) || requests.All(r => r.OpId != picked))
            _lendPick[id] = requests[0].OpId;

        var picker = new OptionButton { HorizontalExpand = true };
        for (var i = 0; i < requests.Count; i++)
        {
            picker.AddItem(Loc.GetString("retinue-ui-lend-option", ("operation", Short(requests[i].Operation)), ("reward", requests[i].Reward)), i);
            if (requests[i].OpId == _lendPick[id])
                picker.SelectId(i);
        }

        picker.OnItemSelected += args =>
        {
            picker.SelectId(args.Id);
            _lendPick[id] = requests[args.Id].OpId;
        };

        var lend = new Button { Text = Loc.GetString("retinue-ui-lend") };
        lend.OnPressed += _ => OnAction?.Invoke(RetinueAction.Lend, id, null, _lendPick[id], null);
        return Row(picker, lend);
    }

    // the picker is as wide as its longest line and would push the button out
    private static string Short(string text, int max = 26)
    {
        return text.Length <= max ? text : text[..(max - 1)] + "...";
    }

    private Control RecruitRow(RetinueUiState state)
    {
        var roles = new List<RetinueRolePrototype>();
        foreach (var roleId in state.Roles)
        {
            if (_proto.TryIndex<RetinueRolePrototype>(roleId, out var role))
                roles.Add(role);
        }

        var picker = new OptionButton { HorizontalExpand = true };
        var recruit = new Button { Text = Loc.GetString("retinue-ui-recruit"), Disabled = roles.Count == 0 };
        if (roles.Count == 0)
            return Row(picker, recruit);

        if (_rolePick == null || roles.All(r => r.ID != _rolePick))
            _rolePick = roles[0].ID;

        for (var i = 0; i < roles.Count; i++)
        {
            picker.AddItem(Loc.GetString("retinue-ui-role-option", ("role", Loc.GetString(roles[i].Name)), ("price", RetinueShared.Price(roles[i].Price, state.Rank))), i);
            if (roles[i].ID == _rolePick)
                picker.SelectId(i);
        }

        picker.OnItemSelected += args =>
        {
            picker.SelectId(args.Id);
            _rolePick = roles[args.Id].ID;
        };

        recruit.OnPressed += _ => OnAction?.Invoke(RetinueAction.Recruit, 0, _rolePick, 0, null);
        return Row(picker, recruit);
    }

    // the pact, the militia and the minutemen use the corporate setup but get their own words for it
    private string KindText(string key, RetinueUiState state, params (string, object)[] args)
    {
        key = $"{key}-{state.Kind.ToString().ToLowerInvariant()}";
        if (state.Faction != null && _loc.TryGetString($"{key}-{state.Faction.ToLowerInvariant()}", out var text, args))
            return text;

        return _loc.GetString(key, args);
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

    private static PanelContainer Framed(Control child)
    {
        var panel = new PanelContainer
        {
            PanelOverride = new StyleBoxFlat
            {
                BackgroundColor = Color.FromHex("#1b1b1e"),
                BorderColor = Color.FromHex("#4d4d55"),
                BorderThickness = new Thickness(1),
                ContentMarginLeftOverride = 6,
                ContentMarginRightOverride = 6,
                ContentMarginTopOverride = 4,
                ContentMarginBottomOverride = 4,
            },
            HorizontalExpand = true,
        };

        panel.AddChild(child);
        return panel;
    }
}
