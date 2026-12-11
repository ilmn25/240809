using UnityEngine;

public class RoosterMachine : NestGuardMachine
{
    protected override int PounceCount => 2;

    protected override string DialogueText => "cock-a-doodle-doo!";

    public static Info CreateInfo()
    {
        return new PassiveInfo()
        {
            HealthMax = 16,
            SpeedGround = 7,
            SpeedAir = 8,
            PathAir = 3,
            DistAttack = 3,
            DistAlert = 14,
            DistDisengage = 20,
            DistRoam = 3
        };
    }

    public override void OnUpdate()
    {
        if (!CanSenseThreat) return;

        PlayerInfo player = FindNestIntruder();
        if (UpdateNestGuard(player)) return;
        if (!IsCurrentState<DefaultState>()) return;

        if (Info.Target != null)
        {
            AttackOrChase();
            return;
        }

        if (ReturnToNest()) return;
        if (Random.value > 0.5f)
            SetState<MobRoam>();
        else
            SetState<MobIdle>();
    }
}
