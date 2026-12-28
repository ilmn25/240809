using System;
using System.Collections.Generic;
using Mirror;
using UnityEngine;

public struct BatchEntityInfoMessage : NetworkMessage
{
    public string[] uids;
    public int[] ids;
    public Vector3[] positions;
    public bool[] destroyed;
    /// <summary>Structure health, 0 for non-structures.</summary>
    public float[] healths;
    /// <summary>Owner connection ID per entity: 0=host, >0=client.</summary>
    public int[] ownerIds;

    // Animation/runtime primitive arrays
    public Vector3[] animDirections;
    public bool[] animIsGrounded;
    public float[] animSpeedCurrent;
    public float[] animSpeedTarget;
    public bool[] animFaceTarget;
    public Vector3[] animTargetScreenDirs;

    // One-shot animation trigger (shortNameHash of current Animator state, 0 = none)
    public int[] animTriggers;
    public float[] animNormalizedTimes;
}

public struct StructureHealthMessage : NetworkMessage
{
    public string uid;
    public float health;
}

public static class EntitySync
{
    public static float BroadcastInterval = 0.025f;

    public static void RegisterHandlers()
    {
        NetworkClient.ReplaceHandler<BatchEntityInfoMessage>(OnBatchEntityInfoMessageReceived, false);
        NetworkClient.ReplaceHandler<StructureHealthMessage>(OnStructureHealthReceived, false);
    }

    public static void BroadcastStructureHealth(StructureInfo structure)
    {
        if (!Helper.IsHost() || !NetworkServer.active || structure == null || structure.Machine == null) return;
        NetworkServer.SendToReady(new StructureHealthMessage
        {
            uid = structure.uid,
            health = structure.Health
        });
    }

    private static void OnStructureHealthReceived(StructureHealthMessage message)
    {
        if (Helper.IsHost()) return;
        if (!Info.Dictionary.TryGetValue(message.uid, out Info info) || info is not StructureInfo structure) return;
        structure.Health = Mathf.Max(0f, message.health);
    }

    private class PendingSpawn { public Info info; }
    private class PendingUnload { public string uid; public int id; public Vector3 pos; }
    private static readonly List<PendingSpawn> _pendingSpawns = new List<PendingSpawn>();
    private static readonly List<PendingUnload> _pendingUnloads = new List<PendingUnload>();

    /// <summary>Host-side: container UIDs whose storage has already been sent to clients.
    /// Prevents redundant StorageSyncMessage on every batch tick.</summary>
    private static readonly HashSet<string> _containerStorageSent = new HashSet<string>();

    public static void BroadcastEntityUnload(Info info)
    {
        if (!Helper.IsHost() || !NetworkServer.active || info == null) return;
        _pendingUnloads.Add(new PendingUnload { uid = info.uid, id = (int)info.id, pos = info.position });
    }

    /// <summary>Queue a one-time spawn broadcast for a newly created structure.
    /// (Items use ItemSync's lean batch instead.)</summary>
    public static void BroadcastEntitySpawn(Info info)
    {
        if (!Helper.IsHost() || !NetworkServer.active || info == null || info.Machine == null) return;
        _pendingSpawns.Add(new PendingSpawn { info = info });
    }

    // â”€â”€ Shared coordinate transforms â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    /// <summary>Convert screen-space direction to world-aligned (camera-independent).</summary>
    public static Vector3 ScreenToWorldAligned(Vector3 screenDir)
    {
        float orbitRad = ViewPort.OrbitRotation * Mathf.Deg2Rad;
        float cos = Mathf.Cos(orbitRad);
        float sin = Mathf.Sin(orbitRad);
        return new Vector3(
            screenDir.x * cos + screenDir.y * sin,
            -screenDir.x * sin + screenDir.y * cos,
            0);
    }

