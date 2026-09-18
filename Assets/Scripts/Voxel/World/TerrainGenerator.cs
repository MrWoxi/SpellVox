using System;
using System.Collections.Generic;
using Unity.Collections;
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

    public ChunkData GenerateChunkData(Vector3Int chunkPosition)
    {
        for (int i = 0; i < Octaves.Length; i++)
        {
            if (chunkPosition.y * ChunkData.ChunkSize * ChunkData.VoxelScale > Octaves[i].Amplitude * 2)
            {
                return new ChunkData(chunkPosition, BlockType.Air);
            }
        }

        for (int i = 0; i < Octaves.Length; i++)
        {
            if (chunkPosition.y * ChunkData.ChunkSize * ChunkData.VoxelScale < Octaves[i].Amplitude * 2 * -1)
            {
                return new ChunkData(chunkPosition, BlockType.Stone);
            }
        }

        var blocks = new NativeArray<BlockType>(ChunkData.ChunkSize * ChunkData.ChunkSize * ChunkData.ChunkSize, Allocator.Persistent);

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
                        int index = localZ * ChunkData.ChunkSize * ChunkData.ChunkSize + localY * ChunkData.ChunkSize + localX;
                        blocks[index] = BlockType.Stone;
                    }

                }
            }
        }
        ChunkData chunkData = new ChunkData(blocks, chunkPosition);
        blocks.Dispose();

        return chunkData;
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
