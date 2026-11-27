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
    }

    private static readonly List<Entry> Entries = new();

    public static void Show(Vector3 world, int damage, bool crit, bool onPlayer)
    {
        Color color = onPlayer ? Color.red : crit ? new Color(1f, 0.5f, 0f) : Color.white;
        Add(world, damage.ToString(), color, crit ? 1f : 0.7f, crit ? 35 : 25);
    }

    public static void ShowItem(Vector3 world, ItemSlot slot)
    {
        if (slot is not { Stack: > 0 } || slot.Info == null) return;

        string name = string.IsNullOrEmpty(slot.Modifier) ? slot.Info.Name : slot.Modifier + " " + slot.Info.Name;
        string text = slot.Stack > 1 ? $"+{slot.Stack} {name}" : "+" + name;
        Color color = ColorUtility.TryParseHtmlString(slot.Info.RarityColor, out Color rarity) ? rarity : Color.white;
        Add(world, text, color, 1.2f, 20);
    }

    private static void Add(Vector3 world, string text, Color color, float life, int size)
    {
        Entries.Add(new Entry
        {
            World = world,
            Text = text,
            Color = color,
            Age = 0f,
            Life = life,
            Size = size,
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
        {
            Vector3 screen = Main.Camera.WorldToScreenPoint(entry.World + Vector3.up * (entry.Age * 0.8f));
            if (screen.z < 0f) continue;

            style.fontSize = entry.Size;
            GUIContent content = new GUIContent(entry.Text);
            Vector2 size = style.CalcSize(content);
            float alpha = 1f - entry.Age / entry.Life;

            UnityEngine.GUI.color = new Color(entry.Color.r, entry.Color.g, entry.Color.b, alpha);
            UnityEngine.GUI.Label(new Rect(
                screen.x - size.x * 0.5f,
                Screen.height - screen.y - size.y * 0.5f,
                size.x,
                size.y), content, style);
        }

        UnityEngine.GUI.color = Color.white;
    }
}
