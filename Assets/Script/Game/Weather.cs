using System;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>Ambient phenomena layered over the world's lighting.</summary>
[Flags]
public enum WeatherPhenomena
{
    None = 0,
    Rain = 1 << 0,
    Snow = 1 << 1,
    Leaf = 1 << 2,
    Lightning = 1 << 3,
    Wind = 1 << 4,
    StrongWind = 1 << 5,
    Clear = None,
    Storm = Rain | Lightning | Wind,
}

/// <summary>
/// Drives ambient weather. Environment decides the base lighting; weather adds
/// rain, snow, leaves, lightning or a windy on top and tints the lighting cold or
/// pale while it lasts. Any lighting can share any weather and the weather can
/// shift from day to day. The host evolves it each day and stores it in the save,
/// which EnvironmentSync mirrors to clients.
/// </summary>
public static class Weather
{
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
    // A windy can rise on its own, and every storm brings one.
    private const float WindStartChance = 0.08f;
    private const float WindKeepChance = 0.35f;
    private const float StrongWindStartChance = 0.02f;
    private const float StrongWindKeepChance = 0.45f;
    private static readonly float[] RollDayFractions = { 1f / 5f, 1f / 4f, 1f / 3f, 1f / 2f, 1f };
    private const float LeafRateCalm = 3f;
    private const float LeafRateDrifting = 10f;
    private const float LeafRateWindy = 20f;
    private const float LeafRateStrongWind = LeafRateWindy * 3f;

    private static WeatherPhenomena _applied = (WeatherPhenomena)(-1);
    private static float _rollTimer;
    private static float _rollInterval;

    public static WeatherPhenomena Current => Save.Inst != null ? Save.Inst.phenomena : WeatherPhenomena.None;
    public static bool Rain => Has(WeatherPhenomena.Rain);
    public static bool Snow => Has(WeatherPhenomena.Snow);
    public static bool Leaf => Has(WeatherPhenomena.Leaf);
    public static bool Lightning => Has(WeatherPhenomena.Lightning);
    public static bool Wind => Has(WeatherPhenomena.Wind);
    public static bool StrongWind => Has(WeatherPhenomena.StrongWind);

    private static bool Has(WeatherPhenomena phenomenon) => (Current & phenomenon) != 0;

    public static void Update()
    {
        if (Save.Inst == null) return;
        if (World.IsHub)
        {
            EnvParticle.SetActive(EnvParticles.Rain, false);
            EnvParticle.SetActive(EnvParticles.Snow, false);
            EnvParticle.SetActive(EnvParticles.Leaf, false);
            EnvParticle.UpdateWind();
            return;
        }
        ApplyPhenomena();
        EnvParticle.SetRate(EnvParticles.Leaf, LeafEmission);
        EnvParticle.UpdateWind();
        if (!Helper.IsHost() || !Main.InGameplay) return;
        if (_rollInterval <= 0f) _rollInterval = NextInterval();
        _rollTimer += Time.deltaTime;
        if (_rollTimer < _rollInterval) return;
        _rollTimer = 0f;
        _rollInterval = NextInterval();
        Roll();
    }

    public static void Stop()
    {
        _applied = (WeatherPhenomena)(-1);
        _rollTimer = 0f;
        _rollInterval = 0f;
        EnvParticle.Stop();
        EnvParticle.UpdateWind();
    }

    private static float NextInterval() =>
        Environment.CycleLength * RollDayFractions[Random.Range(0, RollDayFractions.Length)];

    private static void ApplyPhenomena()
    {
        if (Save.Inst.phenomena == _applied) return;
        _applied = Save.Inst.phenomena;
        EnvParticle.SetActive(EnvParticles.Rain, Rain);
        EnvParticle.SetActive(EnvParticles.Snow, Snow);
        EnvParticle.SetActive(EnvParticles.Leaf, true);
    }

    private static float LeafEmission
    {
        get
        {
            if (StrongWind) return Mathf.Lerp(LeafRateCalm, LeafRateStrongWind, global::Wind.Gust);
            if (Wind) return Mathf.Lerp(LeafRateCalm, LeafRateWindy, global::Wind.Gust);
            return Leaf ? LeafRateDrifting : LeafRateCalm;
        }
    }

    /// <summary>Overrides the current phenomena. Host only — the host owns the
    /// weather and clients receive it through EnvironmentSync.</summary>
    public static bool Set(WeatherPhenomena phenomena)
    {
        if (!Helper.IsHost() || Save.Inst == null) return false;
        if ((phenomena & WeatherPhenomena.StrongWind) != 0)
            phenomena |= WeatherPhenomena.Wind;
        if ((phenomena & WeatherPhenomena.Wind) != 0 && !Wind)
            Save.Inst.windDirection = Random.Range(0f, 360f);
        Save.Inst.phenomena = phenomena;
        Update();
        return true;
    }

    private static void Roll()
    {
        bool raining = Rain;
        bool snowing = Snow;
        bool lightning = Lightning;
        bool leaf = Leaf;
        bool windy = Wind;
        bool strongWind = StrongWind;

        if (raining || snowing)
        {
            if (Random.value < PrecipitationEndChance)
                raining = snowing = false;
        }
        else if (Random.value < PrecipitationStartChance)
        {
            if (Seasons.IsWinter && Random.value < SnowShareInWinter)
                snowing = true;
            else
                raining = true;
        }

        if (!Seasons.IsWinter)
            snowing = false;

        // Lightning only exists inside a rainstorm.
        if (!raining)
            lightning = false;
        else
            lightning = lightning ? Random.value < StormKeepChance : Random.value < StormStartChance;

        // A storm always carries a windy; otherwise wind rises and falls on its own.
        if (lightning)
            windy = true;
        else
            windy = windy ? Random.value < WindKeepChance : Random.value < WindStartChance;

        // Leaves only blow when the weather is otherwise clear.
        if (raining || snowing)
            leaf = false;
        else
            leaf = leaf ? Random.value < LeafKeepChance : Random.value < LeafStartChance;

        // Strong wind is a rare clear-sky wind that carries extra leaves and sways trees hard.
        if (raining || snowing)
            strongWind = false;
        else
            strongWind = strongWind ? Random.value < StrongWindKeepChance : Random.value < StrongWindStartChance;
        if (strongWind) windy = true;

        WeatherPhenomena next = WeatherPhenomena.None;
        if (raining) next |= WeatherPhenomena.Rain;
        if (snowing) next |= WeatherPhenomena.Snow;
        if (lightning) next |= WeatherPhenomena.Lightning;
        if (windy) next |= WeatherPhenomena.Wind;
        if (strongWind) next |= WeatherPhenomena.StrongWind;
        if (leaf) next |= WeatherPhenomena.Leaf;

        if (Environment.IsCalmDay) next &= WeatherPhenomena.Leaf;

        if (next != Current)
            Set(next);
    }
}
