using Content.Client._Crescent.FactionOps;
using Content.Client.Eui;
using Content.Shared._Crescent.Warfront;
using Content.Shared.Eui;
using JetBrains.Annotations;
using Robust.Client.Graphics;
using Robust.Client.UserInterface.Controls;
using Robust.Client.UserInterface.CustomControls;

namespace Content.Client._Crescent.Warfront;

// "your warship is here, take command?" for whoever brought it in
[UsedImplicitly]
public sealed class WarshipCommandEui : BaseEui
{
    private readonly DefaultWindow _window;
    private readonly WrapLabel _text;
    private bool _answered;

    public WarshipCommandEui()
    {
        _text = new WrapLabel();
        var accept = new Button { Text = Loc.GetString("warship-command-accept"), HorizontalExpand = true };
        var deny = new Button { Text = Loc.GetString("warship-command-deny"), HorizontalExpand = true };

        accept.OnPressed += _ => Answer(true);
        deny.OnPressed += _ => Answer(false);

        var buttons = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Horizontal, SeparationOverride = 8 };
        buttons.AddChild(accept);
        buttons.AddChild(deny);

        var box = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Vertical, SeparationOverride = 8, Margin = new Thickness(6) };
        box.AddChild(_text);
        box.AddChild(new WrapLabel { Text = Loc.GetString("warship-command-note"), StyleClasses = { "LabelSecondaryColor" } });
        box.AddChild(buttons);

        _window = new DefaultWindow
        {
            Title = Loc.GetString("warship-command-title"),
            MinSize = new(420, 200),
            SetSize = new(420, 220),
        };
        _window.Contents.AddChild(box);
        _window.OnClose += () => Answer(false);
    }

    private void Answer(bool accept)
    {
        if (_answered)
            return;

        _answered = true;
        SendMessage(new WarshipCommandChoiceMessage(accept));
        _window.Close();
    }

    public override void HandleState(EuiStateBase state)
    {
        if (state is WarshipCommandEuiState command)
            _text.Text = Loc.GetString("warship-command-text", ("ship", command.Ship), ("name", command.Body));
    }

    public override void Opened()
    {
        IoCManager.Resolve<IClyde>().RequestWindowAttention();
        _window.OpenCentered();
    }

    public override void Closed()
    {
        _window.Close();
    }
}
