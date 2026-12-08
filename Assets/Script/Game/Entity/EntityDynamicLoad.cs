using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Manages active mob entities. Mobs are never persisted to chunks — Raid handles
/// spawning/respawning. Entities out of player logic range are simply discarded.
/// </summary>
public class EntityDynamicLoad 
{
    private static readonly List<EntityMachine> _activeEntities = new List<EntityMachine>();
    private static readonly List<EntityMachine> _removeList = new List<EntityMachine>();
    public static List<EntityMachine> ActiveEntities => _activeEntities;

    public static void ForgetEntity(EntityMachine entity)
    {
        if (entity == null) return;
        while (_activeEntities.Remove(entity)) { }
    }

    public static void InviteEntity(EntityMachine entity)
    {
        if (entity == null) return;
        if (_activeEntities.Contains(entity)) return;
        _activeEntities.Add(entity);
    }

    public static void OnChunkTraverse()
    {
        if (!Helper.IsHost()) return;
        ScanAndUnload();
    }

    /// <summary>Discard mobs far from all players (Raid will respawn them).</summary>
    private static void ScanAndUnload()
    {
        _removeList.Clear();
        foreach (var entityMachine in _activeEntities)
        {
            // Placed wagons hold the party's cargo — never discard one for being far away.
            if (entityMachine is CarriageMachine) continue;
            Vector3Int entityChunkPosition = World.GetChunkCoordinate(entityMachine.transform.position);
            if (!Scene.AnyPlayerInChunkRange(entityChunkPosition, Scene.LogicDistance))
                _removeList.Add(entityMachine);
        }
        foreach (var entityMachine in _removeList)
        {
            EntitySync.BroadcastEntityUnload(entityMachine.Info);
            entityMachine.Unload();
        }
    }

    /// <summary>Unload all mobs — no persistence (Raid handles respawns).</summary>
    public static void UnloadWorld()
    {
        if (!Helper.IsHost()) return;

        _removeList.Clear();
        _removeList.AddRange(_activeEntities);
        foreach (EntityMachine entityMachine in _removeList)
        {
            EntitySync.BroadcastEntityUnload(entityMachine.Info);
            entityMachine.Unload();
        }
    }
}
 