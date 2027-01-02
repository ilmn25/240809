using System.Collections.Generic;
using UnityEngine;

/// <summary>The diving-bell ship: an unbreakable floor pad carrying the bell and the ship
/// terminal. Structures and loose items resting on the pad are snapshotted into
/// <see cref="Save.shipStructures"/> and restored on the next landing. In the starting port
/// world the pad sits beyond a jumpable gap from a desolate dock, where the party spawns.</summary>
public static class Ship
{
    public const int BaseSide = 6;
    public const int MaxLevel = 4;

    private const int BellSize = 2;
    private const int SidePerLevel = 2;
    private const int PortGap = 16;
    private const int PortApron = 1;
    private const int PortPierWidth = 4;
    private const int PortPierPillarStep = 8;
    private const int PortPierArchHeight = 3;
    private const int PortWidth = 32;
    private const int PortDepth = 26;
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
    private const int PortRelicX = 7;
    private const int PortRelicZ = PortBuildingDepth + 1;
    public const int HubBellCount = 3;
    public const int HubBellCenterIndex = HubBellCount / 2;

    public static int Side => BaseSide + SidePerLevel * (Save.Inst?.ShipLevel ?? 0);

    private readonly struct Layout
    {
        public readonly Vector3Int Origin;
        public readonly int Side;
        public readonly int PadTop;

        public Layout(Vector3Int origin, int side, int padTop)
        {
            Origin = origin;
            Side = side;
            PadTop = padTop;
        }

        public int FloorY => Origin.y;
        public int TopY => Origin.y + 1;
        public Vector3 Anchor => new Vector3(Origin.x + Side / 2f, PadTop - 1, Origin.z + Side / 2f);
        public Vector3Int BellCell => new Vector3Int(Origin.x + (Side - BellSize) / 2, PadTop, Origin.z + (Side - BellSize) / 2);
        public Vector3Int BroadcastBellCell => new Vector3Int(Origin.x + Side, PadTop + 1, Origin.z + (Side - BellSize) / 2);
        public Vector3Int HubCollectionBellCell(int index) => new Vector3Int(Origin.x - BellSize, PadTop + 1, Origin.z + (Side - BellSize * HubBellCount) / 2 + index * BellSize);
        public Vector3Int PortOrigin => new Vector3Int(PortPierX - (PortWidth - PortPierWidth) / 2, FloorY, Origin.z + Side + PortGap);
        public int PortPierX => Origin.x + Side + PortApron;
        public Vector3Int PortSpawn => new Vector3Int(PortPierX + PortPierWidth / 2, TopY, PortZ(PortOrigin, PortBuildingDepth + 4));

        public bool ContainsColumn(int x, int z) =>
            x >= Origin.x && x < Origin.x + Side && z >= Origin.z && z < Origin.z + Side;

        public bool Contains(Vector3Int cell) => cell.y >= PadTop && ContainsColumn(cell.x, cell.z);

        public bool Reserved(Vector3Int cell) =>
            cell.x >= BellCell.x && cell.x < BellCell.x + BellSize &&
            cell.z >= BellCell.z && cell.z < BellCell.z + BellSize;

        public bool AboveBell(Vector3Int cell) =>
            cell.y >= BellCell.y + BellSize &&
            cell.x >= BellCell.x && cell.x < BellCell.x + BellSize &&
            cell.z >= BellCell.z && cell.z < BellCell.z + BellSize;
    }

    private static int PortZ(Vector3Int origin, int localZ) => origin.z + PortDepth - 1 - localZ;

    private static int PadTopFor(World world, int floorY) =>
        world.GenType == GenType.Port ? floorY + 2 : floorY + 1;

    private static Layout? SavedLayout(World world) =>
        world.ShipSide <= 0 ? null : new Layout(world.ShipOrigin, world.ShipSide, PadTopFor(world, world.ShipOrigin.y));

    public static bool ColumnInside(World world, int x, int z) =>
        SavedLayout(world) is { } layout && layout.ContainsColumn(x, z);

    public static bool AboveBell(World world, Vector3Int cell) =>
        SavedLayout(world) is { } layout && layout.AboveBell(cell);

    /// <summary>Middle of the pad deck, at standing height.</summary>
    public static Vector3 PlatformCenter =>
        SavedLayout(World.Inst) is { } layout
            ? new Vector3(layout.Anchor.x, layout.PadTop, layout.Anchor.z)
            : World.Inst.SpawnPoint;

