using UnityEngine;

public enum BellBreakerMode { Explosive, Driller }

[System.Serializable]
public class BellBreakerInfo : EnemyInfo
{
    public BellBreakerMode Mode;

    public override string HoverDetails => "Immune";

    public override void ApplyDamage(int amount, bool crit = false) { }

    public override bool OnHitInternal(Projectile projectile)
    {
        if (Health <= 0 || IframesCurrent != 0) return false;
        if (projectile.TargetHitBoxType == HitboxType.Friendly) return false;
        IframesCurrent = Iframes;
        projectile.SourceInfo.SwingConnected = true;
        FloatingText.ShowImmune(position + Vector3.up * 0.9f);
        return true;
    }
}

public class BellBreakerMachine : GroundMobMachine
{
    private const int MaxHealth = 200;
    private const float MoveSpeed = 1.6f;
    private const int DrillerDamage = 1;
    private const float DrillerInterval = 0.5f;
    private const float FuseDuration = 1.6f;

    private static readonly ExplosionProjectileInfo ExplosiveBlast = new()
    {
        Damage = 30,
        Radius = 4f,
        Sprite = ID.BulletProjectile,
        Class = ProjectileClass.Magic,
        EnvironmentOnly = true,
        SkipSource = true,
        SpawnFireParticles = false,
        BreaksBlocks = false,
        AffectsNatural = false,
    };

    private bool _breaching;
    private float _timer;

    protected override bool EvadesProjectiles => false;

    private BellBreakerMode Mode => ((BellBreakerInfo)Info).Mode;

    public static Info CreateInfo(BellBreakerMode mode) => new BellBreakerInfo
    {
        Mode = mode,
        CharSprite = mode == BellBreakerMode.Explosive ? ID.Bloater : ID.Mole,
        HealthMax = MaxHealth,
        DistAttack = 2,
        DistAlert = 64,
        DistDisengage = 96,
        SpeedGround = MoveSpeed,
        SpeedAir = MoveSpeed,
        SpeedLogic = MoveSpeed,
        PathJump = 1,
        PathAir = 3,
        KnockBackResistance = 0,
    };

    public override void OnStart()
    {
        base.OnStart();
        AddState(new MobIdle());
        AddState(new MobChase());
        AddState(new MobHit());
        _breaching = false;
        _timer = 0f;
    }

    public override void OnUpdate()
    {
        if (Info.Health <= 0) return;

        if (_breaching)
        {
            Halt();
            _timer -= Time.deltaTime;
            if (_timer > 0f) return;
            Breach();
            return;
        }

        DivingBellInfo bell = Bell();
        LockOn(bell);

        if (bell != null && Info.Target == bell && Info.TargetDistance <= Info.DistAttack)
        {
            _breaching = true;
            _timer = Mode == BellBreakerMode.Explosive ? FuseDuration : DrillerInterval;
            Halt();
            return;
        }

        Approach();
    }

    private static DivingBellInfo Bell()
    {
        DivingBellInfo bell = Dive.Bell;
        return bell != null && !bell.Destroyed && bell.Machine != null ? bell : null;
    }

    private void LockOn(DivingBellInfo bell)
    {
        if (bell == null)
        {
            if (Info.Target != null) Info.CancelTarget();
            return;
        }
        if (Info.Target == bell || Info.Target is StructureInfo) return;
        Info.Target = bell;
        Info.PathingStatus = PathingStatus.Pending;
    }

    private void Approach()
    {
        if (Info.Target == null)
        {
            SetState<MobIdle>();
            return;
        }
        if (Info.TargetDistance <= Info.DistAttack)
        {
            Halt();
            return;
        }
        if (!IsCurrentState<DefaultState>()) return;
        if (Info.PathingStatus == PathingStatus.Stuck) SetState<MobIdle>();
        else SetState<MobChase>();
    }

    private void Halt()
    {
        Info.PathingStatus = PathingStatus.Reached;
        Info.Direction = Vector3.zero;
        if (!IsCurrentState<DefaultState>()) SetState<DefaultState>();
    }

    private void Breach()
    {
        if (Mode == BellBreakerMode.Explosive)
        {
            Detonate();
            return;
        }
        _timer = DrillerInterval;
        DivingBellInfo bell = Bell();
        if (bell == null) return;
        bell.ApplyEnvironmentalDamage(DrillerDamage, false, Info);
    }

    private void Detonate()
    {
        if (Info.Health <= 0) return;
        Vector3 origin = transform.position + Vector3.up * 0.5f;
        Projectile.Spawn(origin, origin + Vector3.up, ExplosiveBlast, HitboxType.All, Info);
        Particle.Create(origin, Particles.Smoke, true);
        Info.Health = 0;
    }
}
