using UnityEngine;

public enum BiomeType {Desert, Grass, Forest, Void, Mountain}
public static class GenHelpBiome
{
    /// <summary>
    /// Procedural biome layout driven by the branch/loop network and its
    /// Voronoi regions (see GenTopology). Void marks the land outside the
    /// playable world, which is impassable.
    /// </summary>
    public static BiomeType GetBiomeType(int x, int z)
        => GenTopology.GetBiome(x, z);
}