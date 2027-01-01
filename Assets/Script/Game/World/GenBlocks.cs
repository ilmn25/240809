using System.Collections.Generic;
using UnityEngine;

/// <summary>Low-level block/entity writes shared by the world generators and set
/// piece pasting. These write straight to chunk data — no NavMap sync or map
/// refresh — because they run during generation, before the live world exists.
/// (For runtime edits use World.SetBlock, which keeps NavMap in sync.)</summary>
public static class GenBlocks
{
    /// <summary>The chunk containing a world position, or null when the position
    /// is out of bounds or its chunk isn't created.</summary>
    public static Chunk ChunkAt(World world, Vector3Int pos)
    {
        Chunk chunk = world[World.GetChunkCoordinate(pos)];
        return chunk == null || chunk == Chunk.Zero ? null : chunk;
    }

    /// <summary>Sets a raw block at a world position (no navmap/sync/refresh).</summary>
    public static void SetBlock(World world, Vector3Int pos, int blockID)
    {
        if (pos.x < 0 || pos.x >= world.Bounds.x ||
            pos.y < 0 || pos.y >= world.Bounds.y ||
            pos.z < 0 || pos.z >= world.Bounds.z) return;
        Chunk chunk = world[pos];
        if (chunk == null || chunk == Chunk.Zero) return;
        chunk[World.GetBlockCoordinate(pos)] = blockID;
    }

    public static void SetBlock(World world, int x, int y, int z, int blockID)
        => SetBlock(world, new Vector3Int(x, y, z), blockID);

    /// <summary>First air block directly above a solid block in the column, or -1.</summary>
    public static int FindSurfaceY(World world, int x, int z)
    {
        for (int y = world.Bounds.y - 1; y >= 1; y--)
        {
            Vector3Int block = new Vector3Int(x, y, z);
            Vector3Int chunkCoord = World.GetChunkCoordinate(block);
            Chunk chunk = world[chunkCoord];
            if (chunk == null || chunk == Chunk.Zero) continue;

            int localX = block.x - chunkCoord.x;
            int localY = block.y - chunkCoord.y;
            int localZ = block.z - chunkCoord.z;

            int below;
            if (localY == 0)
            {
                Vector3Int belowChunkCoord = chunkCoord - new Vector3Int(0, World.ChunkSize, 0);
                Chunk belowChunk = world[belowChunkCoord];
                if (belowChunk == null || belowChunk == Chunk.Zero) continue;
                below = belowChunk[localX, World.ChunkSize - 1, localZ];
            }
            else
            {
                below = chunk[localX, localY - 1, localZ];
            }

            if (chunk[localX, localY, localZ] == 0 && below != 0)
                return y;
        }
        return -1;
    }

    /// <summary>Adds a scatter entity to its chunk — see <see cref="Chunk.PlaceEntity"/>.</summary>
    public static void PlaceEntity(World world, Vector3Int cell, ID id)
    {
        if (id == ID.Null || cell.y < 0) return; // nothing to place / no valid surface
        ChunkAt(world, cell)?.PlaceEntity(id, cell);
    }

    /// <summary>True when a static entity or a loose item already fills <paramref name="cell"/>,
    /// taking each entity's footprint bounds into account, so new scatter never stacks on it.</summary>
    public static bool IsOccupied(World world, Vector3Int cell)
    {
        Chunk chunk = ChunkAt(world, cell);
        if (chunk == null) return true;
        return Contains(chunk.StaticEntity, cell) || Contains(chunk.DynamicEntity, cell);
    }

    private static bool Contains(List<Info> entities, Vector3Int cell)
    {
        foreach (Info entity in entities)
        {
            Entity definition = Entity.Dictionary[entity.id];
            Vector3Int bounds = Vector3Int.Max(Vector3Int.FloorToInt(definition.Bounds), Vector3Int.one);
            Vector3Int min = Entity.MinCell(definition, entity.position);
            if (cell.x >= min.x && cell.x < min.x + bounds.x &&
                cell.y >= min.y && cell.y < min.y + bounds.y &&
                cell.z >= min.z && cell.z < min.z + bounds.z) return true;
        }
        return false;
    }
}
