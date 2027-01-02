using System.Collections.Generic;
using UnityEngine;

/// <summary>The diving-bell ship: an unbreakable floor pad carrying the bell and the ship
/// terminal. Structures and loose items resting on the pad are snapshotted into
/// <see cref="Save.shipStructures"/> and restored on the next landing. In the hub the pad
/// sits beyond a jumpable gap from a desolate dock, where the party spawns.</summary>
public static class Ship
{
    public const int BaseSide = 6;
    public const int MaxLevel = 4;

    private const int BellSize = 2;
    private const int SidePerLevel = 2;
    private const int PortGap = 1;
    private const int PortWidth = 48;
    private const int PortDepth = 22;
    private const int PortDeckThickness = 2;
    private const int PortPillarWidth = 2;
    private const int PortPostHeight = 2;
    private const int PortBuildingDepth = 16;
    private const int PortBuildingHeight = 32;
    private const int PortBuildingBayWidth = 4;
    private const int PortBuildingDoorWidth = 6;
    private const int PortBuildingDoorHeight = 8;
    private const int PortBuildingWindowBand = 18;
    private const int PortBuildingWindowHeight = 4;
    private const int PortBuildingUpperWindowBand = 26;
    private const int PortRelicX = 12;
    private const int PortRelicZ = PortBuildingDepth + 1;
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
        public Vector3Int PortOrigin => new Vector3Int(Origin.x + (Side - PortWidth) / 2, FloorY, Origin.z + Side + PortGap);
        public Vector3Int PortSpawn => new Vector3Int(PortOrigin.x + PortWidth / 2, TopY, PortZ(PortOrigin, PortBuildingDepth + 3));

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

    private static int PortZ(Vector3Int origin, int localZ) => origin.z + PortDepth - 1 - localZ;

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

        if (hub)
        {
            BuildPort(world, layout);
            world.SpawnPoint = layout.PortSpawn;
            if (Save.Inst != null && NeedsDockRelic(Save.Inst))
                PlaceDockRelic(world, layout);
        }

        GenBlocks.PlaceEntity(world, layout.BellCell, ID.DivingBell);
        Restore(world, layout);

