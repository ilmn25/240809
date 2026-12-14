using System;
using UnityEngine;

[System.Serializable]
public class BlockInfo : StructureInfo
{
    private Vector3Int Coordinate => Vector3Int.FloorToInt(position);

    public override void Initialize()
    {
        base.Initialize();
        Terraform.PendingBlocks.Add(Coordinate);
        bool miningBox = id == ID.MiningBox;
        Block block = miningBox ? Block.GetBlock(World.GetBlock(Coordinate)) : Block.GetBlock(id);
        operationType = miningBox ? OperationType.Mining : OperationType.Dismantling;
        if (miningBox) Loot = block.StringID;
        Health = block.BreakCost;
        MaxHealth = Health;
        threshold = block.BreakThreshold;
        SfxHit = SfxID.HitMetal;
        SfxDestroy = SfxID.HitMetal;
    }

    private const float BoulderRevealChance = 0.03f;

    public override void OnDestroy(MobInfo info)
    {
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
        Block underlying = id == ID.MiningBox ? Block.GetBlock(World.GetBlock(Coordinate)) : null;
        string name = underlying != null ? Helper.ToDisplayName(underlying.StringID) : Helper.ToDisplayName(id);
        return operationType != OperationType.Dismantling
            ? $"Mining {name} | HP {Health}"
            : $"Dismantling: {name} | {Health:0.#} Left";
    }
}
 