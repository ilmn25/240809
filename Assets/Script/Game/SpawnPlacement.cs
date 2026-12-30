using UnityEngine;
using Random = UnityEngine.Random;

public static class SpawnPlacement
{
    public static Vector3Int Around(Vector3Int center, float distance)
    {
        float angle = Random.Range(0f, Mathf.PI * 2f);
        Vector3 offset = new Vector3(Mathf.Cos(angle) * distance, 0f, Mathf.Sin(angle) * distance);
        Vector3Int cell = center + Vector3Int.FloorToInt(offset);
        if (!NavMap.TryFindSurface(ref cell))
            cell.y = center.y;
        return cell;
    }

    public static Vector3Int OffScreen(Vector3 origin) =>
        OffScreen(origin, Random.Range(0f, Mathf.PI * 2f));

    public static Vector3Int OffScreen(Vector3 origin, float angle)
    {
        Vector3 offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * World.ChunkSize;
        Vector3Int cell = Vector3Int.FloorToInt(origin) + Vector3Int.FloorToInt(offset);

        if (!NavMap.TryFindSurface(ref cell))
            cell.y = Mathf.FloorToInt(origin.y);

        return cell;
    }

    public static Vector3Int OffScreenFromPlayer() => OffScreen(Main.PlayerInfo.position);
}
