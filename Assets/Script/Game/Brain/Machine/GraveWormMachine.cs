using UnityEngine;

public class GraveWormMachine : GroundMobMachine
{
    private const float ParticleInterval = 0.15f;
    private const float MinBurrowTime = 1f;
    private const float ContactInterval = 0.5f;
    private const float BurrowDepth = 0.4f;

    private static readonly ProjectileInfo BiteProjectile = new ContactDamageProjectileInfo
    {
        Damage = 2,
        Knockback = 12,
        CritChance = 10,
        Radius = 0.8f,
    };

    private static readonly ProjectileInfo EmergeProjectile = new ContactDamageProjectileInfo
    {
        Damage = 2,
        Knockback = 14,
        Radius = 1.6f,
    };

    protected virtual float MoveSpeed => Info.SpeedGround;
    protected virtual float BurrowDuration => 3f;
    protected virtual float SurfaceDuration => 0f;
    protected virtual float LeapReach => 7f;
    protected virtual float LeapHeight => LeapReach * 0.35f;
    protected virtual ProjectileInfo BiteWeapon => BiteProjectile;
    protected virtual ProjectileInfo EmergeWeapon => EmergeProjectile;

    private bool _burrowed;
    private float _burrowTimer;
    private float _surfaceTimer;
    private float _particleTimer;
    private float _contactTimer;
    private float _surfaceY;
    private bool _leaping;
    private Vector3 _leapFrom;
    private Vector3 _leapTo;
    private float _leapElapsed;
    private float _leapDuration;
    private Info _prey;
    private Collider _collider;

    public static Info CreateInfo()
    {
        return new EnemyInfo
        {
            HealthMax = 45,
            DistAttack = 2,
            DistAlert = 64,
            DistDisengage = 96,
            DistRoam = 5,
            SpeedGround = 6,
            SpeedAir = 7,
            PathJump = 2,
            PathAir = 4,
            CharSprite = ID.Viper,
        };
    }

    public override void OnStart()
    {
        base.OnStart();
        _collider = GetComponent<Collider>();
        AddMobStates(equip: false);
        SnapToSurface();
        EnterBurrow(null);
    }

    public override void OnUpdate()
    {
        if (_burrowed)
        {
            TickBurrow();
            return;
        }

        TickContact();

        if (_leaping)
        {
            TickLeap();
            return;
        }

        if (Info.Target == null)
        {
            if (!IsCurrentState<DefaultState>()) return;
            UpdateAggro();
            RoamOrIdle();
            return;
        }

        if (Time.time >= _surfaceTimer)
        {
            EnterBurrow(Info.Target);
            return;
        }

        if (!IsCurrentState<DefaultState>()) return;
        UpdateAggro();
        ChargeTarget();
    }

    private void ChargeTarget()
    {
        Vector3 delta = Info.Target.position - transform.position;
        delta.y = 0f;
        Info.Direction = delta.sqrMagnitude > 0.0001f ? delta.normalized : Vector3.zero;
        Info.PathingStatus = PathingStatus.Reached;
    }

    private void TickContact()
    {
        _contactTimer += Time.deltaTime;
        if (_contactTimer < ContactInterval) return;
        _contactTimer = 0f;
        if (BiteWeapon == null) return;

        Projectile.Spawn(transform.position, transform.position + Info.GetDirection(),
            BiteWeapon, Info.targetHitboxType, Info);
    }

    private void EnterBurrow(Info prey)
    {
        _prey = prey;
        _burrowed = true;
        _leaping = false;
        _burrowTimer = BurrowDuration;
        _particleTimer = 0f;
        _contactTimer = 0f;
        Info.Burrowing = true;
        Info.Direction = Vector3.zero;
        Info.Velocity = Vector3.zero;
        Info.PathingStatus = PathingStatus.Reached;
        Info.Target = prey;
        SetState<DefaultState>();
        if (_collider != null) _collider.enabled = false;
        if (Info.SpriteCharRenderer != null) Info.SpriteCharRenderer.enabled = false;

        Particle.Create(transform.position, Particles.HitDust, true);
    }

