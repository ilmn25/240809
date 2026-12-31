using System.Drawing;
using UnityEngine;

public class GenTaskStone : IGenTask
{
    private const float Scale = 0.05f;
    private static int _id;
    private static int Stone => _id == 0 ? Block.ConvertID(ID.StoneBlock) : _id;
    private const int VerticalScale  = World.ChunkSize;
    
    public void RunChunk(World world, Vector3Int currentCoordinate, Chunk currentChunk)
    {
        float offset = Gen.GetDeterministicOffset("Stone");
        int baseHeight = (world.Size.y - 3) * World.ChunkSize;
        for (int x = 0; x < World.ChunkSize; x++)
        {
            float fx = Mathf.Abs(currentCoordinate.x + x) * Scale + offset;

            for (int z = 0; z < World.ChunkSize; z++)
            {
                float fz = Mathf.Abs(currentCoordinate.z + z) * Scale + offset;
                int height = Mathf.FloorToInt(Mathf.PerlinNoise(fx, fz) * VerticalScale + baseHeight);
                
                for (int y = 0; y < World.ChunkSize; y++)
                {
                    if (y + currentCoordinate.y <= height - 5)
                    {
                        currentChunk[x, y, z] = Stone;
                    }
                }
            }
        }
    }
}