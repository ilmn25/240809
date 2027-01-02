using UnityEngine;

/// <summary>Flying eyeball that homes onto the player and bites with contact damage.</summary>
public class DemonEyeMachine : FlyingEnemyMachine
{
    private const float BiteInterval = 1f;

    private static readonly ProjectileInfo TouchProjectile = new ContactDamageProjectileInfo {
        Damage = 1,
        Knockback = 8,
        CritChance = 10,
        Radius = 0.8f,
    };

    private float _biteCooldown;

    public static Info CreateInfo()
    {
        return new EnemyInfo()
        {
            HealthMax = 48,
            DistAttack = 1,
            DistAlert = 7,
            DistDisengage = 10,
            SpeedGround = 0,
            SpeedAir = 4,
            CanFly = true,
        };
    }

    public override void OnUpdate()
    {
        _biteCooldown -= Time.deltaTime;
        base.OnUpdate();
    }

    protected override bool IsThreat(Info i) =>
        i is PlayerInfo p && !p.Destroyed;

    protected override void AttackTarget()
    {
        if (_biteCooldown > 0f) return;
        _biteCooldown = BiteInterval;
        Projectile.Spawn(transform.position, Info.Target.position, TouchProjectile, Info.targetHitboxType, Info);
    }
}
