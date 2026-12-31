using Mirror;

public struct BroadcastBellStateMessage : NetworkMessage
{
    public string uid;
    public byte phase;
    public bool fastAscent;
}

public static class BroadcastBellSync
{
    private static bool _registered;

    public static void RegisterHandlers()
    {
        if (_registered) return;
        NetworkClient.ReplaceHandler<BroadcastBellStateMessage>(OnClientState, false);
        _registered = true;
    }

    public static void UnregisterHandlers()
    {
        if (!_registered) return;
        NetworkClient.UnregisterHandler<BroadcastBellStateMessage>();
        _registered = false;
    }

    public static void Broadcast(BroadcastBellInfo info)
    {
        if (!Helper.IsHost() || !NetworkServer.active || info == null) return;
        NetworkServer.SendToReady(new BroadcastBellStateMessage
        {
            uid = info.uid,
            phase = (byte)info.Phase,
            fastAscent = info.FastAscent,
        });
    }

    private static void OnClientState(BroadcastBellStateMessage msg)
    {
        if (Helper.IsHost()) return;
        if (!Info.Dictionary.TryGetValue(msg.uid, out Info info) || info is not BroadcastBellInfo bell) return;
        bell.Phase = (BroadcastBellPhase)msg.phase;
        bell.FastAscent = msg.fastAscent;
    }
}
