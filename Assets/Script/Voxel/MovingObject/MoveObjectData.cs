using UnityEngine;


public class MoveObjectData
{
    public Vector3Int Size;
    public float VoxelSceil = 0.5f;

    public int CountActiveVoxel = 0;
    public BlockType[,,] Voxel;

    public MoveObjectData() { }
    public MoveObjectData(BlockType[,,] _Voxels, Vector3Int _Size)
    {
        Voxel = _Voxels;
        Size = _Size;
    }
    public Vector3Int offset; // смещение в вокселях от нижнего угла исходного массива

    public MoveObjectData(BlockType[,,] blocks, Vector3Int size, Vector3Int offset)
    {
        this.Voxel = blocks;
        this.Size = size;
        this.offset = offset;
    }
}
