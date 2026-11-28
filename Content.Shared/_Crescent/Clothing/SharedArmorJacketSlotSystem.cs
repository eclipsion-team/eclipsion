using Content.Shared._Crescent.DegradeableArmor;
using Content.Shared.Armor;
using Content.Shared.Clothing.Components;
using Content.Shared.Containers.ItemSlots;
using Content.Shared.Inventory;
using Content.Shared.Whitelist;

namespace Content.Shared._Crescent.Clothing;

public abstract class SharedArmorJacketSlotSystem : EntitySystem
{
    [Dependency] private readonly ItemSlotsSystem _itemSlots = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<ArmorJacketSlotComponent, ComponentInit>(OnInit);
        SubscribeLocalEvent<ArmorJacketSlotComponent, ComponentRemove>(OnRemove);
        SubscribeLocalEvent<ArmorJacketSlotComponent, ItemSlotInsertAttemptEvent>(OnInsertAttempt);
    }

    private void OnInit(Entity<ArmorJacketSlotComponent> armor, ref ComponentInit args)
    {
        var slot = armor.Comp.Slot;
        slot.Name = "armor-jacket-slot-name";
        slot.Whitelist = new EntityWhitelist { Components = ["Clothing"] };

        _itemSlots.AddItemSlot(armor, ArmorJacketSlotComponent.SlotId, slot);
    }

    private void OnRemove(Entity<ArmorJacketSlotComponent> armor, ref ComponentRemove args)
    {
        _itemSlots.RemoveItemSlot(armor, armor.Comp.Slot);
    }

    private void OnInsertAttempt(Entity<ArmorJacketSlotComponent> armor, ref ItemSlotInsertAttemptEvent args)
    {
        if (args.Cancelled || args.Slot.ContainerSlot?.ID != ArmorJacketSlotComponent.SlotId)
            return;

        if (!IsJacket(args.Item))
            args.Cancelled = true;
    }

    // any outer clothing goes over armor as long as it isnt armor itself
    public bool IsJacket(EntityUid item)
    {
        if (HasComp<OverArmorJacketComponent>(item))
            return true;

        if (!TryComp(item, out ClothingComponent? clothing) || (clothing.Slots & SlotFlags.OUTERCLOTHING) == 0)
            return false;

        return !HasComp<ArmorJacketSlotComponent>(item)
            && !HasComp<ArmorComponent>(item)
            && !HasComp<DegradeableArmorComponent>(item);
    }
}
