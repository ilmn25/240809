using System.Collections.Generic;
using UnityEngine;

/// <summary>The diving-bell ship: an unbreakable floor pad at the spawn point carrying the
/// bell and the ship terminal. Structures and loose items resting on the pad are snapshotted
/// into <see cref="Save.shipStructures"/> and restored on the next landing.</summary>
public static class Ship
{
    public const int BaseSide = 6;
    public const int MaxLevel = 4;

    private const int BellSize = 2;
    private const int SidePerLevel = 2;
    public const int HubBellCount = 3;
    public const int HubBellCenterIndex = HubBellCount / 2;

    public static int Side => BaseSide + SidePerLevel * (Save.Inst?.ShipLevel ?? 0);

    private readonly struct Layout
    {
        public readonly Vector3Int Origin;
        public readonly int Side;

        public Layout(Vector3Int origin, int side)
        {
            Origin = origin;
            Side = side;
        }

        public int FloorY => Origin.y;
        public int TopY => Origin.y + 1;
        public Vector3 Anchor => new Vector3(Origin.x + Side / 2f, FloorY, Origin.z + Side / 2f);
        public Vector3Int BellCell => new Vector3Int(Origin.x + (Side - BellSize) / 2, TopY, Origin.z + (Side - BellSize) / 2);
        public Vector3Int BroadcastBellCell => new Vector3Int(Origin.x + Side, TopY + 1, Origin.z + (Side - BellSize) / 2);
        public Vector3Int HubCollectionBellCell(int index) => new Vector3Int(Origin.x - BellSize, TopY + 1, Origin.z + (Side - BellSize * HubBellCount) / 2 + index * BellSize);

        public bool ContainsColumn(int x, int z) =>
            x >= Origin.x && x < Origin.x + Side && z >= Origin.z && z < Origin.z + Side;

        public bool Contains(Vector3Int cell) => cell.y >= TopY && ContainsColumn(cell.x, cell.z);

        public bool Reserved(Vector3Int cell) =>
            cell.x >= BellCell.x && cell.x < BellCell.x + BellSize &&
            cell.z >= BellCell.z && cell.z < BellCell.z + BellSize;

        public bool AboveBell(Vector3Int cell) =>
            cell.y >= BellCell.y + BellSize &&
            cell.x >= BellCell.x && cell.x < BellCell.x + BellSize &&
            cell.z >= BellCell.z && cell.z < BellCell.z + BellSize;
    }

    private static Layout? SavedLayout(World world) =>
        world.ShipSide <= 0 ? null : new Layout(world.ShipOrigin, world.ShipSide);

    public static bool ColumnInside(World world, int x, int z) =>
        SavedLayout(world) is { } layout && layout.ContainsColumn(x, z);

    public static bool AboveBell(World world, Vector3Int cell) =>
        SavedLayout(world) is { } layout && layout.AboveBell(cell);

    public static void Build(World world)
    {
        bool hub = world.GenType == GenType.Ship;
        Vector3Int spawn = world.SpawnPoint;
        int floorY = hub ? spawn.y - 1 : GenBlocks.FindSurfaceY(world, spawn.x, spawn.z);
        if (floorY < 0) return;

        int side = Side;
        Layout layout = new Layout(
            new Vector3Int(spawn.x - side / 2, floorY, spawn.z - side / 2), side);
        world.ShipOrigin = layout.Origin;
        world.ShipSide = side;

        int floor = Block.ConvertID(ID.PlatformBlock);
        for (int x = 0; x < side; x++)
            for (int z = 0; z < side; z++)
            {
                GenBlocks.SetBlock(world, layout.Origin.x + x, layout.FloorY, layout.Origin.z + z, floor);
                GenBlocks.SetBlock(world, layout.Origin.x + x, layout.TopY, layout.Origin.z + z, 0);
            }

        if (hub) world.SpawnPoint = new Vector3Int(layout.Origin.x + 1, layout.TopY, layout.Origin.z + 1);

        GenBlocks.PlaceEntity(world, layout.BellCell, ID.DivingBell);
        Restore(world, layout);
    }

    public static bool TryGetHubBellCell(int index, out Vector3Int cell)
    {
        if (SavedLayout(World.Inst) is { } layout)
        {
            cell = layout.HubCollectionBellCell(index);
            return true;
        }
        cell = default;
        return false;
    }

    public static bool TryGetBroadcastBellCell(out Vector3Int cell)
    {
        if (SavedLayout(World.Inst) is { } layout)
        {
            cell = layout.BroadcastBellCell;
            return true;
        }
        cell = default;
        return false;
    }

