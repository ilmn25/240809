using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class GUIStorageSlot : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private static readonly Color SelectedGlow = new Color(1f, 0.84f, 0.35f, 0.55f);
    private static readonly Color AvailableTint = new Color(1.25f, 1.25f, 1.25f, 1f);
    private static readonly Color UnavailableTint = new Color(0.4f, 0.4f, 0.4f, 1f);
    private const float GlowPulseSpeed = 4f;
    private const float GlowMinAlpha = 0.35f;
    private const float GlowMaxAlpha = 0.75f;

    private Image _image;
    private Image _panel;
    private Sprite _defaultPanel;
    private TextMeshProUGUI _text;
    private bool _highlighted;
    private bool? _usable;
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

    private void OnDisable()
    {
        GUIMain.SetHover(this, false);
        if (GUIStorage != null && GUIStorage.HoveredSlotKey == slotNumber)
            GUIStorage.SetHoveredSlot();
    }

    public void Update()
    {
        if (!_highlighted) return;
        Color color = SelectedGlow;
        color.a = Mathf.Lerp(GlowMinAlpha, GlowMaxAlpha,
            Mathf.PingPong(Time.unscaledTime * GlowPulseSpeed, 1f));
        _panel.color = color;
    }

    public void Refresh()
    {
        if (GUIStorage.Storage?.List == null || slotNumber >= GUIStorage.Storage.List.Count)
        {
            // A storage with no slots has nothing to draw here.
            _image.color = Color.clear;
            _text.text = "";
            _usable = null;
            SetHighlighted(false);
            return;
        }
        ItemSlot slot = GUIStorage.Storage.List[slotNumber];
        if (slot.Stack != 0)
        {
            _image.sprite =Cache.LoadSprite("Sprite/" + slot.ID);
            bool usable = GUIStorage.CanUseSlot(slot);
            _image.color = usable ? AvailableTint : UnavailableTint;
            if (_usable == false && usable && GUIStorage.Showing && GUIMain.Showing &&
                !GUIStorage.Animating)
                GUIStorage.OnUsableGained(_image.rectTransform);
            _usable = usable;
            _text.text = slot.Stack > 1 ? slot.Stack.ToString() : "";
        }
        else 
        {
            _image.color = Color.clear;
            _text.text = "";
            _usable = null;
        } 

        bool isSelected = slot.Stack > 0 && GUICursor.Data.isEmpty() &&
                          ((ReferenceEquals(GUIStorage, GUIMain.StorageInv) &&
                            slotNumber == GUIStorage.Storage.Key) ||
                           (ReferenceEquals(GUIStorage, GUIMain.GUICraft) &&
                            GUIStorage.Storage == ConstructionPalette.Palette &&
                            slot.ID == ConstructionPalette.Selected));
        SetHighlighted(isSelected);
    }

    private void SetHighlighted(bool highlighted)
    {
        if (highlighted == _highlighted) return;
        _highlighted = highlighted;
        if (highlighted)
        {
            _panel.sprite = _defaultPanel;
            _panel.color = SelectedGlow;
            GUIEffect.Punch(_panel.rectTransform, 0.35f, 0.15f);
        }
        else
        {
            _panel.color = Color.clear;
        }
    }
 
    
    public void OnPointerEnter(PointerEventData eventData)
    {
        // Pointer is over an interactive slot: cursor shows the Interact icon and
        // world actions are suppressed. Set before the guards so it always applies.
        GUIMain.SetHover(this, true);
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
        GUIMain.SetHover(this, false);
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