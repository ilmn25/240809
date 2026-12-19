using UnityEngine;
using UnityEngine.EventSystems;

public class HoverModule : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public void OnPointerEnter(PointerEventData eventData)
    {
        GUIMain.SetHover(this, true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        GUIMain.SetHover(this, false);
    }

    private void OnDisable()
    {
        GUIMain.SetHover(this, false);
    }
}