    private void TickBurrow()
    {
        if (!Helper.IsHost()) return;

        if (_prey == null || _prey.Destroyed)
            _prey = EntityScan.FindNearestPlayer(transform.position, Info.DistDisengage);
        if (_prey == null)
        {
            Emerge();
            return;
        }

        _burrowTimer -= Time.deltaTime;

        Vector3Int cell = Vector3Int.FloorToInt(_prey.position);
        float depthY = NavMap.TryFindSurface(ref cell) ? cell.y - BurrowDepth : transform.position.y;
        Vector3 target = new Vector3(_prey.position.x, depthY, _prey.position.z);

        Vector3 position = Vector3.MoveTowards(transform.position, target, MoveSpeed * Time.deltaTime);
        transform.position = position;
        Info.position = position;

        TickBurrowParticles(position);

        float horizontal = Vector2.Distance(
            new Vector2(position.x, position.z),
            new Vector2(_prey.position.x, _prey.position.z));
        bool dugIn = _burrowTimer <= BurrowDuration - MinBurrowTime;
        if (_burrowTimer <= 0f || (dugIn && horizontal <= LeapReach)) Emerge();
    }

    private void TickBurrowParticles(Vector3 position)
    {
        _particleTimer += Time.deltaTime;
        if (_particleTimer < ParticleInterval) return;
        _particleTimer = 0f;
        Particle.Create(SurfaceDust(position), Particles.HitDust, false);
    }

    private Vector3 SurfaceDust(Vector3 position)
    {
        Vector3Int surface = Vector3Int.FloorToInt(position);
        float surfaceY = NavMap.TryFindSurface(ref surface) ? surface.y : position.y + BurrowDepth;
        return new Vector3(position.x, surfaceY + 0.1f, position.z);
    }

    private void Emerge()
    {
        Vector3Int cell = Vector3Int.FloorToInt(transform.position);
        float surfaceY = NavMap.TryFindSurface(ref cell) ? cell.y : transform.position.y + 2f;

        Vector3 position = new Vector3(cell.x + 0.5f, surfaceY - BurrowDepth, cell.z + 0.5f);
        transform.position = position;
        Info.position = position;
        _burrowed = false;

        if (Info.SpriteCharRenderer != null) Info.SpriteCharRenderer.enabled = true;
        if (_collider != null) _collider.enabled = true;

        Vector3 heading = _prey != null && !_prey.Destroyed ? _prey.position - position : Vector3.zero;
        heading.y = 0f;

        if (heading.sqrMagnitude <= 0.01f)
        {
            Burst(position);
            Surface();
            return;
        }

        float reach = Mathf.Min(heading.magnitude, LeapReach);
        heading = heading.normalized;
        _surfaceY = surfaceY;
        _leapFrom = position;
        _leapTo = position + heading * reach;
        Vector3Int landing = Vector3Int.FloorToInt(_leapTo);
        float landY = NavMap.TryFindSurface(ref landing) ? landing.y : surfaceY;
        _leapTo.y = SurfaceDuration > 0f ? landY : landY - BurrowDepth;
        _leapDuration = reach / MoveSpeed;
        _leapElapsed = 0f;
        _leaping = true;
    }

    private void TickLeap()
    {
        _leapElapsed += Time.deltaTime;
        float t = Mathf.Clamp01(_leapElapsed / _leapDuration);
        Vector3 previous = transform.position;
        Vector3 position = Vector3.Lerp(_leapFrom, _leapTo, t)
            + Vector3.up * (LeapHeight * 4f * t * (1f - t));
        transform.position = position;
        Info.position = position;

        if (previous.y <= _surfaceY && position.y > _surfaceY)
            Burst(new Vector3(position.x, _surfaceY, position.z));

        if (t < 1f) return;

        _leaping = false;
        if (SurfaceDuration > 0f)
        {
            Burst(position);
            Surface();
            return;
        }

        EnterBurrow(_prey);
    }

    private void Burst(Vector3 point)
    {
        Particle.Create(point, Particles.HitDust, true);
        if (EmergeWeapon != null)
            Projectile.Spawn(point, point + Vector3.up, EmergeWeapon, HitboxType.Friendly, Info);
    }

    private void Surface()
    {
        Info.Burrowing = false;
        _surfaceTimer = Time.time + SurfaceDuration;
        _contactTimer = 0f;
        Info.Target = _prey != null && !_prey.Destroyed ? _prey : null;
        Info.PathingStatus = PathingStatus.Reached;
        SetState<DefaultState>();
    }
}
