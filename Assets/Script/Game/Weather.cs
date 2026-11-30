using System;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>Ambient phenomena, independent of how the world is lit.</summary>
[Flags]
public enum WeatherPhenomena
{
    None = 0,
    Rain = 1 << 0,
    Snow = 1 << 1,
    Leaf = 1 << 2,
    Lightning = 1 << 3,
}

/// <summary>
/// Drives ambient weather independently of <see cref="Environment"/>. Environment
/// decides the lighting (time of day, special moods); this decides whether rain,
/// snow, leaves or lightning are happening. Any lighting can share any weather and
/// the weather can shift through the day. The host evolves it on the hour and stores
/// it in the save, which EnvironmentSync mirrors to clients.
/// </summary>
public static class Weather
{
    private const int WinterStartDay = 15;
    // Chance precipitation stops, or starts when it was clear, on a given hour.
    private const float PrecipitationEndChance = 0.45f;
    private const float PrecipitationStartChanceDay = 0.10f;
    private const float PrecipitationStartChanceNight = 0.28f;
    // Winter mostly brings snow, but rain can still fall.
    private const float SnowShareInWinter = 0.75f;
    // Once it rains, how likely it also thunders, and keeps thundering.
    private const float StormStartChance = 0.35f;
    private const float StormKeepChance = 0.80f;
    // Leaves drift when the weather is otherwise clear.
    private const float LeafStartChance = 0.15f;
    private const float LeafKeepChance = 0.60f;

    private static bool _initialized;
    private static WeatherPhenomena _applied = (WeatherPhenomena)(-1);

    public static WeatherPhenomena Current => Save.Inst != null ? Save.Inst.phenomena : WeatherPhenomena.None;
    public static bool Rain => Has(WeatherPhenomena.Rain);
    public static bool Snow => Has(WeatherPhenomena.Snow);
    public static bool Leaf => Has(WeatherPhenomena.Leaf);
    public static bool Lightning => Has(WeatherPhenomena.Lightning);
    public static bool Any => Current != WeatherPhenomena.None;

    private static bool Has(WeatherPhenomena phenomenon) => (Current & phenomenon) != 0;

    public static void Initialize()
    {
        if (_initialized) return;
        _initialized = true;
        Environment.HourlyTriggered += OnHour;
    }

    /// <summary>Applies the saved phenomena to the ambient particle emitters. Called
    /// every frame, but only reacts when the synced state actually changes.</summary>
    public static void Update()
    {
        if (Save.Inst == null || Save.Inst.phenomena == _applied) return;
        _applied = Save.Inst.phenomena;
        EnvParticle.SetActive(EnvParticles.Rain, Rain);
        EnvParticle.SetActive(EnvParticles.Snow, Snow);
        EnvParticle.SetActive(EnvParticles.Leaf, Leaf);
    }

    /// <summary>Overrides the current phenomena. Host only — the host owns the
    /// weather and clients receive it through EnvironmentSync.</summary>
    public static bool Set(WeatherPhenomena phenomena)
    {
        if (!Helper.IsHost() || Save.Inst == null) return false;
        Save.Inst.phenomena = phenomena;
        Update();
        return true;
    }

    /// <summary>Starts an immediate thunderstorm (rain plus lightning).</summary>
    public static bool StartStorm() => Set(WeatherPhenomena.Rain | WeatherPhenomena.Lightning);

    private static void OnHour(int hour, int day)
    {
        if (!Helper.IsHost() || Save.Inst == null) return;

        bool raining = Rain;
        bool snowing = Snow;
        bool lightning = Lightning;
        bool leaf = Leaf;

        if (raining || snowing)
        {
            if (Random.value < PrecipitationEndChance)
                raining = snowing = false;
        }
        else
        {
            // Evenings and nights are wetter than midday.
            bool night = hour < 5 || hour >= 19;
            float startChance = night ? PrecipitationStartChanceNight : PrecipitationStartChanceDay;
            if (Random.value < startChance)
            {
                if (day >= WinterStartDay && Random.value < SnowShareInWinter)
                    snowing = true;
                else
                    raining = true;
            }
        }

        // Lightning only exists inside a rainstorm.
        if (!raining)
            lightning = false;
        else
            lightning = lightning ? Random.value < StormKeepChance : Random.value < StormStartChance;

        // Leaves only blow when the weather is otherwise clear.
        if (raining || snowing)
            leaf = false;
        else
            leaf = leaf ? Random.value < LeafKeepChance : Random.value < LeafStartChance;

        WeatherPhenomena next = WeatherPhenomena.None;
        if (raining) next |= WeatherPhenomena.Rain;
        if (snowing) next |= WeatherPhenomena.Snow;
        if (lightning) next |= WeatherPhenomena.Lightning;
        if (leaf) next |= WeatherPhenomena.Leaf;

        if (next != Current)
            Set(next);
    }
}
