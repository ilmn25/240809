using System;

public static class Session
{
    public static event Action Started;
    public static event Action Ended;

    public static void Start() => Started?.Invoke();

    public static void End()
    {
        ReleasePlayers();
        ClearSync();
        World.UnloadWorld();
        Ended?.Invoke();
    }

    public static void ReleasePlayers()
    {
        if (Save.Inst == null) return;
        foreach (PlayerInfo player in Save.Inst.players)
            if (player.Machine != null)
            {
                ObjectPool.ReturnObject(player.Machine.gameObject);
                player.Machine = null;
            }
    }

    public static void ClearSync()
    {
        SaveSync.Clear();
        DropSync.Clear();
        EffectSync.Clear();
        PlayerSync.Clear();
        StorageSync.Clear();
        ItemSync.Clear();
    }
}
