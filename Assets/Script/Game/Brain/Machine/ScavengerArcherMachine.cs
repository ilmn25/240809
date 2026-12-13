/// <summary>A hungry scavenger picking at close range with a longbow — a raider's
/// poorer cousin: less health, shorter reach and few arrows before reloading.</summary>
public class ScavengerArcherMachine : ScoutMachine
{
    protected override ID RangedWeapon => ID.LongBow;
    protected override int AmmoMax => 2;
    protected override float KeepAwayRange => 4f;

    public static new Info CreateInfo()
    {
        return new EnemyInfo
        {
            HealthMax = 6,
            SpeedGround = 4,
            DistAttack = 9,
            DistAlert = 6,
            DistDisengage = 12,
            DistRoam = 6,
            CharSprite = ID.Raider,
        };
    }
}
