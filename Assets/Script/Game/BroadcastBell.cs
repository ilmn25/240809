public static class BroadcastBell
{
    public static BroadcastBellInfo Current;

    public static bool HasBell => Current != null && !Current.Destroyed;
    public static bool Active => HasBell && Current.Phase is BroadcastBellPhase.Dropping or BroadcastBellPhase.Landed;

    public static void Register(BroadcastBellInfo info) => Current = info;

    public static void Unregister(BroadcastBellInfo info)
    {
        if (Current == info) Current = null;
    }

    public static void Reset() => Current = null;

    public static void ShowInstructions()
    {
        if (!Helper.IsHost() || !World.IsHub || HasBell) return;
        if (Ship.TryGetBroadcastBellCell(out UnityEngine.Vector3Int cell))
            Entity.Spawn(ID.BroadcastBell, cell);
    }

    public static void PullUp()
    {
        if (Current?.Machine is BroadcastBellMachine machine)
            machine.PullUp(true);
    }
}
