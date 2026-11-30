using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Host-side registry of all active flammable entities. Used by FlammableModule
/// to spread fire from a burning entity to nearby flammable neighbors.
/// </summary>
public static class FireRegistry
{
    private static readonly List<FlammableModule> _flammables = new List<FlammableModule>();
    private static readonly Collider[] IgniteBuffer = new Collider[50];

    /// <summary>Ignite every flammable entity inside a sphere, sparing the attacker.
    /// Shared by explosions and lightning so both start fire the same way.</summary>
    public static void IgniteSphere(Vector3 center, float radius, MobInfo source)
    {
        int hitCount = Physics.OverlapSphereNonAlloc(center, radius, IgniteBuffer, Main.MaskEntity);
        Machine sourceMachine = source?.Machine;
        for (int i = 0; i < hitCount; i++)
        {
            Machine machine = IgniteBuffer[i].GetComponent<Machine>();
            if (machine == null || machine == sourceMachine) continue;
            machine.GetModule<FlammableModule>()?.Ignite(source);
        }
    }

    public static void Register(FlammableModule module)
    {
        if (module == null) return;
        if (!_flammables.Contains(module))
            _flammables.Add(module);
    }

    public static void Unregister(FlammableModule module)
    {
        if (module == null) return;
        _flammables.Remove(module);
    }

    /// <summary>Remove any modules whose machine/info has been unloaded (destroyed
    /// or returned to the pool), so a stale entity can never be ignited.</summary>
    public static void Prune()
    {
        for (int i = _flammables.Count - 1; i >= 0; i--)
        {
            FlammableModule module = _flammables[i];
            if (module == null || module.Machine == null || module.Info == null || module.Info.Destroyed)
            {
                _flammables.RemoveAt(i);
                continue;
            }

            // A pooled machine can be handed to a different entity; only the module
            // that matches the machine's current info still represents it.
            EntityMachine machine = module.EntityMachine;
            if (machine.Info != module.Info || !machine.gameObject.activeInHierarchy)
                _flammables.RemoveAt(i);
        }
    }

    /// <summary>Attempt to ignite flammable objects near the given burning module.</summary>
    public static void SpreadFrom(FlammableModule source)
    {
        if (source == null || source.Info == null) return;
        Prune();

        Vector3 sourcePos = source.Info.position;
        float radius = source.SpreadRadius;
        float radiusSqr = radius * radius;

        for (int i = 0; i < _flammables.Count; i++)
        {
            FlammableModule target = _flammables[i];
            if (target == null || target == source) continue;
            if (target.Info == null || target.Info.Destroyed) continue;
            // Only spread to objects that aren't already burning.
            if (target.Info.FireLevel > 0f) continue;
            // Friendly fire never burns other players or friendly NPCs.
            if (target.Info is DynamicInfo dynamicInfo && dynamicInfo.IsNonHostile &&
                (source.Igniter == null || source.Igniter.HitboxType != HitboxType.Enemy)) continue;

            Vector3 delta = target.Info.position - sourcePos;
            if (delta.sqrMagnitude > radiusSqr) continue;

            if (Random.value <= source.SpreadChance)
                target.Ignite(source.Igniter);
        }
    }

    /// <summary>Clear all registered flammables (world teardown).</summary>
    public static void Clear()
    {
        _flammables.Clear();
    }
}
