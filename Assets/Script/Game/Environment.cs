using System;
using UnityEngine;
using Random = UnityEngine.Random;

public enum EnvironmentType
{
    None, Black, Sunrise, Rapture, Day, DayOvercast, Sunset, NewMoon, Night, Dim, Backrooms, DayWarm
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

    public static event Action<int> DayTriggered;

    public static EnvironmentType? Forced { get; private set; }

    private static EnvironmentType _target = EnvironmentType.None;
    private static EnvironmentType _dayMood = EnvironmentType.Day;
    private static Mood _shown;
    private static Mood _from;
    private static Mood _to;
    private static float _blend = 1f;

    public static void Force(EnvironmentType type) => Forced = type;

    public static void Release() => Forced = null;

    public static void Snap(EnvironmentType type)
    {
        Forced = type;
        _target = type;
        _blend = 1f;
        _to = _shown = MoodOf(type);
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
            _to = MoodOf(target);
            _target = target;
            _blend = 0f;
        }

        if (_blend >= 1f) return;
        _blend = Mathf.Min(1f, _blend + Time.deltaTime / TransitionDuration);
        _shown = Mood.Lerp(_from, _to, _blend);
        Apply(_shown);
    }

    public static bool IsNight(EnvironmentType type) =>
        type is EnvironmentType.NewMoon or EnvironmentType.Night;

    public static string PhaseName(EnvironmentType type) => type switch
    {
        EnvironmentType.Sunrise => "dawn",
        EnvironmentType.Sunset => "dusk",
        EnvironmentType.NewMoon or EnvironmentType.Night => "night",
        _ => "day",
    };

    public static void BeginRaidNight()
    {
        if (Random.value < NewMoonChance)
        {
            Save.Inst.weather = EnvironmentType.NewMoon;
            Dialogue.ShowEvent("A new moon rises. The dark is absolute.");
            return;
        }
        Save.Inst.weather = EnvironmentType.Night;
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
            Helper.GetColor(33, 31, 43), Helper.GetColor(22, 20, 46)),
        EnvironmentType.Rapture => new Mood(
            Helper.GetColor(150, 100, 100), Helper.GetColor(52, 19, 16),
            Helper.GetColor(238, 113, 113), Helper.GetColor(230, 70, 50)),
        EnvironmentType.DayWarm => new Mood(
            Helper.GetColor(225, 225, 225), Helper.GetColor(52, 51, 47),
            Helper.GetColor(246, 178, 110), Helper.GetColor(135, 124, 121)),
        EnvironmentType.DayOvercast => new Mood(
            Helper.GetColor(178, 178, 184), Helper.GetColor(50, 50, 53),
            Helper.GetColor(188, 188, 198), Helper.GetColor(118, 114, 150)),
        EnvironmentType.Sunset => new Mood(
            Helper.GetColor(156, 124, 112), Helper.GetColor(54, 37, 28),
            Helper.GetColor(177, 130, 94), Helper.GetColor(232, 140, 80)),
        EnvironmentType.NewMoon => new Mood(
            Helper.GetColor(22, 22, 30), Helper.GetColor(3, 3, 5),
            Helper.GetColor(70, 70, 82), Helper.GetColor(56, 44, 132)),
        EnvironmentType.Night => new Mood(
            Helper.GetColor(42, 42, 56), Helper.GetColor(9, 9, 14),
            Helper.GetColor(134, 134, 156), Helper.GetColor(82, 70, 156)),
        EnvironmentType.Sunrise => new Mood(
            Helper.GetColor(120, 86, 66), Helper.GetColor(30, 20, 16),
            Helper.GetColor(131, 101, 79), Helper.GetColor(200, 130, 80)),
        EnvironmentType.Backrooms => new Mood(
            Helper.GetColor(215, 212, 195), Helper.GetColor(112, 108, 95),
            Helper.GetColor(238, 215, 150), Helper.GetColor(128, 124, 108)),
        _ => new Mood(
            Helper.GetColor(255, 222, 206), Helper.GetColor(72, 48, 37),
            Helper.GetColor(157, 136, 134), Helper.GetColor(196, 138, 104)),
    };

    private static void Apply(Mood mood)
    {
        RenderSettings.ambientLight = mood.Ambient;
        RenderSettings.fogColor = mood.Fog;
        Main.DirectionalLight.color = mood.Directional;
        Main.Camera.backgroundColor = mood.Fog;
        PlayerLight.BaseColor = _target == EnvironmentType.NewMoon ? Color.black : mood.Spot;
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
}
