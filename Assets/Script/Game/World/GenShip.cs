using UnityEngine;

/// <summary>Between-dive hub: an empty world holding only the ship platform.</summary>
public class GenShip : Gen
{
    public override Vector3Int GetSize() => new Vector3Int(2, 1, 2);
    public override Vector3Int GetSpawnPoint() => new Vector3Int(World.ChunkSize, 8, World.ChunkSize);

    private readonly IGenTask[] _tasks = { new GenTaskShip() };

    protected override IGenTask[] Tasks => _tasks;
}
