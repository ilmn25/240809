using UnityEngine;

public static class ExchangerResidency
{
    private const int RespawnDays = 3;
    private const float SpawnRadius = 3f;

    private static Info _active;

    public static void Subscribe()
    {
        Session.Started += EnsurePresence;
        Session.Ended += Clear;
        Environment.DayTriggered += OnDay;
        Storage.OnChanged += OnStorageChanged;
    }

    public static void OnDied()
    {
        if (Save.Inst == null) return;
        _active = null;
        Save.Inst.exchangerRespawnDay = Save.Inst.day + RespawnDays;
    }

    private static void Clear() => _active = null;

    private static void OnDay(int day) => EnsurePresence();

    private static void OnStorageChanged(Storage storage)
    {
        if (Save.Inst == null || Save.Inst.exchangerArrived) return;
        if (storage?.info is not PlayerInfo) return;
        EnsurePresence();
    }

    private static void EnsurePresence()
    {
        if (!Helper.IsHost() || Save.Inst == null || Main.PlayerInfo == null) return;
        if (IsAlive(_active)) return;

        Save save = Save.Inst;
        if (!save.exchangerArrived)
        {
            if (Gen.Dictionary[save.current].RegenerateOnVisit) return;
            if (!HoldsOverCopperStack(Main.PlayerInfo)) return;
            save.exchangerArrived = true;
            save.exchangerWorld = save.current;
            save.exchangerRespawnDay = save.day;
        }
        if (save.current != save.exchangerWorld || save.day < save.exchangerRespawnDay) return;

        Vector3Int cell = SpawnPlacement.Around(save.worlds[save.exchangerWorld].SpawnPoint, SpawnRadius);
        if (!NavMap.TryFindSurface(ref cell)) cell = save.worlds[save.exchangerWorld].SpawnPoint;
        _active = Entity.Spawn(ID.Exchanger, cell);
    }

    private static bool IsAlive(Info info) =>
        info != null && !info.Destroyed && info.Machine != null;

    private static bool HoldsOverCopperStack(PlayerInfo player) =>
        player.Storage.Count(ID.Copper) + (player.Backpack?.Count(ID.Copper) ?? 0) > Item.CoinsPerTier;
}
