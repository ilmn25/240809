using System;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>Ambient phenomena layered over the world's lighting.</summary>
[Flags]
public enum WeatherPhenomena
{
    Clear = 0,
    Rain = 1 << 0,
    Snow = 1 << 1,
    Breeze = 1 << 2,
    Lightning = 1 << 3,
    Wind = 1 << 4,
    StrongWind = 1 << 5,
    Miasma = 1 << 6,
    Umbra = 1 << 7,
    Storm = Rain | Lightning | Wind,
}

/// <summary>
/// Drives ambient weather. Environment decides the base lighting; weather adds
/// rain, snow, leaves, lightning, wind or an umbra's darkened sky on top and tints
/// the lighting cold or pale while it lasts. Any lighting can share any weather and the weather can
/// shift from day to day. The host evolves it each day and stores it in the save,
/// which EnvironmentSync mirrors to clients.
/// </summary>
public static class Weather
{
    private const float LeafRateCalm = 3f;
    private const float LeafRateDrifting = 10f;
    private const float LeafRateWindy = 20f;
    private const float LeafRateStrongWind = LeafRateWindy * 3f;

    private static WeatherPhenomena _applied = (WeatherPhenomena)(-1);

    public static WeatherPhenomena Current => Save.Inst != null ? Save.Inst.phenomena : WeatherPhenomena.Clear;
    public static bool Rain => Has(WeatherPhenomena.Rain);
    public static bool Snow => Has(WeatherPhenomena.Snow);
    public static bool Breeze => Has(WeatherPhenomena.Breeze);
    public static bool Lightning => Has(WeatherPhenomena.Lightning);
    public static bool Wind => Has(WeatherPhenomena.Wind);
    public static bool StrongWind => Has(WeatherPhenomena.StrongWind);
    public static bool Miasma => Has(WeatherPhenomena.Miasma);
    public static bool Umbra => Has(WeatherPhenomena.Umbra);
    public static bool DaySwarm => Miasma || Umbra;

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
    }

    public static void Stop()
    {
        _applied = (WeatherPhenomena)(-1);
        EnvParticle.Stop();
        EnvParticle.UpdateWind();
    }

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
            return Breeze ? LeafRateDrifting : LeafRateCalm;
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
        _applied = (WeatherPhenomena)(-1);
        Update();
        return true;
    }
}
