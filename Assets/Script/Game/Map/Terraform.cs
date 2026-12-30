using System.Collections.Generic;
using UnityEngine;

public static class Terraform
{
    private const int MaxSnapRadius = 8;
    private const float SnapWeight = 0.5f;
    private const int Reach = 4;
    private const int CellHoldFrames = 2;
    private const float PreviewSpeed = 40;
    private const float ClickBufferTime = 0.6f;
    private const float PreviewPulseDuration = 0.14f;
    private const float PreviewPulseScale = 0.08f;
    private static readonly Color InvalidPreviewColor = new(1f, 0.15f, 0.15f);
    private static readonly Color MarkerHoverColor = new(1f, 0.9f, 0.2f);

    public static readonly List<Vector3Int> PendingBlocks = new ();
    private static GameObject _previewObject;
    private static LineRenderer[] _previewLines;
    private static Vector3Int _previewCell;
    private static bool _hasPreviewCell;
    private static Vector3Int _stableCell;
    private static bool _hasStableCell;
    private static Vector3Int _candidateCell;
    private static int _candidateFrames;
    private static float _clickLatchUntil = -1f;
    private static float _previewPulse;
    private static ID Target;
    private static bool _clickConsumed;

    public static bool ClickConsumed => _clickConsumed;

    public static void Initialize()
    {
        if (_previewObject == null)
        {
            _previewObject = new GameObject("TerraformPreview");
            _previewLines = new LineRenderer[WireframeBox.EdgeCount];
            WireframeBox.CreateLines(_previewLines, _previewObject.transform, "PreviewEdge",
                WireframeBox.CreateMaterial(), Color.white, 0.05f, false);
        }

        PlacementPreview.Initialize();
        _previewObject.SetActive(false);
        _hasPreviewCell = false;
        _hasStableCell = false;
        _previewPulse = 0f;
    }
    
    public static void Update()
    {
        if (Main.PlayerInfo is { IsRestrained: true })
        {
            HidePreview();
            ClearClick();
            return;
        }

        bool heldDown = Control.Inst.ActionPrimary.Key();
        if (!heldDown) _clickConsumed = false;

        if (GUIStorage.HoveringSlot || GUIMain.IsHover)
        {
            HidePreview();
            return;
        }

        Item held = Inventory.CurrentItemData;
        Control.UpdateMouseTarget(true);

        ID picked = ConstructionPalette.Selected;
        Item item = picked != ID.Null ? Item.GetItem(picked) : held;
        Target = item != null && item.Type is ItemType.Block or ItemType.Structure ? item.ID : ID.Null;

        bool mining = Target == ID.MiningBox;
        Vector3Int aim = Aim.Cell(mining);
        Vector3Int cell = aim;
        bool cellValid = Target != ID.Null && Control.MouseLayer != -1 &&
                         TryFindCell(aim, ref cell);
        if (cellValid)
        {
            Vector3Int aimed = cell;
            cell = StableCell(aimed);
            if (heldDown) cell = aimed;
        }
        else _hasStableCell = false;

        BlockInfo marker = mining && cellValid ? FindMarker(cell) : null;
        bool press = Control.Inst.ActionPrimary.KeyDown() && !GUIMain.PointerOverInteractiveUI();
        bool cancelling = press && marker != null;
        bool stationAllowed = item is { Type: ItemType.Structure } ||
                              cellValid && ConstructionStationMachine.Covers(cell);
        bool showPreview = cellValid && stationAllowed;
        bool withinReach = picked != ID.Null || IsWithinReach(cell);
        bool valid = showPreview && withinReach && !IsStructureOccupied(cell, item) &&
                     (picked == ID.Null || ConstructionPalette.Has(picked));

        RefreshPreview(mining && showPreview, valid, marker != null);
        if (!mining && showPreview) PlacementPreview.Show(item, cell, valid);
        else PlacementPreview.Hide();

        if (cellValid && Target != ID.Null && press && !cancelling)
            _clickLatchUntil = Time.time + ClickBufferTime;
        if (!cellValid)
        {
            ClearClick();
            return;
        }
        if (mining && showPreview) Position(cell);

        if (!press && Time.time >= _clickLatchUntil)
            return;
        if (!stationAllowed)
        {
            ConstructionStationMachine.WarnRequired();
            ClearClick();
            return;
        }
        if (!valid || !Helper.isLayer(Control.MouseLayer, Main.IndexMap))
        {
            ClearClick();
            return;
        }
        if (Main.PlayerInfo.Machine is PlayerMachine player && !player.CanPlace)
            return;
        if (cancelling)
        {
            ClearClick();
            _clickConsumed = true;
            PlaceFeedback(cell, false);
            marker.CancelMining();
            return;
        }
        if (PendingBlocks.Contains(cell))
        {
            ClearClick();
            return;
        }

        ClearClick();
        _clickConsumed = true;
        Place(item, cell, picked != ID.Null);
    }

    private static void HidePreview()
    {
        _previewObject.SetActive(false);
        PlacementPreview.Hide();
        _hasStableCell = false;
        ClearClick();
    }

    private static void ClearClick() => _clickLatchUntil = -1f;

    private static Vector3Int StableCell(Vector3Int cell)
    {
        if (!_hasStableCell || cell == _stableCell)
        {
            _hasStableCell = true;
            _stableCell = cell;
            _candidateCell = cell;
            _candidateFrames = 0;
            return cell;
        }
        if (cell != _candidateCell)
        {
            _candidateCell = cell;
            _candidateFrames = 1;
        }
        else
        {
            _candidateFrames++;
        }
        if (_candidateFrames < CellHoldFrames) return _stableCell;
        _stableCell = cell;
        _candidateFrames = 0;
        return cell;
    }

