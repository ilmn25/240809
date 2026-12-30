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
    private static readonly Color StatusHoverGlow = new Color(1f, 0.9f, 0.45f, 1f);
    private static readonly Color HurtFlash = new Color(1f, 0.35f, 0.3f, 1f);
    private static readonly Color HealFlash = new Color(0.55f, 1f, 0.65f, 1f);
    private const float GlowPulseSpeed = 4f;
    private const float GlowMinAlpha = 0.35f;
    private const float GlowMaxAlpha = 0.75f;
    private const float FlashDuration = 0.28f;
    private const float StatusPulseSpeed = 9f;
    private Image _image;
    private Image _panel;
    private Color _panelColor;
    private Image _status;
    private TextMeshProUGUI _text;
    private string _statusIcon;
    private bool _hovered;
    private bool _statusEffectActive;
    private int _lastHealth;
    private float _flashUntil;
    private Color _flashColor = Color.white;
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
        if (_image != null)
        {
            float remaining = Mathf.Clamp01((_flashUntil - Time.unscaledTime) / FlashDuration);
            _image.color = Color.Lerp(Color.white, _flashColor, remaining);
        }
        UpdateStatusHover();
        UpdateHighlight();
    }

    private bool IsCurrentPlayer => Player != null && ReferenceEquals(Player, Main.PlayerInfo);

    private void UpdateHighlight()
    {
        if (_panel == null) return;
        if (!_hovered && !IsCurrentPlayer)
        {
            _panel.color = _panelColor;
            return;
        }
        // The slot's panel is an opaque card, unlike the hotbar's clear panel: tint it
        // toward the hotbar yellow instead of fading its alpha so the world can't flash
        // through and the hue matches the selected hotbar slot.
        Color glow = HighlightGlow;
        glow.a = _panelColor.a;
        float blend = Mathf.Lerp(GlowMinAlpha, GlowMaxAlpha,
            Mathf.PingPong(Time.unscaledTime * GlowPulseSpeed, 1f));
        _panel.color = Color.Lerp(_panelColor, glow, blend);
    }

    public void Set(PlayerInfo player)
    {
        if (player == null)
        {
            Player = null;
            _lastHealth = 0;
            _flashUntil = 0f;
            ResetStatusEffect();
            if (_image != null) _image.color = Color.white;
            gameObject.SetActive(false);
            return;
        }
        bool changed = !ReferenceEquals(Player, player);
        Player = player;
        gameObject.SetActive(true);
        _image.sprite = Cache.LoadSprite("Sprite/" + player.CharSprite);
        _text.text = player.Health.ToString();
        SetStatus(player.GuiStatusIcon);
        if (changed)
        {
            _lastHealth = player.Health;
            _flashUntil = 0f;
            _image.color = Color.white;
            ResetStatusEffect();
            return;
        }
        if (player.Health < _lastHealth) PlayHitEffect();
        else if (player.Health > _lastHealth) PlayHealEffect();
        _lastHealth = player.Health;
    }

    private void PlayHitEffect()
    {
        _flashColor = HurtFlash;
        _flashUntil = Time.unscaledTime + FlashDuration;
        if (_image == null) return;
        GUIEffect.Punch(_image.rectTransform, 0.5f, 0.22f);
        GUIEffect.Burst(_image.rectTransform, new Color(1f, 0.3f, 0.25f, 0.9f), 0.7f, 2.5f, 0.36f);
    }

    private void PlayHealEffect()
    {
        _flashColor = HealFlash;
        _flashUntil = Time.unscaledTime + FlashDuration;
        if (_image == null) return;
        GUIEffect.Punch(_image.rectTransform, 0.35f, 0.22f);
        GUIEffect.Burst(_image.rectTransform, new Color(0.45f, 1f, 0.55f, 0.9f), 0.65f, 2.4f, 0.4f);
    }

    private void UpdateStatusHover()
    {
        if (_status == null) return;
        bool statusHovered = _status.gameObject.activeInHierarchy &&
                             GUIMain.Showing && GUIPlayerList != null && GUIPlayerList.Showing &&
                             Player != null && IsPointerOverStatus;
        if (statusHovered && !_statusEffectActive)
        {
            _statusEffectActive = true;
            Audio.PlaySFX(SfxID.Text);
            GUIEffect.Burst(_status.rectTransform, StatusHoverGlow, 0.9f, 2.1f, 0.3f);
        }
        if (!statusHovered)
        {
            ResetStatusEffect();
            return;
        }
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * StatusPulseSpeed);
        _status.rectTransform.localScale = Vector3.one * (1.12f + 0.12f * pulse);
        _status.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.unscaledTime * StatusPulseSpeed * 1.3f) * 6f);
        _status.color = Color.Lerp(Color.white, StatusHoverGlow, 0.6f + 0.4f * pulse);
    }

    private void ResetStatusEffect()
    {
        if (!_statusEffectActive || _status == null) return;
        _statusEffectActive = false;
        _status.rectTransform.localScale = Vector3.one;
        _status.rectTransform.localRotation = Quaternion.identity;
        _status.color = Color.white;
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
            UpdateHighlight();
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
        ResetStatusEffect();
        if (GUIPlayerList != null) GUIPlayerList.SetHovered(null);
    }

    public void ClearHover()
    {
        _hovered = false;
        UpdateHighlight();
    }

    public void PlayClickEffect()
    {
        if (_image != null) GUIEffect.Punch(_image.rectTransform, 0.3f, 0.15f);
        if (_status != null && _statusEffectActive)
            GUIEffect.Burst(_status.rectTransform, StatusHoverGlow, 0.9f, 2.1f, 0.3f);
    }

    private void ScaleSlot(float scale)
    {
        _image.rectTransform.localScale = Vector3.one * scale;
    }
}
