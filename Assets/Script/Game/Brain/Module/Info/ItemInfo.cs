using System;
using UnityEngine;

[System.Serializable]
public class ItemInfo : Info
{
    public ItemSlot item;
    public int despawn;
    [NonSerialized] public bool StackOnSpawn = false;
    [NonSerialized] public Vector3 Velocity;
    [NonSerialized] public SpriteRenderer SpriteRenderer;
    /// <summary>Host-side: true while the item's position has changed since the last
    /// item-batch broadcast. Cleared by MarkPositionSynced(). Never set on clients.</summary>
    [NonSerialized] public bool PositionDirty = false;
    [NonSerialized] private Vector3 _lastSyncedPosition;
    [NonSerialized] private float _despawnTimer;

    public override void Initialize()
    { 
        SpriteRenderer = Machine.transform.GetComponent<SpriteRenderer>();
        _lastSyncedPosition = position;
        // Seed the timed-despawn timer from the item's definition.
        _despawnTimer = item.Info.DespawnTime;
    }

    public override void Update()
    {
        if (despawn > 0)
        {
            despawn--;
            if (despawn == 0) Destroy();
        }
        
        if (Machine)
        {
            Vector3 newPosition = Machine.transform.position;
            if ((newPosition - _lastSyncedPosition).sqrMagnitude > 0.01f)
                PositionDirty = true;
            position = newPosition;
            if (Helper.IsHost())
            {
                // On the host: entity is in render range if ANY player is close enough.
                // Prevents items from being simulated with abstract movement near remote clients.
                Vector3Int chunkCoord = World.GetChunkCoordinate(position);
                IsInRenderRange = Scene.AnyPlayerInChunkRange(chunkCoord, Scene.RenderDistance);
            }
            else
            {
                IsInRenderRange = SpriteRenderer.isVisible &&
                                  MapLoad.ActiveChunks.ContainsKey(World.GetChunkCoordinate(position));
            }
        }

        // Timed despawn (ash, etc.) — host-authoritative.
        if (Helper.IsHost() && _despawnTimer > 0f)
        {
            _despawnTimer -= Helper.GetDeltaTime();
            if (_despawnTimer <= 0f)
            {
                Destroy();
                return;
            }
        }
    }

    /// <summary>Host: mark this item as sent to clients, so it stops being re-broadcast.</summary>
    public void MarkPositionSynced()
    {
        _lastSyncedPosition = position;
        PositionDirty = false;
    }

    /// <summary>Whether this drop can actually be collected: an empty or non-pickupable
    /// slot (blood pools) can't be picked up.</summary>
    public bool CanPickUp => item != null && !item.isEmpty() && item.Info.Pickupable;

    /// <summary>Whether this drop is worth writing to a chunk: collectible and not timed debris.</summary>
    public bool Persists => CanPickUp && item.Info.DespawnTime <= 0f;

    public void OnActionSecondary(Info info)
    {        
        if (!CanPickUp) return;
        if (Vector3.Distance(position, info.Machine.transform.position) < 3f) 
        { 
            Audio.PlaySFX(SfxID.Item, position);
            PlayerInfo player = (PlayerInfo)info;
            if (item.Info.HealOnPickup)
            {
                if (TryApplyPickupHeal(player)) Destroy();
                return;
            }
            FloatingText.ShowItem(position + Vector3.up, item);
            // A full bag (or a companion that carries nothing) hands the drop to the cursor
            // instead of leaving it on the ground.
            if (Inventory.TryPickUpToCursor(player, item))
            {
                Destroy();
                return;
            }
            player.Storage.AddItem(item);
            Inventory.RefreshInventory();
            Destroy();
        }
    }

    public bool TryApplyPickupHeal(PlayerInfo player)
    {
        if (item?.Info is not { HealOnPickup: true } info) return false;
        if (player.Health <= 0 || player.Health >= player.HealthMax) return false;

        player.ApplyHeal(info.HealValue);
        return true;
    }

    public override string ToString()
    {
        return string.Empty;
    }
}