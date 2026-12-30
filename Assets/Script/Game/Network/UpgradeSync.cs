using Mirror;

public struct ClientUpgradeRequestMessage : NetworkMessage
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
        NetworkServer.ReplaceHandler<ClientUpgradeRequestMessage>(OnServerRequest, false);
        NetworkClient.ReplaceHandler<UpgradeAppliedMessage>(OnClientApplied, false);
        _registered = true;
    }

    public static void UnregisterHandlers()
    {
        if (!_registered) return;
        NetworkServer.UnregisterHandler<ClientUpgradeRequestMessage>();
        NetworkClient.UnregisterHandler<UpgradeAppliedMessage>();
        _registered = false;
    }

    public static void Clear() => _registered = false;

    public static void Grant(PlayerInfo player, UpgradeId upgrade)
    {
        Upgrades.Apply(player, upgrade);
        NetworkServer.SendToReady(new UpgradeAppliedMessage
        {
            playerUid = player.uid,
            upgrade = (int)upgrade,
        });
    }

    public static void RequestUpgrade(string playerUid, UpgradeId upgrade)
    {
        if (!NetworkClient.isConnected) return;
        NetworkClient.Send(new ClientUpgradeRequestMessage
        {
            playerUid = playerUid,
            upgrade = (int)upgrade,
        });
    }

    private static void OnServerRequest(NetworkConnectionToClient conn, ClientUpgradeRequestMessage msg)
    {
        if (!NetworkServer.active) return;
        if (!TryPlayer(msg.playerUid, msg.upgrade, out PlayerInfo player, out UpgradeId upgrade)) return;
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
