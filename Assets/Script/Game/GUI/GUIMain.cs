using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public static class GUIMain 
{ 
    private const float ShowDuration = 0.31f;
    private const float HideDuration = 0.2f;
    private const float CraftRefreshInterval = 0.2f;
    private static readonly Vector2 InventoryBottom = new Vector2(0, -225);
    private static readonly Vector2 InventoryRaised = new Vector2(0, -143);
    private static readonly Vector2 BackpackRest = new Vector2(0, -307);
    private static readonly Vector2 BackpackRaised = new Vector2(0, -225);
    private static readonly Vector2 StorageBottom = new Vector2(0, -225);
    private static readonly Vector2 StorageLowered = new Vector2(0, -307);
    private static bool _inventoryRaised;
    private static int _backpackStack;
    
    private static CoroutineTask _showTask;
    private static CoroutineTask _tooltipScroll;
    private static object _hoverTarget;
    private static string _hoveredText;
    private static string _hoveredDetails;
    private static bool _menuWasShowing;
    private static int _tutorialStep = -1;
    private static int _backpackSlots;
    private static bool _backpackVisible;
    private static float _craftRefreshAt;
    private static readonly HashSet<object> HoverSources = new();
    public static GUIStorage StorageInv;
    public static GUIStorage Storage; 
    public static GUIBackpack BackpackInv;
    public static GUICraft GUICraft;
    public static GUICursor Cursor;
    public static GUIPlayerList PlayerList;
    public static GUIMenu GUIMenu;

    public static bool Showing = true;
    public static bool HudHidden;
    public static bool IsHover => HoverSources.Count > 0;

    private static PointerEventData _pointerData;
    private static readonly List<RaycastResult> PointerRaycasts = new();

    /// <summary>True while the cursor is over a widget that listens for pointer enter (slots,
    /// buttons, player slots). The always-under-the-mouse cursor graphic and decorative HUD
    /// panels are not interactive, so they never swallow world input.</summary>
    public static bool PointerOverInteractiveUI()
    {
        if (EventSystem.current == null) return false;
        _pointerData ??= new PointerEventData(EventSystem.current);
        _pointerData.position = Input.mousePosition;
        PointerRaycasts.Clear();
        EventSystem.current.RaycastAll(_pointerData, PointerRaycasts);
        foreach (RaycastResult hit in PointerRaycasts)
            if (hit.gameObject.GetComponentInParent<IPointerEnterHandler>() != null) return true;
        return false;
    }

    public static void SetHover(object source, bool hovered)
    {
        if (source == null) return;
        if (hovered) HoverSources.Add(source);
        else HoverSources.Remove(source);
    }
    /// <summary>True while the inventory is open and an item is held on the cursor;
    /// cursor quick-actions take over from world input.</summary>
    public static bool CursorActive => Showing && !GUICursor.Data.isEmpty();
    public static void Initialize()
    {
        GUIMenu = new GUIMenu();
        if (Settings.Inst.SkipTitleScreen)
            GUIMenu.AutoStartNewGame();
        else
            GUIMenu.ShowMain();
        
        Cursor = new GUICursor();
        Cursor.Initialize();

        StorageInv = new GUIChest()
        {
            RowAmount = Inventory.InventoryRowAmount,
            SlotAmount = Inventory.InventorySlotAmount,
            Position = InventoryBottom, 
            SlideOnShow = true,
        };
        StorageInv.Initialize();
        StorageInv.Show(true, true);
        
        Storage = new GUIChest()
        {
            RowAmount = Inventory.InventoryRowAmount,
            SlotAmount = Inventory.InventorySlotAmount,
            Position = StorageBottom, 
            SlideOnShow = true,
        };
        Storage.Initialize();
        Storage.Show(false, true);

        BackpackInv = new GUIBackpack()
        {
            RowAmount = 2,
            SlotAmount = Inventory.InventorySlotAmount,
            Position = BackpackRest,
            SlideOnShow = true,
        };
        BackpackInv.Initialize();
        BackpackInv.Show(false, true);

        Storage storage = CraftInfo.GetPlayerPool();
        GUICraft = new GUICraft()
        {
            Storage = storage,
            DefaultStorage = storage,
            RowAmount = 2,
            SlotAmount = 6,
            Position = new Vector2(300, 205), 
            SlideOnShow = true,
            SlideFromTop = true,
        };
        GUICraft.Initialize();
        GUICraft.Show(true, true);
        
        PlayerList = new GUIPlayerList();
        PlayerList.Initialize();
        
        Dialogue.Show(false);
        Main.GUIInv.transform.localScale = Vector3.zero;
        Showing = false;

        // Subscribe only once the windows exist: item changes during construction have
        // nothing to refresh yet, and the first Show brings the slots up to date.
        Inventory.SlotUpdate += RefreshStorage;
    }

    public static void UpdateMenu()
    {
        // The cursor only follows in game mode, so hide it in the menu to avoid
        // a stuck, non-moving cursor.
        if (Main.GUICursor != null && Main.SceneMode != SceneMode.Game) Main.GUICursor.SetActive(false);
        // Menu screens own this corner of the HUD, and the tooltip update does not run
        // outside game mode, so the recipe label must be cleared here.
        if (GUIMenu.Showing) Main.GUIRecipe.gameObject.SetActive(false);
        BellSignal.Update();
        GUIMenu.Update();
    }

    /// <summary>Call when leaving game mode to hide the inventory GUI.</summary>
    public static void OnGameEnd()
    {
        ContainerWindow.Close();
        ConstructionPalette.Reset();
        Main.GUISiege.gameObject.SetActive(false);
        Main.GUIBell.gameObject.SetActive(false);
        Show(false);
    }

    public static void Update()
    {
        if (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject())
        {
            HoverSources.Clear();
            GUIStorage.Hovered?.SetHoveredSlot();
        }
        SyncHudVisibility();
        ContainerWindow.Update();

        // Re-show the cursor now that we're in game mode (hidden while in menu).
        if (Main.GUICursor != null && !Main.GUICursor.activeSelf) Main.GUICursor.SetActive(true);
        Dialogue.Update(); 
        Cursor.Update();
        if (Showing) Cursor.HandleInteraction();
        StorageInv.Update();
        Storage.Update();
        SyncBackpack();
        SyncInventoryLift();
        BackpackInv.Update();
        GUICraft.Update();
        if (Showing && Time.unscaledTime >= _craftRefreshAt)
        {
            _craftRefreshAt = Time.unscaledTime + CraftRefreshInterval;
            GUICraft.Refresh();
        }
        ConstructionPalette.Update();
        PlayerList.Update();
        GUIBar.Tick();
        UpdateQuotaBounce();
        UpdateHudText();
        CheckAllDowned();

        if (Control.Inst.Inv.KeyDown())
        { 
            Audio.PlaySFX(SfxID.Text);
            HudHidden = !HudHidden;
            SyncHudVisibility();
        }
    }

    private static void SlideWindows(bool isShow)
    {
        StorageInv.PlaySlide(isShow);
        GUICraft.PlaySlide(isShow);
    }

    private static void SyncInventoryLift()
    {
        bool raised = Storage.Open;
        if (raised == _inventoryRaised) return;
        _inventoryRaised = raised;
        StorageInv.SlideTo(raised ? InventoryRaised : InventoryBottom,
            raised ? ShowDuration : HideDuration, raised);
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

        Dive.Fail();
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

        bool panelsVisible = !Scene.Busy && (!GUIMenu.Showing || GUIMenu.TerminalShowing);

        void UpdateSiegeText()
        {
            string siege = panelsVisible ? SiegeHud.Text() : "";
            string status = panelsVisible ? SiegeHud.Status() : "";
            string text = siege.Length > 0 && status.Length > 0 ? siege + "\n\n" + status
                        : siege.Length > 0 ? siege
                        : status;
            Main.GUISiege.gameObject.SetActive(text.Length > 0);
            Main.GUISiege.text = text;
        }

        UpdateSiegeText();

        void UpdateBellText()
        {
            string bell = panelsVisible ? BellHud.Text() : "";
            Main.GUIBell.gameObject.SetActive(bell.Length > 0);
            Main.GUIBell.text = bell;
        }

        UpdateBellText();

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
                : Weather.StrongWind ? "Strong wind"
                : Weather.Wind ? "Windy"
                : Weather.Rain ? "Rainy"
                : Weather.Snow ? "Snowy"
                : Weather.Breeze ? "Breezy"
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
                return $"Shift+LMB: {shiftLmb} | RMB: take one\nShift+RMB: split";
            }
            // Hovering a party member slot: what the clicks do to that player.
            if (GUIPlayerList.Hovered is { } member)
                return GUIPlayerList.HoveredShortcuts(member);
            if (!GUICursor.Data.isEmpty())
            {
                string action = Inventory.CurrentItem?.Info.ActionLabel ?? "";
                return action.Length > 0
                    ? $"LMB: {action} | RMB: drop\n1-9: store in slot"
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
        string construction = ConstructionPalette.Placing
            ? ItemRecipe.GetRecipe(ConstructionPalette.Selected)?.DescribeIngredients(colored: true) ?? ""
            : "";
        UpdateHoveredTooltip();
        Main.GUIHudText.text =
            $"{BuildTimeHudText()} | {BuildWeatherHudText()} | {BuildCameraDirText()}\n" +
            (controlStatus.Length > 0 ? Tint(controlStatus, Yellow) + "\n" : "") +
            BuildTargetHudText(Main.PlayerInfo?.Target) +
            (effects.Length > 0 ? "\n" + Tint("Effects: " + effects, Purple) : "") +
            (construction.Length > 0 ? "\n" + construction : "") +
            "\n" + Tint(BuildShortcutsText(), Dim);
    }

    private static int _lastCargo;

    private static void UpdateQuotaBounce()
    {
        int cargo = Dive.Cargo;
        if (cargo > _lastCargo)
        {
            if (Main.GUISiege != null && Main.GUISiege.gameObject.activeInHierarchy)
                GUIEffect.Punch(Main.GUISiege.rectTransform, 0.12f, 0.2f);
            if (Main.GUIBell != null && Main.GUIBell.gameObject.activeInHierarchy)
                GUIEffect.Punch(Main.GUIBell.rectTransform, 0.12f, 0.2f);
        }
        _lastCargo = cargo;
    }

    private static void UpdateHoveredTooltip()
    {
        // Hovering only counts while the inventory GUI is open and no full-screen menu is up,
        // so a closed window or an opened menu cannot leave a tooltip behind.
        string text = "";
        string details = "";
        object target = null;
        if (Showing && !GUIMenu.Showing)
        {
            // A hovered party member describes itself exactly like a hovered item slot does.
            if (GUIPlayerList.Hovered is { Destroyed: false } player)
            {
                text = PlayerTooltip.Text(player);
                details = PlayerTooltip.Details(player);
                target = player;
            }
            else if (GUIStorage.Hovered is { } storage)
            {
                text = storage.HoveredItemText;
                details = storage.HoveredItemDetails;
                target = (storage, storage.HoveredSlotKey);
            }
        }

        bool hovering = text.Length > 0;
        bool tutorialShown = !hovering && !GUIMenu.Showing && !Intermission.Active;
        int tutorialStep = tutorialShown ? Tutorial.Progress : -1;
        bool tutorialStepChanged = tutorialStep != _tutorialStep;
        string menuText = hovering || GUIMenu.Showing || Intermission.Active
            ? text
            : Tutorial.BuildHudText();

        bool targetChanged = !Equals(target, _hoverTarget) || _menuWasShowing != GUIMenu.Showing;
        bool revealChanged = targetChanged || tutorialStepChanged;
        bool scrolling = _tooltipScroll is { Running: true };
        bool textChanged = menuText != _hoveredText && (!scrolling || revealChanged);
        bool detailsChanged = details != _hoveredDetails;
        _hoverTarget = target;
        _menuWasShowing = GUIMenu.Showing;
        _tutorialStep = tutorialStep;
        if (!textChanged && !detailsChanged && !revealChanged) return;

        _hoveredText = menuText;
        _hoveredDetails = details;
        Main.GUIMenu.gameObject.SetActive(GUIMenu.Showing || menuText.Length > 0);
        // The recipe/price label keeps the same spot for every hovered item, even when it
        // has nothing to show, so the tooltip never shifts.
        Main.GUIRecipe.gameObject.SetActive(hovering);
        Main.GUIRecipe.text = details;
        if (!textChanged && !revealChanged) return;

        if (revealChanged) _tooltipScroll?.Stop();
        Main.GUIMenu.text = menuText;
        if (!revealChanged || menuText.Length == 0 || GUIMenu.Showing) return;

        float mult = Settings.ScrollSpeeds[Settings.Inst.ScrollSpeedIndex];
        int speed = Mathf.RoundToInt(213 * mult);
        _tooltipScroll = TextScroller.HandleScroll(Main.GUIMenu, speed: speed);
    }

    public static void Show(bool isShow)
    {
        if (isShow)
        {
            if (Intermission.Active) return;
            if (!Showing)
            {
                Showing = true;
                RefreshStorage();
                _showTask?.Stop();
                _inventoryRaised = false;
                SlideWindows(true);
                _showTask = new CoroutineTask(Scale(true, ShowDuration, Main.GUIInv, 0.7f));
            }
        }
        else
        {
            if (Showing)
            {
                Showing = false;

                // return any item held on cursor to inventory (or drop if full)
                if (!GUICursor.Data.isEmpty() && Main.PlayerInfo?.Storage != null)
                {
                    Main.PlayerInfo.Storage.AddItem(GUICursor.Data);
                    GUICursor.UpdateCursorSlot();
                }

                _showTask?.Stop();
                SlideWindows(false);
                _showTask = new CoroutineTask(Scale(false, HideDuration, Main.GUIInv, 0));
            }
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
        bool visible = backpack != null && backpack.Capacity > 0;

        int stack = Storage.Open ? 1 : 0;
        if (stack != _backpackStack)
        {
            bool raised = stack > _backpackStack;
            _backpackStack = stack;
            BackpackInv.Position = raised ? BackpackRaised : BackpackRest;
            if (BackpackInv.Showing)
                BackpackInv.SlideTo(BackpackInv.Position, raised ? ShowDuration : HideDuration, raised);
        }

        if (_backpackVisible != visible)
        {
            _backpackVisible = visible;
            BackpackInv.Show(visible);
            Storage.Position = visible ? StorageLowered : StorageBottom;
            if (Storage.Showing)
                Storage.SlideTo(Storage.Position, ShowDuration, true);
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

    /// <summary>Keeps the HUD visible only while the controlled player is alive and
    /// gameplay is running (not mid-transition). Central source of truth: covers death,
    /// revival, and swapping between alive/dead characters from one place.</summary>
    public static void SyncHudVisibility()
    {
        bool alive = Main.PlayerInfo != null && !Main.PlayerInfo.Destroyed &&
                     Main.PlayerInfo.PlayerStatus != PlayerStatus.Incapacitated;
        Show(alive && !HudHidden && !Dialogue.Showing && Main.InGameplay && !Scene.Busy);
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
    
    public static IEnumerator SlideAnchored(RectTransform rect, Vector2 from, Vector2 to,
        float duration, bool easeOut, float easeSpeed = 0.5f)
    {
        float elapsed = 0f;
        while (elapsed < duration * 0.98f)
        {
            float t = elapsed / duration;
            t = easeOut ? Mathf.SmoothStep(0f, 1f, Mathf.Pow(t, easeSpeed)) : t;
            rect.anchoredPosition = Vector2.Lerp(from, to, t);
            elapsed += Time.deltaTime;
            yield return null;
        }
        rect.anchoredPosition = to;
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
