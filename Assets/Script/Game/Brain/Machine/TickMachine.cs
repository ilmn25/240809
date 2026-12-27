using UnityEngine;

public class TickMachine : LatchingMachine
{
    private const float DrainInterval = 1f;
    private const int DrainDamage = 1;

    private float _drainTimer = DrainInterval;

    protected override Vector3 AttachOffset => new Vector3(0f, 0.4f, 0f);
    public override bool RestrainsVictim => false;

    public static Info CreateInfo()
    {
        return new EnemyInfo()
        {
            HealthMax = 20,
            DistAttack = 5,
            DistAlert = 8,
            DistRoam = 4,
            PathJump = 1,
            PathAir = 3,
            SpeedGround = 9,
            SpeedAir = 9,
            JumpVelocity = 10,
        };
    }

    public override void OnUpdate()
    {
        if (IsLatched)
        {
            Drain();
            return;
        }
        UpdateLatchBrain();
    }

    protected override void OnReleased() => _drainTimer = DrainInterval;

    private void Drain()
    {
        if (!Helper.IsHost() || Info.Target is not PlayerInfo victim) return;
        _drainTimer -= Time.deltaTime;
        if (_drainTimer > 0f) return;
        _drainTimer = DrainInterval;
        victim.ApplyLatchDamage(DrainDamage);
    }
}
