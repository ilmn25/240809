using UnityEngine;

public class GenTaskSpawnGarden : GenTaskScatter
{
    public const int GardenRadius = 8;

    private const int CorpseCount = 3;

    private static readonly (double Weight, int FadeRadius, System.Func<System.Random, ID> Pick)[] Decor =
    {
        (45, GardenRadius, _ => ID.Grass),
        (35, GardenRadius - 1, PickFlower),
        (10, 4, _ => ID.FallenTree),
        (10, 4, _ => ID.MudPile),
        (5, 4, _ => ID.Cotton),
    };
    public override void RunWorld(World world)
    {
        System.Random rng = Gen.CreateWorldRandom("SpawnGarden");
        Vector3Int spawn = world.SpawnPoint;

        // Corpses first, so the decoration pass treats their cells and their loot as taken.
        PlaceCorpses(world, rng, spawn);

        ForEachColumnAround(spawn, GardenRadius, (x, z) =>
        {
            if (Ship.ColumnInside(world, x, z)) return;
            if (!TrySurfaceCell(world, x, z, out Vector3Int cell)) return;
            if (IsOccupied(world, cell)) return;

            float distance = Vector2.Distance(new Vector2(x, z), new Vector2(spawn.x, spawn.z));
            GenBlocks.PlaceEntity(world, cell, PickDecoration(rng, distance));
        });
    }

    private static void PlaceCorpses(World world, System.Random rng, Vector3Int spawn)
    {
        for (int i = 0; i < CorpseCount; i++)
        {
            float baseAngle = (float)i / CorpseCount * Mathf.PI * 2f;
            for (int attempt = 0; attempt < 8; attempt++)
            {
                float angle = baseAngle + (float)(rng.NextDouble() - 0.5) * 0.8f;
                int x = spawn.x + Mathf.RoundToInt(Mathf.Cos(angle) * GardenRadius);
                int z = spawn.z + Mathf.RoundToInt(Mathf.Sin(angle) * GardenRadius);
                if (Ship.ColumnInside(world, x, z)) continue;
                if (!TrySurfaceCell(world, x, z, out Vector3Int cell)) continue;
                if (IsOccupied(world, cell)) continue;

                GenCorpse.SpawnSkeleton(world, cell, rng, lootCell => !IsOccupied(world, lootCell));
                break;
            }
        }
    }
    private static ID PickDecoration(System.Random rng, float distance)
    {
        double total = 0;
        foreach (var entry in Decor) total += entry.Weight;

        double roll = rng.NextDouble() * total;
        foreach (var entry in Decor)
        {
            if (roll < entry.Weight)
                return rng.NextDouble() < DensityAt(distance, entry.FadeRadius)
                    ? entry.Pick(rng)
                    : ID.Null;
            roll -= entry.Weight;
        }
        return ID.Null;
    }
    private static double DensityAt(float distance, int fadeRadius)
    {
        if (distance >= fadeRadius) return 0;
        float t = distance / fadeRadius;
        return 1 - t * t;
    }

    private static ID PickFlower(System.Random rng)
    {
        double flower = rng.NextDouble();
        if (flower < 0.34) return ID.Orchids;
        if (flower < 0.67) return ID.Tulips;
        return ID.Daisies;
    }
}
