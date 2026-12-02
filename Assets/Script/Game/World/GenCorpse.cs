using UnityEngine;

public static class GenCorpse
{
    private const int LootRadius = 1;

    public static void SpawnSkeleton(World world, Vector3Int cell, System.Random rng,
        System.Func<Vector3Int, bool> isFree = null)
    {
        GenBlocks.PlaceEntity(world, cell, ID.Skeleton);

        int x = cell.x + rng.Next(-LootRadius, LootRadius + 1);
        int z = cell.z + rng.Next(-LootRadius, LootRadius + 1);
        if (x < 1 || z < 1 || x >= world.Bounds.x - 1 || z >= world.Bounds.z - 1) return;

        Vector3Int lootCell = new Vector3Int(x, cell.y, z);
        if (lootCell == cell) return;
        if (isFree != null && !isFree(lootCell)) return;

        GenBlocks.PlaceEntity(world, lootCell, PickSkeletonLoot(rng));
    }

    private static ID PickSkeletonLoot(System.Random rng)
    {
        double roll = rng.NextDouble();
        double chance = 0;
        if ((chance += 0.25) > roll) return ID.CrudeHatchet;
        if ((chance += 0.25) > roll) return ID.CrudePickaxe;
        if ((chance += 0.18) > roll) return ID.Spear;
        if ((chance += 0.18) > roll) return ID.WoodenShield;
        return ID.Torch;
    }
}
