using System;
using System.Collections.Generic;
using UnityEngine;
public enum EnvParticles {Null, Rain, Leaf, Snow, Fall}

public static class EnvParticle
{
    private const float LeafWindForce = 4f;
    private const float LeafWindSpeed = 8f;
    private const float LeafDrift = 1.5f;
    private const float LeafFallMin = -1.2f;
    private const float LeafFallMax = -3.2f;
    private const float RainWindForce = 60f;
    private const float SnowWindForce = 2f;
    private const float LeafTumbleMin = -3f;
    private const float LeafTumbleMax = 3f;

    private static readonly Dictionary<EnvParticles, GameObject> List = new ();
    private static readonly Dictionary<EnvParticles, ParticleSystem> Systems = new ();
    private static readonly Dictionary<EnvParticles, float> WindForce = new ()
    {
        [EnvParticles.Rain] = RainWindForce,
        [EnvParticles.Leaf] = LeafWindForce,
        [EnvParticles.Snow] = SnowWindForce,
    };

    public static void Initialize()
    {
        foreach (EnvParticles target in Enum.GetValues(typeof(EnvParticles)))
        {
            if (target == EnvParticles.Null) continue;
            GameObject particleObject = Main.ViewPortObject.transform.Find(target.ToString()).gameObject;
            List.Add(target, particleObject);
            ParticleSystem system = particleObject.GetComponent<ParticleSystem>();
            ParticleSystem.MainModule main = system.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            Systems.Add(target, system);

            if (target == EnvParticles.Fall)
            {
                particleObject.SetActive(false);
                continue;
            }

            if (target != EnvParticles.Leaf) continue;
            ParticleSystem.RotationOverLifetimeModule rotation = Systems[target].rotationOverLifetime;
            rotation.enabled = true;
            rotation.separateAxes = false;
            rotation.z = new ParticleSystem.MinMaxCurve(LeafTumbleMin, LeafTumbleMax);
            ParticleSystem.VelocityOverLifetimeModule velocity = Systems[target].velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
        }
    }

    private static void SetLeafWind(Vector3 wind)
    {
        ParticleSystem.VelocityOverLifetimeModule velocity = Systems[EnvParticles.Leaf].velocityOverLifetime;
        velocity.x = new ParticleSystem.MinMaxCurve(wind.x * LeafWindSpeed - LeafDrift, wind.x * LeafWindSpeed + LeafDrift);
        velocity.y = new ParticleSystem.MinMaxCurve(LeafFallMin, LeafFallMax);
        velocity.z = new ParticleSystem.MinMaxCurve(wind.z * LeafWindSpeed - LeafDrift, wind.z * LeafWindSpeed + LeafDrift);
    }

    public static void UpdateWind()
    {
        Vector3 wind = Wind.Active ? Wind.Direction * (Wind.Gust * Wind.ParticleScale) : Vector3.zero;
        SetLeafWind(wind);
        foreach (EnvParticles target in WindForce.Keys)
        {
            ParticleSystem system = Systems[target];
            ParticleSystem.ForceOverLifetimeModule force = system.forceOverLifetime;
            force.enabled = Wind.Active && List[target].activeSelf;
            if (!force.enabled) continue;
            float strength = WindForce[target];
            force.space = ParticleSystemSimulationSpace.World;
            force.x = new ParticleSystem.MinMaxCurve(wind.x * strength);
            force.z = new ParticleSystem.MinMaxCurve(wind.z * strength);
        }
    }

    public static bool Set(EnvParticles target)
    {
        GameObject particleObject = List[target];
        bool currentlyActive = particleObject.activeSelf;
        particleObject.SetActive(!currentlyActive);
        return !currentlyActive;
    }

    public static void SetActive(EnvParticles target, bool active)
    {
        List[target].SetActive(active);
    }

    public static void Stop()
    {
        foreach (GameObject particleObject in List.Values)
            particleObject.SetActive(false);
    }

    public static void SetRate(EnvParticles target, float rate)
    {
        ParticleSystem.EmissionModule emission = Systems[target].emission;
        emission.rateOverTime = rate;
    }
}