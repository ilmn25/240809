using UnityEngine;

/// <summary>A wooden wall shelf that works like a chest: opening it shows a
/// 9-slot storage, and breaking it drops the shelf plus everything stored inside.</summary>
public class ShelfMachine : ChestMachine
{
    private const int HalfFullSlots = 4;
    private const int FullSlots = 7;

    public static Info CreateInfo()
    {
        return new ContainerInfo
        {
            Health = 500,
            Loot = ID.Shelf,
            SfxHit = SfxID.HitStone,
            SfxDestroy = SfxID.HitStone,
            Storage = new Storage(9),
        };
    }

    public override void LateUpdate()
    {
        base.LateUpdate();
        UpdateShelfSprite();
    }

    /// <summary>Swap the shelf art to match how full it is: half at 4-6 occupied
    /// slots and full at 7-9. Runs for everyone so clients see the change too.</summary>
    private void UpdateShelfSprite()
    {
        if (SpriteRenderer == null || Info is not ContainerInfo container) return;
        if (container.Storage?.List == null) return;

        int used = 0;
        foreach (ItemSlot slot in container.Storage.List)
            if (slot is { Stack: > 0 }) used++;

        string path = used >= FullSlots ? "Sprite/ShelfFull"
            : used >= HalfFullSlots ? "Sprite/ShelfHalf"
            : "Sprite/Shelf";
        Sprite sprite = Cache.LoadSprite(path);
        if (sprite != null && SpriteRenderer.sprite != sprite)
            SpriteRenderer.sprite = sprite;
    }
}
