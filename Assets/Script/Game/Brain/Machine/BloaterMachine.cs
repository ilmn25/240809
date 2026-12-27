using UnityEngine;

public class BloaterMachine : SuicideBomberMachine
{
    private static readonly ExplosionProjectileInfo AcidBlast = new()
    {
        Damage = 4,
        Knockback = 10,
        Radius = 3.2f,
        Sprite = ID.BulletProjectile,
        Class = ProjectileClass.Magic,
        SkipSource = true,
        SpawnFireParticles = false,
        SplashParticle = Particles.Acid,
        HitEffect = StatusEffects.Acid,
        BreaksBlocks = true,
    };

    protected override ExplosionProjectileInfo Blast => AcidBlast;

    public static Info CreateInfo()
    {
        return new EnemyInfo
        {
            HealthMax = 18,
            DistAttack = 2,
            DistAlert = 32,
            DistDisengage = 64,
            DistRoam = 5,
            SpeedGround = 4.8f,
            SpeedAir = 5.5f,
            PathJump = 1,
            PathAir = 3,
        };
    }
}
