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

    private FastNoiseLite[] noiseOctaves;
    private BlockType[,,] solidChunkVoxelData = new BlockType[ChunkData.ChunkSize, ChunkData.ChunkSize, ChunkData.ChunkSize];

    public void Awake()
    {
        noiseOctaves = new FastNoiseLite[Octaves.Length];
        for (int i = 0; i < Octaves.Length; i++)
        {
            noiseOctaves[i] = new FastNoiseLite();
            noiseOctaves[i].SetNoiseType(Octaves[i].NoiseType);
            noiseOctaves[i].SetFrequency(Octaves[i].Frequency);
        }
    }

    private void Start()
    {
        for (int x = 0; x < ChunkData.ChunkSize; x++)
            for (int y = 0; y < ChunkData.ChunkSize; y++)
                for (int z = 0; z < ChunkData.ChunkSize; z++)
                    solidChunkVoxelData[x, y, z] = BlockType.Grass;
    }

    public BlockType[,,] GenerateChunkData(Vector3Int chunkPosition)
    {
        // Чанк целиком выше рельефа — пустой
        for (int i = 0; i < Octaves.Length; i++)
        {
            if (chunkPosition.y * ChunkData.ChunkSize * ChunkData.VoxelScale > Octaves[i].Amplitude * 2)
            {
                return null;
            }
        }

        // Чанк целиком ниже рельефа — сплошной
        for (int i = 0; i < Octaves.Length; i++)
        {
            if (chunkPosition.y * ChunkData.ChunkSize * ChunkData.VoxelScale < Octaves[i].Amplitude * 2 * -1)
            {
                var solidVoxels = new BlockType[ChunkData.ChunkSize, ChunkData.ChunkSize, ChunkData.ChunkSize];
                Array.Copy(solidChunkVoxelData, solidVoxels, solidChunkVoxelData.Length);
                return solidVoxels;
            }
        }

        BlockType[,,] chunkVoxelData = new BlockType[ChunkData.ChunkSize, ChunkData.ChunkSize, ChunkData.ChunkSize];

        for (int localX = 0; localX < ChunkData.ChunkSize; localX++)
        {
            float worldX = ChunkData.VoxelScale * (chunkPosition.x * ChunkData.ChunkSize + localX);

            for (int localZ = 0; localZ < ChunkData.ChunkSize; localZ++)
            {
                float worldZ = ChunkData.VoxelScale * (chunkPosition.z * ChunkData.ChunkSize + localZ);

                float worldHeight = GetHeight(worldX, worldZ);

                for (int localY = 0; localY < ChunkData.ChunkSize; localY++)
                {
                    float worldY = ChunkData.VoxelScale * (chunkPosition.y * ChunkData.ChunkSize + localY);

                    if (worldY < worldHeight)
                    {
                        chunkVoxelData[localX, localY, localZ] = BlockType.Grass;
                    }
                    else
                    {
                        chunkVoxelData[localX, localY, localZ] = BlockType.Air;
                    }
                }
            }
        }
        return chunkVoxelData;
    }

    private float GetHeight(float worldX, float worldZ)
    {
        float height = 0;
        for (int i = 0; i < Octaves.Length; i++)
        {
            float noise = noiseOctaves[i].GetNoise(worldX, worldZ);
            height += noise * Octaves[i].Amplitude / 2;
        }
        return height;
    }
}
