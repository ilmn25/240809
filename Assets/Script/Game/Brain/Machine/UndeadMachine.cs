public class UndeadMachine : HostileMeleeMachine
{
    private const float RiseDepth = 2.5f;
    private const float RiseSpeed = 0.9f;

    public override void OnStart()
    {
        base.OnStart();
        SnapToSurface();
        AddState(new MobRise(RiseDepth, RiseSpeed));
        SetState<MobRise>();
    }
}