    /// <summary>Convert world-aligned direction back to local screen-space.</summary>
    public static Vector3 WorldAlignedToScreen(Vector3 worldDir)
    {
        float orbitRad = ViewPort.OrbitRotation * Mathf.Deg2Rad;
        float cos = Mathf.Cos(orbitRad);
        float sin = Mathf.Sin(orbitRad);
        return new Vector3(
            worldDir.x * cos - worldDir.y * sin,
            worldDir.x * sin + worldDir.y * cos,
            0);
    }

    public static void Clear()
    {
        if (!Helper.IsHost())
            UnloadAll(null);
        ClearTracking();
    }

    /// <summary>Client: drop everything synced from the previous host world except players,
    /// whose machines survive a world switch.</summary>
    public static void ClearNonPlayers()
    {
        UnloadAll(typeof(PlayerInfo));
        ClearTracking();
    }

    private static void UnloadAll(Type skip)
    {
        foreach (Info info in new List<Info>(Info.Dictionary.Values))
        {
            if (info == null || (skip != null && skip.IsInstanceOfType(info))) continue;
            if (info.Machine != null) ((EntityMachine)info.Machine).Unload();
        }
    }

    private static void ClearTracking()
    {
        _lastReceivedAnimHash.Clear();
        _pendingSpawns.Clear();
        _pendingUnloads.Clear();
        _containerStorageSent.Clear();
    }

    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    //  Client-side receive
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•

    /// <summary>Tracks last received animation hash per uid so we know when to play a new one-shot.</summary>
    private static readonly Dictionary<string, int> _lastReceivedAnimHash = new Dictionary<string, int>();

    private static void OnBatchEntityInfoMessageReceived(BatchEntityInfoMessage message)
    {
        // Host generates entities locally â€” skip own broadcast to avoid duplicates
        if (Helper.IsHost()) return;
        if (Save.Inst == null) return;
        int n = message.uids.Length;
        for (int i = 0; i < n; i++)
        {
            string uid = message.uids[i];
            if (string.IsNullOrEmpty(uid)) continue;
            int id = message.ids[i];
            Vector3 pos = message.positions[i];
            bool destroyed = message.destroyed[i];
            int ownerId = (message.ownerIds != null && i < message.ownerIds.Length) ? message.ownerIds[i] : 0;
            Vector3 animDir = message.animDirections[i];
            bool animGrounded = message.animIsGrounded[i];
            float animSpeedCurr = message.animSpeedCurrent[i];
            float animSpeedTarg = message.animSpeedTarget[i];
            bool animFace = message.animFaceTarget[i];
            Vector3 animTargetScreen = message.animTargetScreenDirs[i];
            int animTrigger = 0;
            float animNormalizedTime = 0f;
            if (message.animTriggers != null && i < message.animTriggers.Length)
            {
                animTrigger = message.animTriggers[i];
                if (message.animNormalizedTimes != null && i < message.animNormalizedTimes.Length)
                    animNormalizedTime = message.animNormalizedTimes[i];
            }
            bool isExist = Info.Dictionary.TryGetValue(uid, out Info targetInfo);
            if (!isExist)
            {
                if (destroyed) continue;
                // Create the correct typed Info without full spawn serialization
                Info info = Entity.CreateInfo((ID)id, pos);
                info.uid = uid;
                info.ownerId = ownerId;
                info.position = pos;
                Entity.SpawnFromInfo(info, true);
                if (info.Machine is ISpawnSwing placed) placed.SwingIntoPlace();
                isExist = true;
                targetInfo = info;
            }
            else
            {
                targetInfo.ownerId = ownerId;
            }
            if (destroyed)
            {
                if (targetInfo.Machine != null)
                    ((EntityMachine)targetInfo.Machine).Unload();
                continue;
            }

            // Entity might have been destroyed locally (pickup via F/right-click).
            // If Machine was nulled by Unload(), skip â€” the server will broadcast the destroy soon.
            if (targetInfo.Machine == null)
                continue;

            // Skip sync for entities we own â€” we run them locally.
            if (targetInfo.IsOwner())
                continue;

            // Non-player entities are host-owned â€” skip any that slipped through.
            if (targetInfo.ownerId != 0)
                continue;

            // Update minimal authoritative fields
            targetInfo.position = pos;
            EntityMachine target = (EntityMachine)targetInfo.Machine;
            target.transform.position = targetInfo.position;
            if (targetInfo is StructureInfo structure && message.healths != null && i < message.healths.Length && message.healths[i] > 0f)
                structure.Health = message.healths[i];

            // Apply animation/runtime primitives
            if (targetInfo is DynamicInfo dyn)
            {
                dyn.Direction = animDir;
                dyn.IsGrounded = animGrounded;
                dyn.SpeedCurrent = animSpeedCurr;
                dyn.SpeedTarget = animSpeedTarg;
                dyn.TargetScreenDir = WorldAlignedToScreen(animTargetScreen);
            }
            if (targetInfo is MobInfo mob)
                mob.FaceTarget = animFace;

            // One-shot animation trigger: play if hash changed
            if (animTrigger != 0 && targetInfo is DynamicInfo dynAnim)
            {
                int prevHash = _lastReceivedAnimHash.GetValueOrDefault(uid, 0);
                if (animTrigger != prevHash && dynAnim.Animator != null && dynAnim.Animator.isActiveAndEnabled)
                    dynAnim.Animator.Play(animTrigger, 0, animNormalizedTime);
                _lastReceivedAnimHash[uid] = animTrigger;
            }
            else
            {
                _lastReceivedAnimHash.Remove(uid);
            }
        }
    }

    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    //  Host-side batch transmission
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•

