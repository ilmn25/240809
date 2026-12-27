 
using UnityEngine;

public class LatcherMachine : GroundMobMachine, ILatcher
{
    protected override bool UsesDoorBash => true;

    private static readonly Vector3 AttachOffset = new Vector3(0f, 0.6f, 0f);
    private const float LatchCooldownTime = 1.5f;
    private float _latchCooldown;

    public bool IsLatched => IsCurrentState<MobLatched>();

    public static Info CreateInfo()
    {
        return new EnemyInfo()
        {
            HealthMax = 15,
            DistAttack = 8,
            DistAlert = 10,
            PathJump = 2,
            PathAir = 6,
            SpeedGround = 14,
            SpeedAir = 10,
            JumpVelocity = 12,
        };
    }
    public override void OnStart()
    { 
        base.OnStart();

        AddState(new MobIdle());
        AddState(new MobChase());
        AddState(new MobStrafe());
        AddState(new MobRoam());
        AddState(new MobHit());
        AddState(new MobLatchPounce());
        AddState(new MobLatched(AttachOffset));
        AddState(new MobEscape());
    }

    public override void OnUpdate()
    {
        if (_latchCooldown > 0f)
        {
            _latchCooldown -= Time.deltaTime;
            if (Info.Target == null) return;
            if (IsCurrentState<DefaultState>()) SetState<MobEscape>();
            return;
        }

        UpdatePlayerAggro();

        if (!IsCurrentState<DefaultState>()) return;

        if (Info.Target == null)
        {
            switch (Random.Range(1, 6))
            {
                case 1:
                    SetState<MobRoam>();
                    break;
                case 2:
                case 3:
                    SetState<MobStrafe>();
                    break;
                default:
                    SetState<MobIdle>();
                    break;
            }
            return;
        }

        if (Vector3.Distance(Info.Target.position, transform.position) < Info.DistAttack)
        {
            if (Random.value < 0.2f)
                SetState<MobStrafe>();
            else
            {
                Info.AimPosition = Info.Target.position;
                SetState<MobLatchPounce>();
            }
        }
        else if (Info.PathingStatus == PathingStatus.Stuck)
        {
            SetState<MobRoam>();
        }
        else
        {
            SetState<MobChase>();
        }
    }

    public bool Latch(PlayerInfo target)
    {
        if (!Helper.IsHost() || IsLatched || target == null) return false;
        if (!target.AttachLatcher(Info)) return false;

        Info.Target = target;
        SetState<MobLatched>();
        return true;
    }

    public void Release()
    {
        if (!IsLatched) return;
        _latchCooldown = LatchCooldownTime;
        SetState<DefaultState>();
    }
}