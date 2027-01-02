using System;
using System.Collections.Generic;
using UnityEngine;
 
[Serializable]
public class World
{
    public delegate void Vector3IntEvent(Vector3Int position);
    public static event Vector3IntEvent MapUpdated;  
    public const int ChunkSize = 15;

    private static readonly Dictionary<GenType, World> Cache = new();
    public static World Inst => Save.Inst == null ? null : Get(Save.Inst.current);
    /// <summary>Home waters: the ship hub and the starting port share every hub rule
    /// (saving, terminal, calm weather, no wildlife). Use <see cref="IsPort"/> to
    /// tell the dock apart from the ship.</summary>
    public static bool IsHub => Save.Inst != null && Save.Inst.current is GenType.Ship or GenType.Port;
    public static bool IsPort => Save.Inst != null && Save.Inst.current == GenType.Port;

    public static World Get(GenType type)
    {
        if (!Cache.TryGetValue(type, out World world) || world == null)
        {
            world = new World(type);
            Cache[type] = world;
        }
        return world;
    }

    public static void Reset(GenType type) => Cache[type] = new World(type);

    public static void Adopt(World world) => Cache[world.GenType] = world;

    public static void Clear() => Cache.Clear();
 
    public GenType GenType;
    public int Seed;
    public Vector3Int SpawnPoint;
    public Vector3Int ShipOrigin;
    public int ShipSide;
    private Chunk[] _chunks; 
    public readonly Vector3Int Size;
    public readonly Vector3Int Bounds;
    /// <summary>Per-world 2D map state (explored fog, markers, texture).</summary>
    public WorldMap Map;


    public World(GenType genType)
    {
        GenType = genType; 
        Seed = UnityEngine.Random.Range(1, 1000000);
        Size = Gen.Dictionary[genType].GetSize();
        Bounds = new Vector3Int(Size.x * ChunkSize, Size.y * ChunkSize, Size.z * ChunkSize);
        SpawnPoint = Gen.Dictionary[genType].GetSpawnPoint();
        _chunks = new Chunk[Size.x * Size.y * Size.z];
        Map = new WorldMap { Explored = new byte[Bounds.x * Bounds.z] };
    }

    /// <summary>
    /// Populates NavMap for every chunk in this world.
    /// NavMap must already be initialized for the correct world bounds.
    /// </summary>
    public void PopulateNavMap()
    {
        for (int cx = 0; cx < Size.x; cx++)
            for (int cy = 0; cy < Size.y; cy++)
                for (int cz = 0; cz < Size.z; cz++)
                    NavMap.SetChunk(new Vector3Int(cx * ChunkSize, cy * ChunkSize, cz * ChunkSize));
    }

    public static void UnloadWorld()
    {   

        Questmaster.Reset(); // drop the active quest so kill quests stop listening
        EntityDynamicLoad.UnloadWorld();
        EntityItemLoad.UnloadWorld();
        EntityStaticLoad.UnloadWorld();
        MapLoad.UnloadMap(); 
    }

    public static void LoadWorld()
    { 
        EntityDynamicLoad.OnChunkTraverse();
        EntityItemLoad.OnChunkTraverse();
        MapLoad.OnChunkTraverse();
    }

    private int GetIndex(int chunkX, int chunkY, int chunkZ)
    {
        return chunkX + Size.x * (chunkY + Size.y * chunkZ);
    }

    private bool IsInRange(int chunkX, int chunkY, int chunkZ)
    {
        return chunkX >= 0 && chunkX < Size.x &&
               chunkY >= 0 && chunkY < Size.y &&
               chunkZ >= 0 && chunkZ < Size.z;
    }

    public Chunk this[Vector3Int position]
    {
        get
        {
            position /= ChunkSize;
            if (IsInRange(position.x, position.y, position.z))
                return _chunks[GetIndex(position.x, position.y, position.z)];
            return Chunk.Zero;  
        }
        set
        {
            position /= ChunkSize;
            if (IsInRange(position.x, position.y, position.z))
                _chunks[GetIndex(position.x, position.y, position.z)] = value;
            else
                throw new IndexOutOfRangeException("Coordinates are out of bounds.");
        }
    }

    public Chunk this[int x, int y, int z]
    {
        get
        {
            int chunkX = x / ChunkSize;
            int chunkY = y / ChunkSize;
            int chunkZ = z / ChunkSize;

            if (IsInRange(chunkX, chunkY, chunkZ))
                return _chunks[GetIndex(chunkX, chunkY, chunkZ)];
            return Chunk.Zero; 
        }
        set
        {
            int chunkX = x / ChunkSize;
            int chunkY = y / ChunkSize;
            int chunkZ = z / ChunkSize;

            if (IsInRange(chunkX, chunkY, chunkZ))
                _chunks[GetIndex(chunkX, chunkY, chunkZ)] = value;
            else
                throw new IndexOutOfRangeException("Coordinates are out of bounds.");
        }
    }
    