    /// <summary>Is the position standing on the pad deck?</summary>
    public static bool OnPlatform(Vector3 position)
    {
        if (SavedLayout(World.Inst) is not { } layout) return false;
        Vector3Int cell = Vector3Int.FloorToInt(position);
        return layout.ContainsColumn(cell.x, cell.z) && cell.y >= layout.PadTop - 1 && cell.y <= layout.PadTop + 1;
    }

    public static void Build(World world)
    {
        bool hub = world.GenType == GenType.Ship;
        bool port = world.GenType == GenType.Port;
        Vector3Int spawn = world.SpawnPoint;
        int floorY = hub || port ? spawn.y - 1 : GenBlocks.FindSurfaceY(world, spawn.x, spawn.z);
        if (floorY < 0) return;

        int side = Side;
        Layout layout = new Layout(
            new Vector3Int(spawn.x - side / 2, floorY, spawn.z - side / 2), side, PadTopFor(world, floorY));
        world.ShipOrigin = layout.Origin;
        world.ShipSide = side;

        int deck = Block.ConvertID(ID.PlatformBlock);
        FillRow(world, layout.Origin.x, layout.Origin.x + side - 1, layout.Origin.z, layout.Origin.z + side - 1,
            layout.PadTop - 1, layout.PadTop - 1, deck);
        FillRow(world, layout.Origin.x, layout.Origin.x + side - 1, layout.Origin.z, layout.Origin.z + side - 1,
            layout.PadTop, layout.PadTop, 0);

        if (port)
        {
            BuildPortApron(world, layout, deck);
            BuildPortPier(world, layout, deck);
            BuildPort(world, layout, deck);
            world.SpawnPoint = layout.PortSpawn;
            if (Save.Inst != null && NeedsDockRelic(Save.Inst))
                PlaceDockRelic(world, layout);
        }

        GenBlocks.PlaceEntity(world, layout.BellCell, ID.DivingBell);
        Restore(world, layout);

        if ((hub || port) && Save.Inst != null && !Save.Inst.shipRemainsPlaced)
        {
            PlaceCrewRemains(world, layout);
            Save.Inst.shipRemainsPlaced = true;
        }
    }

    private static void FillRow(World world, int minX, int maxX, int minZ, int maxZ, int minY, int maxY, int block)
    {
        for (int x = minX; x <= maxX; x++)
            for (int z = minZ; z <= maxZ; z++)
                for (int y = minY; y <= maxY; y++)
                    GenBlocks.SetBlock(world, x, y, z, block);
    }

    private static void FillPortLocal(World world, Vector3Int origin, Layout layout,
        int minX, int minZ, int maxX, int maxZ, int minY, int maxY, int block) =>
        FillRow(world, origin.x + minX, origin.x + maxX, PortZ(origin, maxZ), PortZ(origin, minZ),
            layout.TopY + minY, layout.TopY + maxY, block);

    private static void BuildPortSlab(World world, int minX, int maxX, int minZ, int maxZ, int top, int block) =>
        FillRow(world, minX, maxX, minZ, maxZ, top - PortDeckThickness + 1, top, block);

    private static void BuildPort(World world, Layout layout, int deck)
    {
        Vector3Int origin = layout.PortOrigin;
        BuildPortDeck(world, origin, layout, deck);
        BuildWarehouse(world, origin, layout, deck);
        BuildContainers(world, origin, layout, deck);
        BuildPortLamps(world, origin, layout);
    }

    private static void BuildPortApron(World world, Layout layout, int deck)
    {
        int berth = layout.Side + PortApron * 2;
        int minZ = layout.Origin.z - PortApron;
        BuildPortBerth(world, layout, deck, layout.Origin.x - PortApron, minZ, berth);
        BuildPortBerth(world, layout, deck, layout.PortPierX + PortPierWidth, minZ, berth);
    }

    private static void BuildPortBerth(World world, Layout layout, int deck, int minX, int minZ, int berth)
    {
        int top = layout.FloorY;
        BuildPortSlab(world, minX, minX + berth - 1, minZ, minZ + berth - 1, top, deck);

        int inset = 1;
        int span = berth - PortPillarWidth - inset;
        (int X, int Z)[] posts = { (inset, inset), (span, inset), (inset, span), (span, span) };
        foreach ((int x, int z) in posts)
            BuildPortPillar(world, minX + x, minZ + z, 0, top - PortDeckThickness, deck);
    }

