
using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider))]

public class ChunkRenderer : MonoBehaviour
{


    [NonSerialized]
    public ChunkData chunkData = new ChunkData();

    ChunkData[,,] neighborChunkDatas = new ChunkData[3, 3, 3];

    private List<Vector3> vertices = new List<Vector3>();
    private List<Vector2> uvs = new List<Vector2>();

    private List<int> triangles = new List<int>();
    Mesh chunkMesh;

    // Кэшированные компоненты
    private MeshFilter meshFilter;
    private MeshRenderer meshRenderer;
    private MeshCollider meshCollider;
    private ChunkManager parentChunks;

    // Статические направления (без аллокаций)
    private static readonly Vector3Int Right = Vector3Int.right;
    private static readonly Vector3Int Left = Vector3Int.left;
    private static readonly Vector3Int Up = Vector3Int.up;
    private static readonly Vector3Int Down = Vector3Int.down;
    private static readonly Vector3Int Forward = Vector3Int.forward;
    private static readonly Vector3Int Back = Vector3Int.back;

    private void Awake()
    {
        chunkMesh = new Mesh();
        meshFilter = GetComponent<MeshFilter>();
        meshRenderer = GetComponent<MeshRenderer>();
        meshCollider = GetComponent<MeshCollider>();
        parentChunks = GetComponentInParent<ChunkManager>();
    }
    private void Start()
    {
        CacheNeighborChunks();
        CountActiveVoxels();
        RenderingMesh();
    }
    private static readonly Vector3Int[] Directions = {
    new Vector3Int( 1, 0, 0), new Vector3Int(-1, 0, 0),
    new Vector3Int( 0, 1, 0), new Vector3Int( 0,-1, 0),
    new Vector3Int( 0, 0, 1), new Vector3Int( 0, 0,-1)
};
    private void CacheNeighborChunks()
    {
        Vector3Int center = new Vector3Int(1, 1, 1);
        foreach (Vector3Int position in Directions)
        {
            Vector3Int neighborOffset = center + position;
            Vector3Int worldChunkPosition = chunkData.ChunkPosition + position;

            if (parentChunks.ChunkDatas.TryGetValue(worldChunkPosition, out ChunkData neighborChunkData))
            {
                neighborChunkDatas[neighborOffset.x, neighborOffset.y, neighborOffset.z] = neighborChunkData;
            }
            else
            {
                neighborChunkDatas[neighborOffset.x, neighborOffset.y, neighborOffset.z] = null;
            }
        }
    }
    private void CountActiveVoxels()
    {
        chunkData.ActiveVoxelCount = 0;
        for (int x = 0; x < ChunkData.ChunkSize; x++)
        {
            for (int y = 0; y < ChunkData.ChunkSize; y++)
            {
                for (int z = 0; z < ChunkData.ChunkSize; z++)
                {
                    if (chunkData.Voxels[x, y, z] != BlockType.Air)
                        chunkData.ActiveVoxelCount += 1;
                }
            }
        }
    }
    public void RenderingMesh()
    {

        if (chunkData.ActiveVoxelCount <= 0)
        {
            meshRenderer.enabled = false;
            meshCollider.enabled = false;
            return;
        }


        chunkMesh.Clear();
        vertices.Clear();
        triangles.Clear();
        uvs.Clear();


        for (int x = 0; x < ChunkData.ChunkSize; x++)
        {
            for (int y = 0; y < ChunkData.ChunkSize; y++)
            {
                for (int z = 0; z < ChunkData.ChunkSize; z++)
                {
                    GenerateVoxel(new Vector3Int(x, y, z));
                }
            }
        }

        chunkMesh.vertices = vertices.ToArray();
        chunkMesh.triangles = triangles.ToArray();
        chunkMesh.uv = uvs.ToArray();

        chunkMesh.Optimize();

        chunkMesh.RecalculateBounds();
        chunkMesh.RecalculateNormals();

        meshFilter.mesh = chunkMesh;
        meshCollider.sharedMesh = chunkMesh;

    }
    private void GenerateVoxel(Vector3Int position)
    {
        if (chunkData.Voxels[position.x, position.y, position.z] == BlockType.Air) { return; }

        if (GetVoxelAtPosition(position + Right) == BlockType.Air) GenerateSideX_Right(position);
        if (GetVoxelAtPosition(position + Left) == BlockType.Air) GenerateSideX_Left(position);
        if (GetVoxelAtPosition(position + Up) == BlockType.Air) GenerateSideY_Up(position);
        if (GetVoxelAtPosition(position + Down) == BlockType.Air) GenerateSideY_Down(position);
        if (GetVoxelAtPosition(position + Forward) == BlockType.Air) GenerateSideZ_Forward(position);
        if (GetVoxelAtPosition(position + Back) == BlockType.Air) GenerateSideZ_Back(position);
    }
    private BlockType GetVoxelAtPosition(Vector3Int voxelPosition)
    {

        if (voxelPosition.x >= 0 && voxelPosition.x < ChunkData.ChunkSize &&
           voxelPosition.y >= 0 && voxelPosition.y < ChunkData.ChunkSize &&
           voxelPosition.z >= 0 && voxelPosition.z < ChunkData.ChunkSize)
        {
            return chunkData.Voxels[voxelPosition.x, voxelPosition.y, voxelPosition.z];
        }
        else
        {
            Vector3Int neighborOffset = new Vector3Int(1, 1, 1);
            if (voxelPosition.x < 0)
            {
                neighborOffset.x--;
                voxelPosition.x += ChunkData.ChunkSize;
            }
            else if (voxelPosition.x >= ChunkData.ChunkSize)
            {
                neighborOffset.x++;
                voxelPosition.x -= ChunkData.ChunkSize;
            }
            else if (voxelPosition.y < 0)
            {
                neighborOffset.y--;
                voxelPosition.y += ChunkData.ChunkSize;
            }
            else if (voxelPosition.y >= ChunkData.ChunkSize)
            {
                neighborOffset.y++;
                voxelPosition.y -= ChunkData.ChunkSize;
            }
            else if (voxelPosition.z < 0)
            {
                neighborOffset.z--;
                voxelPosition.z += ChunkData.ChunkSize;

            }
            else if (voxelPosition.z >= ChunkData.ChunkSize)
            {
                neighborOffset.z++;
                voxelPosition.z -= ChunkData.ChunkSize;
            }

            if (neighborChunkDatas[neighborOffset.x, neighborOffset.y, neighborOffset.z] != null)
            {
                return neighborChunkDatas[neighborOffset.x, neighborOffset.y, neighborOffset.z].Voxels[voxelPosition.x, voxelPosition.y, voxelPosition.z];
            }
            return BlockType.Air;
        }
    }


