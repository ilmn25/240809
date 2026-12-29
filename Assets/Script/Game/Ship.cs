using System.Collections.Generic;
using UnityEngine;

public static class Ship
{
    public const int BaseSide = 6;
    public const int MaxLevel = 4;

    public static int Side => BaseSide + (DiveMeta.Inst?.ShipLevel ?? 0);

    public static Vector3Int Origin(Vector3Int spawn, int side, int floorY) =>
        new Vector3Int(spawn.x - side / 2, floorY, spawn.z - side / 2);

    public static bool ColumnInside(int x, int z)
    {
        if (Save.Inst == null || Save.Inst.shipSide <= 0) return false;
        Vector3Int origin = Save.Inst.shipOrigin;
        int side = Save.Inst.shipSide;
        return x >= origin.x && x < origin.x + side && z >= origin.z && z < origin.z + side;
    }

    public static void Build(World world)
    {
        Vector3Int spawn = world.SpawnPoint;
        int floorY = GenBlocks.FindSurfaceY(world, spawn.x, spawn.z);
        if (floorY < 0) return;

        int side = Side;
        Vector3Int origin = Origin(spawn, side, floorY);
        int floorBlock = Block.ConvertID(ID.ShipFloor);
        int topY = floorY + 1;
        for (int x = 0; x < side; x++)
            for (int z = 0; z < side; z++)
            {
                GenBlocks.SetBlock(world, origin.x + x, floorY, origin.z + z, floorBlock);
                GenBlocks.SetBlock(world, origin.x + x, topY, origin.z + z, 0);
            }

        if (Save.Inst != null)
        {
            Save.Inst.shipOrigin = origin;
            Save.Inst.shipSide = side;
        }

        int bellX = origin.x + (side - 2) / 2;
        int bellZ = origin.z + (side - 2) / 2;
        GenBlocks.PlaceEntity(world, new Vector3Int(bellX, topY, bellZ), ID.DivingBell);
        GenBlocks.PlaceEntity(world, new Vector3Int(bellX + 2, topY, bellZ), ID.ShipComputer);
        Restore(world, spawn, floorY, origin, side, bellX, bellZ);
    }

    private static void Restore(World world, Vector3Int spawn, int floorY, Vector3Int origin, int side, int bellX, int bellZ)
    {
        List<Info> stored = DiveMeta.Inst?.ShipStructures;
        if (stored == null) return;

        Vector3 anchor = new Vector3(spawn.x, floorY, spawn.z);
        foreach (Info entry in stored)
        {
            if (entry == null) continue;
            Vector3 position = anchor + entry.position;
            Vector3Int cell = Vector3Int.FloorToInt(position);
            if (cell.x < origin.x || cell.x >= origin.x + side || cell.z < origin.z || cell.z >= origin.z + side) continue;
            if (cell.y < origin.y + 1) continue;
            if (cell.x >= bellX && cell.x <= bellX + 2 && cell.z >= bellZ && cell.z <= bellZ + 1) continue;
            Chunk chunk = GenBlocks.ChunkAt(world, cell);
            if (chunk == null) continue;
            Info copy = Clone(entry);
            copy.position = position;
            (copy is ItemInfo ? chunk.DynamicEntity : chunk.StaticEntity).Add(copy);
        }
    }

    public static void Capture()
    {
        if (!Helper.IsHost() || Save.Inst == null || DiveMeta.Inst == null) return;
        if (Save.Inst.shipSide <= 0) return;
        if (!Save.Inst.worlds.TryGetValue(GenType.Abyss, out World world)) return;

        Vector3Int origin = Save.Inst.shipOrigin;
        int side = Save.Inst.shipSide;
        Vector3 anchor = new Vector3(world.SpawnPoint.x, origin.y, world.SpawnPoint.z);

        EntityStaticLoad.SnapshotActiveToChunks();

        List<Info> captured = new List<Info>();
        HashSet<string> seen = new HashSet<string>();
        void Consider(Info info)
        {
            if (info == null || !seen.Add(info.uid)) return;
            if (info.id == ID.DivingBell || info.id == ID.ShipComputer || info is BlockInfo) return;
            if (info is not (StructureInfo or ItemInfo)) return;
            if (info is ItemInfo itemInfo && !itemInfo.Persists) return;
            Vector3Int cell = Vector3Int.FloorToInt(info.position);
            if (cell.x < origin.x || cell.x >= origin.x + side || cell.z < origin.z || cell.z >= origin.z + side) return;
            if (cell.y < origin.y + 1) return;
            Info copy = Clone(info);
            copy.position -= anchor;
            captured.Add(copy);
        }

        Vector3Int minChunk = World.GetChunkCoordinate(new Vector3(origin.x, origin.y, origin.z));
        Vector3Int maxChunk = World.GetChunkCoordinate(new Vector3(origin.x + side - 1, origin.y + World.ChunkSize, origin.z + side - 1));
        for (int cx = minChunk.x; cx <= maxChunk.x; cx += World.ChunkSize)
            for (int cy = minChunk.y; cy <= maxChunk.y; cy += World.ChunkSize)
                for (int cz = minChunk.z; cz <= maxChunk.z; cz += World.ChunkSize)
                {
                    Chunk chunk = world[new Vector3Int(cx, cy, cz)];
                    if (chunk == null || chunk == Chunk.Zero) continue;
                    foreach (Info info in chunk.StaticEntity) Consider(info);
                    foreach (Info info in chunk.DynamicEntity) Consider(info);
                }

        foreach (EntityMachine machine in EntityItemLoad.ActiveEntities)
            if (machine?.Info != null) Consider(machine.Info);

        DiveMeta.Inst.ShipStructures = captured;
        DiveMeta.Save();
    }

    private static Info Clone(Info info) => Helper.DeserializeObject<Info>(Helper.SerializeObject(info));
}
