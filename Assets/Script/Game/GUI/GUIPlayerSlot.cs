using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>A single player entry in the player list. Shows the player's
/// sprite and current HP, pops up the info panel on hover, and opens their
/// inventory on click. The status icon cancels whatever task they are on.</summary>
public class GUIPlayerSlot : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private static readonly Color HighlightGlow = new Color(1f, 0.84f, 0.35f, 0.55f);
    private const float GlowPulseSpeed = 4f;
    private const float GlowMinAlpha = 0.35f;
    private const float GlowMaxAlpha = 0.75f;
    private Image _image;
    private Image _panel;
    private Color _panelColor;
    private Image _status;
    private TextMeshProUGUI _text;
    private string _statusIcon;
    private bool _hovered;
    public PlayerInfo Player;
    public GUIPlayerList GUIPlayerList;

    public bool IsPointerOverStatus =>
        _status != null && _status.gameObject.activeInHierarchy &&
        RectTransformUtility.RectangleContainsScreenPoint(_status.rectTransform, Input.mousePosition, Main.GUICamera);

    private void Start()
    {
        _image = transform.Find("Image").GetComponent<Image>();
        _panel = transform.Find("Panel").GetComponent<Image>();
        _panelColor = _panel.color;
        _status = transform.Find("Status").GetComponent<Image>();
        _text = transform.Find("Text").GetComponent<TextMeshProUGUI>();
        _status.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (!_hovered || _panel == null) return;
        Color color = HighlightGlow;
        color.a = Mathf.Lerp(GlowMinAlpha, GlowMaxAlpha,
            Mathf.PingPong(Time.unscaledTime * GlowPulseSpeed, 1f));
        _panel.color = color;
    }

    public void Set(PlayerInfo player)
    {
        Player = player;
        if (player == null)
        {
            gameObject.SetActive(false);
            return;
        }
        gameObject.SetActive(true);
        _image.sprite = Cache.LoadSprite("Sprite/" + player.CharSprite);
        _image.color = Color.white;
        _text.text = player.Health.ToString();
        SetStatus(player.GuiStatusIcon);
    }

    private void SetStatus(string icon)
    {
        if (icon == _statusIcon) return;
        _statusIcon = icon;
        _status.gameObject.SetActive(icon != null);
        if (icon != null) _status.sprite = Cache.LoadSprite(icon);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        // Pointer is over an interactive row: cursor shows the Interact icon.
        GUIMain.SetHover(this, true);
        if (!GUIMain.Showing || !GUIPlayerList.Showing) return;
        if (Player == null) return;
        Audio.PlaySFX(SfxID.Text);
        ScaleSlot(1.1f);
        _hovered = true;
        if (_panel != null)
        {
            GUIEffect.Punch(_panel.rectTransform, 0.35f, 0.15f);
            _panel.color = HighlightGlow;
        }
        GUIPlayerList.SetHovered(this);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        GUIMain.SetHover(this, false);
        ClearHover();
        GUIPlayerList.SetHovered(null);
        if (!GUIMain.Showing || !GUIPlayerList.Showing) return;
        ScaleSlot(1f);
    }

    private void OnDisable()
    {
        GUIMain.SetHover(this, false);
        ClearHover();
        if (GUIPlayerList != null) GUIPlayerList.SetHovered(null);
    }

    public void ClearHover()
    {
        _hovered = false;
        if (_panel != null) _panel.color = _panelColor;
    }

    public void PlayClickEffect()
    {
        if (_image != null) GUIEffect.Punch(_image.rectTransform, 0.3f, 0.15f);
    }

    private void ScaleSlot(float scale)
    {
        _image.rectTransform.localScale = Vector3.one * scale;
    }
}
