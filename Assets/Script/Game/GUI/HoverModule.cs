using UnityEngine;
using UnityEngine.EventSystems;

public class HoverModule : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public void OnPointerEnter(PointerEventData eventData)
    {
        GUIMain.IsHover = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        GUIMain.IsHover = false;
    }
}