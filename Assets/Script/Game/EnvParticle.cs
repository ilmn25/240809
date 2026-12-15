using System;
using System.Collections.Generic;
using UnityEngine;
public enum EnvParticles {Null, Rain, Leaf, Snow}

public static class EnvParticle
{
    private const float LeafWindResponse = 14f;
    private const float RainWindResponse = 90f;
    private const float SnowWindResponse = 5f;
    private const float LeafTumbleMin = -3f;
    private const float LeafTumbleMax = 3f;

    private static readonly Dictionary<EnvParticles, GameObject> List = new ();
    private static readonly Dictionary<EnvParticles, ParticleSystem> Systems = new ();
    private static readonly Dictionary<EnvParticles, Vector2> BaseVelocityX = new ();
    private static readonly Dictionary<EnvParticles, Vector2> BaseVelocityZ = new ();
    private static readonly Dictionary<EnvParticles, float> WindResponse = new ()
    {
        [EnvParticles.Leaf] = LeafWindResponse,
        [EnvParticles.Rain] = RainWindResponse,
        [EnvParticles.Snow] = SnowWindResponse,
    };

    public static void Initialize()
    {
        foreach (EnvParticles target in Enum.GetValues(typeof(EnvParticles)))
        {
            if (target == EnvParticles.Null) continue;
            GameObject particleObject = Main.ViewPortObject.transform.Find(target.ToString()).gameObject;
            List.Add(target, particleObject);
            ParticleSystem system = particleObject.GetComponent<ParticleSystem>();
            Systems.Add(target, system);

            ParticleSystem.VelocityOverLifetimeModule velocity = system.velocityOverLifetime;
            BaseVelocityX.Add(target, new Vector2(velocity.x.constantMin, velocity.x.constantMax));
            BaseVelocityZ.Add(target, new Vector2(velocity.z.constantMin, velocity.z.constantMax));

            if (target != EnvParticles.Leaf) continue;
            ParticleSystem.RotationOverLifetimeModule rotation = system.rotationOverLifetime;
            rotation.enabled = true;
            rotation.separateAxes = false;
            rotation.z = new ParticleSystem.MinMaxCurve(LeafTumbleMin, LeafTumbleMax);
        }
    }

    public static void UpdateWind()
    {
        Vector3 wind = Wind.Active ? Wind.Direction * Wind.Gust : Vector3.zero;
        foreach (EnvParticles target in Systems.Keys)
        {
            if (!List[target].activeSelf || !WindResponse.TryGetValue(target, out float response)) continue;
            ParticleSystem system = Systems[target];
            Vector3 local = system.transform.InverseTransformDirection(wind * response);
            Vector2 x = BaseVelocityX[target];
            Vector2 z = BaseVelocityZ[target];
            ParticleSystem.VelocityOverLifetimeModule velocity = system.velocityOverLifetime;
            velocity.x = new ParticleSystem.MinMaxCurve(x.x + local.x, x.y + local.x);
            velocity.z = new ParticleSystem.MinMaxCurve(z.x + local.z, z.y + local.z);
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

    public static void SetRate(EnvParticles target, float rate)
    {
        ParticleSystem.EmissionModule emission = Systems[target].emission;
        emission.rateOverTime = rate;
    }
}