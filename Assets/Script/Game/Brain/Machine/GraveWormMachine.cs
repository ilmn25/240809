using UnityEngine;

public class GraveWormMachine : GroundMobMachine
{
    private const float ParticleInterval = 0.15f;
    private const float EmergeSpeed = 9f;
    private const float MinBurrowTime = 1f;

    private static readonly ProjectileInfo BiteProjectile = new ContactDamageProjectileInfo
    {
        Damage = 4,
        Knockback = 12,
        CritChance = 10,
        Radius = 0.8f,
    };

    private static readonly ProjectileInfo EmergeProjectile = new ContactDamageProjectileInfo
    {
        Damage = 3,
        Knockback = 14,
        Radius = 1.6f,
    };

    protected virtual float BurrowSpeed => 10f;
    protected virtual float BurrowDuration => 3f;
    protected virtual float SurfaceDuration => 4f;
    protected virtual float EmergeRange => 3.5f;
    protected virtual ProjectileInfo BiteWeapon => BiteProjectile;
    protected virtual ProjectileInfo EmergeWeapon => EmergeProjectile;

    private bool _burrowed;
    private float _burrowTimer;
    private float _surfaceTimer;
    private float _particleTimer;
    private float _riseY = float.MinValue;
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
        AddMobStates(new MobAttackSwing(BiteWeapon), equip: false);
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

        if (_riseY > transform.position.y)
        {
            Vector3 rising = transform.position;
            rising.y = Mathf.MoveTowards(rising.y, _riseY, EmergeSpeed * Time.deltaTime);
            transform.position = rising;
            Info.position = rising;
            if (rising.y < _riseY) return;
            Surface();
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
        EngageTarget();
    }

    private void EnterBurrow(Info prey)
    {
        _prey = prey;
        _burrowed = true;
        _burrowTimer = BurrowDuration;
        _particleTimer = 0f;
        Info.Burrowing = true;
        Info.Direction = Vector3.zero;
        Info.Velocity = Vector3.zero;
        Info.PathingStatus = PathingStatus.Reached;
        Info.Target = prey;
        SetState<DefaultState>();
        if (_collider != null) _collider.enabled = false;
        if (Info.SpriteCharRenderer != null) Info.SpriteCharRenderer.enabled = false;

        Vector3 position = transform.position;
        position.y -= 2f;
        transform.position = position;
        Info.position = position;
        Particle.Create(transform.position + Vector3.up * 2f, Particles.HitDust, true);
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

        Vector3 target = _prey.position;
        Vector3Int cell = Vector3Int.FloorToInt(new Vector3(target.x, transform.position.y, target.z));
        target = NavMap.TryFindSurface(ref cell)
            ? new Vector3(cell.x + 0.5f, cell.y - 1.5f, cell.z + 0.5f)
            : target + Vector3.down * 1.5f;

        Vector3 position = Vector3.MoveTowards(transform.position, target, BurrowSpeed * Time.deltaTime);
        transform.position = position;
        Info.position = position;

        _particleTimer += Time.deltaTime;
        if (_particleTimer >= ParticleInterval)
        {
            _particleTimer = 0f;
            Vector3Int surface = Vector3Int.FloorToInt(position);
            float surfaceY = NavMap.TryFindSurface(ref surface) ? surface.y : position.y + 1.5f;
            Particle.Create(new Vector3(position.x, surfaceY + 0.1f, position.z), Particles.HitDust, false);
        }

        float horizontal = Vector2.Distance(
            new Vector2(position.x, position.z),
            new Vector2(_prey.position.x, _prey.position.z));
        bool dugIn = _burrowTimer <= BurrowDuration - MinBurrowTime;
        if (_burrowTimer <= 0f || (dugIn && horizontal <= EmergeRange)) Emerge();
    }

    private void Emerge()
    {
        Vector3Int cell = Vector3Int.FloorToInt(transform.position);
        float surfaceY = NavMap.TryFindSurface(ref cell) ? cell.y : transform.position.y + 2f;

        Vector3 position = new Vector3(cell.x + 0.5f, transform.position.y, cell.z + 0.5f);
        transform.position = position;
        Info.position = position;

        if (Info.SpriteCharRenderer != null) Info.SpriteCharRenderer.enabled = true;
        Particle.Create(position, Particles.HitDust, true);

        _burrowed = false;
        _riseY = surfaceY;
        if (position.y >= _riseY) Surface();
    }

    private void Surface()
    {
        _riseY = float.MinValue;
        if (_collider != null) _collider.enabled = true;
        Info.Burrowing = false;
        Particle.Create(transform.position, Particles.Dust, true);
        if (EmergeWeapon != null)
            Projectile.Spawn(transform.position, transform.position + Vector3.up,
                EmergeWeapon, HitboxType.Friendly, Info);

        _surfaceTimer = Time.time + SurfaceDuration;
        Info.Target = _prey != null && !_prey.Destroyed ? _prey : null;
        Info.PathingStatus = PathingStatus.Pending;
        SetState<DefaultState>();
        if (Info.Target != null) SetState<MobChase>();
    }
}
