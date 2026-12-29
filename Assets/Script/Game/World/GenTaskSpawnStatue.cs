using UnityEngine;

/// <summary>Places an owl statue just outside the ship platform. Because NPCs
/// aren't saved, the statue (a saved static structure) respawns the Guide.
/// Runs once per world, after chunk generation, for the Abyss dimension.</summary>
public class GenTaskSpawnStatue : GenTaskScatter
{
    public override void RunWorld(World world)
    {
        Vector3Int spawnPos = world.SpawnPoint;

        int side = Save.Inst != null && Save.Inst.shipSide > 0 ? Save.Inst.shipSide : Ship.BaseSide;
        int x = spawnPos.x + side / 2 + 2;
        int z = spawnPos.z;
        int surfaceY = FindSurfaceY(world, x, z);
        if (surfaceY < 0) return;

        GenBlocks.PlaceEntity(world, new Vector3Int(x, surfaceY, z), ID.OwlStatue);
    }
}