    public static bool IsInWorldBounds(Vector3 worldPosition)
    {
        return worldPosition.x < Inst.Bounds.x && worldPosition.x >= 0 &&
               worldPosition.y < Inst.Bounds.y && worldPosition.y >= 0 &&
               worldPosition.z < Inst.Bounds.z && worldPosition.z >= 0;
    }

    public static bool IsInWorldBounds(int x, int y, int z)
    {
        if (x < Inst.Bounds.x && x >= 0 &&
            y < Inst.Bounds.y && y >= 0 &&
            z < Inst.Bounds.z && z >= 0)
            return true;
        return false;
    }

    public static bool IsOutsideWorld(int x, int z)
        => Inst.GenType == GenType.Abyss && GenHelpBiome.GetBiomeType(x, z) == BiomeType.Void;

    public static Vector3Int GetChunkCoordinate(Vector3 coordinate) 
    {
        Vector3Int chunkPosition = new Vector3Int(
            (int)Mathf.Floor(coordinate.x / ChunkSize) * ChunkSize, 
            (int)Mathf.Floor(coordinate.y / ChunkSize) * ChunkSize, 
            (int)Mathf.Floor(coordinate.z / ChunkSize) * ChunkSize);
        return chunkPosition;
    }

    public static Vector3Int GetBlockCoordinate(Vector3 coordinate) 
    {
        Vector3Int chunkPosition = GetChunkCoordinate(coordinate);

        Vector3 blockPositionInChunk = new Vector3(
            coordinate.x - chunkPosition.x, 
            coordinate.y - chunkPosition.y, 
            coordinate.z - chunkPosition.z);

        return Vector3Int.FloorToInt(blockPositionInChunk);
    } 
 
    public static int GetBlock(Vector3Int coordinate) //0 = empty, 1 = block, error = out of bounds
    { 
        return Inst[GetChunkCoordinate(coordinate)][GetBlockCoordinate(coordinate)];
    }

