using System;
using UnityEngine;

[System.Serializable]
public class BlockInfo : StructureInfo
{
    private const int BurstSteps = 4;
    private const float BoulderRevealChance = 0.03f;

    private Vector3Int Coordinate => Vector3Int.FloorToInt(position);

    [NonSerialized] private int _burstStep;

    public float MiningProgress => MaxHealth > 0f ? Mathf.Clamp01(1f - Health / MaxHealth) : 0f;
    private int MiningPercent => Mathf.RoundToInt(MiningProgress * 100f);

    public override string WorldStatus => id == ID.MiningBox && MiningPercent > 0
        ? $"Mining {BlockName} {MiningPercent}%"
        : null;

    public override Color WorldStatusColor =>
        Color.Lerp(new Color(0.65f, 0.9f, 1f), new Color(1f, 0.85f, 0.4f), MiningProgress);

    public override string HoverDetails => id == ID.MiningBox
        ? MiningPercent > 0
            ? $"{BlockName} {MiningPercent}% — blueprint click cancels"
            : $"{BlockName} — blueprint click cancels"
        : base.HoverDetails;

    private string BlockName
    {
        get
        {
            Block block = Block.GetBlock(World.GetBlock(Coordinate));
            return block != null ? Helper.ToDisplayName(block.StringID) : Helper.ToDisplayName(id);
        }
    }

    public override void Initialize()
    {
        _burstStep = 0;
        SpawnsRubble = false;
        bool miningBox = id == ID.MiningBox;
        operationType = miningBox ? OperationType.Mining : OperationType.Dismantling;
        SfxHit = SfxID.HitMetal;
        SfxDestroy = SfxID.HitMetal;
        Block block = miningBox ? Block.GetBlock(World.GetBlock(Coordinate)) : Block.GetBlock(id);
        if (block == null)
        {
            Destroy();
            return;
        }
        Terraform.PendingBlocks.Add(Coordinate);
        if (miningBox) Loot = block.StringID;
        Health = block.BreakCost;
        MaxHealth = Health;
        threshold = block.BreakThreshold;
    }

    public override void OnHit(MobInfo info)
    {
        if (id != ID.MiningBox) return;
        int step = Mathf.FloorToInt(MiningProgress * BurstSteps);
        if (step <= _burstStep) return;
        _burstStep = step;
        Vector3 center = position + Vector3.up * 0.5f;
        Particle.Create(center, Particles.Spark, false);
        Particle.Create(center, Particles.Smoke, false);
    }

    public void CancelMining()
    {
        float repaired = MaxHealth - Health;
        if (repaired > 0f)
            FloatingText.ShowHeal(position + Vector3.up * 0.9f, Mathf.Max(1, Mathf.RoundToInt(repaired)));
        Audio.PlaySFX(SfxHit, position);
        Vector3 center = position + Vector3.up * 0.5f;
        Particle.Create(center, Particles.HitDust, false);
        Particle.Create(center, Particles.Spark, false);
        Discard();
    }

    public static void ClearAt(Vector3Int cell)
    {
        foreach (Info info in Info.Dictionary.Values)
        {
            if (info is BlockInfo { Destroyed: false, id: ID.MiningBox } marker &&
                Vector3Int.FloorToInt(marker.position) == cell)
                marker.Discard();
        }
    }

    private void Discard()
    {
        BlockDamage.Clear(Coordinate);
        RemoveFromChunk();
        Destroy();
    }

    public override void OnDestroy(MobInfo info)
    {
        Destroy();
        bool mining = id == ID.MiningBox;
        bool revealBoulder = mining
            && Helper.IsHost()
            && World.GetBlock(Coordinate) == Block.ConvertID(ID.StoneBlock)
            && UnityEngine.Random.value < BoulderRevealChance;
        World.SetBlock(Coordinate, mining ? 0 : Block.ConvertID(id));
        Terraform.PendingBlocks.Remove(Coordinate);
        // This entity's cell belongs to the terrain now, so drop it from its chunk;
        // otherwise it is re-spawned every time the chunk reloads.
        RemoveFromChunk();
        if (!revealBoulder) return;
        Entity.Spawn(ID.IronBoulder, Coordinate);
        if (info == Main.PlayerInfo)
            BarkModule.Notify("There's a boulder buried here.", BarkModule.WarnColor);
    }

    public override string ToString()
    {
        string name = id == ID.MiningBox ? BlockName : Helper.ToDisplayName(id);
        return operationType != OperationType.Dismantling
            ? $"Mining {name} | HP {Health}"
            : $"Dismantling: {name} | {Health:0.#} Left";
    }
}
 