    private static void BuildPortPier(World world, Layout layout, int deck)
    {
        int minX = layout.PortPierX;
        int minZ = layout.Origin.z - PortApron;
        int maxZ = layout.PortOrigin.z;
        int top = layout.FloorY;
        BuildPortSlab(world, minX, minX + PortPierWidth - 1, minZ, maxZ, top, deck);

        int lastPillar = maxZ - PortPillarWidth + 1;
        int pillarX = minX + (PortPierWidth - PortPillarWidth) / 2;
        for (int z = minZ; z <= lastPillar; z += PortPierPillarStep)
            BuildPortPillar(world, pillarX, z, 0, top - PortDeckThickness, deck, bevel: false);

        for (int z = minZ; z <= maxZ; z++)
        {
            int gap = PierPillarGap(minZ, lastPillar, z);
            int layers = PortPierArchHeight - gap + 1;
            if (gap <= 0 || layers <= 0) continue;
            FillRow(world, pillarX, pillarX + PortPillarWidth - 1, z, z, top - PortDeckThickness + 1 - layers,
                top - PortDeckThickness, deck);
        }
    }

    private static int PierPillarGap(int minZ, int lastPillar, int z)
    {
        int gap = int.MaxValue;
        for (int start = minZ; start <= lastPillar; start += PortPierPillarStep)
        {
            if (z >= start && z < start + PortPillarWidth) return 0;
            int distance = z < start ? start - z : z - (start + PortPillarWidth - 1);
            if (distance < gap) gap = distance;
        }
        return gap;
    }

    private static void BuildPortPillar(World world, int x, int z, int fromY, int toY, int block, bool bevel = true)
    {
        int lastX = x + PortPillarWidth - 1;
        int lastZ = z + PortPillarWidth - 1;
        for (int y = fromY; y <= toY; y++)
        {
            FillRow(world, x, lastX, z, lastZ, y, y, block);
            if (!bevel || y != toY) continue;
            FillRow(world, x, lastX, z - 1, z - 1, y, y, block);
            FillRow(world, x, lastX, lastZ + 1, lastZ + 1, y, y, block);
            FillRow(world, x - 1, x - 1, z, lastZ, y, y, block);
            FillRow(world, lastX + 1, lastX + 1, z, lastZ, y, y, block);
        }
    }

    private static void BuildPortDeck(World world, Vector3Int origin, Layout layout, int deck)
    {
        BuildPortSlab(world, origin.x, origin.x + PortWidth - 1, origin.z, origin.z + PortDepth - 1, layout.FloorY, deck);

        int nearZ = PortZ(origin, PortDepth - 1);
        FillRow(world, origin.x, origin.x, nearZ, nearZ, layout.TopY, layout.TopY + PortPostHeight - 1, deck);
        FillRow(world, origin.x + PortWidth - 1, origin.x + PortWidth - 1, nearZ, nearZ, layout.TopY,
            layout.TopY + PortPostHeight - 1, deck);

        int[] columns = { 1, PortWidth / 4, PortWidth / 2, PortWidth * 3 / 4, PortWidth - PortPillarWidth - 1 };
        int[] rows = { 2, PortDepth / 2 - 1, PortDepth - PortPillarWidth - 2 };
        int pillarTop = layout.FloorY - PortDeckThickness;
        foreach (int x in columns)
            foreach (int z in rows)
                BuildPortPillar(world, origin.x + x, PortZ(origin, z), 0, pillarTop, deck);
    }

