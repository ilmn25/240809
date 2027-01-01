using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>A simple player list. Builds an empty parent in code and keeps a
/// pool of GUIPlayerSlot entries (one per player). Hovering a slot pops up that
/// player's info in the same tooltip items use. Clicking a slot opens that
/// player's inventory; clicking the status icon cancels their task.</summary>
public class GUIPlayerList : GUI
{
    private const int PoolSize = 8;
    private const int SlotSize = 30;
    private const int Spacing = 16;
    private readonly List<GUIPlayerSlot> _slots = new List<GUIPlayerSlot>();
    private readonly List<PlayerInfo> _party = new List<PlayerInfo>();
    private GUIPlayerSlot _hoveredSlot;
    private static bool _clickConsumed;

    /// <summary>The player whose slot the cursor is over, or null — drives the info tooltip
    /// the same way <see cref="GUIStorage.Hovered"/> drives item tooltips.</summary>
    public static PlayerInfo Hovered { get; private set; }

    public static bool ClickConsumed => _clickConsumed;

    public new void Initialize()
    {
        // Simple empty parent (no background), inside the inventory GUI.
        GameObject = new GameObject("GUIPlayerList", typeof(RectTransform));
        GameObject.transform.SetParent(Main.GUIInv.transform, false);
        GameObject.AddComponent<HoverModule>();
        Rect = GameObject.GetComponent<RectTransform>();
        Rect.localScale = Vector3.one * 0.9f;
        Rect.localRotation = Quaternion.Euler(-15, 0, 0);
        Position = new Vector2(-445, 160);
        base.Initialize();

        for (int i = 0; i < PoolSize; i++)
        {
            GameObject slot = Object.Instantiate(
                Resources.Load<GameObject>("Prefab/GUIPlayerSlot"),
                GameObject.transform, false);

            RectTransform slotRect = slot.GetComponent<RectTransform>();
            slotRect.sizeDelta = new Vector2(SlotSize, SlotSize);
            slotRect.anchoredPosition = new Vector2(i * (SlotSize + Spacing), 0);

            GUIPlayerSlot guiSlot = slot.AddComponent<GUIPlayerSlot>();
            guiSlot.GUIPlayerList = this;
            _slots.Add(guiSlot);
        }
    }

    public void Update()
    {
        if (!Control.Inst.ActionPrimary.Key()) _clickConsumed = false;

        // Hiding the list (or losing the save) can't be relied on to fire pointer exits, so
        // drop the hover here — otherwise reopening the inventory pops a stale tooltip.
        if (!GUIMain.Showing || !Showing || Save.Inst == null)
        {
            _hoveredSlot?.ClearHover();
            SetHovered(null);
            return;
        }

        FillParty();
        for (int i = 0; i < _slots.Count; i++)
        {
            _slots[i].Set(i < _party.Count ? _party[i] : null);
        }
        HandleClick();
    }

    private void HandleClick()
    {
        PlayerInfo player = _hoveredSlot?.Player;
        if (player == null || player.Destroyed) return;
        if (!Control.Inst.ActionPrimary.KeyDown()) return;
        _hoveredSlot.PlayClickEffect();
        if (_hoveredSlot.IsPointerOverStatus)
        {
            CancelTask(player);
            return;
        }
        if (player == Main.PlayerInfo || player.IsDelver) return;
        ContainerWindow.Toggle(player, false);
    }

    private void FillParty()
    {
        _party.Clear();
        foreach (PlayerInfo player in Save.Inst.players)
            if (!player.IsDelver) _party.Add(player);

        foreach (PlayerInfo player in Save.Inst.players)
            if (player.IsDelver) _party.Add(player);

        foreach (Info info in Info.Dictionary.Values)
        {
            if (info is not PlayerInfo player || !player.IsDelver || player.Destroyed) continue;
            if (_party.Contains(player)) continue;
            _party.Add(player);
        }
    }

    /// <summary>Cancel the task the status icon advertises, syncing it to the host.</summary>
    public void CancelTask(PlayerInfo player)
    {
        if (player == null || !player.CancelTask()) return;
        PlayerSync.SendCancelTask(player.uid);
        Audio.PlaySFX(SfxID.Text);
        _clickConsumed = true;
    }

    /// <summary>Track which player's slot the cursor is over (null when it leaves) so the
    /// HUD can show that player's info, the same way hovering a slot shows an item's.</summary>
    public void SetHovered(GUIPlayerSlot slot)
    {
        _hoveredSlot = slot;
        Hovered = slot?.Player;
    }

    /// <summary>HUD hint while hovering a party member slot, matching what the clicks will
    /// actually do to that player — the player-list counterpart of the item-slot hint.</summary>
    public static string HoveredShortcuts(PlayerInfo player)
    {
        string cancel = "status: cancel task";
        if (player == Main.PlayerInfo || player.IsDelver) return cancel;
        return "LMB/RMB: open bag | " + cancel;
    }
}
