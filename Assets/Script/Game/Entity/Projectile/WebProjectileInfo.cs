using UnityEngine;

public class WebProjectileInfo : RangedProjectileInfo
{
    private bool _hitTarget;

    protected override bool DropsAmmo => false;

    protected override void OnHitTarget(Projectile projectile, Machine target) => _hitTarget = true;

    protected override void Land(Projectile projectile, Vector3 position)
    {
        bool hitTarget = _hitTarget;
        _hitTarget = false;
        if (!hitTarget && Helper.IsHost())
        {
            Vector3Int cell = Vector3Int.FloorToInt(position);
            if (World.GetBlock(cell) != 0) cell += Vector3Int.up;
            if (World.IsInWorldBounds(cell) && World.GetBlock(cell) == 0)
                Entity.Spawn(ID.SpiderWeb, cell);
        }
        projectile.Delete();
    }
}
