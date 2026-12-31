using UnityEngine;

public enum BiomeType {Desert, Grass, Forest, Void, Mountain}
public static class GenHelpBiome
{
    /// <summary>
    /// Procedural biome layout driven by the branch/loop network and its
    /// Voronoi regions (see GenTopology). Void marks the land outside the
    /// island coastline.
    /// </summary>
    public static BiomeType GetBiomeType(int x, int z)
        => World.Inst is { GenType: GenType.Abyss } ? GenTopology.GetBiome(x, z) : BiomeType.Grass;
}