using UnityEngine;
using Random = UnityEngine.Random;

public enum RaidArchetype { Fighter, Flyer, Burrower, Worm, Kamikaze }

public static class RaidArchetypes
{
    private const float BurrowDistanceMin = 4f;
    private const float BurrowDistanceMax = 9f;
    private const int BurrowSurfaceTolerance = 6;

    private static RaidArchetype Of(ID id) => id switch
    {
        ID.DemonEye or ID.Harpy or ID.Hornet => RaidArchetype.Flyer,
        ID.Risen => RaidArchetype.Burrower,
        ID.GraveWorm => RaidArchetype.Worm,
        ID.SegmentedWorm => RaidArchetype.Worm,
        ID.Mole => RaidArchetype.Burrower,
        ID.Bloater => RaidArchetype.Kamikaze,
        _ => RaidArchetype.Fighter,
    };

    public static Info Spawn(ID id, PlayerInfo player, float angle)
    {
        Info info = Entity.Spawn(id, Placement(Of(id), player.Machine.transform.position, angle));
        if (info is EnemyInfo enemy) enemy.Hunt(player);
        return info;
    }

    private static Vector3Int Placement(RaidArchetype archetype, Vector3 origin, float angle)
    {
        if (archetype is RaidArchetype.Burrower or RaidArchetype.Worm)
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