    private static void RefreshPreview(bool visible, bool valid, bool markerHover)
    {
        _previewObject.SetActive(visible);
        if (!visible) return;

        Color color = !valid ? InvalidPreviewColor : markerHover ? MarkerHoverColor : Color.white;
        WireframeBox.SetColor(_previewLines, color);
    }

    private static void Place(Item item, Vector3Int cell, bool picked)
    {
        bool fromCursor = !picked && !GUICursor.Data.isEmpty();
        if (!picked && !fromCursor && Main.PlayerInfo.Machine is PlayerMachine player) player.PlayPlaceSwing();

        if (Target == ID.MiningBox)
        {
            Audio.PlaySFX(item.Sfx, Main.PlayerInfo.position);
            PlaceFeedback(cell, false);
            if (Main.CreativeMode) World.SetBlock(cell);
            else SpawnStructure(ID.MiningBox, cell);
            return;
        }

        Audio.PlaySFX(item.Sfx, Main.PlayerInfo.position);
        PlaceFeedback(cell, item.Type == ItemType.Structure);

        if (item.Type == ItemType.Structure)
        {
            SpawnStructure(Target, cell);
            Tutorial.OnPlaced(Target);
            ConsumePlacedItem(item, picked);
            return;
        }

        if (Main.CreativeMode)
        {
            Main.PlayerInfo.Storage.CreateAndAddItem(Target);
            World.SetBlock(cell, Block.ConvertID(Target));
            return;
        }

        World.SetBlock(cell, Block.ConvertID(Target));
        ConsumePlacedItem(item, picked);
    }

    private static void SpawnStructure(ID id, Vector3Int cell)
    {
        bool playerBuilt = Item.GetItem(id) is { Type: ItemType.Structure };
        if (Helper.IsHost())
        {
            if (Entity.Spawn(id, cell) is StructureInfo structure)
                structure.PlayerBuilt = playerBuilt;
        }
        else Intents.Send(IntentKind.PlaceStructure, (int)id, cell);
    }

    private static void ConsumePlacedItem(Item item, bool picked)
    {
        if (picked)
        {
            ConstructionPalette.Consume(item.ID);
            return;
        }
        RemoveHeldItem();
    }

    private static void Position(Vector3Int cell)
    {
        if (!_hasPreviewCell || cell != _previewCell)
        {
            _previewCell = cell;
            _hasPreviewCell = true;
            _previewPulse = 1f;
        }

        _previewPulse = Mathf.Max(0f, _previewPulse - Time.deltaTime / PreviewPulseDuration);

        Vector3 position = new(cell.x, cell.y, cell.z);
        _previewObject.transform.position = Vector3.Lerp(_previewObject.transform.position,
            position, Time.deltaTime * PreviewSpeed);

        float extra = PreviewPulseScale * _previewPulse;
        WireframeBox.SetBounds(_previewLines, Vector3.one * (-extra * 0.5f), Vector3.one * (1f + extra * 0.5f));
    }

    private static void PlaceFeedback(Vector3Int cell, bool structure)
    {
        PlacementPreview.Pulse();
        _previewPulse = 1f;
        Vector3 center = new(cell.x + 0.5f, cell.y + 0.1f, cell.z + 0.5f);
        Particle.Create(center, Particles.HitDust, false);
        Particle.Create(center + Vector3.up * 0.5f, structure ? Particles.Spark : Particles.Dust, false);
        if (structure) Particle.Create(center + Vector3.up * 0.3f, Particles.Smoke, false);
        ScreenShake.Shake(60f, structure ? 0.055f : 0.035f, structure ? 0.11f : 0.08f);
    }
  
    private static void RemoveHeldItem()
    {
        PlayerMachine player = Main.PlayerInfo.Machine as PlayerMachine;
        if (player != null) player.SuppressEquipSelect = true;
        ItemSlot held = Inventory.Held;
        held.Stack--;
        if (held.Stack <= 0) held.clear();
        Main.PlayerInfo.Storage.NotifyChanged();
        if (player != null) player.SuppressEquipSelect = false;
    }

    private static bool TryFindCell(Vector3Int aim, ref Vector3Int cell)
    {
        if (IsPlaceableCell(aim))
        {
            cell = aim;
            return true;
        }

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
        if (!World.IsInWorldBounds(cell) || Ship.AboveBell(World.Inst, cell))
            return false;

        return Target == ID.MiningBox
            ? Block.GetBlock(World.GetBlock(cell)) != null
            : World.GetBlock(cell) == 0 && NavMap.Get(cell) == NavMap.Air;
    }

    private static StructureInfo StructureAt(Vector3Int cell)
    {
        foreach (Info info in Info.Dictionary.Values)
        {
            if (info is StructureInfo { Destroyed: false } structure &&
                Vector3Int.FloorToInt(structure.position) == cell)
                return structure;
        }
        return null;
    }

    private static BlockInfo FindMarker(Vector3Int cell) =>
        StructureAt(cell) is BlockInfo { id: ID.MiningBox } marker ? marker : null;

    private static bool IsStructureOccupied(Vector3Int cell, Item held) =>
        held is { Type: ItemType.Structure } && StructureAt(cell) != null;
}
