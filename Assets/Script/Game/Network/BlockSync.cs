using Mirror;
using UnityEngine;

public struct BlockChangeMessage : NetworkMessage
{
    public Vector3Int coordinate;
    public int blockId;
}

/// <summary>Single hook for block edits: World.SetBlock calls OnBlockChanged on every peer.
/// Clients send an intent, the host applies and broadcasts the block change to all clients.</summary>
public static class BlockSync
{
    private static bool _applyingRemote;

    public static void RegisterHandlers()
    {
        NetworkClient.ReplaceHandler<BlockChangeMessage>(OnClientBlockChange, false);
    }

    public static void OnBlockChanged(Vector3Int coordinate, int blockId)
    {
        if (_applyingRemote) return;
        if (NetworkServer.active)
            NetworkServer.SendToReady(new BlockChangeMessage { coordinate = coordinate, blockId = blockId });
        else
            Intents.Send(IntentKind.SetBlock, blockId, coordinate);
    }

    private static void OnClientBlockChange(BlockChangeMessage msg)
    {
        if (Helper.IsHost() || Save.Inst == null) return;
        if (World.GetBlock(msg.coordinate) == msg.blockId) return;
        _applyingRemote = true;
        World.SetBlock(msg.coordinate, msg.blockId);
        _applyingRemote = false;
    }
}
