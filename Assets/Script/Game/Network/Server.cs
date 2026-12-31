using System;
using System.Collections;
using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using Mirror;
using UnityEngine;

public static class Server
{
    internal const int MaxSnapshotChunkSize = 12000;
    private const int DefaultHostPort = 7777;
    private const string DefaultHostAddress = "127.0.0.1";
    private static bool handlersRegistered;
    private static bool _disconnecting;
    private static bool networkSpawned;
    private static readonly Action<NetworkConnectionToClient> serverConnectedHandler = conn => NetworkManager.singleton.StartCoroutine(OnServerConnected(conn));
    private static GameObject networkPrefab;
    static Server()
    {
        networkPrefab = Resources.Load<GameObject>("Prefab/Network");
        NetworkClient.RegisterPrefab(networkPrefab);
        NetworkManager.singleton.spawnPrefabs.Add(networkPrefab);
    }

    public static IEnumerator StartHost(bool newGame = false)
    {
        if (NetworkClient.isConnected)
            NetworkManager.singleton.StopClient();

        if (Save.Inst == null)
            Save.Set(new Save(GenType.Ship));

        ScreenFade.FadeOut(0.5f);
        yield return new WaitForSeconds(0.7f);

        PortTransport transport = Transport.active as PortTransport;
        int port = DefaultHostPort;
        while (IsPortInUse(port)) port++;
        if (transport != null) transport.Port = (ushort)port;

        NetworkManager.singleton.StartHost();
        networkSpawned = false;
        Scene.LoadWorld(newGame);
        Saves.SaveGameNow();
        RegisterHandlers();
    }

    public static void PrintJoinPrompt() => Console.Print($"IP: {HostEndpoint()}\nUse this address to join your game");

    public static IEnumerator StartClient(string address = null)
    {
        if (NetworkServer.active)
            StopHost();

        // Clear any previous save so Save.Inst stays null until the host's full save arrives.
        // A non-null (placeholder or stale-from-previous-host) save lets PlayerSync process
        // messages during the transfer and fire TryInitializeScene prematurely, locking the
        // client out of Game mode (no HUD / control). Matters when leaving one host and
        // joining another.
        Save.Set(null);

        ScreenFade.FadeOut(0.5f);
        yield return new WaitForSeconds(0.7f);

        TryParseAddress(address, out string host, out ushort port);
        if (Transport.active is PortTransport transport) transport.Port = port;
        NetworkManager.singleton.networkAddress = host;
        NetworkManager.singleton.StartClient();
        RegisterHandlers(); 
    }

    public static bool TryParseAddress(string input, out string host, out ushort port)
    {
        host = DefaultHostAddress;
        port = DefaultHostPort;
        if (string.IsNullOrWhiteSpace(input)) return true;
        int colon = input.LastIndexOf(':');
        if (colon < 0)
        {
            host = input;
            return true;
        }
        host = colon == 0 ? DefaultHostAddress : input.Substring(0, colon);
        return ushort.TryParse(input.Substring(colon + 1), out port) && port > 0;
    }

    public static string HostIp() => LocalAddress();

    public static string HostEndpoint()
    {
        int port = NetworkServer.active && Transport.active is PortTransport transport ? transport.Port : DefaultHostPort;
        return LocalAddress() + ":" + port;
    }

