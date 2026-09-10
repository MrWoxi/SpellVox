using JetBrains.Annotations;
using System;
using UnityEngine;
using UnityEngine.Experimental.GlobalIllumination;

public class TireinGenerator : MonoBehaviour
{
    public float BaseHeight;
    public NoiseOctaveSetings[] Octaves;
    private BlockType[,,] clearChankVoxelData = new BlockType[ChankData.ChankSize, ChankData.ChankSize, ChankData.ChankSize];
    private BlockType[,,] fullChankVoxelData = new BlockType[ChankData.ChankSize, ChankData.ChankSize, ChankData.ChankSize];

    private void Start()
    {
        for (int x = 0; x < ChankData.ChankSize; x++)
            for (int y = 0; y < ChankData.ChankSize; y++)
                for (int z = 0; z < ChankData.ChankSize; z++)
                    clearChankVoxelData[x, y, z] = BlockType.Air;

        for (int x = 0; x < ChankData.ChankSize; x++)
            for (int y = 0; y < ChankData.ChankSize; y++)
                for (int z = 0; z < ChankData.ChankSize; z++)
                    fullChankVoxelData[x, y, z] = BlockType.Grass;
    }


    [Serializable]

    public class NoiseOctaveSetings
    {
        public FastNoiseLite.NoiseType NoiseType;
        public float Frequency = 0.2f;
        public float Amplitude = 1f;
    }
    private FastNoiseLite[] octaves;
    public void Awake()
    {
        octaves = new FastNoiseLite[Octaves.Length];
        for (int i = 0; i < Octaves.Length; i++)
        {
            octaves[i] = new FastNoiseLite();
            octaves[i].SetNoiseType(Octaves[i].NoiseType);
            octaves[i].SetFrequency(Octaves[i].Frequency);
        }

    }
    public BlockType[,,] DetachChankData(Vector3Int positionChank)
    {
        for(int i = 0;i < octaves.Length; i++)
        {
            if (positionChank.y * ChankData.ChankSize * ChankData.VoxelSceil > Octaves[i].Amplitude*2)
            {
                return clearChankVoxelData;

            }

        }
        BlockType[,,] chankVoxelData = new BlockType[ChankData.ChankSize, ChankData.ChankSize, ChankData.ChankSize];
        for (int localX = 0; localX < ChankData.ChankSize; localX++)
        {
            float worldX = ChankData.VoxelSceil*(positionChank.x * ChankData.ChankSize + localX);

            for (int localZ = 0; localZ < ChankData.ChankSize; localZ++)
            {
                float worldZ = ChankData.VoxelSceil * (positionChank.z * ChankData.ChankSize + localZ);

                float worldHeight = GetHeight(worldX, worldZ);


                for (int localY = 0; localY < ChankData.ChankSize; localY++)
                {
                    float worldY = ChankData.VoxelSceil * (positionChank.y * ChankData.ChankSize + localY);

                    if (worldY < worldHeight)
                    {
                        chankVoxelData[localX, localY, localZ] = BlockType.Grass;
                    }
                    else
                    {
                        chankVoxelData[localX, localY, localZ] = BlockType.Air;
                    }

                    if (worldY < -10)
                    {
                        chankVoxelData[localX, localY, localZ] = BlockType.Stoun;

                    }
                }
            }
        }
        return chankVoxelData;
    }

    private  float GetHeight(float worldX, float worldY)
    {
        float height = 0;
        for(int i = 0; i < Octaves.Length; i++)
        {
            float noise = octaves[i].GetNoise(worldX, worldY);
            height += noise * Octaves[i].Amplitude / 2; 
        }
        return height;
    }
}
