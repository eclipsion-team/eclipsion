using Content.Shared.Input;
using Robust.Client.UserInterface;
using Robust.Shared.Input.Binding;

namespace Content.Client._Crescent.CinematicMode;

// F9, hud off but speech bubbles stay
public sealed class CinematicModeSystem : EntitySystem
{
    [Dependency] private readonly IUserInterfaceManager _ui = default!;

    private bool _enabled;
    private UIScreen? _screen;
    private readonly Dictionary<Control, bool> _hidden = new();

    public override void Initialize()
    {
        base.Initialize();

        CommandBinds.Builder
            .Bind(ContentKeyFunctions.ToggleCinematicMode, InputCmdHandler.FromDelegate(_ => Toggle()))
            .Register<CinematicModeSystem>();
    }

    public override void Shutdown()
    {
        base.Shutdown();
        CommandBinds.Unregister<CinematicModeSystem>();
        Restore();
    }

    private void Toggle()
    {
        _enabled = !_enabled;
        if (!_enabled)
            Restore();
    }

    private void Restore()
    {
        foreach (var (control, visible) in _hidden)
        {
            if (!control.Disposed)
                control.Visible = visible;
        }

        _hidden.Clear();
        _screen = null;
    }

    public override void FrameUpdate(float frameTime)
    {
        base.FrameUpdate(frameTime);

        if (!_enabled)
            return;

        var screen = _ui.ActiveScreen;
        if (screen != _screen)
        {
            // screen changed
            _hidden.Clear();
            _screen = screen;
        }

        if (screen == null)
            return;

        // some widgets turn back on
        foreach (var child in screen.Children)
        {
            if (child.Name == "ViewportContainer")
                continue;

            _hidden.TryAdd(child, child.Visible);
            if (child.Visible)
                child.Visible = false;
        }
    }
}
