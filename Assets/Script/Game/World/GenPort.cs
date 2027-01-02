using UnityEngine;

/// <summary>Starting port: the dock megastructure with a long pier out to the ship berth.
/// A 5x4x5-chunk world so the hull slab, the 32-high warehouse, the pier and the berth fit.</summary>
public class GenPort : Gen
{
    public override Vector3Int GetSize() => new Vector3Int(5, 4, 5);
    public override Vector3Int GetSpawnPoint() => new Vector3Int(37, 17, World.ChunkSize);

    private readonly IGenTask[] _tasks = { new GenTaskShip() };

    protected override IGenTask[] Tasks => _tasks;
}
