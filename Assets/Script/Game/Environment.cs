using System;
using UnityEngine;
using Random = UnityEngine.Random;

public enum EnvironmentType
{
    None, Black, Sunrise, Rapture, Day, DayOvercast, Sunset, Night, NightBright, Dim, Backrooms, DayWarm
}

public static class Environment
{
    private readonly struct Mood
    {
        public readonly Color Ambient;
        public readonly Color Fog;
        public readonly Color Spot;
        public readonly Color Directional;

        public Mood(Color ambient, Color fog, Color spot, Color directional)
        {
            Ambient = ambient;
            Fog = fog;
            Spot = spot;
            Directional = directional;
        }

        public static Mood Lerp(Mood from, Mood to, float t) => new(
            Color.Lerp(from.Ambient, to.Ambient, t),
            Color.Lerp(from.Fog, to.Fog, t),
            Color.Lerp(from.Spot, to.Spot, t),
            Color.Lerp(from.Directional, to.Directional, t));
    }

    private const float TransitionDuration = 2f;
    private const float NewMoonChance = 0.1f;
    private const float RestingSpotLightIntensity = 4000f;
    private const float SpotLightFadeSpeed = 4000f;
    private const float TorchGlowWeight = 0.7f;
    private const float SurroundingGlowWeight = 0.9f;

    public static event Action<int> DayTriggered;

    public static EnvironmentType? Forced { get; private set; }

    private static EnvironmentType _target = EnvironmentType.None;
    private static EnvironmentType _dayMood = EnvironmentType.Day;
    private static Mood _shown;
    private static Mood _from;
    private static float _blend = 1f;

    public static void Force(EnvironmentType type) => Forced = type;

    public static void Release() => Forced = null;

    public static void Snap(EnvironmentType type)
    {
        Forced = type;
        _target = type;
        _blend = 1f;
        _shown = MoodOf(type);
        Apply(_shown);
    }

    public static void Update()
    {
        if (Save.Inst == null) return;
        Weather.Update();

        EnvironmentType target = Desired();
        if (target != _target)
        {
            _from = _shown;
            _target = target;
            _blend = 0f;
        }

        if (_blend >= 1f) return;
        _blend = Mathf.Min(1f, _blend + Time.deltaTime / TransitionDuration);
        _shown = Mood.Lerp(_from, MoodOf(_target), _blend);
        Apply(_shown);
    }

    public static void UpdatePlayerLight()
    {
        if (Main.SpotLight == null || Save.Inst == null || Main.PlayerInfo == null || World.Inst == null)
            return;

        float target = IsNight(_target)
            ? RestingSpotLightIntensity * PlayerLightProximity()
            : RestingSpotLightIntensity;
        Main.SpotLight.intensity = Mathf.MoveTowards(Main.SpotLight.intensity, target,
            SpotLightFadeSpeed * Time.deltaTime);
    }

    public static bool IsNight(EnvironmentType type) =>
        type is EnvironmentType.Night or EnvironmentType.NightBright;

    public static string PhaseName(EnvironmentType type) => type switch
    {
        EnvironmentType.Sunrise => "dawn",
        EnvironmentType.Sunset => "dusk",
        EnvironmentType.Night or EnvironmentType.NightBright => "night",
        _ => "day",
    };

    public static void BeginRaidNight()
    {
        if (Random.value < NewMoonChance)
        {
            Save.Inst.weather = EnvironmentType.Night;
            Dialogue.ShowEvent("A new moon rises. The dark is absolute.");
            return;
        }
        Save.Inst.weather = EnvironmentType.NightBright;
    }

    public static void SetRaidDay() => Save.Inst.weather = _dayMood;

    public static void SetRaidSunset() => Save.Inst.weather = EnvironmentType.Sunset;

    public static void NextDay()
    {
        Save.Inst.day++;
        _dayMood = RollDayMood();
        MawQuota.OnDayPassed();
        if (Settings.Inst != null && Settings.Inst.AutoSaveIndex == 1)
            Saves.SaveGame();
        DayTriggered?.Invoke(Save.Inst.day);
    }

