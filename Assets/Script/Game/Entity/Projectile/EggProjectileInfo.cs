using UnityEngine;

public class EggProjectileInfo : RangedProjectileInfo
{
    protected override bool DropsAmmo => false;

    protected override void OnLand(Projectile projectile, Vector3 position)
    {
        SpriteDebris.Spawn(projectile.spriteRenderer);
    }
}
