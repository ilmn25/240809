using UnityEngine;

public class WitnessedMachine : SuicideBomberMachine
{
    private static readonly ExplosionProjectileInfo BlastInfo = new()
    {
        Damage = 16,
        Knockback = 18,
        Radius = 2.8f,
        Sprite = ID.BulletProjectile,
        Class = ProjectileClass.Magic,
        SkipSource = true,
        SpawnFireParticles = false,
        BreaksBlocks = true,
    };

    protected override ExplosionProjectileInfo Blast => BlastInfo;

    protected override float FuseDuration => 2f;

    public static Info CreateInfo()
    {
        return new EnemyInfo
        {
            HealthMax = 32,
            DistAttack = 2,
            DistAlert = 32,
            DistDisengage = 64,
            DistRoam = 5,
            SpeedGround = 4.5f,
            SpeedAir = 5.5f,
            PathJump = 1,
            PathAir = 3,
        };
    }
}