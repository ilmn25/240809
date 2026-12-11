using UnityEngine;

public abstract class NestGuardMachine : AnimalMachine
{
    private bool _nestSet;

    protected Vector3 NestPosition { get; private set; }
    protected virtual float NestGuardRange => 4.5f;
    protected virtual int PounceCount => 1;

    public override void OnStart()
    {
        base.OnStart();
        NestPosition = transform.position;
        _nestSet = false;
        AddState(new MobInterpose(() => NestPosition));
        AddState(new MobChase());
        AddState(new MobAttackPounce(PounceCount));
        AddState(new MobReturnHome());
    }

    protected void EnsureNest()
    {
        if (_nestSet || !Info.IsGrounded) return;
        _nestSet = true;
        NestPosition = transform.position;
    }

    protected bool CanSenseThreat =>
        IsCurrentState<DefaultState>() || IsCurrentState<MobInterpose>() ||
        IsCurrentState<MobReturnHome>() || IsCurrentState<MobIdle>() || IsCurrentState<MobRoam>();

    protected PlayerInfo FindNestIntruder()
    {
        PlayerInfo player = EntityScan.FindNearestPlayer(transform.position, Info.DistAlert);
        if (player != null) return player;
        return Info.Target is PlayerInfo target && !target.Destroyed &&
               Vector3.Distance(target.position, transform.position) <= Info.DistDisengage
            ? target
            : null;
    }

    protected bool UpdateNestGuard(PlayerInfo player)
    {
        EnsureNest();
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

    protected bool ReturnToNest()
    {
        EnsureNest();
        if ((transform.position - NestPosition).sqrMagnitude < 4f) return false;
        GetModule<PathingModule>().HomePosition = NestPosition;
        SetState<MobReturnHome>();
        return true;
    }
}
