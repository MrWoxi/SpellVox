
using UnityEngine;

public class ChankData
{
    public const int ChankSize = 32;
    public const float VoxelSceil = 1f;
    public Vector3Int chankPosition;

    public static Vector3 ChankSizeVector = new Vector3(ChankData.ChankSize * ChankData.VoxelSceil, ChankData.ChankSize * ChankData.VoxelSceil, ChankData.ChankSize * ChankData.VoxelSceil);
    public int CountActiveVoxel = 0;
    public BlockType[,,] Voxel = new BlockType[ChankSize, ChankSize, ChankSize];

    public ChankData() { }
    public ChankData(BlockType[,,] voxels, Vector3Int Size, Vector3Int position)
    {
        Voxel = voxels;

    }
}
