using System.Collections.Generic;
using Unity.Collections;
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

    public OctreeNode Root;
    public Dictionary<NodeKey, OctreeNode> OctoTreeLinks;

    public ChunkData() { }

    public ChunkData(NativeArray<BlockType> voxels, Vector3Int chunkPosition)
    {
        ChunkPosition = chunkPosition;
        OctoTreeLinks = new Dictionary<NodeKey, OctreeNode>();
        Root = new OctreeNode(voxels, ChunkSize, Vector3Int.zero, OctoTreeLinks, ChunkPosition);
        CountActiveVoxels();
    }

    public ChunkData(Vector3Int chunkPosition, BlockType blockType)
    {
        ChunkPosition = chunkPosition;
        if(blockType != BlockType.Air)
        {
            ActiveVoxelCount = ChunkSize * ChunkSize * ChunkSize;
        }
        Root = new OctreeNode(ChunkSize, Vector3Int.zero, blockType, chunkPosition);
        OctoTreeLinks = new Dictionary<NodeKey, OctreeNode>();
        OctoTreeLinks.Add(new NodeKey(0, 0, 0, 32), Root);

    }
    public void CountActiveVoxels()
    {

        if (OctoTreeLinks == null || OctoTreeLinks.Count == 0)
        {
            ActiveVoxelCount = 0;
            return;
        }
        ActiveVoxelCount = 0;
        foreach (var lear in OctoTreeLinks.Values)
        {
            if (lear.blockType != BlockType.Air)
            {
                ActiveVoxelCount += lear.Size * lear.Size * lear.Size;
            }

        }
    }
}
