using UnityEngine;

/// <summary>Keeps its distance and lobs burning shots: backs off when the target closes
/// in, holds its ground in the middle band and fires on a cooldown.</summary>
public class ArtilleryMachine : HostileMeleeMachine
{
    private const float FireCooldown = 3.5f;
    private const float MinRange = 4f;
    private const float MaxRange = 14f;

    private static readonly ProjectileInfo Lob = new RangedProjectileInfo
    {
        Damage = 4,
        Knockback = 8,
        CritChance = 5,
        Radius = 0.3f,
        Speed = 13f,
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
        if (GetState<MobEvade>() == null) AddState(new MobEvade());
        _cooldown = FireCooldown;
    }

    public override void OnUpdate()
    {
        UpdateAggro();
        if (!IsCurrentState<DefaultState>()) return;

        if (Info.Target == null)
        {
            _holding = false;
            RoamOrIdle();
            return;
        }

        float distance = Vector3.Distance(Info.Target.position, transform.position);
        if (distance < MinRange)
        {
            _holding = false;
            SetState<MobEvade>();
            return;
        }
        if (distance > MaxRange)
        {
            _holding = false;
            EngageTarget();
            return;
        }

        if (!_holding)
        {
            _holding = true;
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
