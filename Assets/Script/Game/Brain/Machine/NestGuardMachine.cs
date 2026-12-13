using UnityEngine;

public abstract class NestGuardMachine : AnimalMachine, IActionSecondaryInteract, INestDweller
{
    private GuardModule _guard;

    protected Vector3 NestPosition { get; private set; }
    protected virtual float NestGuardRange => 4.5f;
    protected virtual float NestLeash => 8f;
    protected virtual int PounceCount => 1;

    public override void OnStart()
    {
        base.OnStart();
        NestPosition = transform.position;
        AddState(new MobInterpose(() => NestPosition));
        AddState(new MobChase());
        AddState(new MobAttackPounce(PounceCount));
        _guard = GuardModule.Attach(this, NestPosition, NestLeash);
    }

    /// <summary>Pins a spawned guard to the nest it hatched from, so it lays eggs and
    /// interposes there instead of wherever the nest dropped it.</summary>
    public void SetNest(Vector3 nest)
    {
        NestPosition = nest;
        if (_guard != null)
            _guard.HomePosition = nest;
    }

    public void OnActionSecondary(Info info)
    {
        if (Info.Target != null) return;
        FloatingText.Say(Info, BarkText);
    }

    /// <summary>Nest duty for one frame: fend off an intruder, fight whatever already hit
    /// it, walk home, otherwise idle or roam.</summary>
    protected void GuardNest()
    {
        if (!CanSenseThreat) return;
        if (UpdateNestGuard(FindNestIntruder())) return;
        if (!IsCurrentState<DefaultState>()) return;

        if (Info.Target != null) AttackOrChase();
        else if (!ReturnToNest())
        {
            if (Random.value > 0.5f) SetState<MobRoam>();
            else SetState<MobIdle>();
        }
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

    private bool ReturnToNest()
    {
        if ((transform.position - NestPosition).sqrMagnitude < 4f) return false;
        GetModule<PathingModule>().HomePosition = NestPosition;
        SetState<MobReturnHome>();
        return true;
    }
}