        if (hub && Save.Inst != null && !Save.Inst.shipRemainsPlaced)
        {
            PlaceCrewRemains(world, layout);
            Save.Inst.shipRemainsPlaced = true;
        }
    }

    private static void BuildPort(World world, Layout layout)
    {
        int deck = Block.ConvertID(ID.PlatformBlock);
        int brick = Block.ConvertID(ID.BrickBlock);
        Vector3Int origin = layout.PortOrigin;

        BuildPortDeck(world, origin, layout, deck);

        for (int y = 0; y < PortPostHeight; y++)
        {
            GenBlocks.SetBlock(world, origin.x, layout.TopY + y, PortZ(origin, PortDepth - 1), deck);
            GenBlocks.SetBlock(world, origin.x + PortWidth - 1, layout.TopY + y, PortZ(origin, PortDepth - 1), deck);
        }

        BuildWarehouse(world, origin, layout, brick);
        BuildContainers(world, origin, layout, brick);
        BuildPortLamps(world, origin, layout);
    }

    private static void BuildPortDeck(World world, Vector3Int origin, Layout layout, int deck)
    {
        for (int x = 0; x < PortWidth; x++)
            for (int z = 0; z < PortDepth; z++)
            {
                for (int y = 0; y < PortDeckThickness; y++)
                    GenBlocks.SetBlock(world, origin.x + x, layout.FloorY - y, PortZ(origin, z), deck);
                GenBlocks.SetBlock(world, origin.x + x, layout.TopY, PortZ(origin, z), 0);
            }

        int[] columns = { 0, PortWidth / 4, PortWidth / 2, PortWidth * 3 / 4, PortWidth - PortPillarWidth };
        int[] rows = { 0, PortDepth / 2 - 1, PortDepth - PortPillarWidth };
        int top = layout.FloorY - PortDeckThickness;
        for (int y = 0; y <= top; y++)
            foreach (int x in columns)
                foreach (int z in rows)
                    for (int dx = 0; dx < PortPillarWidth; dx++)
                        for (int dz = 0; dz < PortPillarWidth; dz++)
                            GenBlocks.SetBlock(world, origin.x + x + dx, y, PortZ(origin, z + dz), deck);
    }

    private static void BuildWarehouse(World world, Vector3Int origin, Layout layout, int brick)
    {
        FillPortBox(world, origin, layout, 0, 0, PortWidth - 1, PortBuildingDepth - 1, 0, PortBuildingHeight - 1, brick);

        int doorMinX = PortWidth / 2 - PortBuildingDoorWidth / 2;
        int doorMaxX = doorMinX + PortBuildingDoorWidth - 1;

        for (int bay = 0; bay < PortWidth; bay += PortBuildingBayWidth)
            for (int x = bay; x <= bay + 1 && x < PortWidth; x++)
            {
                if (x >= doorMinX && x <= doorMaxX) continue;
                FillPortBox(world, origin, layout, x, PortBuildingDepth, x, PortBuildingDepth, 0, PortBuildingHeight - 3, brick);
            }
        FillPortBox(world, origin, layout, 0, PortBuildingDepth, PortWidth - 1, PortBuildingDepth, PortBuildingHeight - 2, PortBuildingHeight - 2, brick);

        FillPortBox(world, origin, layout, doorMinX, PortBuildingDepth - 3, doorMaxX, PortBuildingDepth - 1, 0, PortBuildingDoorHeight - 1, 0);

        CarveWindows(world, origin, layout, PortBuildingWindowBand, doorMinX, doorMaxX);
        CarveWindows(world, origin, layout, PortBuildingUpperWindowBand, doorMinX, doorMaxX);
    }

    private static void CarveWindows(World world, Vector3Int origin, Layout layout, int band, int doorMinX, int doorMaxX)
    {
        for (int y = band; y < band + PortBuildingWindowHeight; y++)
            for (int bay = 0; bay < PortWidth; bay += PortBuildingBayWidth)
                for (int x = bay + 2; x <= bay + 3 && x < PortWidth; x++)
                {
                    if (x >= doorMinX && x <= doorMaxX) continue;
                    GenBlocks.SetBlock(world, origin.x + x, layout.TopY + y, PortZ(origin, PortBuildingDepth - 1), 0);
                }
    }

    private static void BuildContainers(World world, Vector3Int origin, Layout layout, int brick)
    {
        int front = PortBuildingDepth + 2;

        FillPortBox(world, origin, layout, 2, front, 6, front + 1, 0, 1, brick);
        FillPortBox(world, origin, layout, 10, front, 13, front + 1, 0, 1, brick);
        FillPortBox(world, origin, layout, 11, front, 11, front + 1, 2, 2, brick);
        FillPortBox(world, origin, layout, 34, front, 38, front + 1, 0, 1, brick);
        FillPortBox(world, origin, layout, 41, front, 45, front + 1, 0, 1, brick);
    }

    private static void BuildPortLamps(World world, Vector3Int origin, Layout layout)
    {
        int[] columns = { 10, PortWidth / 2, PortWidth - 6 };
        foreach (int x in columns)
            GenBlocks.PlaceEntity(world, new Vector3Int(origin.x + x, layout.TopY + PortBuildingDoorHeight + 2, PortZ(origin, PortBuildingDepth)), ID.Lamp);
    }

    private static void FillPortBox(World world, Vector3Int origin, Layout layout,
        int minX, int minZ, int maxX, int maxZ, int minY, int maxY, int block)
    {
        for (int x = minX; x <= maxX; x++)
            for (int z = minZ; z <= maxZ; z++)
                for (int y = minY; y <= maxY; y++)
                    GenBlocks.SetBlock(world, origin.x + x, layout.TopY + y, PortZ(origin, z), block);
    }

    private static bool NeedsDockRelic(Save save)
    {
        if (save.Has(DestinationUnlock.TideChart)) return false;
        foreach (PlayerInfo player in save.players)
            if (player?.Storage != null && player.Storage.Count(ID.TideChart) > 0) return false;
        return true;
    }

    private static void PlaceDockRelic(World world, Layout layout)
    {
        Vector3Int origin = layout.PortOrigin;
        Vector3Int cell = new Vector3Int(origin.x + PortRelicX, layout.TopY, PortZ(origin, PortRelicZ));
        GenBlocks.PlaceEntity(world, cell, ID.TideChart);
    }

    private static void PlaceCrewRemains(World world, Layout layout)
    {
        List<Vector3Int> cells = RemainCells(world, layout);
        System.Random rng = Gen.CreateWorldRandom("crew-remains");
        foreach (ID id in new[] { ID.CharredRubble, ID.Skeleton })
        {
            if (cells.Count == 0) return;
            int index = rng.Next(cells.Count);
            GenBlocks.PlaceEntity(world, cells[index], id);
            cells.RemoveAt(index);
        }
    }

    private static List<Vector3Int> RemainCells(World world, Layout layout)
    {
        List<Vector3Int> cells = new List<Vector3Int>();
        for (int dx = -1; dx <= BellSize; dx++)
            for (int dz = -1; dz <= BellSize; dz++)
            {
                if (dx >= 0 && dx < BellSize && dz >= 0 && dz < BellSize) continue;
                Vector3Int cell = new Vector3Int(layout.BellCell.x + dx, layout.TopY, layout.BellCell.z + dz);
                if (!layout.Contains(cell)) continue;
                if (cell.x == layout.Origin.x || cell.x == layout.Origin.x + layout.Side - 1) continue;
                if (cell.z == layout.Origin.z || cell.z == layout.Origin.z + layout.Side - 1) continue;
                if (GenBlocks.IsOccupied(world, cell)) continue;
                cells.Add(cell);
            }
        return cells;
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
