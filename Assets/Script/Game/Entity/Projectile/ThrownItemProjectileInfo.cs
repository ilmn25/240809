using UnityEngine;

/// <summary>An item lobbed at a player: it hits like a thrown rock and drops back
/// onto the ground where it lands, stack and wear intact.</summary>
public class ThrownItemProjectileInfo : RangedProjectileInfo
{
    private readonly ItemSlot _item;
    private readonly bool _drop;

    public ThrownItemProjectileInfo(ItemSlot item, bool drop = true)
    {
        _item = item;
        _drop = drop;
        Sprite = item.ID;
        Damage = 4;
        Knockback = 6;
        CritChance = 5;
        Radius = 0.35f;
        Speed = 16f;
        Gravity = -20f;
        LifeSpan = 400;
        HighArc = true;
        Class = ProjectileClass.Ranged;
    }

    protected override void Land(Projectile projectile, Vector3 position)
    {
        SpriteDebris.Spawn(projectile.spriteRenderer, ShardGrid);
        if (_drop && Helper.IsHost())
            Entity.SpawnItem(_item, position, stackOnSpawn: false);
        projectile.Delete();
    }
}
