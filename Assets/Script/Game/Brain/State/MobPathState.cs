class MobPathState : MobState
{
    private readonly PathingTarget _target;

    protected MobPathState(PathingTarget target) => _target = target;

    public override void OnEnterState()
    {
        Module<PathingModule>().SetTarget(_target);
    }

    public override void OnUpdateState()
    {
        if (Info.PathingStatus != PathingStatus.Pending) Machine.SetState<DefaultState>();
    }
}
