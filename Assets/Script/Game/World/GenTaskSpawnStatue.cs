using UnityEngine;

/// <summary>Places an owl statue beside the world's spawn point. Because NPCs
/// aren't saved, the statue (a saved static structure) respawns the Guide.
/// Runs once per world, after chunk generation, for the Abyss dimension.</summary>
public class GenTaskSpawnStatue : GenTaskScatter
{
    /// <summary>Places the diving bell at the centre of the spawn pad and the owl statue
    /// (the Guide's home) just beside it.</summary>
    public override void RunWorld(World world)
    {
        Vector3Int spawnPos = world.SpawnPoint;

        int bellX = spawnPos.x;
        int bellZ = spawnPos.z - 4;
        int bellY = FindSurfaceY(world, bellX, bellZ);
        if (bellY >= 0)
            GenBlocks.PlaceEntity(world, new Vector3Int(bellX, bellY, bellZ), ID.DivingBell);

        // Snap the spot beside spawn down onto the ground so the statue never floats.
        int x = spawnPos.x + 4;
        int z = spawnPos.z;
        int surfaceY = FindSurfaceY(world, x, z);
        if (surfaceY < 0) return;

        GenBlocks.PlaceEntity(world, new Vector3Int(x, surfaceY, z), ID.OwlStatue);
    }
}
