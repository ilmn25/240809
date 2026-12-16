using UnityEngine;
using UnityEngine.UI;

public class GUIChest : GUIStorage
{
    protected override string PanelSprite =>
        ReferenceEquals(this, GUIMain.StorageInv) ? "GUI/Inventory" : "GUI/ContainerNine";

    protected override int VisibleSlotCount(Storage storage) =>
        storage?.List?.Count ?? base.VisibleSlotCount(storage);

    protected override int SlotColumns(Storage storage) => VisibleSlotCount(storage);

    protected override void OnStorageChanged()
    {
        if (ReferenceEquals(this, GUIMain.StorageInv)) return;

        string panel = VisibleSlotCount(Storage) <= 4 ? "GUI/ContainerFour" : "GUI/ContainerNine";
        GameObject.transform.Find("Panel").GetComponent<Image>().sprite = Cache.LoadSprite(panel);
    }

    /// <summary>Where a shift-click moves the stack. The player inventory moves to the open
    /// container, or to the backpack when no container is open; any other window moves into
    /// the player inventory. Null means the stack is dropped.</summary>
    public GUIStorage TransferTarget
    {
        get
        {
            if (!ReferenceEquals(this, GUIMain.StorageInv)) return GUIMain.StorageInv;
            if (GUIMain.Storage.Showing) return GUIMain.Storage;
            return GUIMain.BackpackInv.Storage is { Capacity: > 0 } ? GUIMain.BackpackInv : null;
        }
    }

    protected override void ActionPrimaryDown()
    {
        if (Storage.List[CurrentSlotKey].isEmpty() && GUICursor.Data.isEmpty())
        {
            return;
        }
        if (!Storage.Accepts(GUICursor.Data))
        {
            return;
        }
        if (Input.GetKey(KeyCode.LeftShift))
        {
            if (TrySell(Storage.List[CurrentSlotKey]))
            {
                Audio.PlaySFX(SfxID.Item);
                return;
            }

            GUIStorage target = TransferTarget;
            if (target?.Storage != null && target.Storage.Accepts(Storage.List[CurrentSlotKey]))
            {
                ItemSlot moving = Storage.List[CurrentSlotKey];
                Storage to = target.Storage;
                GUIStorageSlot destination = target.GetSlot(FirstDestination(to, moving));
                if (destination != null)
                    GUIEffect.FlyItem(moving.ID, GetSlot(CurrentSlotKey).Icon.rectTransform, destination.Icon.rectTransform);
                Storage.SuppressSync = true;
                to.SuppressSync = true;
                to.AddItem(moving);
                Storage.SuppressSync = false;
                to.SuppressSync = false;
                StorageSync.SendTransfer(Storage.SyncKey, Storage, to.SyncKey, to);
            }
            else
            {
                Inventory.DropToWorld(Storage.List[CurrentSlotKey], Storage.List[CurrentSlotKey].Stack, Storage, Main.PlayerInfo.position);
            }
        }
        else
        {
            GUIStorageSlot slot = GetSlot(CurrentSlotKey);
            if (GUICursor.Data.isEmpty())
            { 
                ID movedId = Storage.List[CurrentSlotKey].ID;
                GUICursor.Data.Add(Storage.List[CurrentSlotKey]);
                FlyToCursor(slot, movedId);
            } 
            else if (Storage.List[CurrentSlotKey].isSame(GUICursor.Data))
            { 
                ID movedId = GUICursor.Data.ID;
                Storage.List[CurrentSlotKey].Add(GUICursor.Data);
                FlyFromCursor(slot, movedId);
            } 
            else
            {
                ID toSlotId = GUICursor.Data.ID;
                ID toCursorId = Storage.List[CurrentSlotKey].ID;
                ItemSlot item = new ItemSlot();
                item.Add(GUICursor.Data);
                GUICursor.Data.Add(Storage.List[CurrentSlotKey]);
                Storage.List[CurrentSlotKey].Add(item);
                FlyToCursor(slot, toSlotId);
                FlyFromCursor(slot, toCursorId);
            } 
        } 
        Audio.PlaySFX(SfxID.Item);
        Storage.NotifyChanged();
        // Single‑storage sync is handled by Storage.OnChanged hook
    }
    
    protected override void ActionSecondaryDown()
    {
        ItemSlot itemSlot = Storage.List[CurrentSlotKey];
        if (itemSlot.isEmpty()) return;

        // Shift+right-click splits half; plain right-click takes one onto the cursor.
        if (Input.GetKey(KeyCode.LeftShift))
        {
            if (GUICursor.Data.isEmpty() || itemSlot.isSame(GUICursor.Data))
            {
                ID movedId = itemSlot.ID;
                GUICursor.Data.Add(itemSlot, itemSlot.Stack / 2);
                FlyToCursor(GetSlot(CurrentSlotKey), movedId);
                Audio.PlaySFX(SfxID.Item);
                Storage.NotifyChanged();
            }
        }
        else if (GUICursor.Data.isEmpty() || itemSlot.isSame(GUICursor.Data))
        {
            ID movedId = itemSlot.ID;
            GUICursor.Data.Add(itemSlot, 1);
            FlyToCursor(GetSlot(CurrentSlotKey), movedId);
            Audio.PlaySFX(SfxID.Item);
            Storage.NotifyChanged();
        }
    }

    private static void FlyToCursor(GUIStorageSlot slot, ID itemID)
    {
        if (slot == null) return;
        GUIEffect.FlyItem(itemID, slot.Icon.rectTransform, GUICursor.IconImage.rectTransform);
        GUIEffect.Punch(slot.Icon.rectTransform);
        GUIEffect.Punch(GUICursor.IconImage.rectTransform, 0.35f, 0.16f);
    }

    private static void FlyFromCursor(GUIStorageSlot slot, ID itemID)
    {
        if (slot == null) return;
        GUIEffect.FlyItem(itemID, GUICursor.IconImage.rectTransform, slot.Icon.rectTransform);
        GUIEffect.Punch(slot.Icon.rectTransform);
    }

    private static int FirstDestination(Storage storage, ItemSlot moving)
    {
        if (storage.List == null) return -1;
        int limit = storage.Limited ? Mathf.Min(storage.Capacity, storage.List.Count) : storage.List.Count;
        for (int i = 0; i < limit; i++)
            if (storage.List[i].isSame(moving) && !storage.List[i].isFull()) return i;
        for (int i = 0; i < limit; i++)
            if (storage.List[i].isEmpty()) return i;
        return -1;
    }
    /// <summary>Sells the hovering slot's stack to the open shop, when it deals in that item.</summary>
    private bool TrySell(ItemSlot slot)
    {
        if (GUIMain.StorageInv != this || slot.isEmpty()) return false;
        if (GUIMain.GUICraft is not { Mode: TradeMode.Shop } shop || !shop.ActiveCraftInfo.WantsItem(slot.ID)) return false;

        int worth = Trade.SellPrice(slot.ID) * slot.Stack;
        Storage.RemoveItem(slot.ID, slot.Stack, CurrentSlotKey);
        Trade.Pay(Storage, worth);
        GUIStorageSlot guiSlot = GetSlot(CurrentSlotKey);
        if (guiSlot != null) GUIEffect.Punch(guiSlot.Icon.rectTransform, 0.4f, 0.2f);
        return true;
    }
}