using System;
using UnityEngine;
using Random = UnityEngine.Random;

public enum ProjectileClass {Melee, Ranged, Magic, Summon}

public class ProjectileInfo 
{ 
    protected static readonly Collider[] HitBuffer = new Collider[50];
    private static readonly Collider[] ExtraHitBuffer = new Collider[50];
    
    public int Damage;
    public float Knockback;
    public float CritChance;
    public float Spread;
    public float Recoil;
    public float Lunge;
    public float Radius;  
    public float Speed;
    public int Breaking = 0;
    public OperationType OperationType = OperationType.None;
    public string Effects;
    public ProjectileClass Class; 
    public ID Sprite;
    public ID Ammo;
    public float Scale = 1;
    /// <summary>Status effect applied to the victim on a successful hit, or only on a crit
    /// when <see cref="HitEffectOnCrit"/> is set.</summary>
    public StatusEffect HitEffect;
    /// <summary>Land <see cref="HitEffect"/> only on a critical hit.</summary>
    public bool HitEffectOnCrit;

    public virtual void AI(Projectile projectile) { }
    public virtual void OnSpawn(Projectile projectile) { }
    public int GetDamage() => GetDamage(out _);

    /// <summary>Damage for one hit, doubled on a crit. <paramref name="crit"/> reports that
    /// same roll, so on-hit effects crit with the hit instead of rolling their own dice.</summary>
    public int GetDamage(out bool crit)
    {
        crit = Random.value * 100f < CritChance;
        return crit ? Damage * 2 : Damage;
    }

    /// <summary>Damage entities in a sphere: 0 hits everything in range, 1 hits only the
    /// closest. Every hit runs the full pipeline so structures react too.</summary>
    protected void HitSphere(Projectile projectile, Vector3 center, float radius, int maxTargets = 0)
    {
        int hitCount = Physics.OverlapSphereNonAlloc(center, radius, HitBuffer, Main.MaskEntity);
        HitOverlap(projectile, hitCount, maxTargets);
    }

    /// <summary>Damage entities inside a capsule from <paramref name="start"/> to
    /// <paramref name="end"/>; target selection works like <see cref="HitSphere"/>.</summary>
    protected void HitCapsule(Projectile projectile, Vector3 start, Vector3 end, float radius, int maxTargets = 0)
    {
        int hitCount = Physics.OverlapCapsuleNonAlloc(start, end, radius, HitBuffer, Main.MaskEntity);
        HitOverlap(projectile, hitCount, maxTargets);
    }

    protected void HitCapsuleAndSphere(Projectile projectile, Vector3 start, Vector3 end, float radius,
        Vector3 sphereCenter, float sphereRadius, int maxTargets = 0)
    {
        int capCount = Physics.OverlapCapsuleNonAlloc(start, end, radius, HitBuffer, Main.MaskEntity);
        int sphereCount = Physics.OverlapSphereNonAlloc(sphereCenter, sphereRadius, ExtraHitBuffer, Main.MaskEntity);
        int hitCount = capCount;
        for (int i = 0; i < sphereCount && hitCount < HitBuffer.Length; i++)
        {
            Collider collider = ExtraHitBuffer[i];
            bool duplicate = false;
            for (int j = 0; j < capCount; j++)
            {
                if (HitBuffer[j] != collider) continue;
                duplicate = true;
                break;
            }
            if (!duplicate) HitBuffer[hitCount++] = collider;
        }
        HitOverlap(projectile, hitCount, maxTargets);
    }

    private static void HitOverlap(Projectile projectile, int hitCount, int maxTargets)
    {
        Machine source = projectile.SourceInfo?.Machine;

        if (maxTargets == 0)
        {
            for (int i = 0; i < hitCount; i++)
            {
                Machine machine = HitBuffer[i].GetComponent<IActionPrimary>() as Machine;
                if (machine == null || machine == source) continue;
                machine.GetModule<Info>().ApplyHit(projectile);
            }
            return;
        }

        // A single-target swing still lands on the closest structure and the closest
        // mob, while harvestables and friendly NPCs are all hit.
        Machine closestStructure = null;
        Machine closestMob = null;
        float structureDistSqr = float.MaxValue;
        float mobDistSqr = float.MaxValue;

        for (int i = 0; i < hitCount; i++)
        {
            Machine machine = HitBuffer[i].GetComponent<IActionPrimary>() as Machine;
            if (machine == null || machine == source) continue;

            Info info = machine.GetModule<Info>();
            float distSqr = (HitBuffer[i].transform.position - projectile.transform.position).sqrMagnitude;

            if (IsUncappedTarget(info))
            {
                info.ApplyHit(projectile);
            }
            else if (info is StructureInfo)
            {
                if (distSqr < structureDistSqr)
                {
                    structureDistSqr = distSqr;
                    closestStructure = machine;
                }
            }
            else if (distSqr < mobDistSqr)
            {
                mobDistSqr = distSqr;
                closestMob = machine;
            }
        }

        if (closestStructure != null)
            closestStructure.GetModule<Info>().ApplyHit(projectile);
        if (closestMob != null)
            closestMob.GetModule<Info>().ApplyHit(projectile);
    }

    private static bool IsUncappedTarget(Info info) =>
        info is HarvestableInfo or PlayerInfo or PlanterInfo { IsGrown: true } ||
        info is DynamicInfo { IsNPC: true } ||
        info is DynamicInfo { IsPet: true };

    /// <summary>Visit each machine in a sphere except the source; the float is squared distance.</summary>
    protected void ForEachMachine(Projectile projectile, Vector3 center, float radius, Action<Machine, float> action)
    {
        int hitCount = Physics.OverlapSphereNonAlloc(center, radius, HitBuffer, Main.MaskEntity);
        Machine source = projectile.SourceInfo?.Machine;

        for (int i = 0; i < hitCount; i++)
        {
            Machine machine = HitBuffer[i].GetComponent<Machine>();
            if (machine == null || machine == source) continue;

            action(machine, (machine.transform.position - projectile.transform.position).sqrMagnitude);
        }
    }
}