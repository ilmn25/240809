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
    Wind = 1 << 4,
}

/// <summary>
/// Drives ambient weather independently of <see cref="Environment"/>. Environment
/// decides the lighting (time of day, special moods); this decides whether rain,
/// snow, leaves, lightning or a gale are happening. Any lighting can share any
/// weather and the weather can shift from day to day. The host evolves it each day
/// and stores it in the save, which EnvironmentSync mirrors to clients.
/// </summary>
public static class Weather
{
    private const int WinterStartDay = 15;
    // Chance precipitation stops, or starts when it was clear, on a given hour.
    private const float PrecipitationEndChance = 0.45f;
    private const float PrecipitationStartChance = 0.18f;
    // Winter mostly brings snow, but rain can still fall.
    private const float SnowShareInWinter = 0.75f;
    // Once it rains, how likely it also thunders, and keeps thundering.
    private const float StormStartChance = 0.35f;
    private const float StormKeepChance = 0.80f;
    // Leaves drift when the weather is otherwise clear.
    private const float LeafStartChance = 0.15f;
    private const float LeafKeepChance = 0.60f;
    // A gale can rise on its own, and every storm brings one.
    private const float WindStartChance = 0.20f;
    private const float WindKeepChance = 0.50f;

    private static bool _initialized;
    private static WeatherPhenomena _applied = (WeatherPhenomena)(-1);

    public static WeatherPhenomena Current => Save.Inst != null ? Save.Inst.phenomena : WeatherPhenomena.None;
    public static bool Rain => Has(WeatherPhenomena.Rain);
    public static bool Snow => Has(WeatherPhenomena.Snow);
    public static bool Leaf => Has(WeatherPhenomena.Leaf);
    public static bool Lightning => Has(WeatherPhenomena.Lightning);
    public static bool Wind => Has(WeatherPhenomena.Wind);
    public static bool Any => Current != WeatherPhenomena.None;

    private static bool Has(WeatherPhenomena phenomenon) => (Current & phenomenon) != 0;

    public static void Initialize()
    {
        if (_initialized) return;
        _initialized = true;
        Environment.DayTriggered += OnDay;
    }

    /// <summary>Applies the saved phenomena to the ambient particle emitters. Called
    /// every frame, but only reacts when the synced state actually changes.</summary>
    public static void Update()
    {
        if (Save.Inst == null || Save.Inst.phenomena == _applied) return;
        _applied = Save.Inst.phenomena;
        EnvParticle.SetActive(EnvParticles.Rain, Rain);
        EnvParticle.SetActive(EnvParticles.Snow, Snow);
        EnvParticle.SetActive(EnvParticles.Leaf, Leaf || (Wind && !Snow));
    }

    /// <summary>Overrides the current phenomena. Host only — the host owns the
    /// weather and clients receive it through EnvironmentSync.</summary>
    public static bool Set(WeatherPhenomena phenomena)
    {
        if (!Helper.IsHost() || Save.Inst == null) return false;
        if ((phenomena & WeatherPhenomena.Wind) != 0 && !Wind)
            Save.Inst.windDirection = Random.Range(0f, 360f);
        Save.Inst.phenomena = phenomena;
        Update();
        return true;
    }

    /// <summary>Starts an immediate storm (rain, lightning and the gale that drives it).</summary>
    public static bool StartStorm() =>
        Set(WeatherPhenomena.Rain | WeatherPhenomena.Lightning | WeatherPhenomena.Wind);

    private static void OnDay(int day)
    {
        if (!Helper.IsHost() || Save.Inst == null) return;

        bool raining = Rain;
        bool snowing = Snow;
        bool lightning = Lightning;
        bool leaf = Leaf;
        bool windy = Wind;

        if (raining || snowing)
        {
            if (Random.value < PrecipitationEndChance)
                raining = snowing = false;
        }
        else if (Random.value < PrecipitationStartChance)
        {
            if (day >= WinterStartDay && Random.value < SnowShareInWinter)
                snowing = true;
            else
                raining = true;
        }

        // Lightning only exists inside a rainstorm.
        if (!raining)
            lightning = false;
        else
            lightning = lightning ? Random.value < StormKeepChance : Random.value < StormStartChance;

        // A storm always carries a gale; otherwise wind rises and falls on its own.
        if (lightning)
            windy = true;
        else
            windy = windy ? Random.value < WindKeepChance : Random.value < WindStartChance;

        // Leaves only blow when the weather is otherwise clear.
        if (raining || snowing)
            leaf = false;
        else
            leaf = leaf ? Random.value < LeafKeepChance : Random.value < LeafStartChance;

        WeatherPhenomena next = WeatherPhenomena.None;
        if (raining) next |= WeatherPhenomena.Rain;
        if (snowing) next |= WeatherPhenomena.Snow;
        if (lightning) next |= WeatherPhenomena.Lightning;
        if (windy) next |= WeatherPhenomena.Wind;
        if (leaf) next |= WeatherPhenomena.Leaf;

        if (next != Current)
            Set(next);
    }
}
