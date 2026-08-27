
using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider))]

public class ChankRenderer : MonoBehaviour
{


    [NonSerialized]
    public ChankData chankData = new ChankData();

    ChankData[,,] neighborsChankDatas = new ChankData[3, 3, 3];

    private List<Vector3> verticies = new List<Vector3>();
    private List<Vector2> uvs = new List<Vector2>();

    private List<int> triangles = new List<int>();
    Mesh chankMesh;

    // Кэшированные компоненты
    private MeshFilter meshFilter;
    private MeshRenderer meshRenderer;
    private MeshCollider meshCollider;
    private WorldChanks parentChunks;

    // Статические направления (без аллокаций)
    private static readonly Vector3Int Right = Vector3Int.right;
    private static readonly Vector3Int Left = Vector3Int.left;
    private static readonly Vector3Int Up = Vector3Int.up;
    private static readonly Vector3Int Down = Vector3Int.down;
    private static readonly Vector3Int Forward = Vector3Int.forward;
    private static readonly Vector3Int Back = Vector3Int.back;

    private void Awake()
    {
        chankMesh = new Mesh();
        meshFilter = GetComponent<MeshFilter>();
        meshRenderer = GetComponent<MeshRenderer>();
        meshCollider = GetComponent<MeshCollider>();
        parentChunks = GetComponentInParent<WorldChanks>();
    }
    private void Start()
    {
        CashChanks();
        SumCountVoxel();
        RenderingMesh();
    }
    private static readonly Vector3Int[] Directions = {
    new Vector3Int( 1, 0, 0), new Vector3Int(-1, 0, 0),
    new Vector3Int( 0, 1, 0), new Vector3Int( 0,-1, 0),
    new Vector3Int( 0, 0, 1), new Vector3Int( 0, 0,-1)
};
    private void CashChanks()
    {
        Vector3Int center = new Vector3Int(1, 1, 1);
        foreach (Vector3Int position in Directions)
        {
            Vector3Int localChankPosition = center + position;
            Vector3Int worldChankPosition = chankData.chankPosition + position;

            if (parentChunks.ChankDatas.TryGetValue(worldChankPosition, out ChankData newChankData))
            {
                neighborsChankDatas[localChankPosition.x, localChankPosition.y, localChankPosition.z] = newChankData;
            }
            else
            {
                neighborsChankDatas[localChankPosition.x, localChankPosition.y, localChankPosition.z] = null;
            }
        }
    }
    private void SumCountVoxel()
    {
        chankData.CountActiveVoxel = 0;
        for (int x = 0; x < ChankData.ChankSize; x++)
        {
            for (int y = 0; y < ChankData.ChankSize; y++)
            {
                for (int z = 0; z < ChankData.ChankSize; z++)
                {
                    if (chankData.Voxel[x, y, z] != BlockType.Air)
                        chankData.CountActiveVoxel += 1;
                }
            }
        }
    }
    public void RenderingMesh()
    {

        if (chankData.CountActiveVoxel <= 0)
        {
            meshRenderer.enabled = false;
            meshCollider.enabled = false;
            return;
        }


        chankMesh.Clear();
        verticies.Clear();
        triangles.Clear();
        uvs.Clear();


        for (int x = 0; x < ChankData.ChankSize; x++)
        {
            for (int y = 0; y < ChankData.ChankSize; y++)
            {
                for (int z = 0; z < ChankData.ChankSize; z++)
                {
                    GenerateVoxel(new Vector3Int(x, y, z));
                }
            }
        }

        chankMesh.vertices = verticies.ToArray();
        chankMesh.triangles = triangles.ToArray();
        chankMesh.uv = uvs.ToArray();

        chankMesh.Optimize();

        chankMesh.RecalculateBounds();
        chankMesh.RecalculateNormals();

        meshFilter.mesh = chankMesh;
        meshCollider.sharedMesh = chankMesh;

    }
    private void GenerateVoxel(Vector3Int position)
    {
        if (chankData.Voxel[position.x, position.y, position.z] == BlockType.Air) { return; }

        if (GetVoxelAtPosition(position + Right) == BlockType.Air) GenerateSideX_Right(position);
        if (GetVoxelAtPosition(position + Left) == BlockType.Air) GenerateSideX_Left(position);
        if (GetVoxelAtPosition(position + Up) == BlockType.Air) GenerateSideY_Up(position);
        if (GetVoxelAtPosition(position + Down) == BlockType.Air) GenerateSideY_Down(position);
        if (GetVoxelAtPosition(position + Forward) == BlockType.Air) GenerateSideZ_Forward(position);
        if (GetVoxelAtPosition(position + Back) == BlockType.Air) GenerateSideZ_Back(position);
    }
    private BlockType GetVoxelAtPosition(Vector3Int positionVoxel)
    {

        if (positionVoxel.x >= 0 && positionVoxel.x < ChankData.ChankSize &&
           positionVoxel.y >= 0 && positionVoxel.y < ChankData.ChankSize &&
           positionVoxel.z >= 0 && positionVoxel.z < ChankData.ChankSize)
        {
            return chankData.Voxel[positionVoxel.x, positionVoxel.y, positionVoxel.z];
        }
        else
        {
            Vector3Int newChankPosition = new Vector3Int(1, 1, 1);
            if (positionVoxel.x < 0)
            {
                newChankPosition.x--;
                positionVoxel.x += ChankData.ChankSize;
            }
            else if (positionVoxel.x >= ChankData.ChankSize)
            {
                newChankPosition.x++;
                positionVoxel.x -= ChankData.ChankSize;
            }
            else if (positionVoxel.y < 0)
            {
                newChankPosition.y--;
                positionVoxel.y += ChankData.ChankSize;
            }
            else if (positionVoxel.y >= ChankData.ChankSize)
            {
                newChankPosition.y++;
                positionVoxel.y -= ChankData.ChankSize;
            }
            else if (positionVoxel.z < 0)
            {
                newChankPosition.z--;
                positionVoxel.z += ChankData.ChankSize;

            }
            else if (positionVoxel.z >= ChankData.ChankSize)
            {
                newChankPosition.z++;
                positionVoxel.z -= ChankData.ChankSize;
            }

            if (neighborsChankDatas[newChankPosition.x, newChankPosition.y, newChankPosition.z] != null)
            {
                return neighborsChankDatas[newChankPosition.x, newChankPosition.y, newChankPosition.z].Voxel[positionVoxel.x, positionVoxel.y, positionVoxel.z];
            }
            return BlockType.Air;
        }
    }


