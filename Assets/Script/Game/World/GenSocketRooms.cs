using UnityEngine;

/// <summary>Shared scaffolding for the socket-room worlds — the dungeon and the backrooms.
/// The world starts as one solid <see cref="MatrixBlock"/> matrix and is filled with
/// authored set pieces laid out by <see cref="DungeonLayout"/>. There is no carving pass:
/// the pasted pieces supply the floor, ceiling and walls. A subclass supplies its palette
/// and then adds its own content in <see cref="Gen.GenPostWorld"/>.</summary>
public abstract class GenSocketRooms : Gen
{
    /// <summary>Solid block the whole world starts as; the rooms are carved out of it.</summary>
    protected abstract int MatrixBlock { get; }

    /// <summary>The authored room pieces the layout fills the world with.</summary>
    protected abstract Chunk[] RoomPieces { get; }

    /// <summary>Piece forced into the centred spawn room, or null to pick one at random.</summary>
    protected virtual Chunk AnchorPiece => null;

    /// <summary>How many rooms to grow the layout to.</summary>
    protected virtual int MaxRooms => 70;

    /// <summary>Salt for the deterministic layout seed.</summary>
    protected abstract string LayoutSalt { get; }

    protected readonly struct RoomLayout
    {
        public readonly DungeonPlan Plan;
        public readonly int Width;
        public readonly int Depth;
        public readonly int Seed;

        public RoomLayout(DungeonPlan plan, int width, int depth, int seed)
        {
            Plan = plan;
            Width = width;
            Depth = depth;
            Seed = seed;
        }
    }

    public override Vector3Int GetSize() => new Vector3Int(20, 1, 20);

    /// <summary>The world centre — which is the centre of the anchor room the layout
    /// commits there, so it is where the player spawns.</summary>
    public override Vector3Int GetSpawnPoint()
    {
        int c = GetSize().x / 2 * World.ChunkSize;
        return new Vector3Int(c, 2, c);
    }

    protected override void GenChunk(World world, Vector3Int currentCoordinate, Chunk currentChunk)
    {
        if (currentCoordinate.y != 0) return;

        // Solid matrix that the rooms are carved into.
        int cs = World.ChunkSize;
        int block = MatrixBlock;
        for (int y = 0; y < cs; y++)
            for (int x = 0; x < cs; x++)
                for (int z = 0; z < cs; z++)
                    currentChunk[x, y, z] = block;
    }

    /// <summary>Grows the layout and renders it — pastes every room's piece and carves
    /// the doorways between them.</summary>
    protected RoomLayout BuildLayout(World world)
    {
        int width = world.Size.x * World.ChunkSize;
        int depth = world.Size.z * World.ChunkSize;
        int seed = Gen.CreateWorldRandom(LayoutSalt).Next();
        DungeonPlan plan = DungeonLayout.Generate(width, depth, MaxRooms, seed,
                                                   RoomPieces, AnchorPiece);
        DungeonLayout.Render(world, plan);
        return new RoomLayout(plan, width, depth, seed);
    }
}
