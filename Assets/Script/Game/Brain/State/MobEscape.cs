using UnityEngine;

class MobEscape : MobState {
    public float StopDistance = -1f;

    public override void OnEnterState()
    {
        // Face the direction of movement (away from the threat), not the target.
        Info.FaceTarget = false;
        Module<PathingModule>().SetTarget(PathingTarget.Escape);
    }
    
    public override void OnUpdateState()
    {
        if (StopDistance >= 0f)
            KeepEscaping();
        else
            TryEndEscape();
    }

    private void KeepEscaping()
    {
        if (Info.Target == null ||
            Vector3.Distance(Machine.transform.position, Info.Target.position) > StopDistance ||
            Info.PathingStatus == PathingStatus.Stuck)
        {
            Machine.SetState<DefaultState>();
            return;
        }

        if (Info.PathingStatus != PathingStatus.Pending)
            Module<PathingModule>().SetTarget(PathingTarget.Escape);
    }

    /// <summary>Shared escape exit: stops fleeing when the path is done or the
    /// threat has backed off. Returns true when the escape ended this frame.</summary>
    protected bool TryEndEscape()
    {
        if (Info.PathingStatus != PathingStatus.Pending)
        {
            Machine.SetState<DefaultState>();
            return true;
        }
        if (Info.Target == null || Vector3.Distance(Machine.transform.position, Info.Target.position) > Info.DistAttack + 1)
        {
            Info.PathingStatus = PathingStatus.Reached;
            return true;
        }
        return false;
    }
}