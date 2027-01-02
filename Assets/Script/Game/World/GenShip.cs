using UnityEngine;

/// <summary>Between-dive hub: a 4x4x4-chunk world holding the ship platform and its
/// dock, sized so the megastructure warehouse fits with room above the 16-deep hull slab.</summary>
public class GenShip : Gen
{
    public override Vector3Int GetSize() => new Vector3Int(4, 4, 4);
    public override Vector3Int GetSpawnPoint() => new Vector3Int(World.ChunkSize * 2, 17, World.ChunkSize * 2);

    private readonly IGenTask[] _tasks = { new GenTaskShip() };

    protected override IGenTask[] Tasks => _tasks;
}
