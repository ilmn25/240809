using UnityEngine;

public class GUI
{ 
    protected const float ShownScale = 0.9f;
    protected float ShowSpeed = 0.246f;
    protected float HideSpeed = 0.2f;
    
    protected RectTransform Rect;
    public Vector2 Position;
    protected GameObject GameObject;
    protected RectTransform ParentRect; 
    public CoroutineTask ScaleTask;
    public bool Showing = true;
    
    public void Initialize()
    {
        Rect.anchoredPosition = Position;
        ParentRect = Rect.parent.GetComponent<RectTransform>();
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