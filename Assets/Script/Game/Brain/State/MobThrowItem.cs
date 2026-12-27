using UnityEngine;

/// <summary>Lobs the item the mob is holding at its target; the item drops back into
/// the world where the shot lands.</summary>
class MobThrowItem : MobLob
{
    public MobThrowItem() : base(null) { }

    protected override ProjectileInfo TakeShot()
    {
        if (Info.Equipment is not { Stack: > 0 } held) return null;
        var slot = new ItemSlot { ID = held.ID, Stack = held.Stack, Durability = held.Durability, Modifier = held.Modifier };
        Info.SetEquipment(null);
        return new ThrownItemProjectileInfo(slot);
    }
}
