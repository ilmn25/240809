using System.Collections.Generic;
using UnityEngine;

public class EntityStaticLoad
{
    public static readonly Dictionary<Vector3Int, (List<Info>, List<EntityMachine>)> ActiveEntities = new Dictionary<Vector3Int, (List<Info>, List<EntityMachine>)>();
    private static readonly List<EntityMachine> _removeList = new List<EntityMachine>();

    public static void ForgetEntity(EntityMachine entityMachine, Entity entity)
    {
        if (ActiveEntities.TryGetValue(World.GetChunkCoordinate(entityMachine.transform.position), out var entry))
            entry.Item2.Remove(entityMachine);
        NavMap.SetEntity(entity, entityMachine.transform.position, NavMap.Air);
    }
    public static void InviteEntity(EntityMachine entityMachine, Entity entity) {
        Vector3Int chunkCoord = World.GetChunkCoordinate(entityMachine.transform.position);
        if (!ActiveEntities.ContainsKey(chunkCoord))
            ActiveEntities[chunkCoord] = (new List<Info>(), new List<EntityMachine>());
        ActiveEntities[chunkCoord].Item2.Add(entityMachine);
        NavMap.SetEntity(entity, entityMachine.transform.position, entity.NavValue);
    } 
      
    public static void UnloadEntitiesInChunk(Vector3Int key)
    {
        if (!ActiveEntities.TryGetValue(key, out var entry)) return;
        _removeList.Clear();
        foreach (EntityMachine entityMachine in entry.Item2)
        { 
            AddStatic(entry.Item1, entityMachine.Info);
            _removeList.Add(entityMachine);
        }
        foreach (var entityMachine in _removeList) entityMachine.Unload();
    }

    public static void UnloadWorld()
    {
        foreach (Vector3Int key in new List<Vector3Int>(ActiveEntities.Keys))
        {
            UnloadEntitiesInChunk(key);
            ActiveEntities.Remove(key);
        }
    }

    public static void LoadEntitiesInChunk(Vector3Int chunkCoordinate)
    {  
        List<Info> activeEntities = World.Inst[chunkCoordinate].StaticEntity;
        if (ActiveEntities.TryGetValue(chunkCoordinate, out var existing))
        {
            // A multi-cell structure is listed under its min-cell chunk but registers
            // through its centre position, which can open this chunk's entry early with
            // an orphan list. Rebind to the chunk list so unloading cannot lose it.
            if (!ReferenceEquals(existing.Item1, activeEntities))
                foreach (Info orphan in existing.Item1) AddStatic(activeEntities, orphan);
            ActiveEntities[chunkCoordinate] = (activeEntities, existing.Item2);
        }
        else
        {
            ActiveEntities[chunkCoordinate] = (activeEntities, new List<EntityMachine>());
        }
        foreach (Info info in activeEntities)
        {
            Entity.SpawnFromInfo(info);
            info.IsInRenderRange = true;
        }
        activeEntities.Clear();
    } 

    private static void AddStatic(List<Info> statics, Info info)
    {
        if (!statics.Contains(info)) statics.Add(info);
    }

    /// <summary>Save active static entities back into their chunk lists.</summary>
    public static void SnapshotToChunks()
    {
        foreach (var kv in ActiveEntities)
        {
            _removeList.Clear();
            _removeList.AddRange(kv.Value.Item2);
            foreach (var entityMachine in _removeList)
            {
                AddStatic(kv.Value.Item1, entityMachine.Info);
                entityMachine.Unload();
            }
        }
    }

    /// <summary>Write active static entities into their chunk.StaticEntity lists without
    /// unloading them, so snapshot/capture scans see worldgen entities moved out of chunk
    /// lists on load.</summary>
    public static void SnapshotActiveToChunks()
    {
        foreach (var kv in ActiveEntities)
        {
            if (!World.IsInWorldBounds(kv.Key)) continue;
            List<Info> statics = World.Inst[kv.Key].StaticEntity;
            foreach (EntityMachine entityMachine in kv.Value.Item2)
                AddStatic(statics, entityMachine.Info);
        }
    }

    /// <summary>Write active static entities back into their chunk.StaticEntity lists
    /// (deduplicated) so world-data scans like SetPiece.Copy see placed structures.
    /// Clears the chunk lists first since live entities were already moved out of them
    /// on load; SnapshotToChunks then re-adds each machine's info exactly once.</summary>
    public static void FlushToChunks()
    {
        foreach (var kv in ActiveEntities)
            kv.Value.Item1.Clear();
        SnapshotToChunks();
    }

    /// <summary>Re-spawn static entities from their chunk lists.</summary>
    public static void LoadActiveChunks()
    {
        foreach (var key in new List<Vector3Int>(ActiveEntities.Keys))
            LoadEntitiesInChunk(key);
    }
}
 