using UnityEngine;

public class WebProjectileInfo : RangedProjectileInfo
{
    protected override bool DropsAmmo => false;

    protected override void Land(Projectile projectile, Vector3 position)
    {
        if (Helper.IsHost())
        {
            Vector3Int cell = Vector3Int.FloorToInt(position);
            if (World.GetBlock(cell) != 0) cell += Vector3Int.up;
            if (World.IsInWorldBounds(cell) && World.GetBlock(cell) == 0)
                Entity.Spawn(ID.SpiderWeb, cell);
        }
        projectile.Delete();
    }
}
