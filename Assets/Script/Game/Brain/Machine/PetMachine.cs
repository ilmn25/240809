using UnityEngine;

/// <summary>A pet: an animal companion that trails the party leader, bites anything hostile
/// that closes on it, and hauls the party's wagon train. It carries nothing.</summary>
public class PetMachine : GroundMobMachine
{
    private static readonly ProjectileInfo Bite = new ContactDamageProjectileInfo
    {
        Damage = 2,
        Knockback = 12,
        CritChance = 10,
        Radius = 0.9f,
    };

    /// <summary>How hard this pet hauls: the same train tires a weak puller out more.</summary>
    public virtual float PullPower => 2f;

    /// <summary>Drag of the wagon train it hauls, refreshed by the lead wagon. Decays back to
    /// normal when a refresh stops arriving (the train left), so a pet can never stay bogged
    /// down by a wagon that is gone.</summary>
    private float Pull => Time.time - _pullAt < PullDecay ? _pullMultiplier : 1f;

    private const float PullDecay = 2f;
    private float _pullMultiplier = 1f;
    private float _pullAt;

    public void SetPull(float multiplier)
    {
        _pullMultiplier = multiplier;
        _pullAt = Time.time;
    }

    public static Info CreateInfo()
    {
        return new PassiveInfo
        {
            HealthMax = 20,
            SpeedGround = 10,
            SpeedAir = 10,
            DistAttack = 2,
            DistAlert = 7,
            DistFollow = 1.5f,
            targetHitboxType = HitboxType.Enemy,
            CharSprite = ID.Watchdog,
            IsPet = true,
        };
    }

    public override void OnStart()
    {
        base.OnStart();
        AddState(new MobChase());
        AddState(new MobHit());
        AddState(new MobAttackSwing(Bite));
    }

    public override void OnUpdate()
    {
        if (IsCurrentState<MobHit>() || IsCurrentState<MobAttackSwing>()) return;

        Info.SpeedModifier = Pull;

        // Pets never leave the party: they bite only what walks into reach.
        if (InBiteRange() is { } enemy)
        {
            Info.Target = enemy;
            Info.AimPosition = enemy.position;
            SetState<MobAttackSwing>();
            return;
        }

        FollowLeader();
    }

    private MobInfo InBiteRange() =>
        EntityScan.FindNearest(transform.position, Info.DistAttack, i => i is EnemyInfo { Destroyed: false }) as MobInfo;

    private void FollowLeader()
    {
        if (Main.PlayerInfo is not { Destroyed: false } leader) return;
        if (Helper.SquaredDistance(leader.position, transform.position) < Info.DistFollow * Info.DistFollow) return;

        Info.Target = leader;
        Info.ActionType = IActionType.Follow;
        Info.PathingStatus = PathingStatus.Pending;
        SetState<MobChase>();
    }
}

