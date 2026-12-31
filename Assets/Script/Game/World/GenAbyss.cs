using UnityEngine;

public class GenAbyss : Gen
{
    // 16 chunks wide = 240 blocks across; the topology and scatter radii scale off this.
    public override Vector3Int GetSize() => new Vector3Int(16, 4, 16);
    public override Vector3Int GetSpawnPoint() => new Vector3Int(GetSize().x / 2, GetSize().y - 2, GetSize().z / 2) * World.ChunkSize;

    private readonly IGenTask[] _tasks = new IGenTask[]
    {
        // Chunk pass: base land > biome surfaces > mountains.
        new GenTaskStone(), new GenTaskGranite(), new GenTaskMarble(), new GenTaskDirt(),
        new GenTaskSand(), new GenTaskForest(), new GenTaskMountain(),
        // World pass: flatten the spawn pad, entrances, spawn statue + garden, surface
        // scatter, entities last.
        new GenTaskSpawnFlat(),
        new GenDungeonEntrance(), new GenTaskShip(), new GenTaskSpawnStatue(),
        new GenTaskSpawnGarden(),
        new GenTaskGraveyard(), new GenTaskCrashedBell(),
        new GenTaskBeehiveArea(), new GenTaskScavCamp(), new GenTaskPond(),
        new GenOutpost(), new GenTaskTower(), new GenTaskEntity(),
    };

    protected override IGenTask[] Tasks => _tasks;
}
