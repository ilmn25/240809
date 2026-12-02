using System.Collections.Generic;
using UnityEngine;

/// <summary>Screen-space labels anchored to world positions (damage, healing, pickups,
/// rare finds, speech). Everything lives in one entry list and is drawn from OnGUI.</summary>
public static class FloatingText
{
    private const int SpeechSize = 26;
    private const float SpeechHeight = 1.7f;
    private const float SpeechFadeTime = 0.6f;
    private const float SpeechHoldTime = 2.5f;
    private const float SpeechCharsPerSecond = 28f;
    private const float SpeechRiseSpeed = 0.35f;

    private const float DamageLife = 0.7f;
    private const float CritLife = 1f;
    private const float HealLife = 0.9f;
    private const float RareLife = 1.5f;
    private const float RiseSpeed = 0.8f;
    private const float NameHeight = 1.4f;
    private const float ReferenceHeight = 1080f;

    private static readonly List<Entry> Entries = new();
    private static readonly Font GameFont = Resources.Load<Font>("Font/OrangeKid/OrangeKid");
    private static readonly Color SpeechColor = new Color(1f, 0.97f, 0.85f);
    private static readonly Color CritColor = new Color(1f, 0.85f, 0.25f);
    private static readonly Color HealColor = new Color(0.35f, 0.95f, 0.45f);
    private static readonly Color RareFindColor = new Color(1f, 0.72f, 0.25f);
    private static readonly Color EvadeColor = new Color(0.6f, 0.9f, 1f);

    private static int _nextId;
    private static GUIStyle _style;
    private static Info _nameTarget;

    // ------------------------------------------------------------------ public API

    public static void ShowDamage(Vector3 world, int damage, bool crit, bool onPlayer)
    {
        Color color = onPlayer ? Color.red : crit ? new Color(1f, 0.5f, 0f) : Color.white;
        Add(world, damage.ToString(), color, crit ? CritLife : DamageLife, crit ? 35 : 25);
        if (crit) Add(world + Vector3.up * 0.4f, "Crit!", CritColor, 0.9f, SpeechSize);
    }

    public static void ShowHeal(Vector3 world, int amount)
    {
        if (amount > 0) Add(world, "+" + amount, HealColor, HealLife, SpeechSize);
    }

    public static void ShowEvade(Vector3 world) => Add(world, "Evade!", EvadeColor, DamageLife, 25);

    public static void ShowBlocked(Vector3 world) => Add(world, "Blocked!", EvadeColor, DamageLife, 25);

    public static void ShowGuard(Vector3 world, int guardHearts) =>
        Add(world, "Guard +" + guardHearts, EvadeColor, HealLife, SpeechSize);

    /// <summary>Pickup label. Rapid pickups of the same item extend one label instead of
    /// stacking new ones, and the count simply adds up ("2 Sword" → "5 Sword").</summary>
    public static void ShowItem(Vector3 world, ItemSlot slot, bool countsAsPickup = true)
    {
        if (slot is not { Stack: > 0 } || slot.Info == null) return;

        string name = ItemName(slot);
        if (countsAsPickup && ItemCombo.TryExtend(name, slot.Stack)) return;

        Entry entry = Add(world, ItemCombo.ComposeText(slot.Stack, name), RarityColor(slot), ItemCombo.Life, SpeechSize);
        if (countsAsPickup) ItemCombo.Begin(entry, name, slot.Stack);
    }

    /// <summary>Callout for a valuable find, shown where it dropped so the player notices
    /// it even while focused on the swing.</summary>
    public static void ShowRare(Vector3 world, ItemSlot slot)
    {
        if (slot?.Info == null) return;
        Add(world + Vector3.up * 0.6f, "Rare! " + ItemName(slot), RareFindColor, RareLife, SpeechSize + 4);
    }

    public static void SetName(Info target) => _nameTarget = target;

    public static void Say(Info speaker, string text) => Say(speaker, text, SpeechColor);

    public static void Say(Info speaker, string text, Color color)
    {
        ClearSpeech(speaker.uid);
        float life = text.Length / SpeechCharsPerSecond + SpeechHoldTime + SpeechFadeTime;
        Add(Vector3.zero, text, color, life, SpeechSize, speaker.uid);
    }

    // --------------------------------------------------------------- entry storage

    public static void Update()
    {
        for (int i = Entries.Count - 1; i >= 0; i--)
        {
            Entry entry = Entries[i];
            entry.Age += Time.deltaTime;
            if (entry.Age >= entry.Life) Entries.RemoveAt(i);
        }
    }

    private static Entry Add(Vector3 world, string text, Color color, float life, int size, string speaker = null)
    {
        Entry entry = new Entry
        {
            Id = ++_nextId,
            World = world,
            Text = text,
            Color = color,
            Life = life,
            Size = size,
            Speaker = speaker,
        };
        Entries.Add(entry);
        return entry;
    }

    private static Entry Find(int id)
    {
        foreach (Entry entry in Entries)
            if (entry.Id == id) return entry;
        return null;
    }

    private static void ClearSpeech(string speaker)
    {
        for (int i = Entries.Count - 1; i >= 0; i--)
            if (Entries[i].Speaker == speaker) Entries.RemoveAt(i);
    }

    // ------------------------------------------------------------------ rendering

    public static void OnGUI()
    {
        if (Main.Camera == null) return;
        if (UnityEngine.Event.current.type != UnityEngine.EventType.Repaint) return;

        GUIStyle style = Style;
        foreach (Entry entry in Entries)
            style.font?.RequestCharactersInTexture(entry.Text, ScaledSize(entry.Size), FontStyle.Bold);

        foreach (Entry entry in Entries)
            Draw(style, entry);

        DrawName(style);

        UnityEngine.GUI.color = Color.white;
    }