    private static void BuildWarehouse(World world, Vector3Int origin, Layout layout, int block)
    {
        FillPortLocal(world, origin, layout, 0, 0, PortWidth - 1, PortBuildingDepth - 1, 0, PortBuildingHeight - 1, block);

        int doorMinX = PortWidth / 2 - PortBuildingDoorWidth / 2;
        int doorMaxX = doorMinX + PortBuildingDoorWidth - 1;

        for (int bay = 0; bay < PortWidth; bay += PortBuildingBayWidth)
            for (int offset = 0; offset <= PortBuildingBayWidth - 1; offset += PortBuildingBayWidth - 1)
            {
                int x = bay + offset;
                if (x >= PortWidth || (x >= doorMinX && x <= doorMaxX)) continue;
                FillPortLocal(world, origin, layout, x, PortBuildingDepth, x, PortBuildingDepth, 0, PortBuildingHeight - 3, block);
            }
        FillPortLocal(world, origin, layout, 0, PortBuildingDepth, PortWidth - 1, PortBuildingDepth,
            PortBuildingHeight - 2, PortBuildingHeight - 2, block);

        FillPortLocal(world, origin, layout, doorMinX, PortBuildingDepth - 3, doorMaxX, PortBuildingDepth - 1,
            0, PortBuildingDoorHeight - 1, 0);

        CarveWindows(world, origin, layout, PortBuildingWindowBand, doorMinX, doorMaxX);
        CarveWindows(world, origin, layout, PortBuildingUpperWindowBand, doorMinX, doorMaxX);
    }

    private static void CarveWindows(World world, Vector3Int origin, Layout layout, int band, int doorMinX, int doorMaxX)
    {
        for (int y = band; y < band + PortBuildingWindowHeight; y++)
            for (int bay = 0; bay < PortWidth; bay += PortBuildingBayWidth)
                for (int x = bay + 1; x <= bay + 2 && x < PortWidth; x++)
                {
                    if (x >= doorMinX && x <= doorMaxX) continue;
                    FillPortLocal(world, origin, layout, x, PortBuildingDepth - 1, x, PortBuildingDepth - 1, y, y, 0);
                }
    }

    private static void BuildContainers(World world, Vector3Int origin, Layout layout, int block)
    {
        int front = PortBuildingDepth + 2;
        int[] leftEdges = { 2, 6 };
        foreach (int left in leftEdges)
        {
            FillPortLocal(world, origin, layout, left, front, left + 2, front + 1, 0, 1, block);
            FillPortLocal(world, origin, layout, PortWidth - 3 - left, front, PortWidth - 1 - left, front + 1, 0, 1, block);
        }
        int crate = leftEdges[1] + 1;
        FillPortLocal(world, origin, layout, crate, front, crate, front + 1, 2, 2, block);
        FillPortLocal(world, origin, layout, PortWidth - 1 - crate, front, PortWidth - 1 - crate, front + 1, 2, 2, block);
    }

    private static void BuildPortLamps(World world, Vector3Int origin, Layout layout)
    {
        int lampY = layout.TopY + PortBuildingDoorHeight + 2;
        int lampZ = PortZ(origin, PortBuildingDepth);
        foreach (int left in new[] { 5, 10 })
        {
            GenBlocks.PlaceEntity(world, new Vector3Int(origin.x + left, lampY, lampZ), ID.Lamp);
            GenBlocks.PlaceEntity(world, new Vector3Int(origin.x + PortWidth - 1 - left, lampY, lampZ), ID.Lamp);
        }
    }

    private static bool NeedsDockRelic(Save save)
    {
        if (save.Has(DestinationUnlock.TideChart)) return false;
        foreach (PlayerInfo player in save.players)
            if (player?.Storage != null && player.Storage.Count(ID.TideLog) > 0) return false;
        return true;
    }

    private static void PlaceDockRelic(World world, Layout layout)
    {
        Vector3Int origin = layout.PortOrigin;
        Vector3Int cell = new Vector3Int(origin.x + PortRelicX, layout.TopY, PortZ(origin, PortRelicZ));
        GenBlocks.PlaceEntity(world, cell, ID.TideLog);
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
                Vector3Int cell = new Vector3Int(layout.BellCell.x + dx, layout.PadTop, layout.BellCell.z + dz);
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
            if (copy is ItemInfo)
                Entity.SpawnFromInfo(copy, true);
            else
                chunk.StaticEntity.Add(copy);
        }
    }

    /// <summary>Host: rebuilds the hub so ship/bell upgrades show up immediately,
    /// keeping whatever was resting on the pad.</summary>
    public static void RebuildHub()
    {
        if (!Helper.IsHost() || Save.Inst == null || !World.IsHub || World.IsPort || Scene.Busy) return;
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
        for (int y = layout.PadTop; y < world.Bounds.y; y++)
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
        // Drops without a despawn timer stay, including non-pickupable gore (blood pools, organs).
        ItemInfo item => item.item != null && !item.item.isEmpty() && item.item.Info.DespawnTime <= 0f,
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
