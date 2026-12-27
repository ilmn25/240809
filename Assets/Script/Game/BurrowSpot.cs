using UnityEngine;
using Random = UnityEngine.Random;

public static class BurrowSpot
{
    private const int Attempts = 8;
    private const int SurfaceTolerance = 6;

    public static Vector3 Pick(Vector3 origin, Vector3 near, float minRange, float maxRange, float minSeparation)
    {
        Vector3 best = origin;
        float bestSeparation = -1f;
        for (int attempt = 0; attempt < Attempts; attempt++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float distance = Random.Range(minRange, maxRange);
            Vector3Int cell = Vector3Int.FloorToInt(near + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * distance);
            if (!NavMap.TryFindSurface(ref cell)) continue;
            if (Mathf.Abs(cell.y - origin.y) > SurfaceTolerance) continue;

            Vector3 candidate = new Vector3(cell.x + 0.5f, cell.y, cell.z + 0.5f);
            float separation = FlatDistance(candidate, origin);
            if (separation >= minSeparation) return candidate;
            if (separation > bestSeparation)
            {
                bestSeparation = separation;
                best = candidate;
            }
        }
        return best;
    }

    private static float FlatDistance(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x;
        float dz = a.z - b.z;
        return Mathf.Sqrt(dx * dx + dz * dz);
    }
}