    // Reusable batch buffers to reduce per-tick allocations
    private static readonly List<string> _batchUids = new List<string>();
    private static readonly List<int> _batchIds = new List<int>();
    private static readonly List<Vector3> _batchPositions = new List<Vector3>();
    private static readonly List<bool> _batchDestroyed = new List<bool>();
    private static readonly List<float> _batchHealths = new List<float>();
    private static readonly List<Vector3> _batchAnimDirs = new List<Vector3>();
    private static readonly List<bool> _batchAnimGrounded = new List<bool>();
    private static readonly List<float> _batchAnimSpeedCurr = new List<float>();
    private static readonly List<float> _batchAnimSpeedTarg = new List<float>();
    private static readonly List<bool> _batchAnimFace = new List<bool>();
    private static readonly List<Vector3> _batchAnimTargetScreens = new List<Vector3>();
    private static readonly List<int> _batchAnimTriggers = new List<int>();
    private static readonly List<float> _batchAnimNormalizedTimes = new List<float>();
    private static readonly List<int> _batchOwnerIds = new List<int>();

    public static void SendBatch()
    {
        if (!NetworkServer.active) return;
        _batchUids.Clear(); _batchIds.Clear(); _batchPositions.Clear(); _batchDestroyed.Clear(); _batchHealths.Clear();
        _batchAnimDirs.Clear(); _batchAnimGrounded.Clear(); _batchAnimSpeedCurr.Clear();
        _batchAnimSpeedTarg.Clear(); _batchAnimFace.Clear(); _batchAnimTargetScreens.Clear();
        _batchAnimTriggers.Clear(); _batchAnimNormalizedTimes.Clear(); _batchOwnerIds.Clear();

        void AddAnimData(DynamicInfo dyn)
        {
            _batchAnimDirs.Add(dyn.Direction);
            _batchAnimGrounded.Add(dyn.IsGrounded);
            _batchAnimSpeedCurr.Add(dyn.SpeedCurrent);
            _batchAnimSpeedTarg.Add(dyn.SpeedTarget);
            _batchAnimFace.Add((dyn is MobInfo mob) ? mob.FaceTarget : false);
            _batchAnimTargetScreens.Add(ScreenToWorldAligned(dyn.TargetScreenDir));
            if (dyn.Animator != null && dyn.Animator.isActiveAndEnabled)
            {
                AnimatorStateInfo state = dyn.Animator.GetCurrentAnimatorStateInfo(0);
                _batchAnimTriggers.Add(state.shortNameHash);
                _batchAnimNormalizedTimes.Add(state.normalizedTime);
            }
            else
            {
                _batchAnimTriggers.Add(0);
                _batchAnimNormalizedTimes.Add(0f);
            }
        }

        void AddZeroAnimData()
        {
            _batchAnimDirs.Add(Vector3.zero);
            _batchAnimGrounded.Add(false);
            _batchAnimSpeedCurr.Add(0f);
            _batchAnimSpeedTarg.Add(0f);
            _batchAnimFace.Add(false);
            _batchAnimTargetScreens.Add(Vector3.zero);
            _batchAnimTriggers.Add(0);
            _batchAnimNormalizedTimes.Add(0f);
        }

        void AddEntityToBatch(EntityMachine em)
        {
            if (em == null || em.Info == null) return;
            _batchUids.Add(em.Info.uid);
            _batchOwnerIds.Add(em.Info.ownerId);
            _batchIds.Add((int)em.Info.id);
            _batchPositions.Add(em.Info.position);
            _batchDestroyed.Add(em.Info.Destroyed);
            _batchHealths.Add(em.Info is StructureInfo structure ? structure.Health : 0f);
            if (em.Info is DynamicInfo dyn)
                AddAnimData(dyn);
            else
                AddZeroAnimData();
        }

        foreach (var em in EntityDynamicLoad.ActiveEntities)
            AddEntityToBatch(em);

        // Pending spawns: one-shot structures that only need a single broadcast to appear.
        // (Items use ItemSync's lean batch instead.)
        foreach (var ps in _pendingSpawns)
        {
            if (ps.info?.Machine is EntityMachine em)
                AddEntityToBatch(em);
        }
        _pendingSpawns.Clear();

        // Pending unloads (processed BEFORE the empty check so the last entity's
        // destroy is always broadcast to clients).
        foreach (var pu in _pendingUnloads)
        {
            _batchUids.Add(pu.uid);
            _batchOwnerIds.Add(0);
            _batchIds.Add(pu.id);
            _batchPositions.Add(pu.pos);
            _batchDestroyed.Add(true);
            _batchHealths.Add(0f);
            AddZeroAnimData();
        }
        _pendingUnloads.Clear();

        if (_batchUids.Count == 0) return;

        NetworkServer.SendToReady(new BatchEntityInfoMessage
        {
            uids = _batchUids.ToArray(),
            ids = _batchIds.ToArray(),
            positions = _batchPositions.ToArray(),
            destroyed = _batchDestroyed.ToArray(),
            healths = _batchHealths.ToArray(),
            ownerIds = _batchOwnerIds.ToArray(),
            animDirections = _batchAnimDirs.ToArray(),
            animIsGrounded = _batchAnimGrounded.ToArray(),
            animSpeedCurrent = _batchAnimSpeedCurr.ToArray(),
            animSpeedTarget = _batchAnimSpeedTarg.ToArray(),
            animFaceTarget = _batchAnimFace.ToArray(),
            animTargetScreenDirs = _batchAnimTargetScreens.ToArray(),
            animTriggers = _batchAnimTriggers.ToArray(),
            animNormalizedTimes = _batchAnimNormalizedTimes.ToArray()
        });

        // Send initial storage for NEW container entities (StorageSync only sends on
        // modification). Batch creates the entity; storage follows in-order.
        void SendContainerStorageFor(EntityMachine em)
        {
            if (em?.Info?.Container is not { List: not null } storage) return;
            if (!_containerStorageSent.Add(em.Info.uid)) return; // already sent once
            NetworkServer.SendToReady(new StorageSyncMessage
            {
                entityUid = em.Info.uid,
                storageData = Helper.SerializeObject(storage.List)
            });
        }
        foreach (var em in EntityDynamicLoad.ActiveEntities) SendContainerStorageFor(em);
        foreach (var kv in EntityStaticLoad.ActiveEntities)
            foreach (var em in kv.Value.Item2) SendContainerStorageFor(em);
    }
}
