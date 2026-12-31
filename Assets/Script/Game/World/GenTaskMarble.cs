using UnityEngine;

public class GenTaskMarble : IGenTask
{
    private const float Scale = 0.05f;
    private static int _id;
    
    private static int Marble => _id == 0 ? Block.ConvertID(ID.MarbleBlock) : _id;
    
    public void RunChunk(World world, Vector3Int currentCoordinate, Chunk currentChunk)
    {
        float offset = Gen.GetDeterministicOffset("Marble");
        for (int x = 0; x < World.ChunkSize; x++)
        {
            float fx = (currentCoordinate.x + x) * Scale + offset;

            for (int z = 0; z < World.ChunkSize; z++)
            {
                float fz = (currentCoordinate.z + z) * Scale + offset;
                int height = Mathf.FloorToInt(Mathf.PerlinNoise(fx, fz) * World.ChunkSize);
                
                for (int y = 0; y < World.ChunkSize; y++)
                {
                    if (y + currentCoordinate.y <= height)
                    {
                        currentChunk[x, y, z] = Marble;
                    }
                }
            }
        }
    }
}