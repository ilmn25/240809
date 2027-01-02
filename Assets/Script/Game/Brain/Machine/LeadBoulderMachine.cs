public class LeadBoulderMachine : StructureMachine
{
    public static Info CreateInfo()
    {
        return new GatherableInfo()
        {
            Health = 70,
            Loot = ID.LeadBoulder,
            SfxHit = SfxID.HitMetal,
            SfxDestroy = SfxID.HitMetal,
            operationType = OperationType.Mining,
            SpawnsRubble = false,
        };
    }
}
