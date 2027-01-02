using System.Collections.Generic;
using UnityEngine;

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
    private const int DamageSize = 25;
    private const int CritDamageSize = 35;
    private const float HealLife = 0.9f;
    private const float RareLife = 1.5f;
    private const float DamageMergeWindow = 0.35f;
    private const float PopTime = 0.16f;
    private const float CritPopScale = 1.45f;
    private const float DamagePopScale = 1.12f;
    private const float RiseSpeed = 0.8f;
    private const float NameHeight = 1.4f;
    private const float ReferenceHeight = 1080f;
    private const int LandmarkSize = 22;
    private const float LandmarkMargin = 16f;
    private const float LandmarkHideRadius = 10f;
    private const float ArrowGap = 6f;
    private const int ArrowSize = LandmarkSize * 2;
    private const int WorldLabelSize = 20;
    private const float WorldLabelHeight = 1.9f;
    private const float WorldLabelRadius = 12f;
    private const float HoverRevealCharsPerSecond = 42f;
    private const float HoverFadeInTime = 0.12f;
    private const float HoverPopTime = 0.16f;
    private const float HoverPopScale = 1.12f;
    private const float HoverRise = 0.08f;
    private static readonly Color DamageLabelColor = new Color(1f, 0.45f, 0.3f);

    private static readonly ID[] Landmarks = { ID.OwlStatue, ID.DivingBell };
    private static readonly Dictionary<string, Landmark> LandmarkCache = new();
    private static readonly Dictionary<string, WorldLabel> StatusCache = new();
    private static readonly Dictionary<string, WorldLabel> DamageCache = new();

    private static readonly List<Entry> Entries = new();
    private static readonly Font GameFont = Resources.Load<Font>("Font/OrangeKid/OrangeKid");
    private static readonly Color SpeechColor = new Color(1f, 0.97f, 0.85f);
    private static readonly Color CritColor = new Color(1f, 0.85f, 0.25f);
    private static readonly Color HealColor = new Color(0.35f, 0.95f, 0.45f);
    private static readonly Color RareFindColor = new Color(1f, 0.72f, 0.25f);
    private static readonly Color EvadeColor = new Color(0.6f, 0.9f, 1f);
    private static readonly Color MissColor = Color.grey;
    private static readonly Color SpentColor = new Color(1f, 0.55f, 0.45f);

    private static int _nextId;
    private static float _landmarkTimer;
    private static GUIStyle _style;
    private static Info _nameTarget;
    private static Info _hoverTarget;
    private static string _hoverLabelKey;
    private static float _hoverLabelAge;
    private static string _nameKey;
    private static float _nameAge;

    public static void ShowDamage(Vector3 world, int damage, bool crit, bool onPlayer, string targetKey = null)
    {
        if (targetKey != null && TryMergeDamage(targetKey, world, damage, crit, onPlayer)) return;

        Color color = onPlayer ? Color.red : crit ? new Color(1f, 0.5f, 0f) : Color.white;
        Entry entry = Add(world, "-" + damage, color, DamageLife, DamageSize);
        entry.DamageKey = targetKey;
        entry.OnPlayer = onPlayer;
        SetDamage(entry, damage, crit);
        if (crit) Add(world + Vector3.up * 0.4f, "Crit!", CritColor, 0.9f, SpeechSize);
    }

    private static bool TryMergeDamage(string key, Vector3 world, int damage, bool crit, bool onPlayer)
    {
        foreach (Entry entry in Entries)
        {
            if (entry.DamageKey != key || entry.Crit != crit || entry.OnPlayer != onPlayer) continue;
            if (entry.Age > DamageMergeWindow) continue;

            entry.World = world;
            entry.Age = 0f;
            SetDamage(entry, entry.Amount + damage, crit);
            return true;
        }
        return false;
    }

    private static void SetDamage(Entry entry, int damage, bool crit)
    {
        entry.Amount = damage;
        entry.Crit = crit;
        entry.Text = "-" + damage;
        entry.Life = crit ? CritLife : DamageLife;
        entry.Size = crit ? CritDamageSize : DamageSize;
        entry.PopScale = crit ? CritPopScale : DamagePopScale;
    }

    public static void ShowHeal(Vector3 world, int amount)
    {
        if (amount > 0) Add(world, "+" + amount, HealColor, HealLife, SpeechSize);
    }

    public static void ShowEvade(Vector3 world) => AddStatus(world, "Evade!", EvadeColor);

    public static void ShowBlocked(Vector3 world) => AddStatus(world, "Blocked!", EvadeColor);

    public static void ShowNoDamage(Vector3 world) => AddStatus(world, "0", MissColor);

    public static void ShowImmune(Vector3 world) => AddStatus(world, "Immune", MissColor);

    public static void ShowMiss(Vector3 world) => AddStatus(world, "Miss!", MissColor);

    private static void AddStatus(Vector3 world, string text, Color color) =>
        Add(world, text, color, DamageLife, DamageSize);

    public static void ShowGuard(Vector3 world, int guardHearts) =>
        Add(world, "Guard +" + guardHearts, EvadeColor, HealLife, SpeechSize);

    public static void ShowItem(Vector3 world, ItemSlot slot, bool countsAsPickup = true)
    {
        if (slot is not { Stack: > 0 } || slot.Info == null) return;

        string name = ItemName(slot);
        if (countsAsPickup && ItemCombo.TryExtend(name, slot.Stack)) return;

        Entry entry = Add(world, ItemCombo.ComposeText(slot.Stack, name), RarityColor(slot), ItemCombo.Life, SpeechSize);
        if (countsAsPickup) ItemCombo.Begin(entry, name, slot.Stack);
    }

    public static void ShowRare(Vector3 world, ItemSlot slot)
    {
        if (slot?.Info == null) return;
        Add(world + Vector3.up * 0.6f, "Rare! " + ItemName(slot), RareFindColor, RareLife, SpeechSize + 4);
    }

    public static void SetName(Info target) => _nameTarget = target;

    public static void SetHover(Info target)
    {
        if (target != _hoverTarget && target?.Machine is IHoverText hover)
            Say(target, hover.HoverText);
        _hoverTarget = target;
    }

    public static void ShowSpentText(Vector3 world, string text) =>
        Add(world, text, SpentColor, ItemCombo.Life, SpeechSize);

    public static void Say(Info speaker, string text) => Say(speaker, text, SpeechColor);

    public static void Say(Info speaker, string text, Color color)
    {
        ClearSpeech(speaker.uid);
        float life = text.Length / SpeechCharsPerSecond + SpeechHoldTime + SpeechFadeTime;
        Add(Vector3.zero, text, color, life, SpeechSize, speaker.uid, false);
    }

    public static void Update()
    {
        UpdateNameTimers();
        _landmarkTimer -= Time.deltaTime;
        if (_landmarkTimer <= 0f)
        {
            _landmarkTimer = 0.25f;
            UpdateLandmarkCache();
            UpdateStatusCache();
            UpdateDamageCache();
        }
        for (int i = Entries.Count - 1; i >= 0; i--)
        {
            Entry entry = Entries[i];
            entry.Age += Time.deltaTime;
            if (entry.Age >= entry.Life) Entries.RemoveAt(i);
        }
    }

    private static Entry Add(Vector3 world, string text, Color color, float life, int size, string speaker = null,
        bool jitter = true)
    {
        if (jitter)
            world += new Vector3(UnityEngine.Random.Range(-0.12f, 0.12f), 0f, UnityEngine.Random.Range(-0.12f, 0.12f));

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
        DrawLandmarks(style);
        DrawStatusLabels(style);
        DrawDamage(style);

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

        DrawText(style, screen, text, entry.Color, Alpha(entry), Mathf.RoundToInt(entry.Size * EntryScale(entry)),
            entry.IsSpeech);
    }

    private static void UpdateNameTimers()
    {
        bool labelsEnabled = LabelsEnabled;
        bool hoverVisible = labelsEnabled && _hoverTarget != null && !_hoverTarget.Destroyed;
        string hoverKey = hoverVisible ? _hoverTarget.uid + "|" + _hoverTarget.HoverTitle : null;
        if (hoverKey != _hoverLabelKey)
        {
            _hoverLabelKey = hoverKey;
            _hoverLabelAge = 0f;
        }
        else if (hoverKey != null) _hoverLabelAge += Time.deltaTime;

        string nameKey = labelsEnabled && !hoverVisible && _nameTarget != null ? _nameTarget.uid : null;
        if (nameKey != _nameKey)
        {
            _nameKey = nameKey;
            _nameAge = 0f;
        }
        else if (nameKey != null) _nameAge += Time.deltaTime;
    }

    private static bool LabelsEnabled => Main.InGameplay && !Scene.Busy;

    private static void DrawName(GUIStyle style)
    {
        if (!LabelsEnabled) return;
        if (_hoverTarget != null && !_hoverTarget.Destroyed)
        {
            DrawHoverLabel(style, _hoverTarget);
            return;
        }
        if (_nameTarget == null) return;
        float rise = HoverRise * (1f - EaseOut(_nameAge / HoverPopTime));
        if (!TryWorldToScreen(_nameTarget.position + Vector3.up * (NameHeight + rise), out Vector3 screen)) return;

        string full = Helper.ToDisplayName(_nameTarget.id);
        string text = Reveal(full, _nameAge);
        if (text.Length == 0) return;
        style.font?.RequestCharactersInTexture(full, ScaledSize(SpeechSize), FontStyle.Bold);
        DrawText(style, screen, text, Color.white, HoverAlpha(_nameAge),
            Mathf.RoundToInt(SpeechSize * HoverScale(_nameAge)), true);
    }

    private static void DrawHoverLabel(GUIStyle style, Info target)
    {
        float rise = HoverRise * (1f - EaseOut(_hoverLabelAge / HoverPopTime));
        if (!TryWorldToScreen(target.position + Vector3.up * (NameHeight + rise), out Vector3 screen)) return;

        float alpha = HoverAlpha(_hoverLabelAge);
        float scale = HoverScale(_hoverLabelAge);
        string title = target.HoverTitle;
        float titleTime = 0f;
        if (!string.IsNullOrEmpty(title))
        {
            string shown = Reveal(title, _hoverLabelAge);
            style.font?.RequestCharactersInTexture(title, ScaledSize(SpeechSize), FontStyle.Bold);
            if (shown.Length > 0)
                DrawText(style, screen, shown, Color.white, alpha,
                    Mathf.RoundToInt(SpeechSize * scale), true);
            titleTime = title.Length / HoverRevealCharsPerSecond;
        }

        string details = target.HoverDetails;
        if (string.IsNullOrEmpty(details)) return;
        string shownDetails = Reveal(details, _hoverLabelAge - titleTime);
        style.font?.RequestCharactersInTexture(details, ScaledSize(WorldLabelSize), FontStyle.Bold);
        if (shownDetails.Length == 0) return;
        float offset = (ScaledSize(SpeechSize) + ScaledSize(WorldLabelSize)) * 0.5f + ScaledSize(4);
        DrawText(style, screen - Vector3.up * offset, shownDetails, new Color(1f, 0.92f, 0.7f), alpha,
            Mathf.RoundToInt(WorldLabelSize * scale), true);
    }

    private static string Reveal(string text, float age)
    {
        int length = Mathf.Clamp(Mathf.FloorToInt(age * HoverRevealCharsPerSecond), 0, text.Length);
        return text.Substring(0, length);
    }

    private static float HoverAlpha(float age) => Mathf.Clamp01(age / HoverFadeInTime);

    private static float HoverScale(float age) =>
        Mathf.Lerp(HoverPopScale, 1f, EaseOut(age / HoverPopTime));

    private static float EaseOut(float t)
    {
        t = Mathf.Clamp01(t);
        return 1f - (1f - t) * (1f - t);
    }

    private static void DrawLandmarks(GUIStyle style)
    {
        if (!LabelsEnabled || Main.PlayerInfo == null) return;

        foreach (Landmark landmark in LandmarkCache.Values)
        {
            ID id = landmark.Id;
            Vector3 position = landmark.Position;
            float distanceSqr = (position - Main.PlayerInfo.position).sqrMagnitude;
            if (distanceSqr < LandmarkHideRadius * LandmarkHideRadius) continue;
            int meters = Mathf.RoundToInt(Mathf.Sqrt(distanceSqr));
            string text = Helper.ToDisplayName(id) + " " + meters + "m";
            style.font?.RequestCharactersInTexture(text, ScaledSize(LandmarkSize), FontStyle.Bold);
            Vector2 size = style.CalcSize(new GUIContent(text));
            Vector2 arrowSize = MeasureArrow(style);
            Vector3 projected = Main.Camera.WorldToScreenPoint(position);
            if (IsOnScreen(projected))
            {
                DrawHoverPointer(style, projected, text, size, arrowSize);
                continue;
            }

            float arrowExtent = Mathf.Max(arrowSize.x, arrowSize.y);
            Vector3 screen = EdgePoint(projected, new Vector2(arrowExtent, arrowExtent), out Vector2 direction);
            direction.Normalize();
            DrawArrow(style, direction, screen);
            float textExtent = Mathf.Abs(direction.x) * size.x * 0.5f + Mathf.Abs(direction.y) * size.y * 0.5f;
            Vector2 textPoint = (Vector2)screen - direction * (arrowSize.x * 0.5f + ArrowGap + textExtent);
            DrawText(style, textPoint, text, Color.white, 1f, LandmarkSize, true);
        }
    }

    private static void DrawHoverPointer(GUIStyle style, Vector3 projected, string text, Vector2 size,
        Vector2 arrowSize)
    {
        Vector3 arrow = projected + Vector3.up * (ArrowGap + arrowSize.y * 0.5f);
        DrawArrow(style, Vector2.down, arrow);

        Vector3 textPoint = arrow + Vector3.up * (arrowSize.y * 0.5f + ArrowGap + size.y * 0.5f);
        DrawText(style, textPoint, text, Color.white, 1f, LandmarkSize, true);
    }

    private static void DrawStatusLabels(GUIStyle style)
    {
        if (Main.SceneMode != SceneMode.Game || Intermission.Active) return;

        foreach (WorldLabel label in StatusCache.Values)
        {
            if (!TryWorldToScreen(label.Position + Vector3.up * WorldLabelHeight, out Vector3 screen)) continue;
            style.font?.RequestCharactersInTexture(label.Text, ScaledSize(WorldLabelSize), FontStyle.Bold);
            DrawText(style, screen, label.Text, label.Color, 1f, WorldLabelSize, true);
        }
    }

    private static void UpdateStatusCache()
    {
        StatusCache.Clear();
        if (Main.PlayerInfo == null) return;

        Vector3 player = Main.PlayerInfo.position;
        float radius = WorldLabelRadius * WorldLabelRadius;
        foreach (Info info in Info.Dictionary.Values)
        {
            if (info is not StructureInfo structure || structure.Destroyed) continue;
            if ((info.position - player).sqrMagnitude > radius) continue;

            string text = structure.WorldStatus;
            if (text != null) StatusCache[info.uid] = new WorldLabel(text, info.position, structure.WorldStatusColor);
        }
    }

    private static void DrawDamage(GUIStyle style)
    {
        if (Main.SceneMode != SceneMode.Game || Intermission.Active) return;

        foreach (WorldLabel label in DamageCache.Values)
        {
            if (!TryWorldToScreen(label.Position + Vector3.up * 1.15f, out Vector3 screen)) continue;
            style.font?.RequestCharactersInTexture(label.Text, ScaledSize(WorldLabelSize), FontStyle.Bold);
            DrawText(style, screen, label.Text, label.Color, 1f, WorldLabelSize, true);
        }
    }

    private static void UpdateDamageCache()
    {
        DamageCache.Clear();
        if (Main.PlayerInfo == null) return;
        if (Main.PlayerInfo.Equipment?.Info?.ID != ID.Hammer) return;

        Vector3 player = Main.PlayerInfo.position;
        float radius = WorldLabelRadius * WorldLabelRadius;
        foreach (Info info in Info.Dictionary.Values)
        {
            if (info is not StructureInfo { Destroyed: false } structure || structure is BlockInfo) continue;
            if (!structure.ShowsHealth || !structure.IsDismantlable || structure.MaxHealth <= 0f || structure.Health >= structure.MaxHealth) continue;
            if ((info.position - player).sqrMagnitude > radius) continue;

            string text = "Repair " + Mathf.CeilToInt(structure.Health) + "/" + Mathf.CeilToInt(structure.MaxHealth);
            DamageCache[info.uid] = new WorldLabel(text, info.position, DamageLabelColor);
        }
    }

    private static void UpdateLandmarkCache()
    {
        LandmarkCache.Clear();
        foreach (Info info in Info.Dictionary.Values)
        {
            if (!IsLandmark(info)) continue;
            LandmarkCache[info.uid] = new Landmark(info.id, info.position);
        }
        if (Dive.Bell != null && !Dive.Bell.Destroyed)
            LandmarkCache[Dive.Bell.uid] = new Landmark(ID.DivingBell, Dive.Bell.position);
    }

    private static bool IsLandmark(Info info)
    {
        if (info.Destroyed) return false;
        if (info is DynamicInfo { IsNPC: true }) return true;
        if (info is CollectionBellInfo bell)
            return bell.Phase is BellDropPhase.Landed or BellDropPhase.Ascending;
        foreach (ID landmark in Landmarks)
            if (landmark == info.id) return true;
        return false;
    }

    private static bool IsOnScreen(Vector3 projected)
    {
        return projected.z > 0f &&
               projected.x > 0f && projected.x < Screen.width &&
               projected.y > 0f && projected.y < Screen.height;
    }

    private static Vector3 EdgePoint(Vector3 projected, Vector2 size, out Vector2 direction)
    {
        Vector2 center = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        Vector2 point = projected.z < 0f
            ? center * 2f - new Vector2(projected.x, projected.y)
            : new Vector2(projected.x, projected.y);

        direction = point - center;
        if (direction.sqrMagnitude < 0.0001f) direction = Vector2.up;

        float halfW = center.x - size.x * 0.5f - LandmarkMargin;
        float halfH = center.y - size.y * 0.5f - LandmarkMargin;
        Vector2 clamped = direction * Mathf.Min(halfW / Mathf.Abs(direction.x), halfH / Mathf.Abs(direction.y));
        return new Vector3(center.x + clamped.x, center.y + clamped.y, projected.z);
    }

    private static Vector2 MeasureArrow(GUIStyle style)
    {
        int size = ScaledSize(ArrowSize);
        style.font?.RequestCharactersInTexture(">", size, FontStyle.Bold);
        style.fontSize = size;
        return style.CalcSize(new GUIContent(">"));
    }

    private static void DrawArrow(GUIStyle style, Vector2 direction, Vector2 point)
    {
        Vector2 pivot = new Vector2(point.x, Screen.height - point.y);
        Matrix4x4 saved = UnityEngine.GUI.matrix;
        GUIUtility.RotateAroundPivot(-Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg, pivot);
        DrawText(style, new Vector3(point.x, point.y, 0f), ">", Color.white, 1f, ArrowSize, true);
        UnityEngine.GUI.matrix = saved;
    }

    private readonly struct Landmark
    {
        public readonly ID Id;
        public readonly Vector3 Position;

        public Landmark(ID id, Vector3 position)
        {
            Id = id;
            Position = position;
        }
    }

    private readonly struct WorldLabel
    {
        public readonly string Text;
        public readonly Vector3 Position;
        public readonly Color Color;

        public WorldLabel(string text, Vector3 position, Color color)
        {
            Text = text;
            Position = position;
            Color = color;
        }
    }

    private static void DrawText(GUIStyle style, Vector3 screen, string text, Color color, float alpha, int size,
        bool shadow)
    {
        alpha *= 1f - ScreenFade.Alpha;
        if (alpha <= 0f) return;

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
        else
        {
            float t = Mathf.Clamp01(entry.Age / entry.Life);
            float eased = 1f - (1f - t) * (1f - t);
            anchor = entry.World + Vector3.up * (eased * entry.Life * RiseSpeed);
        }

        anchor += Wind.TextDrift(anchor, entry.Age);
        return TryWorldToScreen(anchor, out screen);
    }

    private static bool TryWorldToScreen(Vector3 world, out Vector3 screen)
    {
        screen = Main.Camera.WorldToScreenPoint(world);
        return screen.z >= 0f;
    }

    private static string VisibleText(Entry entry)
    {
        if (!entry.IsSpeech) return entry.Text;
        int length = Mathf.Clamp(Mathf.FloorToInt(entry.Age * SpeechCharsPerSecond), 0, entry.Text.Length);
        return entry.Text.Substring(0, length);
    }

    private static float Alpha(Entry entry)
    {
        if (entry.IsSpeech) return Mathf.Clamp01((entry.Life - entry.Age) / SpeechFadeTime);
        float t = Mathf.Clamp01(entry.Age / entry.Life);
        return 1f - t * t;
    }

    private static float EntryScale(Entry entry)
    {
        float t = Mathf.Clamp01(entry.Age / PopTime);
        return Mathf.Lerp(entry.PopScale, 1f, 1f - (1f - t) * (1f - t));
    }

    private static int ScaledSize(int size)
    {
        return Mathf.Max(1, Mathf.RoundToInt(size * Screen.height / ReferenceHeight));
    }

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
        public int Amount;
        public string DamageKey;
        public bool Crit;
        public bool OnPlayer;
        public float PopScale = 1f;

        public bool IsSpeech => Speaker != null;
    }

    private static class ItemCombo
    {
        public const float Life = 1.2f;
        private const float Window = 0.8f;

        private static float _lastTime = float.NegativeInfinity;
        private static string _name;
        private static int _total;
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
            entry.Text = ComposeText(_total, name);
            entry.Age = 0f;
            entry.Life = Life;
            entry.Size = SpeechSize;
            _lastTime = Time.time;
            return true;
        }

        public static void Begin(Entry entry, string name, int stack)
        {
            _entryId = entry.Id;
            _name = name;
            _total = stack;
            _lastTime = Time.time;
        }
    }
}