    public static void SetBlock(Vector3Int coordinate, int blockID = 0)
    {
        Vector3Int blockCoordinate = GetBlockCoordinate(coordinate);
        Vector3Int chunkCoordinate = GetChunkCoordinate(coordinate);
         
        Inst[chunkCoordinate][blockCoordinate] = blockID;
        if (blockID == 0) BlockInfo.ClearAt(coordinate);
        BlockDamage.Clear(coordinate);
        byte navValue = blockID == 0 ? NavMap.Air : NavMap.Block;
        NavMap.Set(coordinate, navValue);
        NavMapSync.BroadcastBlockUpdate(coordinate, navValue);
        BlockSync.OnBlockChanged(coordinate, blockID);
        if (blockID != 0 && Block.GetBlock(blockID) != null)
            PlacementEffect.Block(coordinate, Block.ConvertID(blockID));
        
        MapUpdated?.Invoke(coordinate);
        
        MapLoad.RefreshExistingChunk(chunkCoordinate); // Refresh on screen
        if (blockCoordinate.x != 0 && blockCoordinate.x != ChunkSize - 1 &&
            blockCoordinate.y != 0 && blockCoordinate.y != ChunkSize - 1 &&
            blockCoordinate.z != 0 && blockCoordinate.z != ChunkSize - 1)
            return;
        
        // X-axis checks
        if (blockCoordinate.x == 0)
            MapLoad.RefreshExistingChunk(Helper.AddToVector(chunkCoordinate, -ChunkSize, 0, 0));
        else if (blockCoordinate.x == ChunkSize - 1)
            MapLoad.RefreshExistingChunk(Helper.AddToVector(chunkCoordinate, ChunkSize, 0, 0));

        // Y-axis checks
        if (blockCoordinate.y == 0)
            MapLoad.RefreshExistingChunk(Helper.AddToVector(chunkCoordinate, 0, -ChunkSize, 0));
        else if (blockCoordinate.y == ChunkSize - 1)
            MapLoad.RefreshExistingChunk(Helper.AddToVector(chunkCoordinate, 0, ChunkSize, 0));

        // Z-axis checks
        if (blockCoordinate.z == 0)
            MapLoad.RefreshExistingChunk(Helper.AddToVector(chunkCoordinate, 0, 0, -ChunkSize));
        else if (blockCoordinate.z == ChunkSize - 1)
            MapLoad.RefreshExistingChunk(Helper.AddToVector(chunkCoordinate, 0, 0, ChunkSize));

        // Edge and Corner checks on X, Y, and Z axes
        if (blockCoordinate.x == 0 && blockCoordinate.y == 0 && blockCoordinate.z == 0)
            MapLoad.RefreshExistingChunk(Helper.AddToVector(chunkCoordinate, -ChunkSize, -ChunkSize, -ChunkSize));
        else if (blockCoordinate.x == 0 && blockCoordinate.y == 0 && blockCoordinate.z == ChunkSize - 1)
            MapLoad.RefreshExistingChunk(Helper.AddToVector(chunkCoordinate, -ChunkSize, -ChunkSize, ChunkSize));
        else if (blockCoordinate.x == 0 && blockCoordinate.y == ChunkSize - 1 && blockCoordinate.z == 0)
            MapLoad.RefreshExistingChunk(Helper.AddToVector(chunkCoordinate, -ChunkSize, ChunkSize, -ChunkSize));
        else if (blockCoordinate.x == 0 && blockCoordinate.y == ChunkSize - 1 && blockCoordinate.z == ChunkSize - 1)
            MapLoad.RefreshExistingChunk(Helper.AddToVector(chunkCoordinate, -ChunkSize, ChunkSize, ChunkSize));
        else if (blockCoordinate.x == ChunkSize - 1 && blockCoordinate.y == 0 && blockCoordinate.z == 0)
            MapLoad.RefreshExistingChunk(Helper.AddToVector(chunkCoordinate, ChunkSize, -ChunkSize, -ChunkSize));
        else if (blockCoordinate.x == ChunkSize - 1 && blockCoordinate.y == 0 && blockCoordinate.z == ChunkSize - 1)
            MapLoad.RefreshExistingChunk(Helper.AddToVector(chunkCoordinate, ChunkSize, -ChunkSize, ChunkSize));
        else if (blockCoordinate.x == ChunkSize - 1 && blockCoordinate.y == ChunkSize - 1 && blockCoordinate.z == 0)
            MapLoad.RefreshExistingChunk(Helper.AddToVector(chunkCoordinate, ChunkSize, ChunkSize, -ChunkSize));
        else if (blockCoordinate.x == ChunkSize - 1 && blockCoordinate.y == ChunkSize - 1 && blockCoordinate.z == ChunkSize - 1)
            MapLoad.RefreshExistingChunk(Helper.AddToVector(chunkCoordinate, ChunkSize, ChunkSize, ChunkSize));

        // Edge checks along X, Y, and Z axes
        if (blockCoordinate.x == 0 && blockCoordinate.y == 0)
            MapLoad.RefreshExistingChunk(Helper.AddToVector(chunkCoordinate, -ChunkSize, -ChunkSize, 0));
        else if (blockCoordinate.x == 0 && blockCoordinate.z == 0)
            MapLoad.RefreshExistingChunk(Helper.AddToVector(chunkCoordinate, -ChunkSize, 0, -ChunkSize));
        else if (blockCoordinate.y == 0 && blockCoordinate.z == 0)
            MapLoad.RefreshExistingChunk(Helper.AddToVector(chunkCoordinate, 0, -ChunkSize, -ChunkSize));
        else if (blockCoordinate.x == ChunkSize - 1 && blockCoordinate.y == 0)
            MapLoad.RefreshExistingChunk(Helper.AddToVector(chunkCoordinate, ChunkSize, -ChunkSize, 0));
        else if (blockCoordinate.x == ChunkSize - 1 && blockCoordinate.z == 0)
            MapLoad.RefreshExistingChunk(Helper.AddToVector(chunkCoordinate, ChunkSize, 0, -ChunkSize));
        else if (blockCoordinate.y == ChunkSize - 1 && blockCoordinate.z == 0)
            MapLoad.RefreshExistingChunk(Helper.AddToVector(chunkCoordinate, 0, ChunkSize, -ChunkSize));
        else if (blockCoordinate.x == 0 && blockCoordinate.y == ChunkSize - 1)
            MapLoad.RefreshExistingChunk(Helper.AddToVector(chunkCoordinate, -ChunkSize, ChunkSize, 0));
        else if (blockCoordinate.x == 0 && blockCoordinate.z == ChunkSize - 1)
            MapLoad.RefreshExistingChunk(Helper.AddToVector(chunkCoordinate, -ChunkSize, 0, ChunkSize));
        else if (blockCoordinate.y == 0 && blockCoordinate.z == ChunkSize - 1)
            MapLoad.RefreshExistingChunk(Helper.AddToVector(chunkCoordinate, 0, -ChunkSize, ChunkSize));
        else if (blockCoordinate.x == ChunkSize - 1 && blockCoordinate.y == ChunkSize - 1)
            MapLoad.RefreshExistingChunk(Helper.AddToVector(chunkCoordinate, ChunkSize, ChunkSize, 0));
        else if (blockCoordinate.x == ChunkSize - 1 && blockCoordinate.z == ChunkSize - 1)
            MapLoad.RefreshExistingChunk(Helper.AddToVector(chunkCoordinate, ChunkSize, 0, ChunkSize));
        else if (blockCoordinate.y == ChunkSize - 1 && blockCoordinate.z == ChunkSize - 1)
            MapLoad.RefreshExistingChunk(Helper.AddToVector(chunkCoordinate, 0, ChunkSize, ChunkSize));
 
    }
 
}