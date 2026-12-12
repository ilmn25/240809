using System.Collections;
using UnityEngine;

public static class GUIMain 
{ 
    private const float ShowDuration = 0.5f;
    private const float HideDuration = 0.2f;
    private const float GuiShownScale = 0.7f;
    
    private static CoroutineTask _rootTask;
    private static CoroutineTask _inventoryTask;
    private static bool _rootVisible = true;
    private static bool _inventoryVisible = true;
    private static string _hoveredText;
    private static string _hoveredDetails;
    private static bool _menuWasShowing;
    private static int _backpackSlots;
    private static bool _backpackVisible;
    public static GUIStorage StorageInv;
    public static GUIStorage Storage; 
    public static GUIBackpack BackpackInv;
    public static GUICraft GUICraft;
    public static GUICursor Cursor;
    public static GUIPlayerList PlayerList;
    public static GUIMenu GUIMenu;

    /// <summary>Container for the inventory windows only, so they can hide while the
    /// HUD (a sibling under the same GUI root) stays on screen.</summary>
    public static Transform InventoryWindows { get; private set; }

    public static bool Showing = true;
    public static bool HudHidden;
    public static bool IsHover;
    /// <summary>True while the inventory is open and an item is held on the cursor;
    /// cursor quick-actions take over from world input.</summary>
    public static bool CursorActive => Showing && !GUICursor.Data.isEmpty();
    public static void Initialize()
    {
        GUIMenu = new GUIMenu();
        GUIMenu.ShowMain();
        
        Cursor = new GUICursor();
        Cursor.Initialize();

        CreateInventoryWindows();
        
        StorageInv = new GUIChest()
        {
            RowAmount = Inventory.InventoryRowAmount,
            SlotAmount = Inventory.InventorySlotAmount,
            Position = new Vector2(297, 110), 
        };
        StorageInv.Initialize();
        StorageInv.Show(true, true);
        
        Storage = new GUIChest()
        {
            RowAmount = Inventory.InventoryRowAmount,
            SlotAmount = Inventory.InventorySlotAmount,
            Position = new Vector2(295, 18), 
        };
        Storage.Initialize();
        Storage.Show(false, true);

        BackpackInv = new GUIBackpack()
        {
            RowAmount = 2,
            SlotAmount = Inventory.InventorySlotAmount,
            Position = new Vector2(297, -74),
        };
        BackpackInv.Initialize();
        BackpackInv.Show(false, true);

        Storage storage = CraftInfo.GetPlayerPool();
        GUICraft = new GUICraft()
        {
            Storage = storage,
            DefaultStorage = storage,
            RowAmount = 2,
            SlotAmount = 9,
            Position = new Vector2(300, 205), 
        };
        GUICraft.Initialize();
        GUICraft.Show(true, true);
        
        PlayerList = new GUIPlayerList();
        PlayerList.Initialize();
        
        Dialogue.Show(false);
        Main.GUIInv.transform.localScale = Vector3.zero;
        _rootVisible = false;
        Showing = false;

        // Subscribe only once the windows exist: item changes during construction have
        // nothing to refresh yet, and the first Show brings the slots up to date.
        Inventory.SlotUpdate += RefreshStorage;
    }

