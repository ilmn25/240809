using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>Lighting moods. Weather phenomena (rain, snow, leaves, lightning) are
/// independent and live in <see cref="Weather"/>.</summary>
public enum EnvironmentType
{
    Null, Black, Sunrise, Rapture, Day, DayOvercast, Sunset, Night, NightBright, Dim, Backrooms, DayWarm
}
public class Environment
{
    public const float SpawnLightRadius = 10f;
    private const float NewMoonChance = 0.1f;
    private const float DuskTime = 15f;
    private const float RestingSpotLightIntensity = 4000f;
    private const float SpotLightFadeSpeed = 4000f;

    private const float SpawnGlowWeight = 1f;
    private const float TorchGlowWeight = 0.7f;
    private const float SurroundingGlowWeight = 0.9f;

    public static Dictionary<EnvironmentType, Environment> Environments = new ();
    public static event Action<int, int> HourlyTriggered;
    public Color AmbientLight;
    public Color FogColor;
    public Color SpotLight;
    public Color DirectionalLight;

    static Environment()
    {
        Environments.Add(EnvironmentType.Black, new Environment
        {
            AmbientLight = Color.black,
            FogColor = Color.black,
            SpotLight = Color.black,
            DirectionalLight = Color.black
        });
        Environments.Add(EnvironmentType.Dim, new Environment
        {
            AmbientLight = Helper.GetColor(16, 15, 28),
            FogColor = Helper.GetColor(12, 11, 20),
            SpotLight = Helper.GetColor(26, 25, 34),
            DirectionalLight = Helper.GetColor(22, 20, 46)
        });
        // The world lies underground, but the fog is what swallows the distance, so the
        // daytime moods can stay properly lit — only the night moods actually go
        // dark. The lit hours get a lighter haze (~20%), the nights stay almost black.
        Environments.Add(EnvironmentType.Rapture, new Environment
        {
            AmbientLight = Helper.GetColor(150, 100, 100),
            FogColor = Helper.GetColor(52, 19, 16),
            SpotLight = Helper.GetColor(190, 90, 90),
            DirectionalLight = Helper.GetColor(230, 70, 50)
        });
        Environments.Add(EnvironmentType.Day, new Environment
        {
            AmbientLight = Helper.GetColor(255, 222, 206),
            FogColor = Helper.GetColor(72, 48, 37),
            SpotLight = Helper.GetColor(157, 136, 134),
            DirectionalLight = Helper.GetColor(196, 138, 104)
        });
        // A warm, dusty day: the same light level, but warmer.
        Environments.Add(EnvironmentType.DayWarm, new Environment
        {
            AmbientLight = Helper.GetColor(225, 225, 225),
            FogColor = Helper.GetColor(52, 51, 47),
            SpotLight = Helper.GetColor(197, 142, 88),
            DirectionalLight = Helper.GetColor(135, 124, 121)
        });
        Environments.Add(EnvironmentType.DayOvercast, new Environment
        {
            AmbientLight = Helper.GetColor(178, 178, 184),
            FogColor = Helper.GetColor(50, 50, 53),
            SpotLight = Helper.GetColor(150, 150, 158),
            DirectionalLight = Helper.GetColor(118, 114, 150)
        });
        Environments.Add(EnvironmentType.Sunset, new Environment
        {
            AmbientLight = Helper.GetColor(156, 124, 112),
            FogColor = Helper.GetColor(54, 37, 28),
            SpotLight = Helper.GetColor(196, 144, 104),
            DirectionalLight = Helper.GetColor(232, 140, 80)
        });
        Environments.Add(EnvironmentType.Night, new Environment
        {
            AmbientLight = Helper.GetColor(22, 22, 30),
            FogColor = Helper.GetColor(3, 3, 5),
            SpotLight = Helper.GetColor(88, 88, 102),
            DirectionalLight = Helper.GetColor(56, 44, 132)
        });
        Environments.Add(EnvironmentType.NightBright, new Environment
        {
            AmbientLight = Helper.GetColor(42, 42, 56),
            FogColor = Helper.GetColor(9, 9, 14),
            SpotLight = Helper.GetColor(148, 148, 172),
            DirectionalLight = Helper.GetColor(82, 70, 156)
        });
        Environments.Add(EnvironmentType.Sunrise, new Environment
        {
            AmbientLight = Helper.GetColor(120, 86, 66),
            FogColor = Helper.GetColor(30, 20, 16),
            SpotLight = Helper.GetColor(145, 112, 88),
            DirectionalLight = Helper.GetColor(200, 130, 80)
        });
        Environments.Add(EnvironmentType.Backrooms, new Environment
        {
            AmbientLight = Helper.GetColor(215, 212, 195),
            FogColor = Helper.GetColor(112, 108, 95),
            SpotLight = Helper.GetColor(190, 172, 120),
            DirectionalLight = Helper.GetColor(128, 124, 108)
        });
        _ = new CoroutineTask(Clock());
    }       
     
