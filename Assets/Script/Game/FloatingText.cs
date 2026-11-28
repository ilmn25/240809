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
        public bool Speech;
        public string Key;
    }

    private static readonly List<Entry> Entries = new();
    private static readonly Color SpeechColor = new Color(1f, 0.97f, 0.85f);
    private const float SpeechFadeTime = 0.6f;

    public static void Show(Vector3 world, int damage, bool crit, bool onPlayer)
    {
        Color color = onPlayer ? Color.red : crit ? new Color(1f, 0.5f, 0f) : Color.white;
        Add(world, damage.ToString(), color, crit ? 1f : 0.7f, crit ? 35 : 25);
    }

    public static void ShowHeal(Vector3 world, int amount)
    {
        if (amount <= 0) return;
        Add(world, "+" + amount, new Color(0.35f, 0.95f, 0.45f), 0.9f, 25);
    }

    public static void ShowItem(Vector3 world, ItemSlot slot)
    {
        if (slot is not { Stack: > 0 } || slot.Info == null) return;

        string name = string.IsNullOrEmpty(slot.Modifier) ? slot.Info.Name : slot.Modifier + " " + slot.Info.Name;
        string text = slot.Stack > 1 ? $"+{slot.Stack} {name}" : "+" + name;
        Color color = ColorUtility.TryParseHtmlString(slot.Info.RarityColor, out Color rarity) ? rarity : Color.white;
        Add(world, text, color, 1.2f, 20);
    }

    public static void Say(Vector3 world, string text, string speaker)
    {
        for (int i = Entries.Count - 1; i >= 0; i--)
            if (Entries[i].Speech && Entries[i].Key == speaker) Entries.RemoveAt(i);

        Add(world, text, SpeechColor, 3.5f, 22, true, speaker);
    }

    private static void Add(Vector3 world, string text, Color color, float life, int size, bool speech = false, string key = null)
    {
        Entries.Add(new Entry
        {
            World = world,
            Text = text,
            Color = color,
            Age = 0f,
            Life = life,
            Size = size,
            Speech = speech,
            Key = key,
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
        Vector3 rise = Vector3.up * (entry.Age * (entry.Speech ? 0.15f : 0.8f));
        Vector3 screen = Main.Camera.WorldToScreenPoint(entry.World + rise);
        if (screen.z < 0f) return;

        style.fontSize = entry.Size;
        GUIContent content = new GUIContent(entry.Text);
        Vector2 size = style.CalcSize(content);
        float alpha = entry.Speech
            ? Mathf.Clamp01((entry.Life - entry.Age) / SpeechFadeTime)
            : 1f - entry.Age / entry.Life;

        Rect rect = new Rect(
            screen.x - size.x * 0.5f,
            Screen.height - screen.y - size.y * 0.5f,
            size.x,
            size.y);

        if (entry.Speech)
        {
            UnityEngine.GUI.color = new Color(0f, 0f, 0f, alpha * 0.85f);
            UnityEngine.GUI.Label(new Rect(rect.x + 2f, rect.y + 2f, rect.width, rect.height), content, style);
        }

        UnityEngine.GUI.color = new Color(entry.Color.r, entry.Color.g, entry.Color.b, alpha);
        UnityEngine.GUI.Label(rect, content, style);
    }
}
