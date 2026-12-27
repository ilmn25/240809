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
    private Image _fade;
    private Color _startColor;
    private bool _destroyOnComplete;
    private static Sprite _burstSprite;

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

    public static void Burst(RectTransform source, Color color, float fromScale = 0.7f, float toScale = 2.4f, float duration = 0.35f)
    {
        if (source == null) return;
        RectTransform parent = source.parent as RectTransform;
        if (parent == null) return;

        GameObject go = new GameObject("GUIBurst", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Image image = go.GetComponent<Image>();
        image.sprite = BurstSprite();
        image.color = color;
        image.raycastTarget = false;

        RectTransform rect = (RectTransform)go.transform;
        rect.anchorMin = source.anchorMin;
        rect.anchorMax = source.anchorMax;
        rect.pivot = source.pivot;
        rect.anchoredPosition = source.anchoredPosition;
        rect.sizeDelta = source.rect.size;
        rect.localRotation = source.localRotation;
        rect.SetAsLastSibling();

        GUIEffect effect = go.AddComponent<GUIEffect>();
        effect._icon = null;
        effect._fade = image;
        effect._startColor = color;
        effect._rect = rect;
        effect._fromScale = Vector3.one * fromScale;
        effect._toScale = Vector3.one * toScale;
        effect._duration = duration;
        effect._time = 0f;
        effect._active = true;
        effect._destroyOnComplete = true;
        rect.localScale = effect._fromScale;
    }

    private static Sprite BurstSprite()
    {
        if (_burstSprite != null) return _burstSprite;

        const int size = 64;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            hideFlags = HideFlags.HideAndDontSave,
        };
        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f;
                float dy = (y + 0.5f) / size * 2f - 1f;
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                float ring = Mathf.Exp(-Mathf.Pow((distance - 0.72f) * 8f, 2f));
                float glow = Mathf.Max(0f, 1f - distance) * 0.35f;
                pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(ring + glow));
            }
        }
        texture.SetPixels(pixels);
        texture.Apply();
        _burstSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
        _burstSprite.hideFlags = HideFlags.HideAndDontSave;
        return _burstSprite;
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
            if (_fade != null)
            {
                Color color = _startColor;
                color.a *= 1f - t;
                _fade.color = color;
            }
        }
        if (t >= 1f)
        {
            _active = false;
            if (_destroyOnComplete) Destroy(gameObject);
        }
    }
}
