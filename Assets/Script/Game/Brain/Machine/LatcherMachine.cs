using UnityEngine;

public class LatcherMachine : LatchingMachine
{
    protected override bool UsesDoorBash => true;
    protected override Vector3 AttachOffset => new Vector3(0f, 0.6f, 0f);

    public static Info CreateInfo()
    {
        return new EnemyInfo()
        {
            HealthMax = 30,
            DistAttack = 8,
            DistAlert = 10,
            PathJump = 2,
            PathAir = 6,
            SpeedGround = 14,
            SpeedAir = 10,
            JumpVelocity = 12,
        };
    }

    public override void OnUpdate() => UpdateLatchBrain();
}