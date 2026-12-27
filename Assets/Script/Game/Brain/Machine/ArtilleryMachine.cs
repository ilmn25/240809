using UnityEngine;

/// <summary>Holds its ground inside its firing band and lobs burning shots on a cooldown,
/// closing the distance once the target is out of range.</summary>
public class ArtilleryMachine : HostileMeleeMachine
{
    private const float FireCooldown = 3f;
    private const float InitialCooldown = 0.5f;
    private const float MaxRange = 14f;

    private static readonly ProjectileInfo Lob = new RangedProjectileInfo
    {
        Damage = 8,
        Knockback = 8,
        CritChance = 5,
        Radius = 0.3f,
        Speed = 18f,
        Gravity = -20f,
        LifeSpan = 300,
        Sprite = ID.FlameArrow,
        HitEffect = StatusEffects.Burning,
        Class = ProjectileClass.Magic,
    };

    private float _cooldown;
    private bool _holding;

    public override void OnStart()
    {
        base.OnStart();
        AddState(new MobLob(Lob));
        _cooldown = InitialCooldown;
    }

    public override void OnUpdate()
    {
        UpdateAggro();
        if (!IsCurrentState<DefaultState>() && !IsCurrentState<MobChase>()) return;

        if (Info.Target == null)
        {
            _holding = false;
            if (IsCurrentState<DefaultState>()) RoamOrIdle();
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

        _cooldown -= Time.deltaTime;
        if (_cooldown <= 0f)
        {
            _cooldown = FireCooldown;
            SetState<MobLob>();
        }
    }
}
