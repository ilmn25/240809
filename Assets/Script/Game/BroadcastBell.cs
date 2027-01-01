public static class BroadcastBell
{
    public static BroadcastBellInfo Current;
    public static bool PendingDestroyed;
    public static BroadcastBellScript PendingScript = BroadcastBellScript.Instructions;

    private static int _quotaNoticeDay = -1;

    public static bool HasBell => Current != null && !Current.Destroyed;

    public static bool QuotaDeadlineActive => HasBell && Current.Script == BroadcastBellScript.QuotaDeadline &&
        Current.Phase is BellDropPhase.Dropping or BellDropPhase.Landed;

    private static bool CanShow => Helper.IsHost() && World.IsHub && !HasBell;

    public static void Register(BroadcastBellInfo info) => Current = info;

    public static void Unregister(BroadcastBellInfo info)
    {
        if (Current == info) Current = null;
    }

    public static void Reset() => Current = null;

    public static void ResetPending()
    {
        PendingDestroyed = false;
        _quotaNoticeDay = -1;
    }

    public static void ShowInstructions()
    {
        if (CanShow) Spawn(BroadcastBellScript.Instructions);
    }

    public static void ShowDestroyed()
    {
        if (!CanShow || !PendingDestroyed) return;
        Spawn(BroadcastBellScript.BellDestroyed);
        PendingDestroyed = false;
    }

    public static bool ShowQuotaDeadline()
    {
        if (!CanShow) return false;
        if (Save.Inst == null || !Save.Inst.QuotaDeadlineUnmet || _quotaNoticeDay == Save.Inst.day) return false;
        Spawn(BroadcastBellScript.QuotaDeadline);
        _quotaNoticeDay = Save.Inst.day;
        return true;
    }

    private static void Spawn(BroadcastBellScript script)
    {
        if (!Ship.TryGetBroadcastBellCell(out UnityEngine.Vector3Int cell)) return;
        PendingScript = script;
        Entity.Spawn(ID.BroadcastBell, cell);
        PendingScript = BroadcastBellScript.Instructions;
    }

    public static void PullUp(bool preShake = true)
    {
        if (Current?.Machine is BroadcastBellMachine machine)
            machine.PullUp(preShake);
    }
}
