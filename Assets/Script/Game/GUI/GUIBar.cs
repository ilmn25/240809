using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public abstract class GUIBar
{
        protected readonly List<Image> Bar = new List<Image>();
        private const int IconSpacing = 26;
        private const int IconCount = 20;
        private readonly RectTransform _rect;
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
                }
        }

        public static void Update()
        {
                HealthBar.Logic();
                HungerBar.Logic();
                GuardBar.ContinueAfter(HealthBar);
                GuardBar.Logic();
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

        private void Logic()
        {
                for (int i = 0; i < Bar.Count; i += 1)
                {
                        int target = (i + 1) * UnitsPerIcon;
                        if (target > Max)
                        {
                                Bar[i].sprite = Cache.LoadSprite("GUI/Null");
                        }
                        else if (target <= Current)
                        {
                                Bar[i].sprite = Cache.LoadSprite(FullIcon);
                        }
                        else if (HalfIcon != null && target - UnitsPerIcon / 2 <= Current)
                        {
                                Bar[i].sprite = Cache.LoadSprite(HalfIcon);
                        }
                        else
                        {
                                Bar[i].sprite = Cache.LoadSprite(EmptyIcon);
                        }
                }
        }
}

public class GUIHealthBar : GUIBar
{
        public GUIHealthBar(Vector3Int position) : base(position) { }

        protected override int Max => Main.PlayerInfo.HealthMax;
        protected override int Current => Main.PlayerInfo.Health;
        protected override int UnitsPerIcon => 2;
        protected override string FullIcon => "GUI/GUIHeartFull";
        protected override string EmptyIcon => "GUI/GUIHeartEmpty";
        protected override string HalfIcon => "GUI/GUIHeartHalf";
}

public class GUIHungerBar : GUIBar
{
        public GUIHungerBar(Vector3Int position) : base(position) { }

        protected override int Max => Main.PlayerInfo.HungerMax;
        protected override int Current => Main.PlayerInfo.Hunger;
        protected override string FullIcon => "GUI/GUIHungerFull";
        protected override string EmptyIcon => "GUI/GUIHungerEmpty";
}

public class GUIGuardBar : GUIBar
{
        public GUIGuardBar(Vector3Int position) : base(position) { }

        protected override int Max => Main.PlayerInfo.GuardMax;
        protected override int Current => Main.PlayerInfo.GuardCurrent;
        protected override string FullIcon => "GUI/GUIGuardFull";
        protected override string EmptyIcon => "GUI/GUIGuardEmpty";
}