using UnityEngine;

public class HenMachine : NestDwellerMachine
{
    // Random wait between eggs, in frames: half a day to a day and a half.
    private const int MinLayInterval = 17280;
    private const int MaxLayInterval = 51840;
    private int _nextLayIn;

    protected override string BarkText => "bawk bawk";

    public static Info CreateInfo()
    {
        return new PassiveInfo()
        {
            HealthMax = 16,
            SpeedGround = 7,
            SpeedAir = 8,
            PathAir = 3,
            DistAttack = 7,
            DistAlert = 16,
            DistDisengage = 24,
            DistRoam = 3
        };
    }

    public override void OnStart()
    {
        _nextLayIn = Random.Range(MinLayInterval, MaxLayInterval);
        base.OnStart();
    }

    public override void OnUpdate()
    {
        if (_nextLayIn <= 0)
        {
            Entity.SpawnItem(ID.Egg, NestPosition);
            _nextLayIn = Random.Range(MinLayInterval, MaxLayInterval);
        }
        else
            _nextLayIn--;

        if (IsCurrentState<MobHit>()) return;

        if (Info.Target != null)
        {
            if (Vector3.Distance(Info.Target.position, transform.position) > Info.DistDisengage)
                Info.CancelTarget();
            else if (IsCurrentState<DefaultState>())
                AttackOrChase();
            return;
        }

        if (!IsCurrentState<DefaultState>()) return;
        if (!ReturnToNest()) RoamOrIdle();
    }
}
