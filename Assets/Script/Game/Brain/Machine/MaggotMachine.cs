using UnityEngine;

public class MaggotMachine : GroundMobMachine
{
    private const float Lifetime = 30f;

    private static readonly ProjectileInfo BiteProjectile = new ContactDamageProjectileInfo
    {
        Damage = 1,
        Knockback = 4,
        CritChance = 5,
        Radius = 0.6f,
    };

    private float _life;

    public static Info CreateInfo()
    {
        return new EnemyInfo
        {
            HealthMax = 3,
            DistAttack = 1,
            DistAlert = 12,
            DistDisengage = 20,
            DistRoam = 3,
            SpeedGround = 8,
            SpeedAir = 9,
            PathAir = 3,
            CharSprite = ID.Rat,
        };
    }

    public override void OnStart()
    {
        base.OnStart();
        AddMobStates(new MobAttackSwing(BiteProjectile), equip: false);
        SnapToSurface();
        _life = Lifetime;
    }

    public override void OnUpdate()
    {
        _life -= Time.deltaTime;
        if (_life <= 0f)
        {
            Particle.Create(transform.position, Particles.Smoke, false);
            Info.Destroy();
            return;
        }

        UpdateAggro();
        if (!IsCurrentState<DefaultState>()) return;
        if (!EngageTarget()) RoamOrIdle();
    }
}
