using UnityEngine;

/// <summary>Places an owl statue just outside the ship platform. Because NPCs
/// aren't saved, the statue (a saved static structure) respawns the Guide.
/// Runs once per world, after chunk generation, for the Abyss dimension.</summary>
public class GenTaskSpawnStatue : GenTaskScatter
{
    private const int Clearance = 2;

    public override void RunWorld(World world)
    {
        Vector3Int spawn = world.SpawnPoint;
        int x = spawn.x + Ship.Side / 2 + Clearance;
        int surfaceY = FindSurfaceY(world, x, spawn.z);
        if (surfaceY < 0) return;

        GenBlocks.PlaceEntity(world, new Vector3Int(x, surfaceY, spawn.z), ID.OwlStatue);
    }
}
