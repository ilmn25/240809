using UnityEngine;

public class RoosterMachine : NestDwellerMachine
{
    private const float NestGuardRange = 4.5f;

    protected override int PounceCount => 2;

    protected override string BarkText => "cock-a-doodle-doo!";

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

    public override void OnStart()
    {
        base.OnStart();
        AddState(new MobInterpose(() => NestPosition));
    }

    public override void OnUpdate()
    {
        if (!CanSenseThreat) return;
        if (UpdateNestGuard(FindNestIntruder())) return;
        if (!IsCurrentState<DefaultState>()) return;

        if (Info.Target != null) AttackOrChase();
        else if (!ReturnToNest()) RoamOrIdle();
    }

    private bool CanSenseThreat =>
        IsCurrentState<DefaultState>() || IsCurrentState<MobInterpose>() ||
        IsCurrentState<MobReturnHome>() || IsCurrentState<MobIdle>() || IsCurrentState<MobRoam>();

    /// <summary>Only a human-driven player counts as a nest intruder. Party allies walk
    /// past nests constantly, and pouncing one turns the whole party on the flock.</summary>
    private PlayerInfo FindNestIntruder()
    {
        PlayerInfo player = EntityScan.FindNearestPlayer(transform.position, Info.DistAlert,
            p => p.controllerId != -1);
        if (player != null) return player;
        return Info.Target is PlayerInfo target &&
               Vector3.Distance(target.position, transform.position) <= Info.DistDisengage
            ? target
            : null;
    }

    private bool UpdateNestGuard(PlayerInfo player)
    {
        if (player == null)
        {
            if (Info.Target is PlayerInfo) Info.CancelTarget();
            return false;
        }

        Info.Target = player;
        Info.ActionType = IActionType.Hit;

        float nestDistance = Vector3.Distance(player.position, NestPosition);
        float selfDistance = Vector3.Distance(player.position, transform.position);
        if (nestDistance <= NestGuardRange || selfDistance <= NestGuardRange * 0.5f)
        {
            AttackOrChase();
            return true;
        }

        if (!IsCurrentState<MobInterpose>()) SetState<MobInterpose>();
        return true;
    }
}
