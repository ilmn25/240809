using UnityEngine;
using Random = UnityEngine.Random;

public static class SpawnPlacement
{
    private const float OffScreenMargin = 2f;
    private const int DropHeight = 10;

    public static Vector3Int Around(Vector3Int center, float distance, int height = 0)
    {
        float angle = Random.Range(0f, Mathf.PI * 2f);
        Vector3 offset = new Vector3(Mathf.Cos(angle) * distance, height, Mathf.Sin(angle) * distance);
        return center + Vector3Int.FloorToInt(offset);
    }

    public static Vector3Int OffScreen(Vector3 origin) =>
        OffScreen(origin, Random.Range(0f, Mathf.PI * 2f));

    public static Vector3Int OffScreen(Vector3 origin, float angle)
    {
        Vector3 offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * (Scene.RenderDistance + OffScreenMargin);
        Vector3Int cell = Vector3Int.FloorToInt(origin) + Vector3Int.FloorToInt(offset);

        if (!NavMap.TryFindSurface(ref cell))
            cell.y = Mathf.FloorToInt(origin.y);

        cell.y += DropHeight;
        return cell;
    }

    public static Vector3Int OffScreenFromPlayer() => OffScreen(Main.PlayerInfo.position);
}
