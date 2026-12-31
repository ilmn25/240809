using UnityEngine;
using Random = UnityEngine.Random;

public enum RaidArchetype { Fighter, Flyer, Burrower, Worm, Kamikaze, Structure }

public static class RaidArchetypes
{
    private const float BurrowDistanceMin = 4f;
    private const float BurrowDistanceMax = 9f;
    private const int BurrowSurfaceTolerance = 6;
    private const int UndeadGroupSize = 5;
    private const int ThrallHordeMin = 3;
    private const int ThrallHordeMax = 6;

    public static int GroupSize(ID id) => id switch
    {
        ID.Undead => UndeadGroupSize,
        ID.Thrall => Random.Range(ThrallHordeMin, ThrallHordeMax + 1),
        _ => 1,
    };

    private static RaidArchetype Of(ID id) => id switch
    {
        ID.DemonEye or ID.Harpy or ID.Hornet => RaidArchetype.Flyer,
        ID.Risen or ID.Undead or ID.Mole => RaidArchetype.Burrower,
        ID.GiantWorm => RaidArchetype.Worm,
        ID.Witnessed or ID.Bloater => RaidArchetype.Kamikaze,
        ID.HealerTotem => RaidArchetype.Structure,
        _ => RaidArchetype.Fighter,
    };

    public static int Spawn(ID id, PlayerInfo player, float angle)
    {
        int groupSize = GroupSize(id);
        for (int i = 0; i < groupSize; i++)
        {
            float memberAngle = angle + i * (Mathf.PI * 2f / groupSize);
            Info info = Entity.Spawn(id, Placement(Of(id), player.Machine.transform.position, memberAngle));
            if (info is EnemyInfo enemy) enemy.Hunt(player);
        }
        return groupSize;
    }

    private static Vector3Int Placement(RaidArchetype archetype, Vector3 origin, float angle)
    {
        if (archetype is RaidArchetype.Burrower or RaidArchetype.Worm)
            return BurrowPoint(origin, angle);
        // Structures are placed near the player rather than off-screen.
        if (archetype is RaidArchetype.Structure)
            return BurrowPoint(origin, angle);
        return SpawnPlacement.OffScreen(origin, angle);
    }

    private static Vector3Int BurrowPoint(Vector3 origin, float angle)
    {
        Vector3 offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) *
            Random.Range(BurrowDistanceMin, BurrowDistanceMax);
        Vector3Int cell = Vector3Int.FloorToInt(origin + offset);
        if (NavMap.TryFindSurface(ref cell) && Mathf.Abs(cell.y - origin.y) <= BurrowSurfaceTolerance)
            return cell;

        Vector3Int open = Vector3Int.FloorToInt(origin + offset);
        if (NavMap.TryFindOpenSpot(open, 6, out cell))
            return cell;

        return SpawnPlacement.OffScreen(origin, angle);
    }
}
