using UnityEngine;
using Random = UnityEngine.Random;

public static class Event
{
    private static bool _initialized;

    public static void Initialize()
    {
        if (_initialized) return;
        _initialized = true;

        RaidEvent.Subscribe();
        Weather.Initialize();
        EncounterDirector.Subscribe();
    }

    /// <summary>Random position a set distance from a center point, shared by
    /// world events (raids, caravans, visitors).</summary>
    public static Vector3Int SpawnPointAround(Vector3Int center, float distance)
    {
        float angle = Random.Range(0f, Mathf.PI * 2f);
        Vector3 offset = new Vector3(Mathf.Cos(angle) * distance, 5f, Mathf.Sin(angle) * distance);
        return center + Vector3Int.FloorToInt(offset);
    }

    /// <summary>Spawn position a set distance from the current player.</summary>
    public static Vector3Int SpawnPointAroundPlayer(float distance)
    {
        return SpawnPointAround(Vector3Int.FloorToInt(Main.PlayerInfo.position), distance);
    }
}
 
