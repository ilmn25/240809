using UnityEngine;

public class MoleMachine : GraveWormMachine
{
    private static readonly ProjectileInfo ClawProjectile = new ContactDamageProjectileInfo
    {
        Damage = 2,
        Knockback = 8,
        CritChance = 10,
        Radius = 0.7f,
    };

    protected override float BurrowSpeed => 15f;
    protected override float BurrowDuration => 2.5f;
    protected override float SurfaceDuration => 9f;
    protected override float EmergeRange => 3f;
    protected override ProjectileInfo BiteWeapon => ClawProjectile;
    protected override ProjectileInfo EmergeWeapon => null;

    public static new Info CreateInfo()
    {
        return new EnemyInfo
        {
            HealthMax = 18,
            DistAttack = 2,
            DistAlert = 24,
            DistDisengage = 40,
            DistRoam = 4,
            SpeedGround = 7,
            SpeedAir = 8,
            PathJump = 1,
            PathAir = 3,
            CharSprite = ID.Rat,
        };
    }
}
