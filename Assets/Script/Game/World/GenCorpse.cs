using UnityEngine;

public static class GenCorpse
{
    private const int LootCount = 2;
    private const int LootAttempts = 8;

    private static readonly ID[] SkeletonLoot =
    {
        ID.CrudeHatchet, ID.CrudePickaxe, ID.Spear, ID.WoodenShield
    };

    public static void SpawnSkeleton(World world, Vector3Int cell, System.Random rng,
        System.Func<Vector3Int, bool> isFree = null)
    {
        GenBlocks.PlaceEntity(world, cell, ID.Skeleton);

        Vector3Int[] taken = new Vector3Int[LootCount];
        int takenCount = 0;

        for (int i = 0; i < LootCount; i++)
        {
            if (!TryPickLootCell(world, cell, rng, isFree, taken, takenCount, out Vector3Int lootCell)) continue;
            GenBlocks.PlaceEntity(world, lootCell, SkeletonLoot[rng.Next(SkeletonLoot.Length)]);
            taken[takenCount++] = lootCell;
        }
    }

    private static bool TryPickLootCell(World world, Vector3Int cell, System.Random rng,
        System.Func<Vector3Int, bool> isFree, Vector3Int[] taken, int takenCount, out Vector3Int lootCell)
    {
        for (int attempt = 0; attempt < LootAttempts; attempt++)
        {
            int x = cell.x + rng.Next(-1, 2);
            int z = cell.z + rng.Next(-1, 2);
            if (x < 1 || z < 1 || x >= world.Bounds.x - 1 || z >= world.Bounds.z - 1) continue;

            lootCell = new Vector3Int(x, cell.y, z);
            if (lootCell == cell) continue;
            if (isFree != null && !isFree(lootCell)) continue;
            if (System.Array.IndexOf(taken, lootCell, 0, takenCount) >= 0) continue;
            return true;
        }

        lootCell = default;
        return false;
    }
}
