using UnityEngine;

public class GenTaskDirt : IGenTask
{
    private const float Scale = 0.05f;
    private static int _id;
    
    private static int Dirt => _id == 0 ? Block.ConvertID(ID.GrassBlock) : _id;
    private const int VerticalScale  = World.ChunkSize;
    
    public void RunChunk(World world, Vector3Int currentCoordinate, Chunk currentChunk)
    {
        float offset = Gen.GetDeterministicOffset("Dirt");
        int baseHeight = (world.Size.y - 3) * World.ChunkSize;
        for (int x = 0; x < World.ChunkSize; x++)
        {
            float fx = (currentCoordinate.x + x) * Scale + offset;

            for (int z = 0; z < World.ChunkSize; z++)
            { 
                if (GenHelpBiome.GetBiomeType(currentCoordinate.x + x, currentCoordinate.z + z) != BiomeType.Grass) continue; 
                float fz = (currentCoordinate.z + z) * Scale + offset;

                int height = Mathf.FloorToInt(Mathf.PerlinNoise(fx, fz) * VerticalScale + baseHeight);
                
                for (int y = 0; y < World.ChunkSize; y++)
                {
                    if (currentChunk[x, y, z] != 0 &&
                        y + currentCoordinate.y > height - 15)
                    {
                        currentChunk[x, y, z] = Dirt;
                    }
                }
            }
        }
    }
}