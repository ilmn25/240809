using UnityEngine;

public class GUI
{ 
    protected const float ShownScale = 0.9f;
    protected float ShowSpeed = 0.5f;
    protected float HideSpeed = 0.2f;
    
    public bool IsHover;
    protected RectTransform Rect;
    public bool IsDrag;
    public Vector2 Position;
    protected GameObject GameObject;
    protected RectTransform ParentRect; 
    private Vector2 _dragOffset;
    public CoroutineTask ScaleTask;
    public bool Showing = true;
    
    public void Initialize()
    {
        Rect.anchoredPosition = Position;
        ParentRect = Rect.parent.GetComponent<RectTransform>();
    }
    public void UpdateDrag()
    {
        if (IsHover || IsDrag)
        { 
            // While an item is on the cursor, left-click is a quick-action, not a window drag.
            if (Control.Inst.ActionPrimary.KeyDown() && GUICursor.Data.isEmpty())
            {
                Position = Rect.anchoredPosition;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    ParentRect,
                    Input.mousePosition,
                    Main.GUICamera,
                    out _dragOffset
                );
                IsDrag = true;
            }
                
            if (IsDrag && Control.Inst.ActionPrimary.Key())
            {
                RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    ParentRect,
                    Input.mousePosition,
                    Main.GUICamera,
                    out Vector2 mousePosition
                );

                Rect.anchoredPosition = mousePosition - _dragOffset + Position;
            }
                
            if (Control.Inst.ActionPrimary.KeyUp())
            {
                IsDrag = false;
            }
        }
    }  
    public virtual void Show(bool isShow, bool instant = false)
    {
        if (Showing == isShow && !instant) return;
        Showing = isShow;
        ScaleTask?.Stop();

        float target = isShow ? ShownScale : 0f;
        if (instant)
            GameObject.transform.localScale = Vector3.one * target;
        else
            ScaleTask = new CoroutineTask(GUIMain.Scale(isShow, isShow ? ShowSpeed : HideSpeed,
                GameObject, target));
    }
}