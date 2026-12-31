using UnityEngine;

public class GenTaskCrashedBell : GenTaskScatter
{
    private const int Size = 2;
    private const int MaxSpread = 2;

    public override void RunWorld(World world)
    {
        System.Random rng = Gen.CreateWorldRandom("CrashedBell");
        Vector3Int column = PickGrassColumn(world, rng, 40, Size,
            (x, z) => FindFootprintSurface(world, x, z, Size, MaxSpread) >= 0);
        if (column.x < 0) return;

        int surfaceY = FindFootprintSurface(world, column.x, column.z, Size, MaxSpread);
        if (surfaceY < 0) return;
        GenBlocks.PlaceEntity(world, new Vector3Int(column.x, surfaceY, column.z), ID.CrashedBell);
    }
}
