using UnityEngine;

/// <summary>Boss worm: a segmented body drags behind the head, so the whole chain dives
/// under and bursts back out with it. Too massive to be knocked back.</summary>
public class SegmentedWormMachine : GraveWormMachine
{
    private const int BodySegments = 8;

    private static readonly ProjectileInfo Jaws = new ContactDamageProjectileInfo
    {
        Damage = 4,
        Knockback = 14,
        CritChance = 10,
        Radius = 1f,
    };

    private static readonly ProjectileInfo EmergeBlast = new ContactDamageProjectileInfo
    {
        Damage = 5,
        Knockback = 18,
        Radius = 2f,
    };

    protected override float BurrowSpeed => 16f;
    protected override float BurrowDuration => 3.5f;
    protected override float SurfaceDuration => 5f;
    protected override float EmergeRange => 2.5f;
    protected override ProjectileInfo BiteWeapon => Jaws;
    protected override ProjectileInfo EmergeWeapon => EmergeBlast;

    public static new Info CreateInfo()
    {
        return new EnemyInfo
        {
            Boss = true,
            KnockBackResistance = 0f,
            HealthMax = 240,
            DistAttack = 2,
            DistAlert = 48,
            DistDisengage = 72,
            DistRoam = 5,
            SpeedGround = 6,
            SpeedAir = 7,
            PathJump = 2,
            PathAir = 4,
            Defense = 1,
            CharSprite = ID.Viper,
            DeathSfx = SfxID.Thunder,
        };
    }

    public override void OnStart()
    {
        base.OnStart();
        AddModule(new WormBodyModule(BodySegments));
    }
}
