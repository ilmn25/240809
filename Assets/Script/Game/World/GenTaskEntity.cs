using UnityEngine;

public class GenTaskEntity : IGenTask
{
    private static int _id;
    private static int _idForest;
    private static int _idStone;
    private static int _idGranite;
    private static int Dirt => _id == 0 ? Block.ConvertID(ID.GrassBlock) : _id;
    private static int Sand => _id == 0 ? Block.ConvertID(ID.SandBlock) : _id;
    private static int Forest => _idForest == 0 ? Block.ConvertID(ID.ForestBlock) : _idForest;
    private static int Stone => _idStone == 0 ? Block.ConvertID(ID.StoneBlock) : _idStone;
    private static int Granite => _idGranite == 0 ? Block.ConvertID(ID.GraniteBlock) : _idGranite;

    private const double DirtTreeChance = 0.0025;
    private const double DirtGrassChance = 0.08;
    private const double SurfaceChestChance = 0.0002;
    private const double SurfaceSkeletonChance = 0.0001;
    private const double SurfaceSlabChance = 0.0098;
    private const double SurfaceRockPileChance = 0.006;
    private const double SurfaceIronBoulderChance = 0.0015;
    private const double SurfaceLeadBoulderChance = 0.004;
    private const double SurfaceCoalBoulderChance = 0.006;
    private const double SurfaceSandStructureChance = 0.0098;
    private const double SurfaceMeteorChance = 0.0004;
    /// <summary>Chance per surface block to spawn a ground item.</summary>
    private const double GroundItemChance = 0.016;
    private const double StoneGroundItemChance = 0.03;
    private const double GroundItemMudChance = 0.15;
    private const double ForestGroundItemFlintChance = 0.15;
    private const double DirtGroundItemFlintChance = 0.40;

    // Dense forest generation
    private const double ForestTreeChance = 0.0625;
    private const double ForestGrassChance = 0.06;
    private const double ForestDeathcapChance = 0.00125;
    private const double ForestSpiderNestChance = 0.0008;
    private const double ForestHiveChance = 0.0003;
    private const double ForestChickenNestChance = 0.004;
    private const double ForestFallenTreeChance = 0.01;
    private const double ForestOysterShroomChance = 0.004;
    private const double ForestToadstoolChance = 0.002;
    private const double FlowerCHance = 0.009;
    private const double DirtScavTentChance = 0.0004;
    private const double DirtFallenTreeChance = 0.004;
    private const double DirtMudPileChance = 0.006;
    private const double DirtRockPileChance = 0.006;
    private const double DirtToadstoolChance = 0.003;
    private const double DirtCottonChance = 0.004;
    private const float PathScale = 0.02f;
    private const float PathWidth = 0.03f;

    /// <summary>Deterministic check for whether a world position lies on a clear path
    /// (a narrow winding band of Perlin noise) where no trees grow.</summary>
    private static bool IsOnPath(int x, int z, float pathOffset)
    {
        float noise = Mathf.PerlinNoise(x * PathScale + pathOffset, z * PathScale + pathOffset);
        return noise > 0.5f - PathWidth && noise < 0.5f + PathWidth;
    }

    private static ID PickMeadowFlower(System.Random rng)
    {
        double flower = rng.NextDouble();
        if (flower < 0.34) return ID.Orchids;
        if (flower < 0.67) return ID.Tulips;
        return ID.Daisies;
    }

