using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;

public class TreeCreater : MonoBehaviour
{
    BlockType[] Blocks;

    public int Size_X, Size_Y, Size_Z;
    public Vector3Int position;
    public ChunkManager chunkManager;


    /*public void GenerateTree()
    {
        int MedianX = Mathf.CeilToInt(Size_X/2);
        int MedianZ = Mathf.CeilToInt(Size_Z / 2);
        int MaxY = Mathf.CeilToInt(Size_Z * 0.75f);
        int countRay = 6;

        List<(Vector3 startRay, Vector3 endRay)> RayWood = new List<(Vector3 startRay, Vector3 endRay)>();
        Vector3 Start = new Vector3(MedianX, 0, MedianZ);
        Vector3 End = new Vector3(MedianX, MaxY, MedianZ);
        RayWood.Add((Start, End));


        Start = new Vector3(MedianX, 0, MedianZ);
        for(int i  = 0; i < countRay; i++)
        {
            Start = new Vector3(MedianX, MaxY/2.5f, MedianZ);
            End = new Vector3(MedianX + Random.Range(-1, 1) * MedianX*0.7f, MaxY, MedianZ + Random.Range(-1, 1) * MedianZ * 0.7f);
            RayWood.Add((Start, End));
        }

        foreach (var pos in RayWood) 
        {
            GenerateRay(pos.endRay, pos.startRay, (Size_X + Size_Y + Size_Z) / (3*9), BlockType.Wood);
        }

        foreach (var pos in RayWood)
        {
            GenerateRay(pos.endRay, pos.startRay, (Size_X + Size_Y + Size_Z) / (3*3) , BlockType.Leaves);
        }
    }*/


    void Create()
    {
        ChunkDataObject TreeData = ScriptableObject.CreateInstance<ChunkDataObject>();

        TreeData.Blocks = Blocks;
        TreeData.Size_X = Size_X;
        TreeData.Size_Y = Size_Y;
        TreeData.Size_Z = Size_Z;
        chunkManager.AddStructure(position, TreeData);
    }

    public void GenerateRay(Vector3 endRay, Vector3 startRay, float radius, BlockType blockType)
    {
        Blocks = new BlockType[Size_X * Size_Y * Size_Z];
        int index;
        bool[] IsIntersectionRay = IntersectionFigure.IsIntersectionRayAndAllBlocksOnStructure(Size_X, Size_Y, Size_Z, startRay, endRay, radius);
        for (int z =  0; z < Size_Z; z++)
        {
            for (int y = 0; y < Size_Y; y++)
            {
                for (int x = 0; x < Size_X; x++)
                {
                    index = x + y * Size_X + z * Size_X * Size_Y;
                    if (IsIntersectionRay[index])
                        Blocks[index] = blockType;
                }
            }
        }
        Create();

    }

   

}