    public const int Length = 60 * 24;
    private const float BaseSecondsPerGameMinute = 1f;
    /// <summary>Real seconds per in-game minute, stretched by the world's day-length setting.</summary>
    public static float SecondsPerGameMinute =>
        BaseSecondsPerGameMinute * (Save.Inst != null ? Save.Inst.dayLength.Scale() : 1f);
    private const float TransitionDuration = 2f;
    private static float _currentTransitionTime;
    private static int _lightStage = -1;
    private static EnvironmentType _previous = EnvironmentType.Black;
    private static EnvironmentType _current = EnvironmentType.Black; 
    public static EnvironmentType Target = EnvironmentType.Null;
    private static EnvironmentType _dayMood = EnvironmentType.Day;
    private static int Time
    {
        get => Save.Inst.time;
        set => Save.Inst.time = value;
    }
    private static EnvironmentType Lighting
    {
        get => Save.Inst.weather;
        set => Save.Inst.weather = value;
    }

    /// <summary>
    /// Forces the current lighting. Lighting is host-authoritative and synced to
    /// clients through EnvironmentSync, so only the host may change it. Returns
    /// false when the request was ignored.
    /// </summary>
    /// <summary>
    /// Sets the initial environment state so _current/_previous track the
    /// actual visual state. Call once at startup (e.g. Main.Start) instead
    /// of Set() to keep the transition system in sync.
    /// </summary>
    public static void SetStartEnvironment(EnvironmentType type)
    {
        _previous = type;
        _current = type;
        Environment env = Environments[type];
        Set(env.AmbientLight, env.FogColor, env.SpotLight, env.DirectionalLight);
    }

    private static void SetTarget(EnvironmentType target)
    {
        if (target == _current) return;
        _previous = _current;
        _current = target;
        _currentTransitionTime = 0f;
    }

    /// <summary>
    /// Environment forced by the dimension the player is standing in, overriding the
    /// time-of-day lighting. The backrooms are lit by a permanent half-bright glow;
    /// every other dimension follows the clock (Null = no override).
    /// </summary>
    private static EnvironmentType DimensionEnvironment()
        => Save.Inst != null && Save.Inst.current == GenType.Backrooms
            ? EnvironmentType.Backrooms
            : EnvironmentType.Null;

    public static void BeginNight()
    {
        _lightStage = -1;
        bool newMoon = Random.value < NewMoonChance;
        Lighting = newMoon ? EnvironmentType.Night : EnvironmentType.NightBright;
        if (newMoon) Dialogue.ShowEvent("A new moon rises. The dark is absolute.");
    }

    public static void SetIntermission(float breakRemaining)
    {
        int stage = breakRemaining <= DuskTime ? 2 : 1;
        if (stage == _lightStage) return;
        _lightStage = stage;

        if (stage == 1) Lighting = _dayMood;
        else
        {
            Lighting = EnvironmentType.Sunset;
            BarkModule.Notify("The sun's going down. I should get ready...", BarkModule.RaidWarnColor);
        }
    }

    public static IEnumerator Clock()
    {
        while (true)
        {
            yield return new WaitForSeconds(SecondsPerGameMinute);
            if (Helper.IsHost()) MoveTime(1);
        }
    }

    public static void Update() 
    {
        if (Save.Inst == null) return;
        Weather.Update();

        // An explicit Target (menu, intermission) outranks everything; otherwise the
        // dimension's own lighting wins over the time-of-day lighting.
        EnvironmentType dimension = DimensionEnvironment();
        if (Target != EnvironmentType.Null)
            SetTarget(Target);
        else if (dimension != EnvironmentType.Null)
            SetTarget(dimension);
        else
            SetTarget(Lighting);

        if (_currentTransitionTime < TransitionDuration)
        {
            _currentTransitionTime += UnityEngine.Time.deltaTime;
            float t = Mathf.Clamp01(_currentTransitionTime / TransitionDuration);
            Environment previous = Environments[_previous];
            Environment current = Environments[_current];
            Set(Color.Lerp(previous.AmbientLight, current.AmbientLight, t), 
                Color.Lerp(previous.FogColor, current.FogColor, t),
                Color.Lerp(previous.SpotLight, current.SpotLight, t),
                Color.Lerp(previous.DirectionalLight, current.DirectionalLight, t)); 
        }
    }

