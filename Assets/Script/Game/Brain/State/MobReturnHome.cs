using UnityEngine;

class MobReturnHome : MobState
{
    public override void OnEnterState()
    {
        PathingModule pathing = Module<PathingModule>();
        pathing.HomePosition = Module<GuardModule>().HomePosition;
        pathing.SetTarget(PathingTarget.Home);
    }

    public override void OnUpdateState()
    {
        if (Info.PathingStatus != PathingStatus.Pending || !Module<GuardModule>().IsBeyondLeash)
            Machine.SetState<DefaultState>();
    }
}
