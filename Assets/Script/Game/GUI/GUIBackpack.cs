using UnityEngine;

public class GUIBackpack : GUIChest
{
    protected override int VisibleSlotCount(Storage storage) =>
        storage == null ? 0 : Mathf.Min(storage.Capacity, storage.List?.Count ?? 0);

    protected override int SlotColumns(Storage storage) => SlotAmount;
}
