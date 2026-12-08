/// <summary>A coal-rich boulder — mine it for fuel.</summary>
public class CoalBoulderMachine : StructureMachine
{
    public static Info CreateInfo()
    {
        return new SpriteStructureInfo()
        {
            Health = 60,
            Loot = ID.CoalBoulder,
            SfxHit = SfxID.HitMetal,
            SfxDestroy = SfxID.HitMetal,
            operationType = OperationType.Mining,
            SpawnsRubble = false,
        };
    }
}
