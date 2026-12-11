using UnityEngine;

public class ProjectileDodgeModule : MobModule
{
    private const float DodgeRadius = 5f;
    private const float ImpactLeadTime = 0.4f;
    private const float AimTolerance = 0.85f;
    private const float EvadeChance = 0.4f;
    private const int DodgeCooldown = 90;

    private int _cooldown;

    public override void Initialize()
    {
        if (Machine.GetState<MobEvade>() == null)
            Machine.AddState(new MobEvade());
    }

    public override void Update()
    {
        if (!Helper.IsHost()) return;
        if (Info.Burrowing) return;

        if (_cooldown > 0)
        {
            _cooldown--;
            return;
        }

        if (!Machine.IsCurrentState<DefaultState>()) return;
        if (Info.Target == null) return;
        if (!HasIncomingProjectile()) return;

        _cooldown = DodgeCooldown;
        if (UnityEngine.Random.value >= EvadeChance) return;
        Machine.SetState<MobEvade>();
    }

    private bool HasIncomingProjectile()
    {
        Vector3 self = Machine.transform.position + Vector3.up * MobInfo.AimBodyHeight;

        foreach (Projectile projectile in Projectile.Active)
        {
            if (projectile == null || projectile.Info is not RangedProjectileInfo) continue;
            if (projectile.SourceInfo == Info) continue;
            if (projectile.TargetHitBoxType is not (HitboxType.Passive or HitboxType.Enemy or HitboxType.All)) continue;

            Vector3 offset = self - projectile.transform.position;
            float distance = offset.magnitude;
            if (distance < 0.01f || distance > DodgeRadius) continue;

            Vector3 velocity = projectile.Velocity;
            float speed = velocity.magnitude;
            if (speed < 0.01f) continue;
            if (Vector3.Dot(velocity / speed, offset / distance) < AimTolerance) continue;
            if (distance / speed > ImpactLeadTime) continue;

            return true;
        }

        return false;
    }
}