    private void SpawnChunk(World world, Vector3Int currentCoordinate, Chunk currentChunk, Vector3Int spawn)
    {
        System.Random rng = Gen.CreateChunkRandom("Entity", currentCoordinate);
        float pathOffset = Gen.GetDeterministicOffset("ForestPath");

        // Structures placed by earlier world tasks (raider tent, headstone, outpost,
        // ...) live in chunk.StaticEntity and their loose items (corpse loot, ground
        // items) in chunk.DynamicEntity, neither of which is in the terrain Map, so the
        // surface scan below can't see them. Record how many static entities already
        // exist so we skip those cells and never spawn surface filler on top of them.
        int preexistingStatic = currentChunk.StaticEntity.Count;
        Chunk aboveChunk = world[currentCoordinate + new Vector3Int(0, World.ChunkSize, 0)];
        bool hasAbove = aboveChunk != null && aboveChunk != Chunk.Zero;
        int preexistingAbove = hasAbove ? aboveChunk.StaticEntity.Count : 0;

        for (int x = 0; x < World.ChunkSize; x++)
        {
            for (int y = 0; y < World.ChunkSize; y++)
            {
                for (int z = 0; z <  World.ChunkSize; z++)
                {
                    int aboveY = y + 1;
                    Chunk owner = aboveY < World.ChunkSize ? currentChunk : aboveChunk;
                    bool airAbove = owner == currentChunk
                        ? currentChunk[x, aboveY, z] == 0
                        : hasAbove && aboveChunk[x, 0, z] == 0;

                    if (currentChunk[x, y, z] != 0 && airAbove)
                    {
                        Vector3Int position = currentCoordinate + new Vector3Int(x, aboveY, z);

                        if (World.IsOutsideWorld(position.x, position.z))
                            continue;

                        if (Ship.ColumnInside(world, position.x, position.z))
                            continue;

                        int preexistingOwner = owner == currentChunk ? preexistingStatic : preexistingAbove;
                        if (HasEntity(owner, preexistingOwner, position))
                            continue;

                        // The spawn clearing (map centre) stays free of structures — no
                        // tents, spider nests, hives, chests, skeletons or meteors next to spawn.
                        bool spawnClearing = !GenTaskScatter.IsClearOfSpawn(spawn, position.x, position.z);

                        double roll = WorldSettings.DensityRoll(rng);
                        bool skeletonRoll = rng.NextDouble() < SurfaceSkeletonChance;
                        if (skeletonRoll && !spawnClearing)
                        {
                            GenCorpse.SpawnSkeleton(world, position, rng);
                            continue; // one structure per cell — skip the biome spawn
                        }
                        if (currentChunk[x, y, z] == Forest)
                        {
                            // Forest biome: dense trees, but never on the clear paths.
                            if (IsOnPath(position.x, position.z, pathOffset))
                                continue;

                            double chance = ForestTreeChance;
                            if (roll <= chance)
                            {
                                double treeRoll = rng.NextDouble();
                                ID treeID = treeRoll <= 0.7 ? ID.PineTree : treeRoll <= 0.95 ? ID.BirchTree : ID.OakTree;
                                owner.PlaceEntity(treeID, position);
                            }
                            else if (roll <= (chance += ForestGrassChance))
                            {
                                owner.PlaceEntity(ID.Grass, position);
                            }
                            else if (roll <= (chance += ForestDeathcapChance))
                            {
                                owner.PlaceEntity(ID.Deathcap, position);
                            }
                            else if (roll <= (chance += ForestOysterShroomChance))
                            {
                                owner.PlaceEntity(ID.OysterShrooms, position);
                            }
                            else if (roll <= (chance += ForestToadstoolChance))
                            {
                                owner.PlaceEntity(ID.Toadstool, position);
                            }
                            else if (roll <= (chance += ForestSpiderNestChance))
                            {
                                if (!spawnClearing) owner.PlaceEntity(ID.SpiderNest, position);
                            }
                            else if (roll <= (chance += ForestHiveChance))
                            {
                                if (!spawnClearing) owner.PlaceEntity(ID.Hive, position);
                            }
                            else if (roll <= (chance += ForestChickenNestChance))
                            {
                                if (!spawnClearing) owner.PlaceEntity(ID.ChickenNest, position);
                            }
                            else if (roll <= (chance += ForestFallenTreeChance))
                            {
                                owner.PlaceEntity(ID.FallenTree, position);
                            }
                            else if (WorldSettings.DensityRoll(rng) < GroundItemChance)
                            {
                                ID groundItem = PickGrassItem(rng, ForestGroundItemFlintChance);
                                if (groundItem != ID.Null)
                                    owner.PlaceEntity(groundItem, position);
                            }
                        }
                        else if (currentChunk[x, y, z] == Dirt)
                        {
                            double chance = DirtTreeChance;
                            if (roll <= chance)
                            {
                                ID treeID = rng.NextDouble() <= 0.8 ? ID.PineTree : ID.BirchTree;
                                owner.PlaceEntity(treeID, position);
                            }
                            else if (roll <= (chance += DirtGrassChance))
                            {
                                owner.PlaceEntity(ID.Grass, position);
                            }
                            else if (roll <= (chance += FlowerCHance))
                            {
                                owner.PlaceEntity(PickMeadowFlower(rng), position);
                            }
                            else if (roll <= (chance += DirtScavTentChance))
                            {
                                if (!spawnClearing) owner.PlaceEntity(ID.ScavTent, position);
                            }
                            else if (roll <= (chance += DirtFallenTreeChance))
                            {
                                owner.PlaceEntity(ID.FallenTree, position);
                            }
                            else if (roll <= (chance += DirtMudPileChance))
                            {
                                owner.PlaceEntity(ID.MudPile, position);
                            }
                            else if (roll <= (chance += DirtRockPileChance))
                            {
                                owner.PlaceEntity(ID.RockPile, position);
                            }
                            else if (roll <= (chance += DirtToadstoolChance))
                            {
                                owner.PlaceEntity(ID.Toadstool, position);
                            }
                            else if (roll <= (chance += DirtCottonChance))
                            {
                                owner.PlaceEntity(ID.Cotton, position);
                            }
                            else if (roll <= (chance += SurfaceSlabChance))
                            {
                                owner.PlaceEntity(ID.StoneBoulder, position);
                            }
                            else if (roll <= (chance += SurfaceMeteorChance))
                            {
                                if (!spawnClearing) owner.PlaceEntity(ID.Meteor, position);
                            }
                            else if (WorldSettings.DensityRoll(rng) < GroundItemChance)
                            {
                                ID groundItem = PickGrassItem(rng, DirtGroundItemFlintChance);
                                if (groundItem != ID.Null)
                                    owner.PlaceEntity(groundItem, position);
                            }
                        }
                        else
                        {
                            double chance = SurfaceChestChance;
                            bool isDesert = GenHelpBiome.GetBiomeType(position.x, position.z) == BiomeType.Desert;
                            if (roll <= chance)
                            {
                                if (!spawnClearing)
                                {
                                    ContainerInfo chest = (ContainerInfo)owner.PlaceEntity(ID.Chest, position);
                                    Loot.Gettable(ID.Chest).AddToContainer(chest.Storage);
                                }
                            } 
                            else if (isDesert && roll <= (chance += SurfaceSandStructureChance))
                            {
                                ID spawnID = rng.NextDouble() <= 0.5 ? ID.SandPile : ID.SandDebris;
                                owner.PlaceEntity(spawnID, position);
                            }
                            else if (!isDesert && roll <= (chance += SurfaceSlabChance))
                            {
                                owner.PlaceEntity(ID.StoneBoulder, position);
                            }
                            else
                            {
                                bool isRock = currentChunk[x, y, z] == Stone || currentChunk[x, y, z] == Granite;
                                // No structure on this cell — surface items only.
                                if (currentChunk[x, y, z] == Sand && WorldSettings.DensityRoll(rng) < GroundItemChance)
                                {
                                    ID groundItem = PickDesertItem(rng);
                                    if (groundItem != ID.Null)
                                        owner.PlaceEntity(groundItem, position);
                                }
                                else if (isRock && WorldSettings.DensityRoll(rng) < SurfaceRockPileChance)
                                {
                                    owner.PlaceEntity(ID.RockPile, position);
                                }
                                else if (isRock && WorldSettings.DensityRoll(rng) < SurfaceIronBoulderChance)
                                {
                                    owner.PlaceEntity(ID.IronBoulder, position);
                                }
                                else if (isRock && WorldSettings.DensityRoll(rng) < SurfaceCoalBoulderChance)
                                {
                                    owner.PlaceEntity(ID.CoalBoulder, position);
                                }
                                else if (isRock && WorldSettings.DensityRoll(rng) < SurfaceLeadBoulderChance)
                                {
                                    owner.PlaceEntity(ID.LeadBoulder, position);
                                }
                                else if (isRock && WorldSettings.DensityRoll(rng) < StoneGroundItemChance)
                                {
                                    ID groundItem = PickStoneItem(rng);
                                    if (groundItem != ID.Null)
                                        owner.PlaceEntity(groundItem, position);
                                }
                            }
                        }
                    }
                }
            }
        }
    }

