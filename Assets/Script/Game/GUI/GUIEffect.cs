using UnityEngine;
using UnityEngine.UI;

public class GUIEffect : MonoBehaviour
{
    private Image _icon;
    private RectTransform _target;
    private Vector3 _startPosition;
    private Vector3 _lastTargetPosition;
    private Vector3 _startScale;
    private Vector3 _endScale;
    private RectTransform _rect;
    private Vector3 _fromScale;
    private Vector3 _toScale;
    private float _time;
    private float _duration;
    private bool _active;

    public static void FlyItem(ID itemID, RectTransform from, RectTransform to, float duration = 0.2f)
    {
        if (from == null || to == null) return;
        Sprite sprite = Cache.LoadSprite("Sprite/" + itemID);
        if (sprite == null) return;
        Canvas root = GUICursor.IconImage?.canvas.rootCanvas;
        if (root == null) return;

        GameObject go = new GameObject("GUIEffect", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(root.transform, false);
        Image icon = go.GetComponent<Image>();
        Image source = from.GetComponent<Image>();
        if (source != null) icon.material = source.material;
        icon.sprite = sprite;
        icon.color = Color.white;
        icon.raycastTarget = false;

        RectTransform rect = (RectTransform)go.transform;
        rect.sizeDelta = from.rect.size;
        rect.pivot = from.pivot;
        rect.anchorMin = rect.anchorMax = rect.pivot;

        GUIEffect effect = go.AddComponent<GUIEffect>();
        effect._icon = icon;
        effect._target = to;
        effect._startPosition = from.position;
        effect._lastTargetPosition = to.position;
        effect._startScale = ScaleIn(root, from) * 1.15f;
        effect._endScale = ScaleIn(root, to);
        effect._duration = duration;
        effect._active = true;
        go.transform.position = effect._startPosition;
        go.transform.localScale = effect._startScale;
    }

    public static void Scale(RectTransform rect, float scale, float duration = 0.1f)
    {
        if (rect == null) return;
        GUIEffect effect = rect.GetComponent<GUIEffect>();
        if (effect == null) effect = rect.gameObject.AddComponent<GUIEffect>();
        effect._icon = null;
        effect._rect = rect;
        effect._fromScale = rect.localScale;
        effect._toScale = Vector3.one * scale;
        effect._duration = duration;
        effect._time = 0f;
        effect._active = true;
    }

    public static void Punch(RectTransform rect, float amount = 0.25f, float duration = 0.14f)
    {
        if (rect == null) return;
        GUIEffect effect = rect.GetComponent<GUIEffect>();
        if (effect == null) effect = rect.gameObject.AddComponent<GUIEffect>();
        bool scaling = effect._active && effect._icon == null && effect._rect == rect;
        Vector3 baseScale = scaling ? effect._toScale : rect.localScale;
        effect._icon = null;
        effect._rect = rect;
        effect._fromScale = baseScale * (1f + amount);
        effect._toScale = baseScale;
        effect._duration = duration;
        effect._time = 0f;
        effect._active = true;
        rect.localScale = effect._fromScale;
    }

    private static Vector3 ScaleIn(Canvas root, RectTransform rect)
    {
        float rootScale = root.transform.lossyScale.x;
        return Vector3.one * (rect.lossyScale.x / rootScale);
    }

    private void Update()
    {
        if (!_active) return;
        _time += Time.unscaledDeltaTime;
        float t = Mathf.Clamp01(_time / _duration);

        if (_icon != null)
        {
            if (_target != null) _lastTargetPosition = _target.position;
            float eased = t * t * (3f - 2f * t);
            transform.position = Vector3.Lerp(_startPosition, _lastTargetPosition, eased);
            transform.localScale = Vector3.Lerp(_startScale, _endScale, eased);
            if (t >= 1f) Destroy(gameObject);
            return;
        }

        if (_rect != null)
        {
            float eased = 1f - (1f - t) * (1f - t);
            _rect.localScale = Vector3.Lerp(_fromScale, _toScale, eased);
        }
        if (t >= 1f) _active = false;
    }
}
