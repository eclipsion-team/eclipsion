using Content.Client._Crescent.Mainframe;
using Content.Shared._Crescent;
using Content.Shared._Crescent.FactionOps;
using Content.Shared._Crescent.Mainframe;
using Robust.Client.UserInterface;

namespace Content.Client._Crescent.FactionOps;

public sealed class FactionOpsBoundUserInterface : BoundUserInterface
{
    [Dependency] private readonly IUserInterfaceManager _uiManager = default!;

    private FactionOpsPanel? _panel;
    private MainframeUiController? _mainframe;

    public FactionOpsBoundUserInterface(EntityUid owner, Enum uiKey) : base(owner, uiKey)
    {
    }

    protected override void Open()
    {
        base.Open();

        _panel = new FactionOpsPanel();
        _panel.OnStart += (op, target, source, slots, level, reward, invite, arms) =>
            SendMessage(new FactionOpStartMessage(op, target, source, slots, level, reward, invite, arms));
        _panel.OnInvite += (id, user) => SendMessage(new FactionOpInviteMessage(id, user));
        _panel.OnLaunch += id => SendMessage(new FactionOpLaunchMessage(id));

        if (UiSystem.HasUi(Owner, MainframeUiKey.Key))
        {
            _mainframe = _uiManager.GetUIController<MainframeUiController>();
            _mainframe.AttachPanel(Owner, MainframeTab.Operations, _panel, this);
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

        if (state is FactionOpsState ops)
            _panel?.UpdateState(ops);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing)
            _mainframe?.DetachPanel(Owner, MainframeTab.Operations);
    }
}
