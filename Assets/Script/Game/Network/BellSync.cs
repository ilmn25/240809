using Mirror;

public struct BellStateMessage : NetworkMessage
{
    public string uid;
    public byte phase;
    public float remaining;
    public bool fastAscent;
}

public static class BellSync
{
    private static bool _registered;

    public static void RegisterHandlers()
    {
        if (_registered) return;
        NetworkClient.ReplaceHandler<BellStateMessage>(OnClientState, false);
        _registered = true;
    }

    public static void UnregisterHandlers()
    {
        if (!_registered) return;
        NetworkClient.UnregisterHandler<BellStateMessage>();
        _registered = false;
    }

    public static void Broadcast(Info info, BellDropPhase phase, float remaining, bool fastAscent)
    {
        if (!Helper.IsHost() || !NetworkServer.active || info == null) return;
        NetworkServer.SendToReady(new BellStateMessage
        {
            uid = info.uid,
            phase = (byte)phase,
            remaining = remaining,
            fastAscent = fastAscent,
        });
    }

    private static void OnClientState(BellStateMessage msg)
    {
        if (Helper.IsHost()) return;
        if (!Info.Dictionary.TryGetValue(msg.uid, out Info info)) return;
        switch (info)
        {
            case CollectionBellInfo collection:
                collection.Phase = (BellDropPhase)msg.phase;
                collection.Remaining = msg.remaining;
                collection.FastAscent = msg.fastAscent;
                break;

            case BroadcastBellInfo broadcast:
                broadcast.Phase = (BellDropPhase)msg.phase;
                broadcast.FastAscent = msg.fastAscent;
                break;
        }
    }
}
