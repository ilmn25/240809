using UnityEngine;

public class RisenMachine : HostileMeleeMachine
{
    private const float RiseDepth = 2.5f;
    private const float SurfaceDuration = 7f;
    private const float EmergeTelegraph = 0.9f;
    private const float EmergeMinRange = 2.5f;
    private const float EmergeMaxRange = 4.5f;
    private const float EmergeSeparation = 2f;

    private float _nextBurrow;

    public static Info CreateInfo()
    {
        return new EnemyInfo
        {
            HealthMax = 28,
            DistAttack = 2,
            DistAlert = 64,
            DistDisengage = 96,
            DistRoam = 5,
            SpeedGround = 4,
            SpeedAir = 5,
            PathJump = 1,
            PathAir = 3,
        };
    }

    public override void OnStart()
    {
        base.OnStart();
        SnapToSurface();
        AddState(new MobRise(RiseDepth));
        AddState(new MobBurrow(EmergeTelegraph, EmergeMinRange, EmergeMaxRange, EmergeSeparation));
        SetState<MobRise>();
    }

    public override void OnUpdate()
    {
        if (IsCurrentState<DefaultState>())
        {
            if (Info.Target == null) _nextBurrow = 0f;
            else if (_nextBurrow <= 0f) _nextBurrow = Time.time + SurfaceDuration;
            else if (Time.time >= _nextBurrow)
            {
                _nextBurrow = 0f;
                SetState<MobBurrow>();
                return;
            }
        }
        base.OnUpdate();
    }
}
