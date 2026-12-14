using System.Collections.Generic;
using UnityEngine;

public static class BlockDamage
{
    private static readonly Dictionary<Vector3Int, (int blockId, int remaining)> Damaged = new();

    public static bool Damage(Vector3Int cell, int amount)
    {
        if (amount <= 0) return false;
        int blockId = World.GetBlock(cell);
        Block block = Block.GetBlock(blockId);
        if (block == null) return false;

        int remaining = Damaged.TryGetValue(cell, out var entry) && entry.blockId == blockId
            ? entry.remaining
            : block.BreakCost;
        remaining -= amount;

        Vector3 center = new(cell.x + 0.5f, cell.y + 0.5f, cell.z + 0.5f);
        if (remaining > 0)
        {
            Damaged[cell] = (blockId, remaining);
            Audio.PlaySFX(SfxID.HitStone, center);
            Particle.Create(center, Particles.HitDust, false);
            return false;
        }

        Damaged.Remove(cell);
        World.SetBlock(cell, 0);
        Audio.PlaySFX(SfxID.HitStone, center);
        Particle.Create(center, Particles.HitDust, true);
        return true;
    }

    public static void Clear(Vector3Int cell) => Damaged.Remove(cell);
}
