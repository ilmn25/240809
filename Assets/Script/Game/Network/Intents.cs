using Mirror;
using UnityEngine;

public enum IntentKind : byte { PlaceStructure, DropItem, SetBlock, LeaveDive, LaunchDive, CallCollectionBell, DepartPort }

public struct ClientIntentMessage : NetworkMessage
{
    public IntentKind kind;
    public int id;
    public Vector3 position;
    public int amount;
}

/// <summary>Single client > host entry point for world mutations. The host validates and
/// applies; results replicate through the normal sync channels.</summary>
public static class Intents
{
    public static void RegisterHandlers()
    {
        NetworkServer.ReplaceHandler<ClientIntentMessage>(OnServerIntent, false);
    }

    public static void Send(IntentKind kind, int id, Vector3 position = default, int amount = 1)
    {
        if (Helper.IsHost() || !NetworkClient.isConnected) return;
        NetworkClient.Send(new ClientIntentMessage { kind = kind, id = id, position = position, amount = amount });
    }

    private static void OnServerIntent(NetworkConnectionToClient conn, ClientIntentMessage msg)
    {
        if (!NetworkServer.active) return;
        switch (msg.kind)
        {
            case IntentKind.PlaceStructure:
                if (!Entity.Dictionary.TryGetValue((ID)msg.id, out Entity entity) || !entity.StaticLoad) return;
                if (Entity.Spawn((ID)msg.id, Vector3Int.FloorToInt(msg.position)) is StructureInfo structure)
                    structure.PlayerBuilt = Item.GetItem((ID)msg.id) is { Type: ItemType.Structure };
                break;
            case IntentKind.DropItem:
                if (msg.amount <= 0) return;
                Entity.SpawnItem((ID)msg.id, msg.position, amount: msg.amount);
                break;
            case IntentKind.SetBlock:
                if (!World.IsInWorldBounds(msg.position)) return;
                Vector3Int cell = Vector3Int.FloorToInt(msg.position);
                if (World.GetBlock(cell) == msg.id) return;
                World.SetBlock(cell, msg.id);
                break;
            case IntentKind.LeaveDive:
                Dive.ServerLeave();
                break;
            case IntentKind.LaunchDive:
                if (msg.id < 0 || msg.id >= Destinations.All.Length) return;
                Dive.Launch(Destinations.All[msg.id]);
                break;
            case IntentKind.CallCollectionBell:
                CollectionBell.ServerCall();
                break;
            case IntentKind.DepartPort:
                Dive.DepartPort();
                break;
        }
    }
}