    private static void CreateInventoryWindows()
    {
        RectTransform guiRect = Main.GUIInv.GetComponent<RectTransform>();
        GameObject windows = new GameObject("InventoryWindows", typeof(RectTransform));
        RectTransform rect = windows.GetComponent<RectTransform>();
        rect.SetParent(guiRect, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.pivot = guiRect.pivot;
        InventoryWindows = rect;
    }

    public static void UpdateMenu()
    {
        // The cursor only follows in game mode, so hide it in the menu to avoid
        // a stuck, non-moving cursor.
        if (Main.GUICursor != null) Main.GUICursor.SetActive(false);
        // Menu screens own this corner of the HUD, and the tooltip update does not run
        // outside game mode, so the recipe label must be cleared here.
        if (GUIMenu.Showing) Main.GUIRecipe.gameObject.SetActive(false);
        GUIMenu.Update();
    }

    /// <summary>Call when leaving game mode to hide the inventory GUI.</summary>
    public static void OnGameEnd()
    {
        ContainerWindow.Close();
        Main.GUIRaid.gameObject.SetActive(false);
        Show(false);
    }

    public static void Update()
    {
        SyncHudVisibility();
        ContainerWindow.Update();

        // Re-show the cursor now that we're in game mode (hidden while in menu).
        if (Main.GUICursor != null) Main.GUICursor.SetActive(true);
        Dialogue.Update(); 
        Cursor.Update();
        if (Showing) Cursor.HandleInteraction();
        StorageInv.Update();
        Storage.Update();
        SyncBackpack();
        BackpackInv.Update();
        GUICraft.Update();
        PlayerList.Update();
        UpdateHudText();
        CheckAllDowned();

        if (Control.Inst.Inv.KeyDown())
        { 
            Audio.PlaySFX(SfxID.Text);
            HudHidden = !HudHidden;
            SyncHudVisibility();
        }
    }

    // Shows the death menu when every player is downed (incapacitated).
    private static void CheckAllDowned()
    {
        if (Save.Inst == null || Save.Inst.players.Count == 0) return;
        if (GUIMenu.Showing) return;

        foreach (PlayerInfo player in Save.Inst.players)
        {
            // Delvers are AI-only — they can't "carry" the run.
            if (player == null || player.IsDelver) continue;
            if (player.PlayerStatus != PlayerStatus.Incapacitated)
                return;
        }

        GUIMenu.ShowDeath();
    }

    private static void UpdateHudText()
    {
        Tutorial.Update();

        const string Sky = "#8ECAE6";
        const string Dim = "#9AA0A6";
        const string Red = "#EF5350";
        const string Purple = "#C792EA";
        const string Yellow = "#FFEE58";
        const string Body = "#E6E6E6";
        const string Warn = "#FFB74D";

        static string Tint(string text, string hex) => $"<color={hex}>{text}</color>";

        static void UpdateRaidText()
        {
            string raid = GUIMenu.Showing ? "" : RaidHud.Text();
            Main.GUIRaid.gameObject.SetActive(raid.Length > 0);
            Main.GUIRaid.text = raid;
        }

        UpdateRaidText();

        string BuildTimeHudText()
        {
            string seasonColor = Seasons.Current switch
            {
                Season.Winter => "#8ECAE6",
                Season.Spring => "#A5D6A7",
                Season.Summer => "#F4A261",
                _ => "#E0B080",
            };
            return Tint($"Day {Save.Inst.day}", Sky) + " · " + Tint(Seasons.Current.ToString(), seasonColor);
        }

        string BuildWeatherHudText()
        {
            string phase = Environment.PhaseName(Save.Inst.weather);
            string weather = Weather.Lightning ? "Stormy"
                : Weather.Wind ? "Gale"
                : Weather.Rain ? "Rainy"
                : Weather.Snow ? "Snowy"
                : Weather.Leaf ? "Windy"
                : "";
            string color = Environment.IsNight(Save.Inst.weather) ? Purple : Sky;
            if (weather.Length == 0)
                return Tint(char.ToUpperInvariant(phase[0]) + phase.Substring(1), color);
            return Tint($"{weather} {phase}", color);
        }

        string BuildCameraDirText()
        {
            if (Camera.main == null) return "";
            Vector3 fwd = Camera.main.transform.forward;
            fwd.y = 0;
            if (fwd.sqrMagnitude < 0.0001f) return "";
            fwd.Normalize();
            // North = -Z, East = +X, South = +Z, West = -X.
            float angle = Mathf.Atan2(fwd.x, -fwd.z) * Mathf.Rad2Deg;
            if (angle < 0) angle += 360f;
            string[] dirs = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
            return Tint(dirs[Mathf.RoundToInt(angle / 45f) % 8], Dim);
        }

        string BuildTargetHudText(Info target)
        {
            // Downed player: show status instead of the (cancelled) target.
            if (Main.PlayerInfo?.PlayerStatus == PlayerStatus.Incapacitated)
                return Tint("Incapacitated", Red);

            if (target == null)
                return "";

            string text = target.ToString();
            if (target is DynamicInfo { HealthMax: > 0 } living)
                text += " " + AsciiBar.Of(living.Health, living.HealthMax, 10);

            if (target is StructureInfo structureInfo &&
                Main.PlayerInfo?.Equipment?.Info?.ProjectileInfo != null &&
                Main.PlayerInfo.Equipment.Info.ProjectileInfo.Breaking < structureInfo.threshold)
            {
                return Tint(text, Body) + Tint(" (tool too weak)", Warn);
            }

            return Tint(text, Body);
        }

        // Mouse/inventory shortcuts, matching the actual slot/cursor behavior.
        string BuildShortcutsText()
        {
            if (GUIStorage.HoveringSlot)
            {
                // What a click on a slot does in the open window: a shop buys, a collector's
                // window sells, a crafting station crafts.
                if (GUIStorage.Hovered == GUIMain.GUICraft)
                    return $"LMB/hold RMB: {GUIMain.GUICraft.ActionLabel}";

                // Shift+LMB moves to the open container, the backpack, or the player
                // inventory, whichever the hovered window transfers to; otherwise it drops.
                bool moves = GUIStorage.Hovered is GUIChest chest && chest.TransferTarget?.Storage != null;
                string shiftLmb = moves ? "move" : "drop";
                return $"Shift+LMB: {shiftLmb} | RMB: take one | Shift+RMB: split";
            }
            // Hovering a party member slot: what the clicks do to that player.
            if (GUIPlayerList.Hovered is { } member)
                return GUIPlayerList.HoveredShortcuts(member);
            if (!GUICursor.Data.isEmpty())
            {
                string action = Inventory.CurrentItem?.Info.ActionLabel ?? "";
                return action.Length > 0
                    ? $"LMB: {action} | RMB: drop | 1-9: store in slot"
                    : "RMB: drop | 1-9: store in slot";
            }
            return "";
        }
    
        if (Scene.Busy)
        {
            Main.GUIHudText.text = string.Empty;
            return;
        }

        string uid = Main.PlayerInfo?.uid ?? "";
        bool isSpectating = Helper.IsHost()
            ? PlayerSync.IsClaimedByRemoteClient(uid)
            : !PlayerSync.CanLocalClientControl(uid);
        string controlStatus = isSpectating ? "spectating" : "";

        string effects = Main.PlayerInfo?.Machine?.GetModule<StatusEffectModule>()?.ActiveEffectsText() ?? "";
        UpdateHoveredTooltip();
        Main.GUIHudText.text =
            $"{BuildTimeHudText()} | {BuildWeatherHudText()} | {BuildCameraDirText()}\n" +
            (controlStatus.Length > 0 ? Tint(controlStatus, Yellow) + "\n" : "") +
            BuildTargetHudText(Main.PlayerInfo?.Target) +
            (effects.Length > 0 ? "\n" + Tint("Effects: " + effects, Purple) : "") +
            "\n" + Tint(BuildShortcutsText(), Dim);
    }

    private static void UpdateHoveredTooltip()
    {
        // Hovering only counts while the inventory GUI is open and no full-screen menu is up,
        // so a closed window or an opened menu cannot leave a tooltip behind.
        string text = "";
        string details = "";
        if (Showing && !GUIMenu.Showing)
        {
            // A hovered party member describes itself exactly like a hovered item slot does.
            if (GUIPlayerList.Hovered is { Destroyed: false } player)
            {
                text = PlayerTooltip.Text(player);
                details = PlayerTooltip.Details(player);
            }
            else if (GUIStorage.Hovered is { } storage)
            {
                text = storage.HoveredItemText;
                details = storage.HoveredItemDetails;
            }
        }

        bool hovering = text.Length > 0;
        string menuText = hovering || GUIMenu.Showing || Intermission.Active
            ? text
            : Tutorial.BuildHudText();

        bool changed = menuText != _hoveredText || details != _hoveredDetails ||
                       _menuWasShowing != GUIMenu.Showing;
        _hoveredText = menuText;
        _hoveredDetails = details;
        _menuWasShowing = GUIMenu.Showing;
        if (!changed) return;

        Main.GUIMenu.gameObject.SetActive(GUIMenu.Showing || menuText.Length > 0);
        Main.GUIMenu.text = menuText;
        // The recipe/price label keeps the same spot for every hovered item, even when it
        // has nothing to show, so the tooltip never shifts.
        Main.GUIRecipe.gameObject.SetActive(hovering);
        Main.GUIRecipe.text = details;
    }

    public static void Show(bool isShow)
    {
        if (isShow && (Intermission.Active || Main.PlayerInfo?.IsDelver == true)) return;

        SetShowing(isShow);
        SetVisibility(isShow, isShow);
    }

    private static void SetShowing(bool showing)
    {
        if (Showing == showing) return;
        Showing = showing;

        if (showing)
        {
            RefreshStorage();
            return;
        }

        // return any item held on cursor to inventory (or drop if full)
        if (GUICursor.Data.isEmpty() || Main.PlayerInfo?.Storage == null) return;
        Main.PlayerInfo.Storage.AddItem(GUICursor.Data);
        GUICursor.UpdateCursorSlot();
    }

    /// <summary>Scales the whole GUI root and, separately, the inventory windows. The
    /// root carries the HUD, so a controlled non-permanent ally hides the windows only.</summary>
    private static void SetVisibility(bool rootVisible, bool inventoryVisible)
    {
        if (_rootVisible != rootVisible)
        {
            _rootVisible = rootVisible;
            _rootTask?.Stop();
            _rootTask = new CoroutineTask(Scale(rootVisible, rootVisible ? ShowDuration : HideDuration,
                Main.GUIInv, rootVisible ? GuiShownScale : 0f));
        }

        if (_inventoryVisible != inventoryVisible)
        {
            _inventoryVisible = inventoryVisible;
            _inventoryTask?.Stop();
            _inventoryTask = new CoroutineTask(Scale(inventoryVisible,
                inventoryVisible ? ShowDuration : HideDuration,
                InventoryWindows.gameObject, inventoryVisible ? 1f : 0f));
        }
    }

    public static void RefreshStorage()
    {
        StorageInv.Refresh();
        Storage.Refresh();
        BackpackInv.Refresh();
        GUICraft.Refresh();
        GUICursor.UpdateCursorSlot();
    }

    /// <summary>Keep the backpack window bound to the controlled player, sized to the
    /// backpack they carry. It is always available with the inventory; a player with no
    /// backpack has no window.</summary>
    private static void SyncBackpack()
    {
        Storage backpack = Main.PlayerInfo?.Backpack;
        bool visible = backpack != null && backpack.Capacity > 0 && !Main.PlayerInfo.IsDelver;
        if (_backpackVisible != visible)
        {
            _backpackVisible = visible;
            BackpackInv.Show(visible);
        }
        if (!visible) return;

        if (!ReferenceEquals(BackpackInv.TargetStorage, backpack))
        {
            BackpackInv.ShowStorage(backpack);
            _backpackSlots = backpack.Capacity;
            return;
        }

        if (ReferenceEquals(BackpackInv.Storage, backpack) && backpack.Capacity != _backpackSlots)
        {
            _backpackSlots = backpack.Capacity;
            BackpackInv.RefreshSlots();
        }
    }

    /// <summary>Keeps the inventory hidden unless the controlled player is alive and owns
    /// one. A non-permanent ally has no inventory of its own, but the HUD stays visible.</summary>
    public static void SyncHudVisibility()
    {
        bool alive = Main.PlayerInfo != null && !Main.PlayerInfo.Destroyed &&
                     Main.PlayerInfo.PlayerStatus != PlayerStatus.Incapacitated;
        bool hud = alive && !HudHidden;

        if (!hud)
        {
            Show(false);
            return;
        }

        if (Main.PlayerInfo.IsDelver)
        {
            // Hide only the inventory windows; the root (HUD) stays up.
            SetShowing(false);
            SetVisibility(true, false);
            return;
        }

        Show(true);
    }
    public static IEnumerator Scale(bool show, float duration, GameObject target, float scale, float easeSpeed = 0.5f)
    { 
        Vector3 initialScale = target.transform.localScale;
        Vector3 targetScale = Vector3.one * scale;
        float elapsedTime = 0f;

        while (elapsedTime < duration * 0.98f)
        {
            float t = elapsedTime / duration;
            if (show)
            {
                t = Mathf.SmoothStep(0f, 1f, Mathf.Pow(t, easeSpeed)); // Apply adjustable ease-out effect
            }
            else
            {
                t = Mathf.Lerp(0f, 1f, t); // Linear interpolation for hiding
            }

            target.transform.localScale = Vector3.Lerp(initialScale, targetScale, t);
            elapsedTime += Time.deltaTime;
            yield return null;
        }

        target.transform.localScale = targetScale;
    }
    
    public static IEnumerator Slide(bool show, float duration, GameObject target, Vector3 position, float easeSpeed = 0.5f)
    {
        Vector3 initialPos = target.transform.localPosition;
        float elapsedTime = 0f;

        while (elapsedTime < duration)
        {
            float t = elapsedTime / duration;

            if (show)
            {
                t = Mathf.SmoothStep(0f, 1f, Mathf.Pow(t, easeSpeed)); // Ease-out
            }
            else
            {
                t = Mathf.Lerp(0f, 1f, t); // Linear for hiding
            }

            target.transform.localPosition = Vector3.Lerp(initialPos, position, t);
            elapsedTime += Time.deltaTime;
            yield return null;
        }

        target.transform.localPosition = position;
    }
}