    private static GUIStyle Style
    {
        get
        {
            if (_style != null) return _style;
            return _style = new GUIStyle(UnityEngine.GUI.skin.label)
            {
                font = GameFont,
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                wordWrap = false,
                clipping = TextClipping.Overflow,
            };
        }
    }

    private static void Draw(GUIStyle style, Entry entry)
    {
        if (!TryGetScreenPosition(entry, out Vector3 screen)) return;

        string text = VisibleText(entry);
        if (text.Length == 0) return;

        DrawText(style, screen, text, entry.Color, Alpha(entry), entry.Size, entry.IsSpeech);
    }

    private static void DrawName(GUIStyle style)
    {
        if (_nameTarget == null) return;
        if (!TryWorldToScreen(_nameTarget.position + Vector3.up * NameHeight, out Vector3 screen)) return;

        string text = Helper.ToDisplayName(_nameTarget.id);
        style.font?.RequestCharactersInTexture(text, ScaledSize(SpeechSize), FontStyle.Bold);
        DrawText(style, screen, text, Color.white, 1f, SpeechSize, true);
    }

    private static void DrawText(GUIStyle style, Vector3 screen, string text, Color color, float alpha, int size,
        bool shadow)
    {
        style.fontSize = ScaledSize(size);
        GUIContent content = new GUIContent(text);
        Vector2 dimensions = style.CalcSize(content);
        Rect rect = new Rect(
            screen.x - dimensions.x * 0.5f,
            Screen.height - screen.y - dimensions.y * 0.5f,
            dimensions.x,
            dimensions.y);

        if (shadow)
        {
            UnityEngine.GUI.color = new Color(0f, 0f, 0f, alpha * 0.85f);
            UnityEngine.GUI.Label(new Rect(rect.x + 2f, rect.y + 2f, rect.width, rect.height), content, style);
        }

        UnityEngine.GUI.color = new Color(color.r, color.g, color.b, alpha);
        UnityEngine.GUI.Label(rect, content, style);
    }

    private static bool TryGetScreenPosition(Entry entry, out Vector3 screen)
    {
        Vector3 anchor;
        if (entry.IsSpeech)
        {
            if (!Info.Dictionary.TryGetValue(entry.Speaker, out Info speaker))
            {
                screen = default;
                return false;
            }
            anchor = speaker.position + Vector3.up * (SpeechHeight + entry.Age * SpeechRiseSpeed);
        }
        else anchor = entry.World + Vector3.up * (entry.Age * RiseSpeed);

        return TryWorldToScreen(anchor, out screen);
    }

    private static bool TryWorldToScreen(Vector3 world, out Vector3 screen)
    {
        screen = Main.Camera.WorldToScreenPoint(world);
        return screen.z >= 0f;
    }

    /// <summary>Speech types itself out; every other label is shown in full.</summary>
    private static string VisibleText(Entry entry)
    {
        if (!entry.IsSpeech) return entry.Text;
        int length = Mathf.Clamp(Mathf.FloorToInt(entry.Age * SpeechCharsPerSecond), 0, entry.Text.Length);
        return entry.Text.Substring(0, length);
    }

    private static float Alpha(Entry entry)
    {
        if (entry.IsSpeech) return Mathf.Clamp01((entry.Life - entry.Age) / SpeechFadeTime);
        return 1f - entry.Age / entry.Life;
    }

    private static int ScaledSize(int size)
    {
        return Mathf.Max(1, Mathf.RoundToInt(size * Screen.height / ReferenceHeight));
    }

    // -------------------------------------------------------------------- helpers

    private static string ItemName(ItemSlot slot)
    {
        return string.IsNullOrEmpty(slot.Modifier) ? slot.Info.Name : slot.Modifier + " " + slot.Info.Name;
    }

    private static Color RarityColor(ItemSlot slot)
    {
        return ColorUtility.TryParseHtmlString(slot.Info.RarityColor, out Color rarity) ? rarity : Color.white;
    }

    private sealed class Entry
    {
        public int Id;
        public Vector3 World;
        public string Text;
        public Color Color;
        public float Age;
        public float Life;
        public int Size;
        public string Speaker;

        public bool IsSpeech => Speaker != null;
    }

    /// <summary>Rapid successive pickups of the same item keep extending one label, so
    /// quantities read as a running total instead of a pile of separate labels.</summary>
    private static class ItemCombo
    {
        public const float Life = 1.2f;
        private const float Window = 0.8f;
        private const int MaxSizeBonus = 12;

        private static float _lastTime = float.NegativeInfinity;
        private static string _name;
        private static int _total;
        private static int _merges;
        private static int _entryId = -1;

        public static string ComposeText(int stack, string name)
        {
            return stack > 1 ? name + " (" + stack + ")" : name;
        }

        public static bool TryExtend(string name, int stack)
        {
            if (name != _name || Time.time - _lastTime > Window) return false;

            Entry entry = Find(_entryId);
            if (entry == null) return false;

            _total += stack;
            _merges++;
            entry.Text = ComposeText(_total, name);
            entry.Age = 0f;
            entry.Life = Life;
            entry.Size = SpeechSize + Mathf.Min(MaxSizeBonus, (_merges - 1) * 2);
            _lastTime = Time.time;
            return true;
        }

        public static void Begin(Entry entry, string name, int stack)
        {
            _entryId = entry.Id;
            _name = name;
            _total = stack;
            _merges = 0;
            _lastTime = Time.time;
        }
    }
}
