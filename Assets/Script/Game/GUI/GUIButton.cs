using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public class GUIButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{ 
    private TextMeshProUGUI _text;
    [NonSerialized] public bool IsHovered;
    private void Start()
    {
        _text = transform.Find("Text").GetComponent<TextMeshProUGUI>();
    } 
    
    public void OnPointerEnter(PointerEventData eventData)
    {
        // Pointer is over an interactive button: cursor shows the Interact icon.
        GUIMain.SetHover(this, true);
        Audio.PlaySFX(SfxID.Text);
        ScaleSlot(1.1f);
        IsHovered = true;
    }
 
    public void OnPointerExit(PointerEventData eventData)
    {
        GUIMain.SetHover(this, false);
        ScaleSlot(1f);
        IsHovered = false;
    }

    private void OnDisable()
    {
        GUIMain.SetHover(this, false);
        IsHovered = false;
    }
    private void ScaleSlot(float scale)
    {
        GUIEffect.Scale(_text.rectTransform, scale);
    }
}