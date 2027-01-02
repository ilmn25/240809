using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>A floor trap of sharpened stakes. Anything standing on it is slowed;
/// creatures other than players, NPCs and pets also take damage ticks. Every
/// damaging tick wears the trap down until it breaks. No-collide so creatures
/// walk right over it instead of being pushed off.</summary>
public class SpikeTrapMachine : StructureMachine
{
    private const int TickInterval = 30;    // frames between trap ticks (~0.5s at 60fps)
    private const float TrapRadius = 0.55f; // small sphere over the trap: catches creatures standing on it, not beside it
    private const float TrapHeight = 0.35f;
    private const int DurabilityPerHit = 1;
    private int _timer;

    /// <summary>Which variant this placed trap is (wood vs metal).</summary>
    private bool IsMetal => Info.id == ID.MetalSpikeTrap;

    private int Damage => IsMetal ? 8 : 4;

    public static Info CreateInfo()
    {
        return new StructureInfo
        {
            Health = 30,
            SfxHit = SfxID.HitStone,
            SfxDestroy = SfxID.HitStone,
            operationType = OperationType.Dismantling,
            threshold = 1,
            SpawnsRubble = false,
        };
    }

    public override void OnStart()
    {
        base.OnStart();
        _timer = Random.Range(0, TickInterval); // stagger so nearby traps don't all fire together
        // Loot/health depend on which variant this is (CreateInfo runs before the id is known).
        if (Info is StructureInfo si)
        {
            si.Loot = Info.id;
            si.Health = IsMetal ? 70 : 30;
        }
    }

    public override void OnUpdate()
    {
        base.OnUpdate();
        if (!Helper.IsHost()) return;
        if (Info.Destroyed) return;
        if (++_timer < TickInterval) return;
        _timer = 0;

        Vector3 center = transform.position + Vector3.up * TrapHeight;
        int hits = 0;
        EntityScan.ForEach(center, TrapRadius,
            i => i is DynamicInfo d && !d.Destroyed && d.Health > 0,
            i =>
            {
                DynamicInfo target = (DynamicInfo)i;
                target.Machine?.GetModule<StatusEffectModule>()?.Apply(StatusEffects.Snared);
                if (target.IsNonHostile) return;
                target.ApplyDamage(Damage);
                hits++;
            });

        if (hits == 0) return;
        if (Info is StructureInfo structure) structure.ApplyEnvironmentalDamage(hits * DurabilityPerHit);
    }
}
