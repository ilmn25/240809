using Mirror;

/// <summary>Client â†’ Server: request to toggle a lamp by uid.</summary>
public struct LampToggleMessage : NetworkMessage
{
    public string uid;
}

/// <summary>Server â†’ Clients: authoritative lamp light state.</summary>
public struct LampStateMessage : NetworkMessage
{
    public string uid;
    public bool on;
}

/// <summary>Syncs the lamp's on/off light state between host and clients.
/// Static structures are not part of the periodic entity batch, so lamp
/// toggles travel on their own small message. Joining clients get the
/// correct state from the full-save transfer (GlowOn is serialized).</summary>
public static class LampSync
{
    private static bool _registered;

    public static void RegisterHandlers()
    {
        if (_registered) return;
        NetworkServer.ReplaceHandler<LampToggleMessage>(OnServerLampToggle, false);
        NetworkClient.ReplaceHandler<LampStateMessage>(OnClientLampState, false);
        _registered = true;
    }

    public static void UnregisterHandlers()
    {
        if (!_registered) return;
        NetworkServer.UnregisterHandler<LampToggleMessage>();
        NetworkClient.UnregisterHandler<LampStateMessage>();
        _registered = false;
    }

    public static void Clear()
    {
        _registered = false;
    }

    /// <summary>Called by a toggleable structure right after a local toggle.
    /// Host broadcasts the new state; a client relays the request to the host.</summary>
    public static void Toggle(StructureMachine machine, StructureInfo structureInfo)
    {
        if (NetworkServer.active)
        {
            NetworkServer.SendToReady(new LampStateMessage
            {
                uid = machine.Info.uid,
                on = structureInfo.GlowOn
            });
        }
        else if (NetworkClient.isConnected)
        {
            NetworkClient.Send(new LampToggleMessage { uid = machine.Info.uid });
        }
    }

    private static StructureInfo Toggleable(Info info) =>
        info is StructureInfo { Machine: LampMachine or ConstructionStationMachine } structure ? structure : null;

    private static void OnServerLampToggle(NetworkConnectionToClient conn, LampToggleMessage msg)
    {
        if (!NetworkServer.active) return;
        if (!Info.Dictionary.TryGetValue(msg.uid, out Info info)) return;
        StructureInfo structure = Toggleable(info);
        if (structure == null) return;

        // Flip the authoritative state; the broadcast below updates every client.
        structure.GlowOn = !structure.GlowOn;
        NetworkServer.SendToReady(new LampStateMessage
        {
            uid = msg.uid,
            on = structure.GlowOn
        });
    }

    private static void OnClientLampState(LampStateMessage msg)
    {
        // Host applies toggles locally already â€” ignore its own broadcast.
        if (Helper.IsHost()) return;
        if (!Info.Dictionary.TryGetValue(msg.uid, out Info info)) return;
        StructureInfo structure = Toggleable(info);
        if (structure == null) return;

        structure.GlowOn = msg.on;
    }
}
