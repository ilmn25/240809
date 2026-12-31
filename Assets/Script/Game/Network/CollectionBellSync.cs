using Mirror;

public struct CollectionBellStateMessage : NetworkMessage
{
    public string uid;
    public byte phase;
    public float remaining;
    public bool fastAscent;
}

public static class CollectionBellSync
{
    private static bool _registered;

    public static void RegisterHandlers()
    {
        if (_registered) return;
        NetworkClient.ReplaceHandler<CollectionBellStateMessage>(OnClientState, false);
        _registered = true;
    }

    public static void UnregisterHandlers()
    {
        if (!_registered) return;
        NetworkClient.UnregisterHandler<CollectionBellStateMessage>();
        _registered = false;
    }

    public static void Broadcast(CollectionBellInfo info)
    {
        if (!Helper.IsHost() || !NetworkServer.active || info == null) return;
        NetworkServer.SendToReady(new CollectionBellStateMessage
        {
            uid = info.uid,
            phase = (byte)info.Phase,
            remaining = info.Remaining,
            fastAscent = info.FastAscent,
        });
    }

    private static void OnClientState(CollectionBellStateMessage msg)
    {
        if (Helper.IsHost()) return;
        if (!Info.Dictionary.TryGetValue(msg.uid, out Info info) || info is not CollectionBellInfo bell) return;
        bell.Phase = (CollectionBellPhase)msg.phase;
        bell.Remaining = msg.remaining;
        bell.FastAscent = msg.fastAscent;
    }
}
