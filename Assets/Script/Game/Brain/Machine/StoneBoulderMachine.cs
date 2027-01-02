public class StoneBoulderMachine : StructureMachine
{
    public static Info CreateInfo()
    {
        return new GatherableInfo() {
            Health = 40,
            Loot = ID.StoneBoulder,
            SfxHit = SfxID.HitMetal,
            SfxDestroy = SfxID.HitMetal,
            operationType = OperationType.Mining,
            SpawnsRubble = false,
        }; 
    }
}