    private static EnvironmentType Desired() =>
        Forced ?? (Save.Inst.current == GenType.Backrooms ? EnvironmentType.Backrooms : Save.Inst.weather);

    private static Mood MoodOf(EnvironmentType type) => type switch
    {
        EnvironmentType.Black => new Mood(Color.black, Color.black, Color.black, Color.black),
        EnvironmentType.Dim => new Mood(
            Helper.GetColor(16, 15, 28), Helper.GetColor(12, 11, 20),
            Helper.GetColor(26, 25, 34), Helper.GetColor(22, 20, 46)),
        EnvironmentType.Rapture => new Mood(
            Helper.GetColor(150, 100, 100), Helper.GetColor(52, 19, 16),
            Helper.GetColor(190, 90, 90), Helper.GetColor(230, 70, 50)),
        EnvironmentType.DayWarm => new Mood(
            Helper.GetColor(225, 225, 225), Helper.GetColor(52, 51, 47),
            Helper.GetColor(197, 142, 88), Helper.GetColor(135, 124, 121)),
        EnvironmentType.DayOvercast => new Mood(
            Helper.GetColor(178, 178, 184), Helper.GetColor(50, 50, 53),
            Helper.GetColor(150, 150, 158), Helper.GetColor(118, 114, 150)),
        EnvironmentType.Sunset => new Mood(
            Helper.GetColor(156, 124, 112), Helper.GetColor(54, 37, 28),
            Helper.GetColor(196, 144, 104), Helper.GetColor(232, 140, 80)),
        EnvironmentType.Night => new Mood(
            Helper.GetColor(22, 22, 30), Helper.GetColor(3, 3, 5),
            Helper.GetColor(88, 88, 102), Helper.GetColor(56, 44, 132)),
        EnvironmentType.NightBright => new Mood(
            Helper.GetColor(42, 42, 56), Helper.GetColor(9, 9, 14),
            Helper.GetColor(148, 148, 172), Helper.GetColor(82, 70, 156)),
        EnvironmentType.Sunrise => new Mood(
            Helper.GetColor(120, 86, 66), Helper.GetColor(30, 20, 16),
            Helper.GetColor(145, 112, 88), Helper.GetColor(200, 130, 80)),
        EnvironmentType.Backrooms => new Mood(
            Helper.GetColor(215, 212, 195), Helper.GetColor(112, 108, 95),
            Helper.GetColor(190, 172, 120), Helper.GetColor(128, 124, 108)),
        _ => new Mood(
            Helper.GetColor(255, 222, 206), Helper.GetColor(72, 48, 37),
            Helper.GetColor(157, 136, 134), Helper.GetColor(196, 138, 104)),
    };

    private static void Apply(Mood mood)
    {
        RenderSettings.ambientLight = mood.Ambient;
        RenderSettings.fogColor = mood.Fog;
        Main.SpotLight.color = mood.Spot;
        Main.DirectionalLight.color = mood.Directional;
        Main.Camera.backgroundColor = mood.Fog;
    }

    private static EnvironmentType RollDayMood()
    {
        if (Save.Inst.day >= 10 && Random.value < 0.15f)
        {
            Dialogue.ShowEvent("The sky is red...");
            return EnvironmentType.Rapture;
        }
        if (Random.value < 0.25f) return EnvironmentType.DayWarm;
        if (Save.Inst.day >= 15) return EnvironmentType.DayOvercast;
        return EnvironmentType.Day;
    }

    private static float PlayerLightProximity()
    {
        float glow = SurroundingGlowWeight * WorldLights.GlowAt(Main.PlayerInfo.position);
        if (IsHoldingLight())
            glow += TorchGlowWeight;
        return Mathf.Clamp01(glow);
    }

    private static bool IsHoldingLight()
    {
        ItemSlot held = Inventory.Held;
        return held is { Stack: > 0 } && held.Info != null && held.Info.Glow;
    }
}