    private void GenerateSideZ_Back(Vector3Int voxelPosition)
    {

        vertices.Add((new Vector3(0, 0, 0) + voxelPosition) * ChunkData.VoxelScale);
        vertices.Add((new Vector3(0, 1, 0) + voxelPosition) * ChunkData.VoxelScale);
        vertices.Add((new Vector3(1, 0, 0) + voxelPosition) * ChunkData.VoxelScale);
        vertices.Add((new Vector3(1, 1, 0) + voxelPosition) * ChunkData.VoxelScale);

        AddQuadTriangles();
    }
    private void GenerateSideZ_Forward(Vector3Int voxelPosition)
    {

        vertices.Add((new Vector3(0, 0, 1) + voxelPosition) * ChunkData.VoxelScale);
        vertices.Add((new Vector3(1, 0, 1) + voxelPosition) * ChunkData.VoxelScale);
        vertices.Add((new Vector3(0, 1, 1) + voxelPosition) * ChunkData.VoxelScale);
        vertices.Add((new Vector3(1, 1, 1) + voxelPosition) * ChunkData.VoxelScale);
        AddQuadTriangles();
    }

    private void GenerateSideX_Left(Vector3Int voxelPosition)
    {

        vertices.Add((new Vector3(0, 0, 0) + voxelPosition) * ChunkData.VoxelScale);
        vertices.Add((new Vector3(0, 0, 1) + voxelPosition) * ChunkData.VoxelScale);
        vertices.Add((new Vector3(0, 1, 0) + voxelPosition) * ChunkData.VoxelScale);
        vertices.Add((new Vector3(0, 1, 1) + voxelPosition) * ChunkData.VoxelScale);

        AddQuadTriangles();
    }
    private void GenerateSideX_Right(Vector3Int voxelPosition)
    {
        vertices.Add((new Vector3(1, 0, 0) + voxelPosition) * ChunkData.VoxelScale);
        vertices.Add((new Vector3(1, 1, 0) + voxelPosition) * ChunkData.VoxelScale);
        vertices.Add((new Vector3(1, 0, 1) + voxelPosition) * ChunkData.VoxelScale);
        vertices.Add((new Vector3(1, 1, 1) + voxelPosition) * ChunkData.VoxelScale);

        AddQuadTriangles();
    }

