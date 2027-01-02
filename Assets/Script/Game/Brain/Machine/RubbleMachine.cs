/// <summary>Rubble left behind when a structure is broken. Harvested in one hit for gravel.</summary>
public class RubbleMachine : HarvestableMachine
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
