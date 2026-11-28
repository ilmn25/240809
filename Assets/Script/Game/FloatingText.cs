using System.Collections.Generic;
using UnityEngine;

public static class FloatingText
{
    private struct Entry
    {
        public Vector3 World;
        public string Text;
        public Color Color;
        public float Age;
        public float Life;
        public int Size;
        public string Speaker;
    }

    private static readonly List<Entry> Entries = new();
    private static readonly Font GameFont = Resources.Load<Font>("Font/OrangeKid/OrangeKid");
    private static readonly Color SpeechColor = new Color(1f, 0.97f, 0.85f);
    private const int SpeechSize = 26;
    private const float SpeechHeight = 1.7f;
    private const float SpeechFadeTime = 0.6f;
    private const float SpeechHoldTime = 2.5f;
    private const float SpeechCharsPerSecond = 28f;

    public static void Show(Vector3 world, int damage, bool crit, bool onPlayer)
    {
        Color color = onPlayer ? Color.red : crit ? new Color(1f, 0.5f, 0f) : Color.white;
        Add(world, damage.ToString(), color, crit ? 1f : 0.7f, crit ? 35 : 25);
    }

    public static void ShowHeal(Vector3 world, int amount)
    {
        if (amount <= 0) return;
        Add(world, "+" + amount, new Color(0.35f, 0.95f, 0.45f), 0.9f, SpeechSize);
    }

    public static void ShowItem(Vector3 world, ItemSlot slot)
    {
        if (slot is not { Stack: > 0 } || slot.Info == null) return;

        string name = string.IsNullOrEmpty(slot.Modifier) ? slot.Info.Name : slot.Modifier + " " + slot.Info.Name;
        string text = slot.Stack > 1 ? $"+{slot.Stack} {name}" : "+" + name;
        Color color = ColorUtility.TryParseHtmlString(slot.Info.RarityColor, out Color rarity) ? rarity : Color.white;
        Add(world, text, color, 1.2f, SpeechSize);
    }

    public static void Say(Info speaker, string text)
    {
        for (int i = Entries.Count - 1; i >= 0; i--)
            if (Entries[i].Speaker == speaker.uid) Entries.RemoveAt(i);

        float life = text.Length / SpeechCharsPerSecond + SpeechHoldTime + SpeechFadeTime;
        Add(Vector3.zero, text, SpeechColor, life, SpeechSize, speaker.uid);
    }

    private static void Add(Vector3 world, string text, Color color, float life, int size, string speaker = null)
    {
        Entries.Add(new Entry
        {
            World = world,
            Text = text,
            Color = color,
            Age = 0f,
            Life = life,
            Size = size,
            Speaker = speaker,
        });
    }

    public static void Update()
    {
        for (int i = Entries.Count - 1; i >= 0; i--)
        {
            Entry entry = Entries[i];
            entry.Age += Time.deltaTime;
            if (entry.Age >= entry.Life) Entries.RemoveAt(i);
            else Entries[i] = entry;
        }
    }

    public static void OnGUI()
    {
        if (Entries.Count == 0 || Main.Camera == null) return;
        if (UnityEngine.Event.current.type != UnityEngine.EventType.Repaint) return;

        GUIStyle style = new GUIStyle(UnityEngine.GUI.skin.label)
        {
            font = GameFont,
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold,
            wordWrap = false,
            clipping = TextClipping.Overflow,
        };

        foreach (Entry entry in Entries)
            style.font?.RequestCharactersInTexture(entry.Text, entry.Size, FontStyle.Bold);

        foreach (Entry entry in Entries)
            Draw(style, entry);

        UnityEngine.GUI.color = Color.white;
    }

    private static void Draw(GUIStyle style, Entry entry)
    {
        bool speech = entry.Speaker != null;
        Vector3 anchor;

        if (speech)
        {
            if (!Info.Dictionary.TryGetValue(entry.Speaker, out Info speaker)) return;
            anchor = speaker.position + Vector3.up * (SpeechHeight + entry.Age * 0.35f);
        }
        else anchor = entry.World + Vector3.up * (entry.Age * 0.8f);

        Vector3 screen = Main.Camera.WorldToScreenPoint(anchor);
        if (screen.z < 0f) return;

        style.fontSize = entry.Size;
        string text = speech
            ? entry.Text.Substring(0, Mathf.Min(entry.Text.Length, Mathf.FloorToInt(entry.Age * SpeechCharsPerSecond)))
            : entry.Text;
        if (text.Length == 0) return;

        GUIContent content = new GUIContent(text);
        Vector2 size = style.CalcSize(content);
        float alpha = speech
            ? Mathf.Clamp01((entry.Life - entry.Age) / SpeechFadeTime)
            : 1f - entry.Age / entry.Life;

        Rect rect = new Rect(
            screen.x - size.x * 0.5f,
            Screen.height - screen.y - size.y * 0.5f,
            size.x,
            size.y);

        if (speech)
        {
            UnityEngine.GUI.color = new Color(0f, 0f, 0f, alpha * 0.85f);
            UnityEngine.GUI.Label(new Rect(rect.x + 2f, rect.y + 2f, rect.width, rect.height), content, style);
        }

        UnityEngine.GUI.color = new Color(entry.Color.r, entry.Color.g, entry.Color.b, alpha);
        UnityEngine.GUI.Label(rect, content, style);
    }
}