    private void GenerateSideY_Down(Vector3Int voxelPosition)
    {

        vertices.Add((new Vector3(0, 0, 0) + voxelPosition) * ChunkData.VoxelScale);
        vertices.Add((new Vector3(1, 0, 0) + voxelPosition) * ChunkData.VoxelScale);
        vertices.Add((new Vector3(0, 0, 1) + voxelPosition) * ChunkData.VoxelScale);
        vertices.Add((new Vector3(1, 0, 1) + voxelPosition) * ChunkData.VoxelScale);

        AddQuadTriangles();
    }
    private void GenerateSideY_Up(Vector3Int voxelPosition)
    {
        vertices.Add((new Vector3(0, 1, 0) + voxelPosition) * ChunkData.VoxelScale);
        vertices.Add((new Vector3(0, 1, 1) + voxelPosition) * ChunkData.VoxelScale);
        vertices.Add((new Vector3(1, 1, 0) + voxelPosition) * ChunkData.VoxelScale);
        vertices.Add((new Vector3(1, 1, 1) + voxelPosition) * ChunkData.VoxelScale);

        AddQuadTriangles();
    }
    private void AddQuadTriangles()
    {

        uvs.Add(new Vector2(0, 0));
        uvs.Add(new Vector2(0, 1));
        uvs.Add(new Vector2(1, 0));
        uvs.Add(new Vector2(1, 1));


        int vertexCount = vertices.Count;
        triangles.Add(vertexCount - 4);
        triangles.Add(vertexCount - 3);
        triangles.Add(vertexCount - 2);

        triangles.Add(vertexCount - 3);
        triangles.Add(vertexCount - 1);
        triangles.Add(vertexCount - 2);
    }

    public List<Vector3> DeleteBlocks(Vector3 worldHitPoint, float worldRadius)
    {
        if (chunkData.ActiveVoxelCount <= 0) { return new List<Vector3>(); }
        Vector3 localPoint = transform.InverseTransformPoint(worldHitPoint);
        Vector3Int centerVoxelIndex = Vector3Int.CeilToInt(localPoint / ChunkData.VoxelScale);
        int radius = (int)(worldRadius / ChunkData.VoxelScale);

        List<Vector3> deletedVoxelWorldPositions = new List<Vector3>();
        float sqrRadius = radius * radius;

        int minX = Mathf.Max(0, centerVoxelIndex.x - radius);
        int maxX = Mathf.Min(ChunkData.ChunkSize - 1, centerVoxelIndex.x + radius);

        int minY = Mathf.Max(0, centerVoxelIndex.y - radius);
        int maxY = Mathf.Min(ChunkData.ChunkSize - 1, centerVoxelIndex.y + radius);

        int minZ = Mathf.Max(0, centerVoxelIndex.z - radius);
        int maxZ = Mathf.Min(ChunkData.ChunkSize - 1, centerVoxelIndex.z + radius);

        for (int x = minX; x <= maxX; x++)
        {
            for (int y = minY; y <= maxY; y++)
            {
                for (int z = minZ; z <= maxZ; z++)
                {
                    if (x < 0 || x >= ChunkData.ChunkSize ||
                        y < 0 || y >= ChunkData.ChunkSize ||
                        z < 0 || z >= ChunkData.ChunkSize)
                    {
                        continue;
                    }

                    int dx = x - centerVoxelIndex.x;
                    int dy = y - centerVoxelIndex.y;
                    int dz = z - centerVoxelIndex.z;

                    if (dx * dx + dy * dy + dz * dz <= sqrRadius)
                    {
                        if (chunkData.Voxels[x, y, z] != BlockType.Air)
                        {
                            chunkData.Voxels[x, y, z] = BlockType.Air;
                            chunkData.ActiveVoxelCount -= 1;
                            //deletedVoxelWorldPositions.Add(ConvertIndexToWorldCoordinat(new Vector3(x, y, z)));

                        }

                    }

                }
            }
        }

        return deletedVoxelWorldPositions;
    }

}
