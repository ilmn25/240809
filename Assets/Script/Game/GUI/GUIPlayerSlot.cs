using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>A single player entry in the player list. Shows the player's
/// sprite and current HP, pops up the info panel on hover, and opens their
/// inventory on click. The status icon cancels whatever task they are on.</summary>
public class GUIPlayerSlot : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    private Image _image;
    private Image _status;
    private TextMeshProUGUI _text;
    private string _statusIcon;
    public PlayerInfo Player;
    public GUIPlayerList GUIPlayerList;

    private void Start()
    {
        _image = transform.Find("Image").GetComponent<Image>();
        _status = transform.Find("Status").GetComponent<Image>();
        _text = transform.Find("Text").GetComponent<TextMeshProUGUI>();
        _status.gameObject.SetActive(false);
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
        GUIPlayerList.SetHovered(Player);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        GUIMain.SetHover(this, false);
        GUIPlayerList.SetHovered(null);
        if (!GUIMain.Showing || !GUIPlayerList.Showing) return;
        ScaleSlot(1f);
    }

    private void OnDisable()
    {
        GUIMain.SetHover(this, false);
        if (GUIPlayerList != null) GUIPlayerList.SetHovered(null);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (!GUIMain.Showing || !GUIPlayerList.Showing) return;
        if (Player == null || Player.Destroyed) return;
        if (eventData.pointerCurrentRaycast.gameObject == _status.gameObject)
        {
            GUIPlayerList.CancelTask(Player);
            return;
        }
        if (Player == Main.PlayerInfo) return;
        if (Player.IsDelver) return;
        ContainerWindow.Toggle(Player, false);
    }

    private void ScaleSlot(float scale)
    {
        _image.rectTransform.localScale = Vector3.one * scale;
    }
}