    private void GenerateSideZ_Back(Vector3Int voxelPositint)
    {

        verticies.Add((new Vector3(0, 0, 0) + voxelPositint) * ChankData.VoxelSceil);
        verticies.Add((new Vector3(0, 1, 0) + voxelPositint) * ChankData.VoxelSceil);
        verticies.Add((new Vector3(1, 0, 0) + voxelPositint) * ChankData.VoxelSceil);
        verticies.Add((new Vector3(1, 1, 0) + voxelPositint) * ChankData.VoxelSceil);

        AddLastVerticiesTringls();
    }
    private void GenerateSideZ_Forward(Vector3Int voxelPositint)
    {

        verticies.Add((new Vector3(0, 0, 1) + voxelPositint) * ChankData.VoxelSceil);
        verticies.Add((new Vector3(1, 0, 1) + voxelPositint) * ChankData.VoxelSceil);
        verticies.Add((new Vector3(0, 1, 1) + voxelPositint) * ChankData.VoxelSceil);
        verticies.Add((new Vector3(1, 1, 1) + voxelPositint) * ChankData.VoxelSceil);
        AddLastVerticiesTringls();
    }

    private void GenerateSideX_Left(Vector3Int voxelPositint)
    {

        verticies.Add((new Vector3(0, 0, 0) + voxelPositint) * ChankData.VoxelSceil);
        verticies.Add((new Vector3(0, 0, 1) + voxelPositint) * ChankData.VoxelSceil);
        verticies.Add((new Vector3(0, 1, 0) + voxelPositint) * ChankData.VoxelSceil);
        verticies.Add((new Vector3(0, 1, 1) + voxelPositint) * ChankData.VoxelSceil);

        AddLastVerticiesTringls();
    }
    private void GenerateSideX_Right(Vector3Int voxelPositint)
    {
        verticies.Add((new Vector3(1, 0, 0) + voxelPositint) * ChankData.VoxelSceil);
        verticies.Add((new Vector3(1, 1, 0) + voxelPositint) * ChankData.VoxelSceil);
        verticies.Add((new Vector3(1, 0, 1) + voxelPositint) * ChankData.VoxelSceil);
        verticies.Add((new Vector3(1, 1, 1) + voxelPositint) * ChankData.VoxelSceil);

        AddLastVerticiesTringls();
    }

