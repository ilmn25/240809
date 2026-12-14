using Mirror;

public struct TorchStandRelayMessage : NetworkMessage
{
    public string uid;
    public int durability;
}

public struct TorchStandStateMessage : NetworkMessage
{
    public string uid;
    public int durability;
}

public static class TorchStandSync
{
    private static bool _registered;

    public static void RegisterHandlers()
    {
        if (_registered) return;
        NetworkServer.ReplaceHandler<TorchStandRelayMessage>(OnServerRelay, false);
        NetworkClient.ReplaceHandler<TorchStandStateMessage>(OnClientState, false);
        _registered = true;
    }

    public static void UnregisterHandlers()
    {
        if (!_registered) return;
        NetworkServer.UnregisterHandler<TorchStandRelayMessage>();
        NetworkClient.UnregisterHandler<TorchStandStateMessage>();
        _registered = false;
    }

    public static void Send(TorchStandMachine stand, TorchStandInfo info)
    {
        if (NetworkServer.active)
        {
            NetworkServer.SendToReady(new TorchStandStateMessage
            {
                uid = stand.Info.uid,
                durability = info.TorchDurability
            });
        }
        else if (NetworkClient.isConnected)
        {
            NetworkClient.Send(new TorchStandRelayMessage
            {
                uid = stand.Info.uid,
                durability = info.TorchDurability
            });
        }
    }

    private static void OnServerRelay(NetworkConnectionToClient conn, TorchStandRelayMessage msg)
    {
        if (!NetworkServer.active) return;
        if (!TryGet(msg.uid, out TorchStandMachine stand, out TorchStandInfo info)) return;

        stand.ApplyState(msg.durability);
        NetworkServer.SendToReady(new TorchStandStateMessage
        {
            uid = msg.uid,
            durability = info.TorchDurability
        });
    }

    private static void OnClientState(TorchStandStateMessage msg)
    {
        if (Helper.IsHost()) return;
        if (!TryGet(msg.uid, out TorchStandMachine stand, out _)) return;

        stand.ApplyState(msg.durability);
    }

    private static bool TryGet(string uid, out TorchStandMachine stand, out TorchStandInfo info)
    {
        stand = null;
        info = null;
        if (!Info.Dictionary.TryGetValue(uid, out Info found)) return false;
        stand = found.Machine as TorchStandMachine;
        info = found as TorchStandInfo;
        return stand != null && info != null;
    }
}
