using System.Collections.Generic;
using UnityEngine;

public static class GenCorpse
{
    private const int LootCount = 2;
    private const int LootSpread = 1;
    private const int LootMaxHeightDelta = 2;

    private static readonly ID[] SkeletonLoot =
    {
        ID.CrudeHatchet, ID.CrudePickaxe, ID.Spear, ID.WoodenShield
    };

    public static void SpawnSkeleton(World world, Vector3Int cell, System.Random rng)
    {
        GenBlocks.PlaceEntity(world, cell, ID.Skeleton);

        List<Vector3Int> lootCells = LootCells(world, cell);
        for (int i = 0; i < LootCount && lootCells.Count > 0; i++)
        {
            int index = rng.Next(lootCells.Count);
            GenBlocks.PlaceEntity(world, lootCells[index], SkeletonLoot[rng.Next(SkeletonLoot.Length)]);
            lootCells.RemoveAt(index);
        }
    }

    /// <summary>The free surface cells of the eight neighbouring columns a tool can lie on:
    /// each column's own surface air cell (never the corpse's height, which can be inside the
    /// ground or floating), near the corpse's level, off the ship pad and not already taken.</summary>
    private static List<Vector3Int> LootCells(World world, Vector3Int cell)
    {
        List<Vector3Int> cells = new List<Vector3Int>();
        for (int dx = -LootSpread; dx <= LootSpread; dx++)
        {
            for (int dz = -LootSpread; dz <= LootSpread; dz++)
            {
                if (dx == 0 && dz == 0) continue;

                int x = cell.x + dx;
                int z = cell.z + dz;
                if (x < 1 || z < 1 || x >= world.Bounds.x - 1 || z >= world.Bounds.z - 1) continue;
                if (Ship.ColumnInside(world, x, z)) continue;

                int y = GenBlocks.FindSurfaceY(world, x, z);
                if (y < 0 || Mathf.Abs(y - cell.y) > LootMaxHeightDelta) continue;

                Vector3Int lootCell = new Vector3Int(x, y, z);
                if (GenBlocks.IsOccupied(world, lootCell)) continue;
                cells.Add(lootCell);
            }
        }
        return cells;
    }
}
