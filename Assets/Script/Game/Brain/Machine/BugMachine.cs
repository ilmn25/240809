 
using UnityEngine;

public class BugMachine : GroundMobMachine
{
    protected override bool UsesDoorBash => true;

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
        AddState(new MobAttackPounce(5));
        AddState(new MobEscape());
    }

    public override void OnUpdate()
    { 
        UpdateAggro();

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
                SetState<MobAttackPounce>();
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
}