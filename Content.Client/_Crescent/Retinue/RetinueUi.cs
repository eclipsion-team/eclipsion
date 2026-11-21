using Content.Client.UserInterface.Fragments;
using Content.Shared._Crescent.Retinue;
using Content.Shared.CartridgeLoader;
using Robust.Client.UserInterface;

namespace Content.Client._Crescent.Retinue;

public sealed partial class RetinueUi : UIFragment
{
    private RetinueUiFragment? _fragment;

    public override Control GetUIFragmentRoot()
    {
        return _fragment!;
    }

    public override void Setup(BoundUserInterface userInterface, EntityUid? fragmentOwner)
    {
        _fragment = new RetinueUiFragment();
        _fragment.OnAction += (action, npc, arg, op, sector) =>
            userInterface.SendMessage(new CartridgeUiMessage(new RetinueUiMessageEvent(action, npc, arg, op, sector)));
        _fragment.OnPersonal += (npc, op, target) =>
            userInterface.SendMessage(new CartridgeUiMessage(new RetinueUiMessageEvent(RetinueAction.Personal, npc, op, target: target)));
    }

    public override void UpdateState(BoundUserInterfaceState state)
    {
        if (state is RetinueUiState retinue)
            _fragment?.UpdateState(retinue);
    }
}
