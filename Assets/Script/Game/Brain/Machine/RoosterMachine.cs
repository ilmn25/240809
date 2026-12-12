public class RoosterMachine : NestGuardMachine
{
    protected override int PounceCount => 2;

    protected override string BarkText => "cock-a-doodle-doo!";

    public static Info CreateInfo()
    {
        return new PassiveInfo()
        {
            HealthMax = 16,
            SpeedGround = 7,
            SpeedAir = 8,
            PathAir = 3,
            DistAttack = 3,
            DistAlert = 14,
            DistDisengage = 20,
            DistRoam = 3
        };
    }

    public override void OnUpdate() => GuardNest();
}
