using Mirror;

public struct ClientUpgradePickMessage : NetworkMessage
{
    public string cacheUid;
    public string playerUid;
    public int upgrade;
}

public static class UpgradeSync
{
    private static bool _registered;

    public static void RegisterHandlers()
    {
        if (_registered) return;
        NetworkServer.ReplaceHandler<ClientUpgradePickMessage>(OnServerPick, false);
        _registered = true;
    }

    public static void UnregisterHandlers()
    {
        if (!_registered) return;
        NetworkServer.UnregisterHandler<ClientUpgradePickMessage>();
        _registered = false;
    }

    public static void Clear() => _registered = false;

    public static void Request(string cacheUid, string playerUid, UpgradeId upgrade)
    {
        if (!NetworkClient.isConnected) return;
        NetworkClient.Send(new ClientUpgradePickMessage
        {
            cacheUid = cacheUid,
            playerUid = playerUid,
            upgrade = (int)upgrade,
        });
    }

    private static void OnServerPick(NetworkConnectionToClient conn, ClientUpgradePickMessage msg)
    {
        if (!NetworkServer.active) return;
        if (!Info.Dictionary.TryGetValue(msg.cacheUid, out Info cache)) return;
        if (cache.Machine is not UpgradeCacheMachine || cache.Destroyed) return;
        if (!Info.Dictionary.TryGetValue(msg.playerUid, out Info info) || info is not PlayerInfo player) return;

        Upgrades.Apply(player, (UpgradeId)msg.upgrade);
        cache.Destroy();
    }
}
