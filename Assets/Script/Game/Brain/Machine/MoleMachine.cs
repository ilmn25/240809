using UnityEngine;
using Random = UnityEngine.Random;

public class MoleMachine : HostileMeleeMachine
{
    private const float ShotInterval = 2f;
    private const float InitialDelay = 0.5f;
    private const float MaxRange = 15f;
    private const float ReburrowDelay = 2.5f;
    private const int ShotsPerBurrow = 2;

    private static readonly ProjectileInfo Mortar = new RockProjectile
    {
        Damage = 2,
        Knockback = 9,
        CritChance = 5,
        Radius = 0.35f,
        Speed = 20f,
        Gravity = -22f,
        LifeSpan = 320,
        Sprite = ID.RockPile,
        Class = ProjectileClass.Ranged,
        HighArc = true,
    };

    private sealed class RockProjectile : RangedProjectileInfo
    {
        private static readonly ID[] Sprites = { ID.Flint, ID.Charcoal, ID.RockPile, ID.Geode };

        public override void OnSpawn(Projectile projectile)
        {
            base.OnSpawn(projectile);
            projectile.spriteRenderer.sprite = Cache.LoadSprite("Sprite/" + Sprites[Random.Range(0, Sprites.Length)]);
        }
    }

    private float _nextShotAt;
    private bool _holding;
    private int _shotsLeft;
    private float _burrowAt;

    public static new Info CreateInfo()
    {
        return new MoleInfo
        {
            HealthMax = 20,
            DistAttack = 2,
            DistAlert = 24,
            DistDisengage = 40,
            DistRoam = 5,
            SpeedGround = 6,
            SpeedAir = 7,
            PathJump = 1,
            PathAir = 3,
        };
    }

    public override void OnStart()
    {
        base.OnStart();
        AddState(new MobLob(Mortar, aimAtFeet: true));
        AddState(new MobBurrow());
        _holding = false;
        _burrowAt = 0f;
        _shotsLeft = ShotsPerBurrow;
        _nextShotAt = Time.time + InitialDelay;
    }

    public override void OnUpdate()
    {
        UpdateAggro();
        if (!IsCurrentState<DefaultState>() && !IsCurrentState<MobChase>()) return;

        if (Info.Target == null)
        {
            _holding = false;
            _burrowAt = 0f;
            _shotsLeft = ShotsPerBurrow;
            if (IsCurrentState<DefaultState>()) RoamOrIdle();
            return;
        }

        if (_burrowAt > 0f && Time.time >= _burrowAt && IsCurrentState<DefaultState>())
        {
            BurrowAway();
            return;
        }

        if (Vector3.Distance(Info.Target.position, transform.position) > MaxRange)
        {
            _holding = false;
            EngageTarget();
            return;
        }

        if (!_holding)
        {
            _holding = true;
            if (!IsCurrentState<DefaultState>()) SetState<DefaultState>();
            GetModule<PathingModule>().SetTarget(PathingTarget.None);
            Info.Direction = Vector3.zero;
        }

        if (!IsCurrentState<DefaultState>()) return;
        if (_burrowAt > 0f || Time.time < _nextShotAt) return;

        _nextShotAt = Time.time + ShotInterval;
        if (--_shotsLeft <= 0)
        {
            _shotsLeft = ShotsPerBurrow;
            _burrowAt = Time.time + ReburrowDelay;
        }
        SetState<MobLob>();
    }

    public void BurrowAway()
    {
        if (Info.Burrowing) return;
        _holding = false;
        _shotsLeft = ShotsPerBurrow;
        _burrowAt = 0f;
        SetState<MobBurrow>();
    }
}

[System.Serializable]
public class MoleInfo : EnemyInfo
{
    public override bool OnHitInternal(Projectile projectile)
    {
        bool hit = base.OnHitInternal(projectile);
        if (hit && Health > 0 && Machine is MoleMachine mole)
            mole.BurrowAway();
        return hit;
    }
}
