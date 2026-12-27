using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>Base for enemies that leap at a player, latch on and ride them until
/// dislodged by a weapon swing or damage. The victim's PlayerInfo owns the latch
/// rules; subclasses choose the attach offset, whether the victim is restrained,
/// and what happens while attached or after being released.</summary>
public abstract class LatchingMachine : GroundMobMachine, ILatcher
{
    private const float LatchCooldownTime = 1.5f;
    private float _latchCooldown;

    protected abstract Vector3 AttachOffset { get; }
    public bool IsLatched => IsCurrentState<MobLatched>();
    public virtual bool RestrainsVictim => true;

    public override void OnStart()
    {
        base.OnStart();
        AddState(new MobIdle());
        AddState(new MobChase());
        AddState(new MobStrafe());
        AddState(new MobRoam());
        AddState(new MobHit());
        AddState(new MobLatchPounce());
        AddState(new MobLatched(AttachOffset));
        AddState(new MobEscape());
    }

    public bool Latch(PlayerInfo target)
    {
        if (!Helper.IsHost() || IsLatched || target == null) return false;
        if (!target.AttachLatcher(Info)) return false;

        Info.Target = target;
        SetState<MobLatched>();
        return true;
    }

    public void Release()
    {
        if (!IsLatched) return;
        _latchCooldown = LatchCooldownTime;
        SetState<DefaultState>();
        OnReleased();
    }

    protected virtual void OnReleased() { }

    /// <summary>Who the latcher hunts. Defaults to the nearest player of any kind.</summary>
    protected virtual void UpdateLatchTarget() => UpdatePlayerAggro();

    /// <summary>Shared latch AI: flee briefly after being dislodged, aggro on sight,
    /// otherwise hop at the target to latch again.</summary>
    protected void UpdateLatchBrain()
    {
        if (_latchCooldown > 0f)
        {
            _latchCooldown -= Time.deltaTime;
            if (Info.Target == null) return;
            if (IsCurrentState<DefaultState>()) SetState<MobEscape>();
            return;
        }

        UpdateLatchTarget();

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
                SetState<MobLatchPounce>();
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
