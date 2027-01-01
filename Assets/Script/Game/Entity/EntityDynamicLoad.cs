using System.Collections.Generic;
using UnityEngine;

using Random = UnityEngine.Random;

/// <summary>
/// Manages active mob entities. Mobs are never persisted to chunks — Siege handles
/// spawning/respawning. Entities out of player logic range are simply discarded.
/// </summary>
public class EntityDynamicLoad 
{
    private const float DropDistanceMin = 12f;

    private static readonly List<EntityMachine> _activeEntities = new List<EntityMachine>();
    private static readonly List<EntityMachine> _removeList = new List<EntityMachine>();
    private static float _nextStragglerCheck;
    public static List<EntityMachine> ActiveEntities => _activeEntities;

    public static PlayerInfo RandomReadyPlayer()
    {
        int ready = 0;
        PlayerInfo pick = null;
        foreach (PlayerInfo player in Save.Inst.players)
            if (IsReady(player) && Random.Range(0, ++ready) == 0) pick = player;
        return pick;
    }

    public static bool IsReady(PlayerInfo player) =>
        !player.Destroyed && player.Machine != null && player.controllerId != -1;

    public static Vector3Int DropPoint(Vector3 origin)
    {
        float angle = Random.Range(0f, Mathf.PI * 2f);
        Vector3Int cell = Vector3Int.FloorToInt(origin + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) *
            Random.Range(DropDistanceMin, Scene.RenderDistance));
        if (!NavMap.TryFindSurface(ref cell))
            cell.y = Mathf.FloorToInt(origin.y);
        return cell;
    }

    public static void DespawnRaiders()
    {
        for (int i = _activeEntities.Count - 1; i >= 0; i--)
            if (_activeEntities[i].Info is EnemyInfo { Relentless: true })
                _activeEntities[i].Despawn();
    }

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

    public static void Update()
    {
        if (!Helper.IsHost() || Time.time < _nextStragglerCheck) return;
        _nextStragglerCheck = Time.time + 3f;

        float farthestSqr = Scene.LogicDistance * Scene.LogicDistance;
        EntityMachine farthest = null;
        foreach (EntityMachine entityMachine in _activeEntities)
        {
            if (entityMachine.Info is not EnemyInfo { Relentless: true }) continue;
            float sqr = float.MaxValue;
            foreach (PlayerInfo player in Save.Inst.players)
            {
                if (!IsReady(player)) continue;
                float playerSqr = (player.Machine.transform.position - entityMachine.transform.position).sqrMagnitude;
                if (playerSqr < sqr) sqr = playerSqr;
            }
            if (sqr <= farthestSqr) continue;
            farthestSqr = sqr;
            farthest = entityMachine;
        }
        farthest?.Despawn();
    }

    /// <summary>Discard mobs far from all players (Siege will respawn them).</summary>
    private static void ScanAndUnload()
    {
        List<EntityMachine> removeList = _removeList;
        removeList.Clear();
        foreach (var entityMachine in _activeEntities)
        {
            // Placed wagons hold the party's cargo — never discard one for being far away.
            if (entityMachine is CarriageMachine) continue;
            // Friendly NPCs (daily encounters, caravans, quest givers) wait in place until they leave on their own.
            if (entityMachine.Info is DynamicInfo { IsNPC: true }) continue;
            if (entityMachine is CowMachine { Caravan: not null }) continue;
            Vector3Int entityChunkPosition = World.GetChunkCoordinate(entityMachine.transform.position);
            if (!Scene.AnyPlayerInChunkRange(entityChunkPosition, Scene.LogicDistance))
                removeList.Add(entityMachine);
        }
        foreach (var entityMachine in removeList)
            entityMachine.Despawn();
    }

    /// <summary>Unload all mobs — no persistence (Siege handles respawns).</summary>
    public static void UnloadWorld()
    {
        if (!Helper.IsHost()) return;

        List<EntityMachine> removeList = _removeList;
        removeList.Clear();
        removeList.AddRange(_activeEntities);
        foreach (var entityMachine in removeList)
            entityMachine.Despawn();
    }
}
