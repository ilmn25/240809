class MobEvade : MobPathState {
    public MobEvade() : base(PathingTarget.Evade) { }

    public override void OnUpdateState()
    {
        Info.Direction.y = 0.5f;
        base.OnUpdateState();
    }
}