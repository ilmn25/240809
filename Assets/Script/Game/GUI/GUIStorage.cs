using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public abstract class GUIStorage : GUI
{  
    private const int SlotSize = 30;
    private const float SlideHiddenY = -340f;
    private const float SlideHiddenTopY = 340f;
    private readonly Vector2 _margin = new Vector2(10, 10);
    private CoroutineTask _slideTask;
    public bool SlideOnShow;
    public bool SlideFromTop;
    private int _cooldown;
    private int _cooldownSpeed = 40;
    private int _lastPrimarySlot = -1;
    private int _reopenToken;
    private CoroutineTask _reopenTask;
    private Storage _pendingStorage;
    private readonly List<GUIStorageSlot> _slots = new List<GUIStorageSlot>();
    
    public Storage Storage; 
    public int RowAmount = 1;
    public int SlotAmount = 9;
    protected abstract string PanelSprite { get; }
    protected int CurrentSlotKey = -1;
    public int HoveredSlotKey => CurrentSlotKey;
    /// <summary>True while the mouse is over any storage slot (inventory management
    /// takes priority over cursor quick-actions).</summary>
    public static bool HoveringSlot => Hovered != null;
    /// <summary>The storage currently hovered (null when not hovering a slot).</summary>
    public static GUIStorage Hovered;

    public new void Initialize()
    {  
        GameObject = Object.Instantiate(Resources.Load<GameObject>($"Prefab/GUIStorage"),
            Main.GUIInv.transform);
        RefreshPanel();
        Rect = GameObject.GetComponent<RectTransform>();
        base.Initialize();
        for (int i = 0; i < SlotAmount * RowAmount; i++)
        {
            GameObject slot = Object.Instantiate(Resources.Load<GameObject>($"Prefab/GUIItemSlot"),
                GameObject.transform, false);
            slot.SetActive(false);

            int row = i / SlotAmount;
            int column = i % SlotAmount;

            RectTransform slotRectTransform = slot.GetComponent<RectTransform>();
            slotRectTransform.sizeDelta = new Vector2(SlotSize, SlotSize);
            slotRectTransform.anchoredPosition = new Vector2(
                column * (SlotSize + _margin.x) - 160,
                -row * (SlotSize + _margin.y)
            );
            GUIStorageSlot guiStorageSlot = slot.AddComponent<GUIStorageSlot>();
            guiStorageSlot.slotNumber = row * SlotAmount + column;
            guiStorageSlot.GUIStorage = this;
            guiStorageSlot.Initialize();
            _slots.Add(guiStorageSlot);
        }

        LayoutSlots(SlotAmount * RowAmount, SlotAmount);
    }

    public void Refresh()
    {
        foreach (GUIStorageSlot slot in _slots)
            slot.Refresh();
    }

    public GUIStorageSlot GetSlot(int index) =>
        index >= 0 && index < _slots.Count ? _slots[index] : null;

    public virtual bool CanUseSlot(ItemSlot slot) => true;

    public virtual bool MarksUsable => false;

    public virtual void OnUsableGained(RectTransform icon) => GUIEffect.Punch(icon, 0.4f, 0.22f);

    public virtual void OnUsableLost(RectTransform icon) => GUIEffect.Punch(icon, 0.2f, 0.16f);

    protected virtual int VisibleSlotCount(Storage storage) => SlotAmount * RowAmount;

    protected virtual int SlotColumns(Storage storage) => SlotAmount;

    protected virtual void OnStorageChanged() { }

    private void ApplyStorageLayout()
    {
        RefreshPanel();
        LayoutSlots(VisibleSlotCount(Storage), SlotColumns(Storage));
        Refresh();
        OnStorageChanged();
    }

    private void RefreshPanel()
    {
        Image panel = GameObject.transform.Find("Panel").GetComponent<Image>();
        panel.sprite = Cache.LoadSprite(PanelSprite);
        LayoutPanel(panel);
    }

    protected virtual void LayoutPanel(Image panel) { }

    // Panel rect units per art pixel, so every window's art renders at the same density
    // as the inventory art the shared prefab panel rect was authored for (301.3 / 188).
    private const float PanelArtDensity = 301.3f / 188f;

    protected void FitPanelToArt(Image panel)
    {
        RectTransform rect = panel.rectTransform;
        rect.sizeDelta = panel.sprite.rect.size * PanelArtDensity;
        rect.anchoredPosition = new Vector2(0, -(RowAmount - 1) * (SlotSize + _margin.y) * 0.5f);
    }

    public void RefreshSlots()
    {
        if (Storage != null) ApplyStorageLayout();
    }

    private void LayoutSlots(int count, int columns)
    {
        int visible = Mathf.Clamp(count, 0, _slots.Count);
        int cols = Mathf.Clamp(columns, 1, Mathf.Max(visible, 1));
        float spacing = SlotSize + _margin.x;
        float half = (cols - 1) * spacing * 0.5f;
        for (int i = 0; i < _slots.Count; i++)
        {
            GUIStorageSlot slot = _slots[i];
            bool shown = i < visible;
            slot.gameObject.SetActive(shown);
            if (!shown) continue;

            int row = i / cols;
            int column = i % cols;
            slot.GetComponent<RectTransform>().anchoredPosition = new Vector2(
                column * spacing - half,
                -row * (SlotSize + _margin.y)
            );
        }
    }
 
    
    public void Update()
    {
        if (!GUIMain.Showing || !Showing)
        {
            if (CurrentSlotKey != -1)
                SetHoveredSlot();
            return;
        }

        if (Animating) return;
        if (CurrentSlotKey != -1)
        {
            if (Control.Inst.ActionPrimary.KeyDown())
            { 
                ActionPrimaryDown(); 
                _lastPrimarySlot = CurrentSlotKey;
            }
            else if (Control.Inst.ActionPrimary.Key() && Input.GetKey(KeyCode.LeftShift) && CurrentSlotKey != _lastPrimarySlot)
            {
                ActionPrimaryDown();
                _lastPrimarySlot = CurrentSlotKey;
            }
            else if (Control.Inst.ActionSecondary.KeyDown())
            { 
                ActionSecondaryDown(); 
            }
            else if (Control.Inst.ActionSecondary.Key())
            {
                if (_cooldown == 0)
                {
                    _cooldown = _cooldownSpeed;
                    if (_cooldownSpeed != 10) _cooldownSpeed -= 10;
                    ActionSecondaryKey(); 
                }
                else
                {
                    _cooldown--;
                }
            }
            else if (Control.Inst.ActionSecondary.KeyUp())
            { 
                _cooldownSpeed = 40;
                _cooldown = 0;
            }
        }
    }

    /// <summary>Pads a storage out to the number of slots this window draws. Pools are
    /// built with exactly as many slots as they hold, which is fewer than the window
    /// shows, so a station's storage must be fitted before it is displayed.</summary>
    public void FitSlots(Storage storage)
    {
        int count = SlotAmount * RowAmount;
        if (storage.List == null)
            storage.List = new List<ItemSlot>(count);

        while (storage.List.Count < count)
            storage.List.Add(new ItemSlot());
    }

    public void ShowStorage(Storage storage, bool visible = true)
    {
        bool switching = visible && GUIMain.Showing && Showing && Storage != null && Storage != storage;
        if (!switching)
        {
            Storage = storage;
            ApplyStorageLayout();
            Show(visible);
            return;
        }

        _pendingStorage = storage;
        Reopen();
    }

    public Storage TargetStorage => _pendingStorage ?? Storage;

    public bool Animating => ScaleTask is { Running: true } || _slideTask is { Running: true };

    public bool Open => Showing || _pendingStorage != null;

    private Vector2 SlideHiddenPosition =>
        new Vector2(Position.x, SlideFromTop ? SlideHiddenTopY : SlideHiddenY);

    public void SlideTo(Vector2 target, float duration, bool easeOut)
    {
        _slideTask?.Stop();
        _slideTask = new CoroutineTask(
            GUIMain.SlideAnchored(Rect, Rect.anchoredPosition, target, duration, easeOut));
    }

    private void AnimateSlide(bool isShow, bool instant = false)
    {
        if (!SlideOnShow) return;
        if (instant)
        {
            _slideTask?.Stop();
            Rect.anchoredPosition = isShow ? Position : SlideHiddenPosition;
            return;
        }
        if (isShow) Rect.anchoredPosition = SlideHiddenPosition;
        SlideTo(isShow ? Position : SlideHiddenPosition,
            isShow ? ShowSpeed : HideSpeed, isShow);
    }

    public void PlaySlide(bool isShow) => AnimateSlide(isShow);

    private void ApplyShow(bool isShow, bool instant = false)
    {
        base.Show(isShow, instant);
        AnimateSlide(isShow, instant);
    }

    public override void Show(bool isShow, bool instant = false)
    {
        if (!isShow)
        {
            _reopenToken++;
            _pendingStorage = null;
        }

        ApplyShow(isShow, instant);
    }

    private void Reopen()
    {
        _reopenToken++;
        ScaleTask?.Stop();
        _reopenTask?.Stop();
        _reopenTask = new CoroutineTask(ReopenRoutine());
    }

    private IEnumerator ReopenRoutine()
    {
        int token = _reopenToken;
        ApplyShow(false);
        yield return new WaitForSeconds(HideSpeed);
        yield return null;
        if (token != _reopenToken) yield break;

        Storage = _pendingStorage;
        _pendingStorage = null;
        ApplyStorageLayout();
        GUIMain.RefreshStorage();
        ApplyShow(true);
    }

    protected virtual void ActionPrimaryDown() {}
    protected virtual void ActionSecondaryDown() {} 
    protected virtual void ActionSecondaryKey() {} 
    /// <summary>Tracks which slot the cursor is over so the HUD can describe it.
    /// Null (-1) when the cursor leaves the window.</summary>
    public void SetHoveredSlot(int currentSlotKey = -1)
    { 
        CurrentSlotKey = currentSlotKey;
        Hovered = currentSlotKey != -1 ? this : null;
    }
    public virtual string HoveredItemText
    {
        get
        {
            if (CurrentSlot is not { Stack: > 0 } slot) return "";
            return slot.Tooltip();
        }
    }

    /// <summary>Secondary block shown in the recipe label beside the tooltip: the recipe of a
    /// structure in plain storage, otherwise empty.</summary>
    public virtual string HoveredItemDetails
    {
        get
        {
            if (CurrentSlot is not { Stack: > 0 } slot) return "";
            if (slot.Info.Type != ItemType.Structure) return "";
            return ItemRecipe.GetRecipe(slot.ID)?.DescribeIngredients() ?? "";
        }
    }

    protected ItemSlot CurrentSlot =>
        CurrentSlotKey >= 0 && Storage != null && CurrentSlotKey < Storage.List.Count
            ? Storage.List[CurrentSlotKey]
            : null;
}