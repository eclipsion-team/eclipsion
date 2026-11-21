using Content.Server._Crescent.Taxation;
using Content.Server.Administration.Logs;
using Content.Server.DeviceLinking.Systems;
using Content.Server.Popups;
using Content.Server.VendingMachines;
using Content.Shared._Crescent.FactionOps;
using Content.Shared._Crescent.Territory;
using Content.Shared.Database;
using Content.Shared.Interaction;
using Content.Shared.Popups;
using Content.Server.DeviceLinking.Components;

namespace Content.Server._Crescent.Territory;

// depot sales go to the holder treasury. door buttons are holder only too
public sealed class TerritorySupplyDepotSystem : EntitySystem
{
    [Dependency] private readonly IAdminLogManager _adminLog = default!;
    [Dependency] private readonly FactionTreasurySystem _treasury = default!;
    [Dependency] private readonly FactionOps.FactionDutySystem _duties = default!;
    [Dependency] private readonly PopupSystem _popup = default!;
    [Dependency] private readonly TerritoryAccessSystem _access = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<TerritorySupplyDepotComponent, VendingMachinePaidEvent>(OnPaid);
        SubscribeLocalEvent<TerritoryAccessComponent, ActivateInWorldEvent>(OnSwitchActivated, before: [typeof(SignalSwitchSystem)]);
    }

    private void OnPaid(Entity<TerritorySupplyDepotComponent> ent, ref VendingMachinePaidEvent args)
    {
        if (Transform(ent).GridUid is not { } grid ||
            !TryComp<PersistentPoiGridComponent>(grid, out var territory) ||
            territory.Owner is not { } owner ||
            PersistentTerritoryFactions.IsIndependent(owner))
        {
            return;
        }

        var cut = (int) (args.Price * ent.Comp.TreasuryShare);
        if (cut <= 0)
            return;

        _treasury.Add(owner, cut);

        // only real customers count, not the holder buying from itself
        if (PersistentTerritoryFactions.GetTeam(EntityManager, args.Buyer) != owner)
            _duties.Advance(owner, FactionDutyKind.DepotSales, null, cut);

        _adminLog.Add(LogType.Action, LogImpact.Low,
            $"{ToPrettyString(args.Buyer):player} bought from {ToPrettyString(ent):entity}, {cut} went to the {owner} treasury");
    }

    private void OnSwitchActivated(Entity<TerritoryAccessComponent> ent, ref ActivateInWorldEvent args)
    {
        if (args.Handled || !HasComp<SignalSwitchComponent>(ent) || _access.CanPass(ent, args.User))
            return;

        args.Handled = true;
        _popup.PopupEntity(Loc.GetString("faction-machine-access-denied"), ent, args.User, PopupType.SmallCaution);
    }
}
