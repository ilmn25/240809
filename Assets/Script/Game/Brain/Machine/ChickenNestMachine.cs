using UnityEngine;

/// <summary>A nest that keeps a small flock of chickens. The birds themselves aren't
/// saved, so the nest brings them back when it loads and again on each new day.</summary>
public class ChickenNestMachine : SpawnerStructureMachine
{
    protected override int MaxUnits => 4;

    public static Info CreateInfo() => CreateSpawnerInfo(60, ID.ChickenNest);

    protected override Info SpawnUnit(int index)
    {
        ID id = index switch
        {
            0 => ID.Rooster,
            1 or 2 => ID.Hen,
            _ => ID.Chick,
        };

        Vector3Int here = Vector3Int.FloorToInt(transform.position);
        Info chicken = Entity.Spawn(id, SpawnPlacement.Around(here, 1f, 3));
        if (chicken.Machine is NestGuardMachine guard)
            guard.SetNest(transform.position);
        return chicken;
    }
}
