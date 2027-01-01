using UnityEngine;

public static class CollectionBell
{
    public const float CountdownSeconds = 30f;
    public const float DropDuration = 0.4f;
    private const float MinSettleSeconds = 7f;
    private const float MaxSettleSeconds = 13f;

    public static float SettleDelay => UnityEngine.Random.Range(MinSettleSeconds, MaxSettleSeconds);

    private const int LandingAttempts = 32;
    private const float MinShipDistance = 6f;
    private const float MaxShipDistance = 8f;

    public static CollectionBellInfo Current;

    public static bool HasBell => Current != null && !Current.Destroyed;
    public static int Cargo => HasBell ? Trade.Worth(Current.Storage) : 0;
    public static float Countdown => HasBell && Current.Phase == BellDropPhase.Landed ? Current.Remaining : 0f;

    public static void Register(CollectionBellInfo info) => Current = info;

    public static void Unregister(CollectionBellInfo info)
    {
        if (Current == info) Current = null;
    }

    public static void Reset() => Current = null;

    public static void Call()
    {
        if (Helper.IsHost()) HostCall();
        else Intents.Send(IntentKind.CallCollectionBell, 0);
    }

    public static void ServerCall() => HostCall();

    private static void HostCall()
    {
        if (HasBell) return;
        if (World.IsHub)
        {
            if (Ship.TryGetHubBellCell(out Vector3Int hubCell)) Entity.Spawn(ID.CollectionBell, hubCell);
            return;
        }
        if (!Dive.InDive || Dive.Resolved) return;
        if (!TryFindLandingCell(World.Inst, out Vector3Int cell)) return;
        Entity.Spawn(ID.CollectionBell, cell);
    }

    private static bool TryFindLandingCell(World world, out Vector3Int cell)
    {
        Vector3Int spawn = world.SpawnPoint;
        float shipRadius = world.ShipSide * 0.5f;
        for (int attempt = 0; attempt < LandingAttempts; attempt++)
        {
            float angle = UnityEngine.Random.value * Mathf.PI * 2f;
            float distance = shipRadius + UnityEngine.Random.Range(MinShipDistance, MaxShipDistance);
            int x = spawn.x + Mathf.RoundToInt(Mathf.Cos(angle) * distance);
            int z = spawn.z + Mathf.RoundToInt(Mathf.Sin(angle) * distance);
            if (!World.IsInWorldBounds(x, 0, z) || FootprintTouchesShip(world, x, z)) continue;
            int y = GenBlocks.FindSurfaceY(world, x, z);
            if (y < 0 || !FootprintOnGround(world, x, y, z)) continue;
            cell = new Vector3Int(x, y, z);
            return true;
        }
        cell = default;
        return false;
    }

    private static bool FootprintTouchesShip(World world, int x, int z)
    {
        for (int dx = 0; dx < 2; dx++)
        for (int dz = 0; dz < 2; dz++)
            if (Ship.ColumnInside(world, x + dx, z + dz)) return true;
        return false;
    }

    private static bool FootprintOnGround(World world, int x, int y, int z)
    {
        for (int dx = 0; dx < 2; dx++)
        for (int dz = 0; dz < 2; dz++)
            if (GenBlocks.FindSurfaceY(world, x + dx, z + dz) != y) return false;
        return true;
    }
}
