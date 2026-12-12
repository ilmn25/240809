public class ToolRackMachine : ChestMachine
{
    private const int Slots = 9;

    public static Info CreateInfo()
    {
        return new ContainerInfo
        {
            Health = 400,
            Loot = ID.ToolRack,
            SfxHit = SfxID.HitStone,
            SfxDestroy = SfxID.HitStone,
            Storage = new ToolRackStorage(Slots),
        };
    }
}

[System.Serializable]
public class ToolRackStorage : Storage
{
    public ToolRackStorage(int size) : base(size) { }

    public override bool Accepts(ItemSlot slot) =>
        slot.isEmpty() || slot.Info?.Type == ItemType.Tool;
}
