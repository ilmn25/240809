using UnityEngine;

/// <summary>Leaps at the target and latches on contact when the mob is an ILatcher;
/// returns to the default state when it lands without catching a player.</summary>
class MobLatchPounce : MobState
{
    private const float LatchRange = 1.2f;
    private const int JumpWaitFrames = 5;
    private bool _jumped;
    private int _frames;

    public override void OnEnterState()
    {
        Info.PathingStatus = PathingStatus.Reached;
        if (Info.Target != null) Info.AimPosition = Info.Target.position;
        Vector3 dir = Info.AimPosition - Machine.transform.position;
        dir.y = 0f;
        dir = dir.normalized;
        dir.y = 0.5f;
        Info.Direction = dir;
        _jumped = false;
        _frames = 0;
    }

    public override void OnUpdateState()
    {
        if (Info.Target is PlayerInfo player &&
            Vector3.Distance(player.position, Machine.transform.position) <= LatchRange &&
            Machine is ILatcher latcher && latcher.Latch(player))
            return;

        if (!Info.IsGrounded)
        {
            _jumped = true;
            return;
        }
        if (!_jumped)
        {
            if (++_frames > JumpWaitFrames) Finish();
            return;
        }
        Finish();
    }

    private void Finish()
    {
        Info.Direction = Vector3.zero;
        Info.Velocity = Vector3.zero;
        Machine.SetState<DefaultState>();
    }
}
