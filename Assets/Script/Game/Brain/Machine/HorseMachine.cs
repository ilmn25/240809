/// <summary>A pet horse: the same companion as the dog, but a far stronger puller — it
/// loses much less pace to a heavy wagon train.</summary>
public class HorseMachine : PetMachine
{
    public override float PullPower => 5f;

    public static new Info CreateInfo()
    {
        return new PassiveInfo
        {
            HealthMax = 40,
            SpeedGround = 11,
            SpeedAir = 11,
            DistAttack = 2,
            DistAlert = 7,
            DistFollow = 1.5f,
            targetHitboxType = HitboxType.Enemy,
            CharSprite = ID.Horse,
            IsPet = true,
        };
    }
}
