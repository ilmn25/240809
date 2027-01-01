using System.Collections.Generic;
using UnityEngine;

public static class CollectionBell
{
    public const float CountdownSeconds = 30f;
    public const float QuotaDeadlineSeconds = 60f;
    public const float DropDuration = 0.4f;
    private const float MinSettleSeconds = 7f;
    private const float MaxSettleSeconds = 13f;

    public static float SettleDelay => UnityEngine.Random.Range(MinSettleSeconds, MaxSettleSeconds);

    private const int LandingAttempts = 32;
    private const float MinShipDistance = 6f;
    private const float MaxShipDistance = 8f;

    public static readonly List<CollectionBellInfo> Bells = new List<CollectionBellInfo>();
    public static bool PendingQuotaDeadline;

    public static bool HasBell
    {
        get
        {
            TrimDestroyed();
            return Bells.Count > 0;
        }
    }
    public static int Cargo
    {
        get
        {
            TrimDestroyed();
            int total = 0;
            foreach (CollectionBellInfo bell in Bells) total += Trade.Worth(bell.Storage);
            return total;
        }
    }
    public static float Countdown
    {
        get
        {
            TrimDestroyed();
            float remaining = 0f;
            foreach (CollectionBellInfo bell in Bells)
                if (bell.Phase == BellDropPhase.Landed) remaining = Mathf.Max(remaining, bell.Remaining);
            return remaining;
        }
    }
    public static bool HasQuotaDeadlineBell
    {
        get
        {
            TrimDestroyed();
            foreach (CollectionBellInfo bell in Bells)
                if (bell.QuotaDeadline) return true;
            return false;
        }
    }

    private static void TrimDestroyed()
    {
        for (int i = Bells.Count - 1; i >= 0; i--)
            if (Bells[i].Destroyed) Bells.RemoveAt(i);
    }

    public static void Register(CollectionBellInfo info)
    {
        if (!Bells.Contains(info)) Bells.Add(info);
    }

    public static void Unregister(CollectionBellInfo info) => Bells.Remove(info);

    public static void Reset() => Bells.Clear();

    public static void HostSpawnQuotaBell(int index)
    {
        if (!Helper.IsHost() || !World.IsHub) return;
        if (!Ship.TryGetHubBellCell(index, out Vector3Int cell)) return;
        PendingQuotaDeadline = true;
        Entity.Spawn(ID.CollectionBell, cell);
        PendingQuotaDeadline = false;
    }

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
            if (Ship.TryGetHubBellCell(Ship.HubBellCenterIndex, out Vector3Int hubCell)) Entity.Spawn(ID.CollectionBell, hubCell);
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