    public static void UpdatePlayerLight()
    {
        if (Main.SpotLight == null || Save.Inst == null || Main.PlayerInfo == null || World.Inst == null)
            return;

        float target = _current == EnvironmentType.Night
            ? RestingSpotLightIntensity * PlayerLightProximity()
            : RestingSpotLightIntensity;
        Main.SpotLight.intensity = Mathf.MoveTowards(Main.SpotLight.intensity, target,
            SpotLightFadeSpeed * UnityEngine.Time.deltaTime);
    }

    /// <summary>The only lighting moods dark enough for a local light to stand out.
    /// Every brighter one keeps the spotlight at its resting intensity.</summary>
    public static bool IsNight(EnvironmentType type) =>
        type is EnvironmentType.Night or EnvironmentType.NightBright;

    public static string PhaseName(EnvironmentType type) => type switch
    {
        EnvironmentType.Sunrise => "dawn",
        EnvironmentType.Sunset => "dusk",
        EnvironmentType.Night or EnvironmentType.NightBright => "night",
        _ => "day",
    };

    private static float PlayerLightProximity()
    {
        float glow = 0f;

        if (IsPlayerNearSpawn())
            glow += SpawnGlowWeight;
        if (IsHoldingLight())
            glow += TorchGlowWeight;
        glow += SurroundingGlowWeight * WorldLights.GlowAt(Main.PlayerInfo.position);

        return Mathf.Clamp01(glow);
    }

    /// <summary>True when the held item burns (a torch): it already casts its own glow
    /// light, so the spotlight should follow it.</summary>
    private static bool IsHoldingLight()
    {
        ItemSlot held = Inventory.Held;
        return held is { Stack: > 0 } && held.Info != null && held.Info.Glow;
    }

    private static bool IsPlayerNearSpawn()
    {
        Vector3 playerPosition = Main.PlayerInfo.position;
        Vector3 spawnPosition = World.Inst.SpawnPoint;
        playerPosition.y = 0f;
        spawnPosition.y = 0f;
        return (playerPosition - spawnPosition).sqrMagnitude <= SpawnLightRadius * SpawnLightRadius;
    }

    public static void MoveTime(int amount)
    {
        if (!Helper.IsHost()) return;
        while (amount != 0)
        {  
            CheckLighting(); 
            Time++;
            amount--;
            if (Time == Length)
            {
                Time = 0;
                Save.Inst.day++;
                // Judge the previous day's Maw quota and set today's.
                MawQuota.OnDayPassed();
                // Auto-save at the start of each new day when enabled.
                if (Settings.Inst != null && Settings.Inst.AutoSaveIndex == 1)
                    Saves.SaveGame();
            }

            if (Time % 60 == 0)
            {
                TriggerHourly(Time / 60, Save.Inst.day);
            }
        }
    }

    private static void TriggerHourly(int hour, int day)
    {
        HourlyTriggered?.Invoke(hour, day);
    }
    
    private static void CheckLighting()
    {
        if (Time != 0) return;
        _dayMood = RollDayMood();
    }

    private static EnvironmentType RollDayMood()
    {
        // Rapture is a rare day-long event (15% chance), but never before
        // day 10 — the early game stays calm.
        if (Save.Inst.day >= 10 && Random.value < 0.15f)
        {
            Dialogue.ShowEvent("The sky is red...");
            return EnvironmentType.Rapture;
        }
        // Warm days turn up now and then.
        if (Random.value < 0.25f) return EnvironmentType.DayWarm;
        // Overcast days begin after day 15; before that it's a normal day.
        if (Save.Inst.day >= 15) return EnvironmentType.DayOvercast;
        return EnvironmentType.Day;
    }

    public static void Set(Color ambientLight, Color fogColor, Color spotLight, Color directionalLight)
    {
        RenderSettings.ambientLight = ambientLight;
        RenderSettings.fogColor = fogColor;
        Main.SpotLight.color = spotLight;
        Main.DirectionalLight.color = directionalLight;
        Main.Camera.backgroundColor = fogColor;
    }
 
}