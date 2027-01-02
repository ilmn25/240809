using System;
using System.Collections;
using UnityEngine;
using Random = UnityEngine.Random;

public enum EnvironmentType
{
    None, Black, Sunrise, Rapture, Day, DayOvercast, Sunset, NewMoon, Night, Dim, Backrooms, DayWarm,
    Dawn = Sunrise, Dusk = Sunset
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
    }

    private const float TransitionDuration = 2f;
    private const float NewMoonChance = 0.1f;
    private const int CalmDays = 3;
    private const float BaseCycle = 330f;
    private const float DuskLength = 60f;
    private const float UmbraBlend = 0.85f;

    private static readonly Mood RainMood = new(
        Helper.GetColor(150, 158, 172), Helper.GetColor(58, 62, 72),
        Helper.GetColor(150, 158, 172), Helper.GetColor(105, 110, 130));
    private static readonly Mood SnowMood = new(
        Helper.GetColor(190, 205, 225), Helper.GetColor(105, 118, 140),
        Helper.GetColor(185, 200, 225), Helper.GetColor(140, 155, 195));
    private static readonly Mood WindMood = new(
        Helper.GetColor(198, 202, 198), Helper.GetColor(70, 72, 70),
        Helper.GetColor(190, 194, 190), Helper.GetColor(130, 135, 132));
    private static readonly Mood HeatMood = new(
        Helper.GetColor(255, 205, 165), Helper.GetColor(92, 58, 38),
        Helper.GetColor(255, 200, 150), Helper.GetColor(240, 150, 90));
    private static readonly Mood UmbraMood = new(
        Helper.GetColor(58, 52, 84), Helper.GetColor(16, 14, 28),
        Helper.GetColor(96, 92, 140), Helper.GetColor(74, 66, 130));

    public static event Action<int> DayTriggered;

    public static EnvironmentType? Forced { get; private set; }

    internal static float NightCountdown { get; private set; }
    internal static float CycleLength => BaseCycle;

    private static CoroutineTask _cycle;
    private static float _cycleStartFraction;
    private static EnvironmentType _target = EnvironmentType.None;
    private static EnvironmentType _dayType = EnvironmentType.Day;
    private static Mood _shown;
    private static Mood _from;
    private static Mood _to;
    private static float _blend = 1f;
    private static float _rainWeight;
    private static float _snowWeight;
    private static float _windWeight;
    private static float _strongWindWeight;
    private static float _umbraWeight;

    public static void Force(EnvironmentType type) => Forced = type;

    public static void Release() => Forced = null;

    public static void Snap(EnvironmentType type)
    {
        Forced = type;
        _target = type;
        _blend = 1f;
        _to = _shown = MoodOf(type);
        Apply(Atmosphere(_shown));
    }

    public static void AlignCycle(EnvironmentType type) => NightCountdown = type switch
    {
        EnvironmentType.Sunset => DuskLength,
        EnvironmentType.Night or EnvironmentType.NewMoon or EnvironmentType.Black or EnvironmentType.Dim => 0f,
        _ => CycleLength,
    };

    public static void UpdateAmbient()
    {
        Weather.Update();
        if (Helper.IsHost() && (_cycle == null || !_cycle.Running))
            _cycle = new CoroutineTask(Cycle(Save.Inst));
    }

    public static void Stop()
    {
        if (_cycle != null && _cycle.Running) _cycle.Stop();
        Weather.Stop();
        _rainWeight = _snowWeight = _windWeight = _strongWindWeight = _umbraWeight = 0f;
        _rolledDay = 0;
    }

    public static void Update()
    {
        if (Save.Inst == null) return;
        float weatherStep = Time.deltaTime / TransitionDuration;
        _rainWeight = Mathf.MoveTowards(_rainWeight, Weather.Rain ? 1f : 0f, weatherStep);
        _snowWeight = Mathf.MoveTowards(_snowWeight, Weather.Snow ? 1f : 0f, weatherStep);
        _windWeight = Mathf.MoveTowards(_windWeight, Weather.Wind ? 1f : 0f, weatherStep);
        _strongWindWeight = Mathf.MoveTowards(_strongWindWeight, Weather.StrongWind ? 1f : 0f, weatherStep);
        _umbraWeight = Mathf.MoveTowards(_umbraWeight, Weather.Umbra ? 1f : 0f, weatherStep);
        EnvironmentType target = Forced ?? (Save.Inst.current == GenType.Backrooms
            ? EnvironmentType.Backrooms
            : World.IsHub ? EnvironmentType.DayOvercast : Save.Inst.weather);
        if (target != _target)
        {
            _from = _shown;
            _to = MoodOf(target);
            _target = target;
            _blend = 0f;
        }

        if (_blend < 1f)
        {
            _blend = Mathf.Min(1f, _blend + Time.deltaTime / TransitionDuration);
            _shown = new Mood(
                Color.Lerp(_from.Ambient, _to.Ambient, _blend),
                Color.Lerp(_from.Fog, _to.Fog, _blend),
                Color.Lerp(_from.Spot, _to.Spot, _blend),
                Color.Lerp(_from.Directional, _to.Directional, _blend));
        }
        Apply(Atmosphere(_shown));
    }

    public static bool IsNight(EnvironmentType type) =>
        type is EnvironmentType.NewMoon or EnvironmentType.Night;

    public static bool IsPitchBlack(EnvironmentType type) => type == EnvironmentType.NewMoon;

    public static bool IsDusk => Save.Inst != null && Save.Inst.weather == EnvironmentType.Sunset;

    public static bool IsNightTime => Save.Inst != null &&
        (Save.Inst.weather == EnvironmentType.Sunset || IsNight(Save.Inst.weather));

    public static string PhaseName(EnvironmentType type) => type switch
    {
        EnvironmentType.Sunrise => "dawn",
        EnvironmentType.Sunset => "dusk",
        EnvironmentType.NewMoon or EnvironmentType.Night => "night",
        _ => "day",
    };

    private static bool CyclePaused =>
        Save.Inst == null || World.IsHub || Main.CreativeMode || Save.Inst.Difficulty == MobDifficulty.Peaceful;

    private static IEnumerator Cycle(Save world)
    {
        while (Save.Inst == world && Helper.IsHost() && Main.SceneMode == SceneMode.Game)
        {
            while (!Main.InGameplay) yield return null;

            if (CyclePaused)
            {
                NightCountdown = 0f;
                Save.Inst.weather = _dayType;
                _cycleStartFraction = 0f;
                yield return null;
                continue;
            }

            BeginDay(Save.Inst);
            float startFraction = _cycleStartFraction;
            _cycleStartFraction = 0f;
            Save.Inst.weather = _dayType;
            NightCountdown = CycleLength * (1f - startFraction);
            while (NightCountdown > DuskLength && !CyclePaused)
            {
                if (Main.InGameplay) NightCountdown -= Time.deltaTime;
                yield return null;
            }
            if (CyclePaused) continue;

            if (Save.Inst != world || !Helper.IsHost()) yield break;
            Save.Inst.weather = EnvironmentType.Sunset;
            BarkModule.Alarm("The sun's going down. I should get ready...");
            while (NightCountdown > 0f && !CyclePaused)
            {
                if (Main.InGameplay) NightCountdown -= Time.deltaTime;
                yield return null;
            }
            if (CyclePaused) continue;

            if (Save.Inst != world || !Helper.IsHost()) yield break;
            NightCountdown = 0f;
            if (Save.Inst.day > CalmDays && Random.value < NewMoonChance)
            {
                Save.Inst.weather = EnvironmentType.NewMoon;
                BarkModule.Alarm("A new moon rises. The dark is absolute.");
            }
            else Save.Inst.weather = EnvironmentType.Night;

            while (Save.Inst == world && Helper.IsHost() && Main.SceneMode == SceneMode.Game && !CyclePaused)
                yield return null;
        }
    }

    private static int _rolledDay;

    private static void BeginDay(Save save)
    {
        if (_rolledDay == save.day) return;
        _rolledDay = save.day;
        if (save.day >= 10 && Random.value < 0.15f)
        {
            BarkModule.Alarm("The sky is red...");
            _dayType = EnvironmentType.Rapture;
        }
        else if (Random.value < 0.25f) _dayType = EnvironmentType.DayWarm;
        else if (save.day >= 15) _dayType = EnvironmentType.DayOvercast;
        else _dayType = EnvironmentType.Day;
        if (Settings.Inst != null && Settings.Inst.AutoSaveIndex == 2) Saves.SaveGame();
        DayTriggered?.Invoke(save.day);
    }

    public static void AdvanceTime(float days)
    {
        Save save = Save.Inst;
        if (save == null || days <= 0f) return;

        int wholeDays = Mathf.FloorToInt(days);
        float fraction = days - wholeDays;
        save.day += wholeDays;
        BeginDay(save);

        Forced = null;
        float duskStart = 1f - DuskLength / CycleLength;
        save.weather = fraction >= duskStart ? EnvironmentType.Sunset : _dayType;

        if (_cycle != null && _cycle.Running)
        {
            _cycleStartFraction = fraction;
            _cycle.Stop();
        }
        else NightCountdown = 0f;
    }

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
            Helper.GetColor(170, 145, 116), Helper.GetColor(135, 124, 121)),
        EnvironmentType.DayOvercast => new Mood(
            Helper.GetColor(178, 178, 184), Helper.GetColor(50, 50, 53),
            Helper.GetColor(145, 147, 155), Helper.GetColor(118, 114, 150)),
        EnvironmentType.Sunset => new Mood(
            Helper.GetColor(156, 124, 112), Helper.GetColor(54, 37, 28),
            Helper.GetColor(177, 130, 94), Helper.GetColor(232, 140, 80)),
        EnvironmentType.NewMoon => new Mood(
            Helper.GetColor(22, 22, 30), Helper.GetColor(3, 3, 5),
            Helper.GetColor(70, 70, 82), Helper.GetColor(56, 44, 132)),
        EnvironmentType.Night => new Mood(
            Helper.GetColor(32, 32, 42), Helper.GetColor(7, 7, 11),
            Helper.GetColor(134, 134, 166), Helper.GetColor(62, 53, 117)),
        EnvironmentType.Sunrise => new Mood(
            Helper.GetColor(120, 86, 66), Helper.GetColor(30, 20, 16),
            Helper.GetColor(131, 101, 79), Helper.GetColor(200, 130, 80)),
        EnvironmentType.Backrooms => new Mood(
            Helper.GetColor(215, 212, 195), Helper.GetColor(112, 108, 95),
            Helper.GetColor(238, 215, 150), Helper.GetColor(128, 124, 108)),
        _ => new Mood(
            Helper.GetColor(255, 222, 206), Helper.GetColor(72, 48, 37),
            Helper.GetColor(157, 140, 136), Helper.GetColor(196, 150, 124)),
    };

    private static Mood Atmosphere(Mood mood)
    {
        if (Save.Inst == null) return mood;
        if (_target is EnvironmentType.NewMoon or EnvironmentType.Black or EnvironmentType.Backrooms ||
            IsNight(_target) || _target == EnvironmentType.Sunset)
            return mood;

        float daylight = Mathf.Clamp01(mood.Ambient.grayscale * 2.5f);
        float temperature = Seasons.Temperature;
        if (temperature < 0f) mood = Blend(mood, SnowMood, 0.5f * -temperature * daylight);
        else if (temperature > 0f) mood = Blend(mood, HeatMood, 0.45f * temperature * daylight);

        if (_umbraWeight > 0f) mood = Blend(mood, UmbraMood, UmbraBlend * _umbraWeight);

        if (_snowWeight > 0f) return Blend(mood, SnowMood, 0.55f * _snowWeight * daylight);
        if (_rainWeight > 0f)
            return Blend(mood, RainMood, (Weather.Lightning ? 0.65f : 0.45f) * _rainWeight * daylight);
        float windWeight = 0.30f * _windWeight + 0.15f * _strongWindWeight;
        if (windWeight > 0f) return Blend(mood, WindMood, windWeight * daylight);
        return mood;
    }

    private static Mood Blend(Mood from, Mood to, float weight) => new(
        Color.Lerp(from.Ambient, to.Ambient, weight),
        Color.Lerp(from.Fog, to.Fog, weight),
        Color.Lerp(from.Spot, to.Spot, weight),
        Color.Lerp(from.Directional, to.Directional, weight));

    private static void Apply(Mood mood)
    {
        RenderSettings.ambientLight = mood.Ambient;
        RenderSettings.fogColor = mood.Fog;
        Main.DirectionalLight.color = mood.Directional;
        Main.Camera.backgroundColor = mood.Fog;
        PlayerLight.BaseColor = _target == EnvironmentType.NewMoon ? Color.black : mood.Spot;
    }
}
