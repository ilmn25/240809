using System;
using System.Collections.Generic;
using UnityEngine;
public enum EnvParticles {Null, Rain, Leaf, Snow}

public static class EnvParticle
{
    private static readonly Dictionary<EnvParticles, GameObject> List = new ();
    private static readonly Dictionary<EnvParticles, ParticleSystem> Systems = new ();

    public static void Initialize()
    {
        foreach (EnvParticles target in Enum.GetValues(typeof(EnvParticles)))
        {
            if (target == EnvParticles.Null) continue;
            GameObject particleObject = Main.ViewPortObject.transform.Find(target.ToString()).gameObject;
            List.Add(target, particleObject);
            Systems.Add(target, particleObject.GetComponent<ParticleSystem>());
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