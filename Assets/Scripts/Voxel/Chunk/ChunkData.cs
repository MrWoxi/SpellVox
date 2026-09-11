using UnityEngine;

public class ChunkData
{
    public const int ChunkSize = 32;
    public const float VoxelScale = 1f;

    public static readonly Vector3 ChunkSizeVector = new Vector3(
        ChunkSize * VoxelScale,
        ChunkSize * VoxelScale,
        ChunkSize * VoxelScale);

    public Vector3Int ChunkPosition;
    public int ActiveVoxelCount = 0;
    public BlockType[,,] Voxels = null;

    public ChunkData() { }

    public ChunkData(BlockType[,,] voxels, Vector3Int chunkPosition)
    {
        Voxels = voxels;
        ChunkPosition = chunkPosition;
    }
}
