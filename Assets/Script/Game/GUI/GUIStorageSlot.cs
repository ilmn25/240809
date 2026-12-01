using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class GUIStorageSlot : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private Image _image;
    private Image _panel;
    private Sprite _defaultPanel;
    private TextMeshProUGUI _text;
    public int slotNumber;
    public GUIStorage GUIStorage;
    
    private void Start()
    {
        GUIStorage.OnRefreshSlot += OnRefreshSlot;
        _image = transform.Find("Image").GetComponent<Image>();
        _text = transform.Find("Text").GetComponent<TextMeshProUGUI>();
        _panel = transform.Find("Panel").GetComponent<Image>();
        _defaultPanel = _panel.sprite;
    }

    private void OnRefreshSlot(object sender, EventArgs e)
    {
        if (_image == null) return;
        if (GUIStorage.Storage?.List == null || slotNumber >= GUIStorage.Storage.List.Count)
        {
            // A storage with no slots (a pet's empty bag) has nothing to draw here.
            _image.color = Color.clear;
            _text.text = "";
            return;
        }
        ItemSlot slot = GUIStorage.Storage.List[slotNumber];
        if (slot.Stack != 0)
        {
            _image.sprite =Cache.LoadSprite("Sprite/" + slot.ID);
            _image.color = Color.white;
            _text.text = slot.Stack > 1 ? slot.Stack.ToString() : "";
        }
        else 
        {
            _image.color = Color.clear;
            _text.text = "";
        } 

        // Highlight the self-inventory's selected slot in red (hidden while an
        // item is held on the cursor, since the cursor item takes over as held).
        bool isSelected = ReferenceEquals(GUIStorage, GUIMain.StorageInv) &&
                          slotNumber == GUIStorage.Storage.Key &&
                          GUICursor.Data.isEmpty();
        _panel.sprite = isSelected ? Cache.LoadSprite("GUI/PanelRed") : _defaultPanel;
    }
 
    
    public void OnPointerEnter(PointerEventData eventData)
    {
        // Pointer is over an interactive slot: cursor shows the Interact icon and
        // world actions are suppressed. Set before the guards so it always applies.
        GUIMain.IsHover = true;
        if (!GUIMain.Showing || !GUIStorage.Showing) return;
        if (GUIStorage.ScaleTask is { Running: true }) return;
        if (GUIStorage.IsDrag) return;
        // Slots past the storage's end (a pet's empty bag) aren't real slots.
        if (GUIStorage.Storage?.List == null || slotNumber >= GUIStorage.Storage.List.Count) return;
        if (GUIStorage.Storage.List[slotNumber].Stack != 0)
            Audio.PlaySFX(SfxID.Text);
        GUIStorage.SetHoveredSlot(slotNumber);
        ScaleSlot(1.1f);
    }
 
    public void OnPointerExit(PointerEventData eventData)
    {
        GUIMain.IsHover = false;
        if (!GUIMain.Showing || !GUIStorage.Showing) return;
        if (GUIStorage.ScaleTask is { Running: true }) return;
        GUIStorage.SetHoveredSlot();
        ScaleSlot(1f);
    }

    private void ScaleSlot(float scale)
    {
        _image.rectTransform.localScale = Vector3.one * scale; 
    }
}