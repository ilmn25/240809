using System.Collections.Generic;
using UnityEngine;

/// <summary>Boss worm: a segmented body drags behind the head, so the whole chain dives
/// under and bursts back out with it. Too massive to be knocked back.</summary>
public class GiantWormMachine : GroundMobMachine
{
    public const int BodyPartHealth = 13;
    private const int BodySegments = 16;
    private const int TrampleInterval = 4;
    private const float ParticleInterval = 0.15f;
    private const float MinBurrowTime = 1f;
    private const float BurrowDepth = 0.4f;
    private const float BurrowDuration = 3.5f;
    private const float LeapReach = 10f;
    private const float LeapHeight = LeapReach * 0.35f;
    private const float EmergeMinRange = 4f;
    private const float EmergeMaxRange = 8f;
    private const float EmergeSeparation = 4f;
    private const float EmergeReach = 0.6f;

    private static readonly ProjectileInfo EmergeBlast = new ContactDamageProjectileInfo
    {
        Damage = 3,
        Knockback = 18,
        Radius = 2f,
    };

    private static readonly ProjectileInfo LeapTrample = new ContactDamageProjectileInfo
    {
        Damage = 3,
        Knockback = 18,
        Radius = 0.7f,
    };

    private bool _burrowed;
    private float _burrowTimer;
    private float _particleTimer;
    private float _surfaceY;
    private bool _leaping;
    private Vector3 _leapFrom;
    private Vector3 _leapTo;
    private Vector3 _leapHeading;
    private int _leapFrame;
    private float _leapElapsed;
    private float _leapDuration;
    private Info _prey;
    private Collider _collider;
    private Vector3 _emergeTarget;
    private bool _hasEmergeTarget;

    public static new Info CreateInfo()
    {
        return new EnemyInfo
        {
            Boss = true,
            KnockBackResistance = 0f,
            HealthMax = BodyPartHealth,
            DistAttack = 2,
            DistAlert = 48,
            DistDisengage = 72,
            DistRoam = 5,
            SpeedGround = 3.5f,
            SpeedAir = 3f,
            PathJump = 2,
            PathAir = 4,
            Defense = 1,
            DeathSfx = SfxID.Thunder,
        };
    }

    public override void OnStart()
    {
        base.OnStart();
        _collider = GetComponent<Collider>();
        AddMobStates(equip: false);
        AddModule(new WormBodyModule(BodySegments));
        SnapToSurface();
        EnterBurrow(null);
    }

    public void AdoptSegments(List<GiantWormSegmentMachine> segments, List<Vector3> trail)
    {
        GetModule<WormBodyModule>().Adopt(segments, trail);
    }

    public override void OnUpdate()
    {
        if (_burrowed)
        {
            TickBurrow();
            return;
        }

        if (_leaping)
        {
            TickLeap();
            return;
        }

        EnterBurrow(Info.Target);
    }

    private void EnterBurrow(Info prey)
    {
        _prey = prey;
        _burrowed = true;
        _leaping = false;
        _burrowTimer = BurrowDuration;
        _particleTimer = 0f;
        _hasEmergeTarget = false;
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

        if (!_hasEmergeTarget)
        {
            Vector3 spot = BurrowSpot.Pick(transform.position, _prey.position,
                EmergeMinRange, EmergeMaxRange, EmergeSeparation);
            _emergeTarget = new Vector3(spot.x, spot.y - BurrowDepth, spot.z);
            _hasEmergeTarget = true;
        }

        _burrowTimer -= Time.deltaTime;

        Vector3 position = Vector3.MoveTowards(transform.position, _emergeTarget, Info.SpeedGround * Time.deltaTime);
        transform.position = position;
        Info.position = position;

        TickBurrowParticles(position);

        float horizontal = Vector2.Distance(
            new Vector2(position.x, position.z),
            new Vector2(_emergeTarget.x, _emergeTarget.z));
        bool dugIn = _burrowTimer <= BurrowDuration - MinBurrowTime;
        if (_burrowTimer <= 0f || (dugIn && horizontal <= EmergeReach)) Emerge();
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
            EnterBurrow(_prey);
            return;
        }

        float reach = Mathf.Min(heading.magnitude, LeapReach);
        heading = heading.normalized;
        _surfaceY = surfaceY;
        _leapFrom = position;
        _leapTo = position + heading * reach;
        _leapHeading = heading;
        _leapFrame = 0;
        Vector3Int landing = Vector3Int.FloorToInt(_leapTo);
        float landY = NavMap.TryFindSurface(ref landing) ? landing.y : surfaceY;
        _leapTo.y = landY - BurrowDepth;
        _leapDuration = reach / Info.SpeedGround;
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

        if (Helper.IsHost() && _leapFrame++ % TrampleInterval == 0)
            Projectile.Spawn(position, position + _leapHeading, LeapTrample, Info.targetHitboxType, Info);

        if (previous.y <= _surfaceY && position.y > _surfaceY)
            Burst(new Vector3(position.x, _surfaceY, position.z));

        if (t < 1f) return;

        _leaping = false;
        EnterBurrow(_prey);
    }

    private void Burst(Vector3 point)
    {
        Particle.Create(point, Particles.HitDust, true);
        Projectile.Spawn(point, point + Vector3.up, EmergeBlast, HitboxType.Friendly, Info);
    }
}
