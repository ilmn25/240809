using System.Collections.Generic;
using UnityEngine;

public static class Terraform
{
    private const int PreviewSpeed = 40;
    private const int MaxSnapRadius = 8;
    private const float SnapWeight = 0.5f;
    private const int Reach = 4;
    private const float PreviewPulseDuration = 0.14f;
    private const float PreviewPulseScale = 0.08f;
    private static readonly Color InvalidPreviewColor = new(1f, 0.15f, 0.15f);

    public static readonly List<Vector3Int> PendingBlocks = new ();
    private static GameObject _previewObject;
    private static LineRenderer[] _previewLines;
    private static bool _hasPreviewPosition;
    private static Vector3Int _previewCell;
    private static bool _hasPreviewCell;
    private static float _previewPulse;
    private static float _lastStationWarnTime = -999f;
    private static ID Target; 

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
        _hasPreviewPosition = false;
        _hasPreviewCell = false;
        _previewPulse = 0f;
    }
    
    public static void Update()
    {
        if (GUIStorage.HoveringSlot)
        {
            _previewObject.SetActive(false);
            _hasPreviewPosition = false;
            PlacementPreview.Hide();
            return;
        }

        Item held = Inventory.CurrentItemData;
        Control.UpdateMouseTarget(true);

        ID picked = ConstructionPalette.Selected;
        Item item = picked != ID.Null ? Item.GetItem(picked) : held;
        Target = picked == ID.Null && Aim.IsMiningTool() ? ID.MiningBox
            : item != null && item.Type is ItemType.Block or ItemType.Structure ? item.ID
            : ID.Null;

        Vector3Int aim = Aim.Cell();
        Vector3Int cell = aim;
        bool mining = Target == ID.MiningBox;
        bool cellValid = Target != ID.Null && Control.MouseLayer != -1 &&
                         TryFindCell(aim, ref cell);
        bool stationAllowed = Target == ID.ConstructionStation ||
                              cellValid && ConstructionStationMachine.Covers(cell);
        bool showPreview = cellValid && stationAllowed;
        bool valid = showPreview && IsWithinReach(cell) && !IsStructureOccupied(cell, item) &&
                     (picked == ID.Null || ConstructionPalette.Has(picked));

        RefreshPreview(mining && showPreview, valid);
        if (!mining && showPreview) PlacementPreview.Show(item, cell, valid);
        else PlacementPreview.Hide();
        if (!cellValid)
            return;

        if (mining && showPreview) Position(cell);

        if (!Control.Inst.ActionPrimary.Key())
            return;
        if (!stationAllowed)
        {
            WarnStationRequired();
            return;
        }
        if (!valid ||
            !Helper.isLayer(Control.MouseLayer, Main.IndexMap) ||
            !Main.PlayerInfo.Machine.IsCurrentState<DefaultState>() ||
            PendingBlocks.Contains(cell))
            return;
        if (Main.PlayerInfo.Machine is PlayerMachine player && player.PlaceSwinging)
            return;

        Place(item, cell, picked != ID.Null);
    }

    private static void WarnStationRequired()
    {
        if (Time.time - _lastStationWarnTime < 2f) return;
        _lastStationWarnTime = Time.time;
        BarkModule.Notify("I need an active construction station nearby.", BarkModule.WarnColor);
    }

    private static void RefreshPreview(bool visible, bool valid)
    {
        _previewObject.SetActive(visible);
        if (!visible) return;

        Color color = valid ? Color.white : InvalidPreviewColor;
        WireframeBox.SetColor(_previewLines, color);
    }

    private static void Place(Item item, Vector3Int cell, bool picked)
    {
        if (Main.PlayerInfo.Machine is PlayerMachine player) player.PlayPlaceSwing();

        if (Target == ID.MiningBox)
        {
            if (Main.CreativeMode) World.SetBlock(cell);
            else if (Helper.IsHost()) Entity.Spawn(ID.MiningBox, cell);
            else Intents.Send(IntentKind.PlaceStructure, (int)ID.MiningBox, cell);
            return;
        }

        Audio.PlaySFX(item.Sfx, Main.PlayerInfo.position);
        PlaceFeedback(cell, item.Type == ItemType.Structure);

        if (item.Type == ItemType.Structure)
        {
            if (Helper.IsHost()) Entity.Spawn(Target, cell);
            else Intents.Send(IntentKind.PlaceStructure, (int)Target, cell);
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
        if (!_hasPreviewPosition)
        {
            _previewObject.transform.position = position;
            _hasPreviewPosition = true;
        }
        else
        {
            _previewObject.transform.position = Vector3.Lerp(_previewObject.transform.position,
                position, Time.deltaTime * PreviewSpeed);
        }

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
        Inventory.CurrentItem.Stack--;
        if (Inventory.CurrentItem.Stack <= 0) Inventory.CurrentItem.clear();
        Main.PlayerInfo.Storage.NotifyChanged();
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
            : World.GetBlock(cell) == 0 && NavMap.Get(cell) == NavMap.Air;
    }

    private static bool IsStructureOccupied(Vector3Int cell, Item held)
    {
        if (held == null || held.Type != ItemType.Structure) return false;

        foreach (Info info in Info.Dictionary.Values)
        {
            if (info is StructureInfo && !info.Destroyed &&
                Vector3Int.FloorToInt(info.position) == cell)
                return true;
        }

        return false;
    }
}
