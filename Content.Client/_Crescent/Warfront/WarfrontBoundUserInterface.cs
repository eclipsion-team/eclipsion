using Content.Client._Crescent.Mainframe;
using Content.Shared._Crescent;
using Content.Shared._Crescent.Mainframe;
using Content.Shared._Crescent.Warfront;
using Robust.Client.UserInterface;

namespace Content.Client._Crescent.Warfront;

public sealed class WarfrontBoundUserInterface : BoundUserInterface
{
    [Dependency] private readonly IUserInterfaceManager _uiManager = default!;

    private WarfrontPanel? _panel;
    private MainframeUiController? _mainframe;

    public WarfrontBoundUserInterface(EntityUid owner, Enum uiKey) : base(owner, uiKey)
    {
    }

    protected override void Open()
    {
        base.Open();

        _panel = new WarfrontPanel();
        _panel.OnOffensive += (from, to, slots, level, reward, invite) =>
            SendMessage(new WarfrontOffensiveMessage(from, to, slots, level, reward, invite));
        _panel.OnRaise += unit => SendMessage(new WarfrontRaiseMessage(unit));
        _panel.OnBuildShip += (sector, vessel) => SendMessage(new WarfrontBuildShipMessage(sector, vessel));
        _panel.OnDeploy += (sector, ship, crew, source) => SendMessage(new WarfrontDeployMessage(sector, ship, crew, source));
        _panel.OnInfiltrate += (to, slots, level, reward, invite) =>
            SendMessage(new WarfrontInfiltrateMessage(to, slots, level, reward, invite));

        if (UiSystem.HasUi(Owner, MainframeUiKey.Key))
        {
            _mainframe = _uiManager.GetUIController<MainframeUiController>();
            _mainframe.AttachPanel(Owner, MainframeTab.Warfront, _panel, this);
        }

        SendMessage(new ViewerUiRefreshMessage());
    }

    protected override void ReceiveMessage(BoundUserInterfaceMessage message)
    {
        base.ReceiveMessage(message);

        if (message is ViewerUiStateMessage viewer)
            UpdateState(viewer.State);
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);

        if (state is WarfrontState war)
            _panel?.UpdateState(war);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing)
            _mainframe?.DetachPanel(Owner, MainframeTab.Warfront);
    }
}
