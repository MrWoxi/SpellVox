using UnityEngine;

public class ChunkData
{
    public const int ChunkSize = 32;
    public const int CountBloks = ChunkSize * ChunkSize * ChunkSize;

    public static readonly Vector3 ChunkSizeVector = Vector3.one * ChunkSize;

    public Vector3Int ChunkPosition;
    public int ActiveBlockCount = 0;
    public BlockType[] Blocks = null;


    public ChunkData() { }

    public ChunkData(BlockType[] _Blocks, Vector3Int _ChunkPosition)
    {
        Blocks = _Blocks;
        ChunkPosition = _ChunkPosition;
    }


}
