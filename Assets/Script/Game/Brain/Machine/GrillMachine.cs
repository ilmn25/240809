public class GrillMachine: CraftingMachine
{
    protected override bool GlowsWhenCrafting => true;

    public static Info CreateInfo()
    {
        return CraftInfo.CreateStructureInfo(ID.Grill, 500, SfxID.HitStone, SfxID.HitStone);
    }
}
