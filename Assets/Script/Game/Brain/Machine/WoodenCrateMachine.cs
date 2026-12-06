public class WoodenCrateMachine : ChestMachine
{
    public static Info CreateInfo()
    {
        return new ContainerInfo
        {
            Health = 250,
            Loot = ID.WoodenCrate,
            SfxHit = SfxID.HitStone,
            SfxDestroy = SfxID.HitStone,
            Storage = new Storage(9),
        };
    }
}
