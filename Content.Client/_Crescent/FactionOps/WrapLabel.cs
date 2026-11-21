using Content.Client._Crescent.UI;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Utility;

namespace Content.Client._Crescent.FactionOps;

// a Label never wraps, so a sentence in a side column runs out of the window. this one does
public sealed class WrapLabel : RichTextLabel
{
    private string _text = string.Empty;
    private Color? _color;

    public WrapLabel()
    {
        HorizontalExpand = true;
    }

    public new string Text
    {
        get => _text;
        set
        {
            _text = value;
            Apply();
        }
    }

    public Color? FontColorOverride
    {
        get => _color;
        set
        {
            _color = value;
            Apply();
        }
    }

    protected override void EnteredTree()
    {
        base.EnteredTree();
        Apply();
    }

    private void Apply()
    {
        var color = _color ?? (HasStyleClass("LabelSecondaryColor") ? ConsolePalette.Secondary : Color.White);
        SetMessage(FormattedMessage.FromUnformatted(_text), defaultColor: color);
    }
}
