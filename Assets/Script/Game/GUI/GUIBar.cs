using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public abstract class GUIBar
{
        protected readonly List<Image> Bar = new List<Image>();
        private readonly List<RectTransform> _icons = new List<RectTransform>();
        private readonly List<Vector2> _basePositions = new List<Vector2>();
        private readonly List<Quaternion> _baseRotations = new List<Quaternion>();
        private const int IconSpacing = 26;
        private const int IconCount = 20;
        private const float HealEffectDuration = 0.42f;
        private const float HurtEffectDuration = 0.28f;
        private const float HealPopAmount = 0.3f;
        private static readonly Color HealTint = new Color(0.55f, 1f, 0.65f);
        private static readonly Color HurtTint = new Color(1f, 0.25f, 0.2f);
        private readonly RectTransform _rect;
        private PlayerInfo _trackedPlayer;
        private int _lastMax;
        private int _lastCurrent;
        private bool _hasState;
        private bool _animated;
        private float _healStartTime = float.NegativeInfinity;
        private float _hurtStartTime = float.NegativeInfinity;
        private static readonly GUIBar HealthBar = new GUIHealthBar(new Vector3Int(-455, 250, 0));
        private static readonly GUIBar HungerBar = new GUIHungerBar(new Vector3Int(-455, 225, 0));
        private static readonly GUIBar GuardBar = new GUIGuardBar(new Vector3Int(-195, 250, 0));

        protected GUIBar(Vector3Int position)
        {
                GameObject obj = new GameObject("Bar", typeof(RectTransform));
                RectTransform rectTransform = obj.GetComponent<RectTransform>();
                _rect = rectTransform;

                rectTransform.SetParent(Main.GUIInv.transform, false);
                rectTransform.localPosition = position;
                rectTransform.localRotation = Quaternion.Euler(-15, 0, 0);

                for (int i = 0; i < IconCount; i++)
                {
                        GameObject iconObj = Object.Instantiate(Resources.Load<GameObject>("Prefab/GUIIcon"), rectTransform);
                        RectTransform iconRect = iconObj.GetComponent<RectTransform>();

                        iconRect.anchoredPosition = new Vector2(i * IconSpacing, 0);
                        iconRect.localScale = Vector3.one;

                        Bar.Add(iconObj.GetComponent<Image>());
                        _icons.Add(iconRect);
                        _basePositions.Add(iconRect.anchoredPosition);
                        _baseRotations.Add(iconRect.localRotation);
                }
        }

        public static void Update()
        {
                HealthBar.Refresh();
                HungerBar.Refresh();
                GuardBar.ContinueAfter(HealthBar);
                GuardBar.Refresh();
        }

        public static void Tick()
        {
                if (Main.PlayerInfo == null) return;
                Update();
                HealthBar.Animate();
                HungerBar.Animate();
        }

        private void ContinueAfter(GUIBar lead)
        {
                int icons = Mathf.Clamp((lead.Max + lead.UnitsPerIcon - 1) / lead.UnitsPerIcon, 0, lead.Bar.Count);
                float x = lead._rect.localPosition.x + icons * IconSpacing;
                _rect.localPosition = new Vector3(x, lead._rect.localPosition.y, 0);
        }

        protected abstract int Max { get; }
        protected abstract int Current { get; }
        protected virtual int UnitsPerIcon => 1;
        protected abstract string FullIcon { get; }
        protected abstract string EmptyIcon { get; }
        protected virtual string HalfIcon => null;
        protected virtual float LowFraction => 0f;
        protected virtual Color LowTint => Color.white;
        protected virtual Color BurstColor => HealTint;

        protected void EnableAnimation() => _animated = true;

        protected virtual float Pulse(float time, float severity, int index)
        {
                float rate = Mathf.Lerp(0.8f, 2.2f, severity);
                return 0.5f + 0.5f * Mathf.Sin((time * rate - index * 0.12f) * Mathf.PI * 2f);
        }

        private void Refresh()
        {
                if (Main.PlayerInfo == null)
                {
                        _trackedPlayer = null;
                        _hasState = false;
                        return;
                }

                int max = Max;
                int current = Current;
                if (!ReferenceEquals(_trackedPlayer, Main.PlayerInfo))
                {
                        _trackedPlayer = Main.PlayerInfo;
                        _lastMax = max;
                        _lastCurrent = current;
                        _hasState = true;
                        _healStartTime = float.NegativeInfinity;
                        _hurtStartTime = float.NegativeInfinity;
                        ResetTransforms();
                }
                else if (_hasState)
                {
                        if (current > _lastCurrent) TriggerHeal(current);
                        else if (current < _lastCurrent) _hurtStartTime = Time.unscaledTime;
                        _lastMax = max;
                        _lastCurrent = current;
                }

                for (int i = 0; i < Bar.Count; i += 1)
                {
                        int target = (i + 1) * UnitsPerIcon;
                        Sprite sprite;
                        if (target > max) sprite = Cache.LoadSprite("GUI/Null");
                        else if (target <= current) sprite = Cache.LoadSprite(FullIcon);
                        else if (HalfIcon != null && target - UnitsPerIcon / 2 <= current) sprite = Cache.LoadSprite(HalfIcon);
                        else sprite = Cache.LoadSprite(EmptyIcon);

                        if (Bar[i].sprite != sprite) Bar[i].sprite = sprite;
                }
        }

        private void TriggerHeal(int current)
        {
                _healStartTime = Time.unscaledTime;
                if (!_animated) return;

                int index = Mathf.Clamp((current - 1) / UnitsPerIcon, 0, _icons.Count - 1);
                GUIEffect.Burst(_icons[index], BurstColor, 0.65f, 2.5f, HealEffectDuration);
        }

        private void Animate()
        {
                if (!_animated || !_hasState) return;

                float time = Time.unscaledTime;
                float max = _lastMax;
                float fraction = max > 0f ? Mathf.Clamp01(_lastCurrent / max) : 0f;
                float severity = LowFraction > 0f ? Mathf.Clamp01((LowFraction - fraction) / LowFraction) : 0f;
                float amplitude = Mathf.Lerp(0.025f, 0.16f, severity);
                float healElapsed = time - _healStartTime;
                float hurtElapsed = time - _hurtStartTime;
                float hurt = hurtElapsed >= 0f && hurtElapsed < HurtEffectDuration
                        ? 1f - hurtElapsed / HurtEffectDuration
                        : 0f;

                for (int i = 0; i < _icons.Count; i++)
                {
                        RectTransform icon = _icons[i];
                        Vector2 basePosition = _basePositions[i];
                        Quaternion baseRotation = _baseRotations[i];
                        int target = (i + 1) * UnitsPerIcon;

                        if (target > _lastMax)
                        {
                                icon.localScale = Vector3.one;
                                icon.anchoredPosition = basePosition;
                                icon.localRotation = baseRotation;
                                Bar[i].color = Color.white;
                                continue;
                        }

                        float pulse = Pulse(time, severity, i);
                        float scale = 1f + amplitude * pulse;
                        float x = 0f;
                        float y = 0f;
                        float angle = 0f;

                        if (severity > 0f)
                        {
                                x += Mathf.Sin(time * 47f + i * 1.7f) * 1.8f * severity;
                                y += Mathf.Sin(time * 61f + i * 2.3f) * 1.1f * severity;
                                angle += Mathf.Sin(time * 53f + i * 1.3f) * 7f * severity;
                        }

                        if (healElapsed >= 0f)
                        {
                                float heal = 1f - Mathf.Clamp01((healElapsed - i * 0.018f) / HealEffectDuration);
                                scale += HealPopAmount * heal * heal;
                        }

                        if (hurt > 0f)
                        {
                                x += Mathf.Sin(hurtElapsed * 90f) * 5f * hurt;
                                scale -= 0.15f * hurt;
                        }

                        icon.localScale = Vector3.one * Mathf.Max(0.1f, scale);
                        icon.anchoredPosition = basePosition + new Vector2(x, y);
                        icon.localRotation = baseRotation * Quaternion.Euler(0f, 0f, angle);

                        Color color = Color.Lerp(Color.white, LowTint, Mathf.Clamp01(severity * Mathf.Max(pulse, 0.35f)) * 0.7f);
                        if (hurt > 0f) color = Color.Lerp(color, HurtTint, hurt);
                        if (healElapsed >= 0f)
                        {
                                float healTint = 1f - Mathf.Clamp01(healElapsed / HealEffectDuration);
                                color = Color.Lerp(color, HealTint, healTint * 0.7f);
                        }
                        Bar[i].color = color;
                }
        }

        private void ResetTransforms()
        {
                for (int i = 0; i < _icons.Count; i++)
                {
                        _icons[i].localScale = Vector3.one;
                        _icons[i].anchoredPosition = _basePositions[i];
                        _icons[i].localRotation = _baseRotations[i];
                        Bar[i].color = Color.white;
                }
        }
}

