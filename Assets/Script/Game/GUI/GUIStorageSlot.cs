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
    private bool _highlighted;
    public int slotNumber;
    public GUIStorage GUIStorage;
    public Image Icon => _image;

    public void Initialize()
    {
        _image = transform.Find("Image").GetComponent<Image>();
        _text = transform.Find("Text").GetComponent<TextMeshProUGUI>();
        _panel = transform.Find("Panel").GetComponent<Image>();
        _defaultPanel = _panel.sprite;
    }

    private void OnEnable() => Refresh();

    public void Refresh()
    {
        if (GUIStorage.Storage?.List == null || slotNumber >= GUIStorage.Storage.List.Count)
        {
            // A storage with no slots has nothing to draw here.
            _image.color = Color.clear;
            _text.text = "";
            SetHighlighted(false);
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
        SetHighlighted(isSelected);
    }

    private void SetHighlighted(bool highlighted)
    {
        _panel.sprite = highlighted ? Cache.LoadSprite("GUI/PanelRed") : _defaultPanel;
        _panel.color = highlighted ? Color.white : Color.clear;
        if (highlighted && !_highlighted)
            GUIEffect.Punch(_panel.rectTransform, 0.35f, 0.15f);
        _highlighted = highlighted;
    }
 
    
    public void OnPointerEnter(PointerEventData eventData)
    {
        // Pointer is over an interactive slot: cursor shows the Interact icon and
        // world actions are suppressed. Set before the guards so it always applies.
        GUIMain.IsHover = true;
        if (!GUIMain.Showing || !GUIStorage.Showing) return;
        if (GUIStorage.Animating) return;
        // Slots past the storage's end aren't real slots.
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
        if (GUIStorage.Animating) return;
        GUIStorage.SetHoveredSlot();
        ScaleSlot(1f);
    }

    private void ScaleSlot(float scale)
    {
        GUIEffect.Scale(_image.rectTransform, scale);
    }
}