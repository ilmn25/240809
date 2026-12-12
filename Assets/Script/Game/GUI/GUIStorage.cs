using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public abstract class GUIStorage : GUI
{  
    private const int SlotSize = 30;
    private readonly Vector2 _margin = new Vector2(10, 10);
    private int _cooldown;
    private int _cooldownSpeed = 40;    
    private int _reopenToken;
    private CoroutineTask _reopenTask;
    private Storage _pendingStorage;
    private readonly List<GUIStorageSlot> _slots = new List<GUIStorageSlot>();
    
    public Storage Storage; 
    public int RowAmount = 1;
    public int SlotAmount = 9;
    protected abstract string PanelSprite { get; }
    protected int CurrentSlotKey = -1;
    /// <summary>True while the mouse is over any storage slot (inventory management
    /// takes priority over cursor quick-actions).</summary>
    public static bool HoveringSlot => Hovered != null;
    /// <summary>The storage currently hovered (null when not hovering a slot).</summary>
    public static GUIStorage Hovered;

    public new void Initialize()
    {  
        GameObject = Object.Instantiate(Resources.Load<GameObject>($"Prefab/GUIStorage"),
            GUIMain.InventoryWindows);
        RefreshPanel();
        GameObject.GetComponent<HoverModule>().GUI = this;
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
        GameObject.transform.Find("Panel").GetComponent<Image>().sprite =
            Cache.LoadSprite(PanelSprite);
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

        if (ScaleTask is { Running: true }) return;
        if (CurrentSlotKey == -1 || IsDrag)
        {
            UpdateDrag();
        } 
        else
        {
            if (Control.Inst.ActionPrimary.KeyDown())
            { 
                ActionPrimaryDown(); 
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

    public override void Show(bool isShow, bool instant = false)
    {
        if (!isShow)
        {
            _reopenToken++;
            _pendingStorage = null;
        }

        base.Show(isShow, instant);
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
        base.Show(false);
        yield return new WaitForSeconds(HideSpeed);
        yield return null;
        if (token != _reopenToken) yield break;

        Storage = _pendingStorage;
        _pendingStorage = null;
        ApplyStorageLayout();
        GUIMain.RefreshStorage();
        base.Show(true);
    }

    /// <summary>Show or hide the panel itself — a storage with no slots has nothing
    /// to draw.</summary>
    public void SetVisible(bool visible)
    {
        if (GameObject != null && GameObject.activeSelf != visible)
            GameObject.SetActive(visible);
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