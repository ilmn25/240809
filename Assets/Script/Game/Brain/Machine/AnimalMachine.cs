using UnityEngine;

/// <summary>Shared base for docile farm animals (hen, rooster, sheep, cow, chick).
/// Handles common module setup and gizmos. Subclasses add their own states,
/// interaction, and retaliation behavior.</summary>
public abstract class AnimalMachine : GroundMobMachine
{
    private const float MinBarkInterval = 6f;
    private const float MaxBarkInterval = 18f;
    private float _nextBarkTime;

    public override void OnStart()
    {
        base.OnStart();

        AddState(new MobIdle());
        AddState(new MobRoam());
        AddState(new MobHit());
        AddState(new EquipSelectState());
    }

    protected abstract string BarkText { get; }

    protected void BarkRandomly()
    {
        if (Time.time < _nextBarkTime) return;

        _nextBarkTime = Time.time + Random.Range(MinBarkInterval, MaxBarkInterval);
        FloatingText.Say(Info, BarkText);
    }

    /// <summary>Point this animal at a target and start chasing it.</summary>
    public void Chase(Info target)
    {
        Info.Target = target;
        Info.ActionType = IActionType.Hit;
        Info.PathingStatus = PathingStatus.Pending;
        SetState<MobChase>();
    }

    /// <summary>Attack the current target if in range, otherwise chase it.</summary>
    protected void AttackOrChase()
    {
        if (Info.Target == null) return;
        if (Vector3.Distance(Info.Target.position, transform.position) < Info.DistAttack)
        {
            Info.AimPosition = Info.Target.position;
            SetState<MobAttackPounce>();
        }
        else
            SetState<MobChase>();
    }
}