    private void GenerateSideY_Down(Vector3Int voxelPositint)
    {

        verticies.Add((new Vector3(0, 0, 0) + voxelPositint) * ChankData.VoxelSceil);
        verticies.Add((new Vector3(1, 0, 0) + voxelPositint) * ChankData.VoxelSceil);
        verticies.Add((new Vector3(0, 0, 1) + voxelPositint) * ChankData.VoxelSceil);
        verticies.Add((new Vector3(1, 0, 1) + voxelPositint) * ChankData.VoxelSceil);

        AddLastVerticiesTringls();
    }
    private void GenerateSideY_Up(Vector3Int voxelPositint)
    {
        verticies.Add((new Vector3(0, 1, 0) + voxelPositint) * ChankData.VoxelSceil);
        verticies.Add((new Vector3(0, 1, 1) + voxelPositint) * ChankData.VoxelSceil);
        verticies.Add((new Vector3(1, 1, 0) + voxelPositint) * ChankData.VoxelSceil);
        verticies.Add((new Vector3(1, 1, 1) + voxelPositint) * ChankData.VoxelSceil);

        AddLastVerticiesTringls();
    }
    private void AddLastVerticiesTringls()
    {

        uvs.Add(new Vector2(0, 0));
        uvs.Add(new Vector2(0, 1));
        uvs.Add(new Vector2(1, 0));
        uvs.Add(new Vector2(1, 1));


        int countVerticies = verticies.Count;
        triangles.Add(countVerticies - 4);
        triangles.Add(countVerticies - 3);
        triangles.Add(countVerticies - 2);

        triangles.Add(countVerticies - 3);
        triangles.Add(countVerticies - 1);
        triangles.Add(countVerticies - 2);
    }

    public List<Vector3> DeleteBlocks(Vector3 worldHitPoint, float worldRadius)
    {
        if (chankData.CountActiveVoxel <= 0) { return new List<Vector3>(); }
        Vector3 localPoint = transform.InverseTransformPoint(worldHitPoint);
        Vector3Int indexPoint = Vector3Int.CeilToInt(localPoint / ChankData.VoxelSceil);
        int radius = (int)(worldRadius / ChankData.VoxelSceil);

        List<Vector3> PositionWorldDelete = new List<Vector3>();
        float sqrRadius = radius * radius;

        int minX = Mathf.Max(0, indexPoint.x - radius);
        int maxX = Mathf.Min(ChankData.ChankSize - 1, indexPoint.x + radius);

        int minY = Mathf.Max(0, indexPoint.y - radius);
        int maxY = Mathf.Min(ChankData.ChankSize - 1, indexPoint.y + radius);

        int minZ = Mathf.Max(0, indexPoint.z - radius);
        int maxZ = Mathf.Min(ChankData.ChankSize - 1, indexPoint.z + radius);

        for (int x = minX; x <= maxX; x++)
        {
            for (int y = minY; y <= maxY; y++)
            {
                for (int z = minZ; z <= maxZ; z++)
                {
                    if (x < 0 || x >= ChankData.ChankSize ||
                        y < 0 || y >= ChankData.ChankSize ||
                        z < 0 || z >= ChankData.ChankSize)
                    {
                        continue;
                    }

                    int dx = x - indexPoint.x;
                    int dy = y - indexPoint.y;
                    int dz = z - indexPoint.z;

                    if (dx * dx + dy * dy + dz * dz <= sqrRadius)
                    {
                        if (chankData.Voxel[x, y, z] != BlockType.Air)
                        {
                            chankData.Voxel[x, y, z] = BlockType.Air;
                            chankData.CountActiveVoxel -= 1;
                            //PositionWorldDelete.Add(ConvertIndexToWorldCordinat(new Vector3(x, y, z)));

                        }

                    }

                }
            }
        }

        return PositionWorldDelete;
    }

}