    /// <summary>Runs entity spawning over every chunk AFTER all block tasks have
    /// finished for the whole world, so surface features sit on final terrain instead
    /// of terrain that later block tasks (mountains, voids, caves) will overwrite.</summary>
    public void RunWorld(World world)
    {
        for (int cx = 0; cx < world.Size.x; cx++)
            for (int cy = 0; cy < world.Size.y; cy++)
                for (int cz = 0; cz < world.Size.z; cz++)
                {
                    Vector3Int coord = new Vector3Int(cx * World.ChunkSize, cy * World.ChunkSize, cz * World.ChunkSize);
                    Chunk chunk = world[coord];
                    if (chunk == null || chunk == Chunk.Zero) continue;
                    SpawnChunk(world, coord, chunk, world.SpawnPoint);
                }
    }

    /// <summary>Desert items — spawn on sand surfaces.</summary>
    private static ID PickDesertItem(System.Random rng)
    {
        double roll = rng.NextDouble();
        double chance = 0;

        if ((chance += 0.10) > roll) return ID.Flint;
        if ((chance += 0.20) > roll) return ID.Shell;
        if ((chance += 0.12) > roll) return ID.Sand;
        return ID.Null;
    }

    /// <summary>Stone/granite items — flint-heavy.</summary>
    private static ID PickStoneItem(System.Random rng)
    {
        double roll = rng.NextDouble();
        double chance = 0;

        if ((chance += 0.55) > roll) return ID.Flint;
        if ((chance += 0.15) > roll) return ID.Gravel;
        if ((chance += 0.30) > roll) return ID.Sticks;
        return ID.Null;
    }

    private static ID PickGrassItem(System.Random rng, double flintChance)
    {
        double roll = rng.NextDouble();
        double chance = 0;

        if ((chance += 1 - GroundItemMudChance - flintChance) > roll) return ID.Sticks;
        if ((chance += GroundItemMudChance) > roll) return ID.Mud;
        if ((chance += flintChance) > roll) return ID.Flint;
        return ID.Null;
    }

    /// <summary>True if <paramref name="position"/> is already taken — by one of the first
    /// <paramref name="staticCount"/> static entities in the chunk (placed by an earlier gen
    /// task) or by any loose item in it (corpse loot, an earlier ground-item pass).</summary>
    private static bool HasEntity(Chunk chunk, int staticCount, Vector3Int position)
    {
        for (int i = 0; i < staticCount; i++)
            if (Vector3Int.FloorToInt(chunk.StaticEntity[i].position) == position)
                return true;

        foreach (Info entity in chunk.DynamicEntity)
            if (Vector3Int.FloorToInt(entity.position) == position)
                return true;

        return false;
    }
}