public class GUIHealthBar : GUIBar
{
        public GUIHealthBar(Vector3Int position) : base(position) { EnableAnimation(); }

        protected override int Max => Main.PlayerInfo.HealthMax;
        protected override int Current => Main.PlayerInfo.Health;
        protected override int UnitsPerIcon => 2;
        protected override string FullIcon => "GUI/GUIHeartFull";
        protected override string EmptyIcon => "GUI/GUIHeartEmpty";
        protected override string HalfIcon => "GUI/GUIHeartHalf";
        protected override float LowFraction => 0.3f;
        protected override Color LowTint => new Color(1f, 0.45f, 0.45f);
        protected override Color BurstColor => new Color(0.45f, 1f, 0.55f, 0.9f);

        protected override float Pulse(float time, float severity, int index)
        {
                float rate = Mathf.Lerp(0.9f, 2.4f, severity);
                float phase = Mathf.Repeat(time * rate, 1f);
                float first = Mathf.Exp(-Mathf.Pow((phase - 0.1f) * 14f, 2f));
                float second = 0.65f * Mathf.Exp(-Mathf.Pow((phase - 0.3f) * 16f, 2f));
                return first + second;
        }
}

public class GUIHungerBar : GUIBar
{
        public GUIHungerBar(Vector3Int position) : base(position) { EnableAnimation(); }

        protected override int Max => Main.PlayerInfo.HungerMax;
        protected override int Current => Main.PlayerInfo.Hunger;
        protected override string FullIcon => "GUI/GUIHungerFull";
        protected override string EmptyIcon => "GUI/GUIHungerEmpty";
        protected override float LowFraction => 0.35f;
        protected override Color LowTint => new Color(1f, 0.72f, 0.4f);
        protected override Color BurstColor => new Color(1f, 0.78f, 0.32f, 0.9f);
}

public class GUIGuardBar : GUIBar
{
        public GUIGuardBar(Vector3Int position) : base(position) { }

        protected override int Max => Main.PlayerInfo.GuardMax;
        protected override int Current => Main.PlayerInfo.GuardCurrent;
        protected override string FullIcon => "GUI/GUIGuardFull";
        protected override string EmptyIcon => "GUI/GUIGuardEmpty";
}