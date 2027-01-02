using UnityEngine;

/// <summary>Carries a latched player up into the air, then lets go so they fall and
/// take fall damage. The victim is restrained (PlayerInfo.Carried) and follows the
/// harpy; attacking breaks the latch early and drops them from a lower height.</summary>
class MobHarpyCarry : MobState
{
    private const float ClimbSpeed = 14f;
    private const float LiftHeight = 14f;
    private const float MaxCarryTime = 5f;
    private const float HoldOffsetY = -0.8f;

    private PlayerInfo _victim;
    private float _dropY;
    private float _elapsed;
    private float _knockBackResistance;

    public override void OnEnterState()
    {
        _victim = Info.Target as PlayerInfo;
        _elapsed = 0f;
        _dropY = Machine.transform.position.y + LiftHeight;
        _knockBackResistance = Info.KnockBackResistance;
        Info.KnockBackResistance = 0f;
        Info.Direction = Vector3.zero;
        Info.Velocity = Vector3.zero;
        Module<PathingModule>().SetTarget(PathingTarget.None);
        Info.PathingStatus = PathingStatus.Reached;
        if (Helper.IsHost() && _victim != null)
            _victim.Carried = true;
    }

    public override void OnUpdateState()
    {
        if (!Helper.IsHost()) return;

        if (_victim == null || _victim.Destroyed || _victim.Machine == null || _victim.Health <= 0 || !_victim.IsLatched)
        {
            ((HarpyMachine)Machine).EndGrab();
            return;
        }

        _elapsed += Time.deltaTime;

        Info.Direction = Vector3.zero;
        Info.PathingStatus = PathingStatus.Reached;
        Info.Velocity = new Vector3(0f, ClimbSpeed, 0f);

        Vector3 hold = Machine.transform.position + new Vector3(0f, HoldOffsetY, 0f);
        _victim.position = hold;
        _victim.Machine.transform.position = hold;
        _victim.Velocity = Vector3.zero;

        if (Machine.transform.position.y >= _dropY || _elapsed >= MaxCarryTime)
            ((HarpyMachine)Machine).EndGrab();
    }

    public override void OnExitState()
    {
        Info.KnockBackResistance = _knockBackResistance;
        Info.Velocity = Vector3.zero;
        if (Helper.IsHost() && _victim != null && !_victim.Destroyed)
            _victim.DetachLatcher(Info);
        _victim = null;
    }
}
