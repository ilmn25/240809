using Mirror;

public struct ClientUpgradePickMessage : NetworkMessage
{
    public string cacheUid;
    public string playerUid;
    public int upgrade;
}

public struct ClientUpgradeChooseMessage : NetworkMessage
{
    public string playerUid;
    public int upgrade;
}

public struct UpgradeAppliedMessage : NetworkMessage
{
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
        NetworkServer.ReplaceHandler<ClientUpgradeChooseMessage>(OnServerChoose, false);
        NetworkClient.ReplaceHandler<UpgradeAppliedMessage>(OnClientApplied, false);
        _registered = true;
    }

    public static void UnregisterHandlers()
    {
        if (!_registered) return;
        NetworkServer.UnregisterHandler<ClientUpgradePickMessage>();
        NetworkServer.UnregisterHandler<ClientUpgradeChooseMessage>();
        NetworkClient.UnregisterHandler<UpgradeAppliedMessage>();
        _registered = false;
    }

    public static void Clear() => _registered = false;

    public static bool Grant(PlayerInfo player, UpgradeId upgrade)
    {
        if (Upgrades.IsMaxed(player, upgrade)) return false;

        Upgrades.Apply(player, upgrade);
        NetworkServer.SendToReady(new UpgradeAppliedMessage
        {
            playerUid = player.uid,
            upgrade = (int)upgrade,
        });
        return true;
    }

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

    public static void RequestChoose(string playerUid, UpgradeId upgrade)
    {
        if (!NetworkClient.isConnected) return;
        NetworkClient.Send(new ClientUpgradeChooseMessage
        {
            playerUid = playerUid,
            upgrade = (int)upgrade,
        });
    }

    private static void OnServerPick(NetworkConnectionToClient conn, ClientUpgradePickMessage msg)
    {
        if (!NetworkServer.active) return;
        if (!Info.Dictionary.TryGetValue(msg.cacheUid, out Info cache)) return;
        if (cache.Machine is not UpgradeCacheMachine || cache.Destroyed) return;
        if (!TryPlayer(msg.playerUid, msg.upgrade, out PlayerInfo player, out UpgradeId upgrade)) return;

        if (!Grant(player, upgrade)) return;
        cache.Destroy();
    }

    private static void OnServerChoose(NetworkConnectionToClient conn, ClientUpgradeChooseMessage msg)
    {
        if (!NetworkServer.active) return;
        if (!TryPlayer(msg.playerUid, msg.upgrade, out PlayerInfo player, out UpgradeId upgrade)) return;
        if (player.PendingLevelUps <= 0 || Upgrades.IsMaxed(player, upgrade)) return;
        player.PendingLevelUps--;
        Grant(player, upgrade);
    }

    private static bool TryPlayer(string playerUid, int rawUpgrade, out PlayerInfo player, out UpgradeId upgrade)
    {
        player = null;
        upgrade = (UpgradeId)rawUpgrade;
        if (!System.Enum.IsDefined(typeof(UpgradeId), upgrade)) return false;
        if (!Info.Dictionary.TryGetValue(playerUid, out Info info) || info is not PlayerInfo infoPlayer) return false;

        player = infoPlayer;
        return true;
    }

    private static void OnClientApplied(UpgradeAppliedMessage msg)
    {
        if (Helper.IsHost()) return;
        if (!System.Enum.IsDefined(typeof(UpgradeId), (UpgradeId)msg.upgrade)) return;
        if (!Info.Dictionary.TryGetValue(msg.playerUid, out Info info) || info is not PlayerInfo player) return;

        Upgrades.Apply(player, (UpgradeId)msg.upgrade);
    }
}
