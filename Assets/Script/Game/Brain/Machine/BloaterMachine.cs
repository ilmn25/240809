using UnityEngine;

public class BloaterMachine : GroundMobMachine
{
    private const float FuseSeconds = 12f;
    private const float TriggerRange = 2.4f;

    private static readonly ExplosionProjectileInfo Blast = new()
    {
        Damage = 8,
        Knockback = 18,
        Radius = 2.8f,
        Sprite = ID.BulletProjectile,
        Class = ProjectileClass.Magic,
        SkipSource = true,
        SpawnFireParticles = false,
        BreaksBlocks = true,
    };

    private float _fuse;
    private bool _armed;

    public static Info CreateInfo()
    {
        return new EnemyInfo
        {
            HealthMax = 16,
            DistAttack = 2,
            DistAlert = 32,
            DistDisengage = 64,
            DistRoam = 5,
            SpeedGround = 4.5f,
            SpeedAir = 5.5f,
            PathJump = 1,
            PathAir = 3,
            CharSprite = ID.Thrall,
        };
    }

    public override void OnStart()
    {
        base.OnStart();
        AddState(new MobIdle());
        AddState(new MobChase());
        AddState(new MobRoam());
        AddState(new MobHit());
        _armed = false;
        _fuse = 0f;
    }

    public override void OnUpdate()
    {
        if (Info.Health <= 0) return;

        UpdateAggro();

        if (_armed)
        {
            _fuse -= Time.deltaTime;
            bool reached = Info.Target != null &&
                Vector3.Distance(Info.Target.position, transform.position) <= TriggerRange;
            if (reached || _fuse <= 0f)
            {
                Detonate();
                return;
            }
        }
        else if (Info.Target != null)
        {
            _armed = true;
            _fuse = FuseSeconds;
            Audio.PlaySFX(SfxID.Notification, transform.position);
        }

        if (!IsCurrentState<DefaultState>()) return;
        if (Info.Target != null) SetState<MobChase>();
        else RoamOrIdle();
    }

    private void Detonate()
    {
        if (Info.Health <= 0) return;
        Projectile.Spawn(transform.position, transform.position + Vector3.up, Blast, HitboxType.Friendly, Info);
        Particle.Create(transform.position + Vector3.up * 0.5f, Particles.Smoke, true);
        Info.Health = 0;
    }
}
