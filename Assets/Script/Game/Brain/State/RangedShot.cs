using UnityEngine;
using Random = UnityEngine.Random;

static class RangedShot
{

    public static bool Fire(MobInfo info, bool playSfx = true)
    {
        Item equipment = info.Equipment?.Info;
        string modifier = info.Equipment?.Modifier;
        ProjectileInfo projectile = equipment?.ProjectileInfo;
        if (projectile == null) return false;

        if (info is PlayerInfo player && !AmmoRegistry.TryTakeAmmo(player, info.Equipment, out projectile))
            return false;

        if (playSfx) Audio.PlaySFX(equipment.Sfx, info.position);

        Vector3 direction = info.GetDirection();
        Vector3 origin = info.SpriteToolTrack.position + direction * equipment.ProjectileOffset;
        Vector3 aim = Main.PlayerInfo == info ? info.AimPosition : info.GetAimPoint(origin, projectile);
        float spread = projectile.Spread;
        if (info.Machine is PlayerMachine { InDimDarkness: true }) spread += PlayerMachine.DimSpread;
        aim = SpreadAim(origin, aim, spread);

        if (Helper.IsHost() || info.IsOwner())
            info.KnockBack(info.position + direction, projectile.Recoil, true);

        ProjectileSync.SpawnProjectile(info, origin, aim, projectile,
            info.targetHitboxType, equipment.ID, modifier);

        if (Main.PlayerInfo == info)
            ScreenShake.Shake(60f, 0.1f + projectile.Recoil * 0.02f, 0.18f);

        if (AmmoRegistry.IsGun(equipment.ID))
            Entity.SpawnItem(ID.Casing, info.position + Vector3.up * 0.5f, 1, false,
                (Vector3.up - direction) * 5, 15000);

        return true;
    }

    private static Vector3 SpreadAim(Vector3 origin, Vector3 aim, float spread)
    {
        if (spread <= 0f) return aim;
        Vector3 offset = aim - origin;
        return origin + Quaternion.Euler(0f, Random.Range(-spread, spread), 0f) * offset;
    }
}
