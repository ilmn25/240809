/// <summary>Charred rubble left behind when a wooden structure burns out. Harvested in one hit for gravel.</summary>
public class CharredRubbleMachine : HarvestableMachine
{
    public static new Info CreateInfo()
    {
        return new HarvestableInfo()
        {
            Health = 1,
            SfxHit = SfxID.HitStone,
            SfxDestroy = SfxID.HitStone,
        };
    }
}