    private static void Restore(World world, Layout layout)
    {
        List<ShipBlock> blocks = Save.Inst?.shipBlocks;
        if (blocks != null)
        {
            foreach (ShipBlock entry in blocks)
            {
                if (entry == null) continue;
                Vector3Int cell = layout.Origin + entry.offset;
                if (!layout.Contains(cell) || layout.Reserved(cell)) continue;
                GenBlocks.SetBlock(world, cell, entry.block);
            }
        }

        List<Info> stored = Save.Inst?.shipStructures;
        if (stored == null) return;

        foreach (Info entry in stored)
        {
            if (entry == null) continue;
            Vector3 position = layout.Anchor + entry.position;
            Vector3Int cell = Vector3Int.FloorToInt(position);
            if (!layout.Contains(cell) || layout.Reserved(cell)) continue;
            if (GenBlocks.ChunkAt(world, cell) is not { } chunk) continue;

            Info copy = Clone(entry);
            copy.position = position;
            (copy is ItemInfo ? chunk.DynamicEntity : chunk.StaticEntity).Add(copy);
        }
    }

    /// <summary>Host: rebuilds the hub so ship/bell upgrades show up immediately,
    /// keeping whatever was resting on the pad.</summary>
    public static void RebuildHub()
    {
        if (!Helper.IsHost() || Save.Inst == null || !World.IsHub || Scene.Busy) return;
        Capture();
        Scene.SwitchWorld(GenType.Ship, null, fullSaveToClients: true, resetDestination: true);
    }

    /// <summary>Host: snapshot everything kept on the pad, relative to the ship anchor.</summary>
    public static void Capture()
    {
        if (!Helper.IsHost() || Save.Inst == null) return;
        World world = World.Inst;
        if (SavedLayout(world) is not { } layout) return;

        EntityStaticLoad.SnapshotActiveToChunks();

        List<Info> captured = new List<Info>();
        HashSet<string> seen = new HashSet<string>();
        void Consider(Info info)
        {
            if (info == null || !seen.Add(info.uid) || !Kept(info)) return;
            Vector3Int cell = Vector3Int.FloorToInt(info.position);
            if (!layout.Contains(cell) || layout.Reserved(cell)) return;

            Info copy = Clone(info);
            copy.position -= layout.Anchor;
            captured.Add(copy);
        }

        foreach (Chunk chunk in ChunksOver(world, layout))
        {
            foreach (Info info in chunk.StaticEntity) Consider(info);
            foreach (Info info in chunk.DynamicEntity) Consider(info);
        }
        foreach (EntityMachine machine in EntityItemLoad.ActiveEntities)
            if (machine != null) Consider(machine.Info);

        Save.Inst.shipStructures = captured;

        List<ShipBlock> blocks = new List<ShipBlock>();
        for (int y = layout.TopY; y < world.Bounds.y; y++)
            for (int x = layout.Origin.x; x < layout.Origin.x + layout.Side; x++)
                for (int z = layout.Origin.z; z < layout.Origin.z + layout.Side; z++)
                {
                    Vector3Int cell = new Vector3Int(x, y, z);
                    if (layout.Reserved(cell)) continue;
                    int block = World.GetBlock(cell);
                    if (block == 0) continue;
                    blocks.Add(new ShipBlock { offset = cell - layout.Origin, block = block });
                }
        Save.Inst.shipBlocks = blocks;
    }

    private static bool Kept(Info info) => info switch
    {
        ItemInfo item => item.Persists,
        BlockInfo => false,
        StructureInfo => info.id != ID.DivingBell && info.id != ID.CollectionBell && info.id != ID.BroadcastBell,
        _ => false,
    };

    private static IEnumerable<Chunk> ChunksOver(World world, Layout layout)
    {
        Vector3Int min = World.GetChunkCoordinate(new Vector3(layout.Origin.x, layout.FloorY, layout.Origin.z));
        Vector3Int max = World.GetChunkCoordinate(new Vector3(
            layout.Origin.x + layout.Side - 1, layout.FloorY + World.ChunkSize, layout.Origin.z + layout.Side - 1));

        for (int x = min.x; x <= max.x; x += World.ChunkSize)
            for (int y = min.y; y <= max.y; y += World.ChunkSize)
                for (int z = min.z; z <= max.z; z += World.ChunkSize)
                    if (world[new Vector3Int(x, y, z)] is { } chunk && chunk != Chunk.Zero)
                        yield return chunk;
    }

    private static Info Clone(Info info) => Helper.DeserializeObject<Info>(Helper.SerializeObject(info));
}
