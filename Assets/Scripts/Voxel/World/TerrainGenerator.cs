using System;
using UnityEngine;

public class TerrainGenerator : MonoBehaviour
{
    public float BaseHeight;
    public NoiseOctaveSettings[] Octaves;

    [Serializable]
    public class NoiseOctaveSettings
    {
        public FastNoiseLite.NoiseType NoiseType;
        public float Frequency = 0.2f;
        public float Amplitude = 1f;
    }
    BlockType[] solidChunkVoxelData = new BlockType[ChunkData.CountBloks];
    float SumAmplitude = 0;
    private FastNoiseLite[] noiseOctaves;

    public void Awake()
    {
        noiseOctaves = new FastNoiseLite[Octaves.Length];
        for (int i = 0; i < Octaves.Length; i++)
        {
            noiseOctaves[i] = new FastNoiseLite();
            noiseOctaves[i].SetNoiseType(Octaves[i].NoiseType);
            noiseOctaves[i].SetFrequency(Octaves[i].Frequency);

        }

        for (int i = 0; i < Octaves.Length; i++)
        {
            SumAmplitude += Octaves[i].Amplitude;
        }
    }

    private void Start()
    {
        for (int i = 0; i < ChunkData.CountBloks; i++)
            solidChunkVoxelData[i] = BlockType.Stone;
    }

    public ChunkData GenerateChunkData(Vector3Int chunkPosition)
    {

        if (chunkPosition.y * ChunkData.ChunkSize > (SumAmplitude + 1))
        {
            return new ChunkData(null, chunkPosition);
        }

        if (chunkPosition.y * ChunkData.ChunkSize < (SumAmplitude + 1) * -1)
        {
            var solidVoxels = new BlockType[ChunkData.CountBloks];
            Array.Copy(solidChunkVoxelData, solidVoxels, solidChunkVoxelData.Length);
            return new ChunkData(solidVoxels, chunkPosition);
        }
        


        BlockType[] chunkBlocksData = new BlockType[ChunkData.CountBloks];
        int index;
        for (int localX = 0; localX < ChunkData.ChunkSize; localX++)
        {
            float worldX = (chunkPosition.x * ChunkData.ChunkSize + localX);

            for (int localZ = 0; localZ < ChunkData.ChunkSize; localZ++)
            {
                float worldZ = (chunkPosition.z * ChunkData.ChunkSize + localZ);

                float worldHeight = GetHeight(worldX, worldZ);

                for (int localY = 0; localY < ChunkData.ChunkSize; localY++)
                {
                    float worldY = (chunkPosition.y * ChunkData.ChunkSize + localY);
                    index = localX + localY * ChunkData.ChunkSize + localZ * ChunkData.ChunkSize * ChunkData.ChunkSize;


                    if(worldHeight > 32 && worldHeight - worldY > -2 && worldHeight - worldY < 0)
                    {
                        chunkBlocksData[index] = BlockType.Snow;

                    }
                    else if (worldHeight - worldY <= 2 && worldHeight - worldY > 0)
                    {
                        chunkBlocksData[index] = BlockType.Grass;

                    }
                    else if (worldY < worldHeight)
                    {
                        chunkBlocksData[index] = BlockType.Stone;

                    }
                    else
                    {
                        chunkBlocksData[index] = BlockType.Air;
                    }
                }
            }
        }
        return new ChunkData(chunkBlocksData, chunkPosition);
    }

    private float GetHeight(float worldX, float worldZ)
    {
        float height = 0;
        for (int i = 0; i < Octaves.Length; i++)
        {
            float noise = noiseOctaves[i].GetNoise(worldX, worldZ);
            height += noise * Octaves[i].Amplitude / 2;
        }
        return height + BaseHeight;
    }
}
