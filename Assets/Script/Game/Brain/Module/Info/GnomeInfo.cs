/// <summary>Info for the gnome. It holds the item it is about to throw; on death the
/// held item drops back onto the ground.</summary>
[System.Serializable]
public class GnomeInfo : EnemyInfo
{
    protected override void OnUpdate()
    {
        if (Health <= 0) DropHeld();
        base.OnUpdate();
    }

    private void DropHeld()
    {
        if (Equipment is not { Stack: > 0 }) return;
        ItemSlot held = Equipment;
        SetEquipment(null);
        Entity.SpawnItem(held, Machine.transform.position, stackOnSpawn: false);
    }
}
