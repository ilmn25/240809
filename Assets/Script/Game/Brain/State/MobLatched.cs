using UnityEngine;

/// <summary>Latched onto a player: rides the victim until the latch breaks. The victim's
/// PlayerInfo owns the latch bookkeeping and removal rules; this state only keeps the
/// mob attached and lets go when the latch is released.</summary>
public class MobLatched : MobState
{
    private readonly Vector3 _offset;
    private PlayerInfo _victim;
    private float _knockBackResistance;

    public MobLatched(Vector3 offset) { _offset = offset; }

    public override void OnEnterState()
    {
        _victim = Info.Target as PlayerInfo;
        _knockBackResistance = Info.KnockBackResistance;
        Info.KnockBackResistance = 0f;
        Info.Velocity = Vector3.zero;
        Module<PathingModule>().SetTarget(PathingTarget.None);
        Info.PathingStatus = PathingStatus.Reached;
        Info.Direction = Vector3.zero;
        Attach();
    }

    public override void OnUpdateState()
    {
        if (!Helper.IsHost()) return;
        if (_victim == null || _victim.Destroyed || _victim.Health <= 0 || !_victim.IsLatched)
        {
            Machine.SetState<DefaultState>();
            return;
        }

        Info.Direction = Vector3.zero;
        Info.Velocity = Vector3.zero;
        Info.SpeedCurrent = 0f;
        Info.PathingStatus = PathingStatus.Reached;
        Attach();
    }

    private void Attach()
    {
        Vector3 attached = _victim.position + _offset;
        Machine.transform.position = attached;
        Info.position = attached;
    }

    public override void OnExitState()
    {
        Info.KnockBackResistance = _knockBackResistance;
        if (_victim != null)
            _victim.DetachLatcher(Info);
        _victim = null;
    }
}
