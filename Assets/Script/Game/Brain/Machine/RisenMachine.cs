using UnityEngine;

public class RisenMachine : HostileMeleeMachine
{
    private const float RiseDepth = 2.5f;

    public static Info CreateInfo()
    {
        return new EnemyInfo
        {
            HealthMax = 22,
            DistAttack = 2,
            DistAlert = 64,
            DistDisengage = 96,
            DistRoam = 5,
            SpeedGround = 4,
            SpeedAir = 5,
            PathJump = 1,
            PathAir = 3,
            CharSprite = ID.Skeleton,
        };
    }

    public override void OnStart()
    {
        base.OnStart();
        SnapToSurface();
        AddState(new MobRise(RiseDepth));
        SetState<MobRise>();
    }
}