    private static string LocalAddress()
    {
        string fallback = DefaultHostAddress;
        foreach (NetworkInterface nic in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (nic.OperationalStatus != OperationalStatus.Up || nic.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
            IPInterfaceProperties props = nic.GetIPProperties();
            bool hasGateway = false;
            foreach (GatewayIPAddressInformation gw in props.GatewayAddresses)
                if (gw.Address.AddressFamily == AddressFamily.InterNetwork && !gw.Address.Equals(IPAddress.Any)) hasGateway = true;
            foreach (UnicastIPAddressInformation info in props.UnicastAddresses)
            {
                if (info.Address.AddressFamily != AddressFamily.InterNetwork) continue;
                if (hasGateway) return info.Address.ToString();
                if (fallback == DefaultHostAddress) fallback = info.Address.ToString();
            }
        }
        return fallback;
    }

    public static void StopHost()
    {
        NetworkManager.singleton.StopHost();
        networkSpawned = false;
        UnregisterHandlers();
        handlersRegistered = false;
        if (Transport.active is PortTransport transport) transport.Port = DefaultHostPort;
    }

    private static void UnregisterHandlers()
    {
        NetworkClient.OnConnectedEvent -= OnClientConnected;
        NetworkClient.OnDisconnectedEvent -= OnClientDisconnected;
        NetworkServer.OnConnectedEvent -= serverConnectedHandler;
        NetworkServer.OnDisconnectedEvent -= PlayerSync.OnServerDisconnected;
        NetworkClient.UnregisterHandler<ServerToClientTextMessage>();
        NetworkServer.UnregisterHandler<ClientToServerTextMessage>();
        NetworkClient.UnregisterHandler<HostToClientFullSaveMessage>();
        NetworkClient.UnregisterHandler<HostToClientWorldSwitchMessage>();
        NetworkClient.UnregisterHandler<BatchEntityInfoMessage>();
        NetworkServer.UnregisterHandler<ClientIntentMessage>();
        NetworkClient.UnregisterHandler<BlockChangeMessage>();
        NetworkClient.UnregisterHandler<PlayerSyncMessage>();
        NetworkClient.UnregisterHandler<YourConnectionIdMessage>();
        NetworkServer.UnregisterHandler<ClientToServerPlayerMessage>();
        NetworkServer.UnregisterHandler<PlayerCancelTaskMessage>();
        LampSync.UnregisterHandlers();
        TorchStandSync.UnregisterHandlers();
        BarrelSync.UnregisterHandlers();
        PlanterSync.UnregisterHandlers();
        CollectionBellSync.UnregisterHandlers();
        BroadcastBellSync.UnregisterHandlers();
        UpgradeSync.UnregisterHandlers();
        Lightning.UnregisterHandlers();
        Dive.UnregisterHandlers();
    }

    private static void RegisterHandlers()
    {
        if (handlersRegistered) return;
        // Unregister first to prevent double-subscription if called again
        // (e.g. after a disconnect that didn't run UnregisterHandlers)
        NetworkClient.OnConnectedEvent -= OnClientConnected;
        NetworkClient.OnConnectedEvent += OnClientConnected;
        NetworkClient.OnDisconnectedEvent -= OnClientDisconnected;
        NetworkClient.OnDisconnectedEvent += OnClientDisconnected;
        Chat.RegisterHandlers();
        SaveSync.RegisterHandlers();
        EntitySync.RegisterHandlers();
        ItemSync.RegisterHandlers();
        PlayerSync.RegisterHandlers();
        StorageSync.RegisterHandlers();
        EffectSync.RegisterHandlers();
        ProjectileSync.RegisterHandlers();
        NavMapSync.RegisterHandlers();
        BlockSync.RegisterHandlers();
        Intents.RegisterHandlers();
        LampSync.RegisterHandlers();
        TorchStandSync.RegisterHandlers();
        BarrelSync.RegisterHandlers();
        PlanterSync.RegisterHandlers();
        CollectionBellSync.RegisterHandlers();
        BroadcastBellSync.RegisterHandlers();
        UpgradeSync.RegisterHandlers();
        Lightning.RegisterHandlers();
        Dive.RegisterHandlers();
        NetworkServer.OnConnectedEvent += serverConnectedHandler;
        NetworkServer.OnDisconnectedEvent += PlayerSync.OnServerDisconnected;
        NetTick.Start();
        handlersRegistered = true;
    }

    private static void OnClientConnected()
    {
        GUIMain.GUIMenu.Show(false);
    }

    private static void OnClientDisconnected()
    {
        if (_disconnecting) return;
        _disconnecting = true;
        Console.Print("Disconnected from host");

        // Clear HUD text, then switch to menu â€” stops game logic updates.
        // Environment.Update() still runs (called before the SceneMode guard in Main.Update()),
        // so the fade continues.
        if (Main.GUIHudText != null) Main.GUIHudText.text = "";
        GUIMain.OnGameEnd();
        Main.LeaveGame();

        // Reset client sync state immediately so a fast reconnect doesn't
        // inherit stale state (e.g. _clientSceneInitialized still true from
        // the previous session, which would block TryInitializeScene).
        PlayerSync.Clear();

        // Fade to black, then clean up players/world after it completes
        _ = new CoroutineTask(DisconnectCleanup());
    }

    private static IEnumerator DisconnectCleanup()
    {
        ScreenFade.FadeOut(0.5f);
        yield return new WaitForSeconds(0.7f);

        Session.ClearSync();
        handlersRegistered = false;
        Scene.Busy = false;
        World.UnloadWorld();

        if (Save.Inst != null) Save.Inst.phenomena = WeatherPhenomena.None;
        Environment.Snap(EnvironmentType.DayOvercast);
        _disconnecting = false;

        // Show main menu after disconnect â€” fade back in so the screen isn't
        // left black (QuitToMenu's FadeIn is overridden by this coroutine's FadeOut).
        GUIMain.GUIMenu.Show(true);
        ScreenFade.FadeIn(1f, 0f);
    }

    private static IEnumerator OnServerConnected(NetworkConnectionToClient conn)
    {
        while (!conn.isReady)
            yield return null;

        while (Scene.Busy || Intermission.Busy)
        {
            if (!NetworkServer.connections.ContainsKey(conn.connectionId)) yield break;
            yield return null;
        }
        if (!NetworkServer.connections.ContainsKey(conn.connectionId)) yield break;
 
        EntityStaticLoad.SnapshotToChunks();
        SaveSync.SendFullSave(conn, Save.Inst);
        ItemSync.SendActiveItems(conn);
        EntityStaticLoad.LoadActiveChunks();
        World.LoadWorld();
        if (!networkSpawned)
        {
            NetworkServer.Spawn(UnityEngine.Object.Instantiate(networkPrefab));
            networkSpawned = true;
        }

        PlayerSync.SendConnectionId(conn);

        // Notify all clients
        int userId = conn.connectionId + 1;
        NetworkServer.SendToReady(new ServerToClientTextMessage { text = $"User {userId} connected" });
    }

    private static bool IsPortInUse(int port)
    {
        try { IPGlobalProperties properties = IPGlobalProperties.GetIPGlobalProperties(); foreach (var endpoint in properties.GetActiveUdpListeners()) if (endpoint.Port == port) return true; foreach (var endpoint in properties.GetActiveTcpListeners()) if (endpoint.Port == port) return true; }
        catch { }
        return false;
    }

}
