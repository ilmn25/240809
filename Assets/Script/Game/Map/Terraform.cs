using System.Collections.Generic;
using UnityEngine;

public static class Terraform
{
    private const int PreviewSpeed = 17;
    private const int MaxSnapRadius = 8;
    private const float SnapWeight = 0.5f;
    private const int Reach = 4;

    public static readonly List<Vector3Int> PendingBlocks = new ();
    private static GameObject _blockObj;
    private static bool _overlayEnabled;
    private static (ID blockID, float scale, bool valid) _preview;
    private static ID Target; 

    public static void Initialize()
    {
        _blockObj = ObjectPool.GetObject(ID.BlockPrefab);
        _blockObj.SetActive(false);
        _preview = (ID.Null, 0f, false);
    }
    
    public static void Update()
    {
        if (GUIStorage.HoveringSlot)
        {
            _blockObj.SetActive(false);
            return;
        }

        if (Control.Inst.terraform.KeyDown())
            _overlayEnabled = !_overlayEnabled;

        Item held = Inventory.CurrentItemData;
        Target = Aim.IsMiningTool() ? ID.MiningBox
            : held != null && held.Type is ItemType.Block or ItemType.Structure ? held.ID
            : ID.Null;

        Vector3Int aim = Aim.Cell();
        Vector3Int cell = aim;
        bool aimVisible = Target != ID.MiningBox || _overlayEnabled;
        bool cellValid = Target != ID.Null && Control.MouseLayer != -1 &&
                         TryFindCell(aim, ref cell);
        bool valid = cellValid && IsWithinReach(cell);

        RefreshPreview(held, aimVisible && cellValid, valid);
        if (!aimVisible || !cellValid)
            return;

        Position(_blockObj, cell);

        bool overMap = Helper.isLayer(Control.MouseLayer, Main.IndexMap) &&
                       Main.PlayerInfo.Machine.IsCurrentState<DefaultState>();
        if (valid && overMap && !PendingBlocks.Contains(cell) &&
            Control.Inst.ActionPrimary.Key())
            Place(held, cell);
    }

    /// <summary>Shows/hides the shared preview object and re-tints it only when the block,
    /// scale or reachability changes. Out-of-reach cells render red.</summary>
    private static void RefreshPreview(Item held, bool visible, bool valid)
    {
        _blockObj.SetActive(visible);
        if (!visible || !TryGetPreview(held, out ID blockID, out float scale)) return;

        var state = (blockID, scale, valid);
        if (state == _preview) return;
        _preview = state;
        BlockPreview.Apply(_blockObj, blockID, scale, valid);
    }

    /// <summary>Resolves how the current target should be drawn. Mining and structures use
    /// the overlay block; a held block uses its own id.</summary>
    private static bool TryGetPreview(Item held, out ID blockID, out float scale)
    {
        scale = 1f;
        if (Target == ID.MiningBox) { blockID = ID.OverlayBlock; scale = 1.04f; return true; }
        if (held == null) { blockID = ID.Null; return false; }
        if (held.Type == ItemType.Structure) { blockID = ID.OverlayBlock; return true; }
        if (held.Type == ItemType.Block) { blockID = Target; return true; }
        blockID = ID.Null;
        return false;
    }

    private static void Place(Item held, Vector3Int cell)
    {
        if (Target == ID.MiningBox)
        {
            if (Main.CreativeMode) World.SetBlock(cell);
            else Entity.Spawn(ID.MiningBox, cell);
            return;
        }

        Main.PlayerInfo.Machine.SetState<MobAttackSwing>();
        Audio.PlaySFX(held.Sfx, Main.PlayerInfo.position);

        if (held.Type == ItemType.Structure)
        {
            Entity.Spawn(Target, cell);
            Tutorial.OnPlaced(Target);
            RemoveHeldItem();
            return;
        }

        if (Main.CreativeMode)
        {
            Main.PlayerInfo.Storage.CreateAndAddItem(Target);
            World.SetBlock(cell, Block.ConvertID(Target));
            return;
        }

        Tutorial.OnBlockPlaced();
        World.SetBlock(cell, Block.ConvertID(Target));
        RemoveHeldItem();
    }

    private static void Position(GameObject obj, Vector3Int cell)
    {
        obj.transform.position = Vector3.Lerp(obj.transform.position,
            cell + new Vector3(0.5f, 0, 0.5f), Time.deltaTime * PreviewSpeed);
    }
  
    private static void RemoveHeldItem()
    {
        Inventory.CurrentItem.Stack--;
        if (Inventory.CurrentItem.Stack <= 0) Inventory.CurrentItem.clear();
        Inventory.RefreshInventory();
    }

    private static bool TryFindCell(Vector3Int aim, ref Vector3Int cell)
    {
        if (IsPlaceableCell(aim))
        {
            cell = aim;
            return true;
        }

        if (Target == ID.MiningBox) return false;

        Vector3Int toward = new(
            -(int)Mathf.Sign(Control.MouseDirection.x),
            -(int)Mathf.Sign(Control.MouseDirection.y),
            -(int)Mathf.Sign(Control.MouseDirection.z));

        for (int radius = 1; radius <= MaxSnapRadius; radius++)
        {
            bool found = false;
            float best = float.MaxValue;
            for (int dx = -radius; dx <= radius; dx++)
            for (int dy = -radius; dy <= radius; dy++)
            for (int dz = -radius; dz <= radius; dz++)
            {
                if (Mathf.Max(Mathf.Abs(dx), Mathf.Max(Mathf.Abs(dy), Mathf.Abs(dz))) != radius)
                    continue;

                Vector3Int candidate = aim + new Vector3Int(dx, dy, dz);
                if (!IsPlaceableCell(candidate)) continue;

                float score = dx * dx + dy * dy + dz * dz -
                              SnapWeight * (dx * toward.x + dy * toward.y + dz * toward.z);
                if (score >= best) continue;

                best = score;
                cell = candidate;
                found = true;
            }

            if (found) return true;
        }

        return false;
    }

    private static bool IsWithinReach(Vector3Int cell)
    {
        Vector3 center = new(cell.x + 0.5f, cell.y + 0.5f, cell.z + 0.5f);
        return Helper.SquaredDistance(Main.PlayerInfo.position, center) <= Reach * Reach;
    }

    private static bool IsPlaceableCell(Vector3Int cell)
    {
        if (!World.IsInWorldBounds(cell))
            return false;

        return Target == ID.MiningBox
            ? Block.GetBlock(World.GetBlock(cell)) != null
            : World.GetBlock(cell) == 0;
    }
}
