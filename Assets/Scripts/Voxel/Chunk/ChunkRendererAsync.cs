using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Rendering;
using static UnityEditor.Recorder.OutputPath;
using static UnityEditor.Searcher.SearcherWindow.Alignment;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider))]
public class ChunkRendererAsync : MonoBehaviour
{
    private static readonly SemaphoreSlim _semaphore = new SemaphoreSlim(Environment.ProcessorCount);

    [NonSerialized]
    public ChunkData chunkData = new ChunkData();

    ChunkData[,,] neighborChunkDatas = new ChunkData[3, 3, 3];

    Mesh chunkMesh;


    private MeshFilter meshFilter;
    private MeshRenderer meshRenderer;
    private MeshCollider meshCollider;
    private ChunkManager parentChunks;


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
        if (chunkData.Voxels == null)
        {
            chunkData.ActiveVoxelCount = 0;
            return;
        }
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
        if (chunkData.ActiveVoxelCount == 0)
        {
            chunkData.Voxels = null;
        }
    }



    public async Task RenderingMeshAsync()
    {
        if (chunkData.Voxels == null)
        {
            return;
        }
        CacheNeighborChunks();
        await _semaphore.WaitAsync();
        try
        {
            ChunkMeshData data = await Task.Run(() => GenerateMeshData());
            ApplyMeshData(data);
        }
        finally
        {
            _semaphore.Release();
        }

    }
    private ChunkMeshData GenerateMeshData()
    {

        List<Vector3> uv3s = new List<Vector3>();
        var verts = new List<Vector3>();
        var tris = new List<int>();
        var uvs = new List<Vector2>();
        int activeVoxels = 0;

        if (chunkData.Voxels == null)
        {
            return new ChunkMeshData();
        }


        foreach (var leaf in chunkData.OctoTreeLinks.Values)
        {
            if (leaf.blockType == BlockType.Air) continue;

            activeVoxels++;

            if (leaf.Position.x + leaf.Size < ChunkData.ChunkSize)
            {
                var FindLeafsRight = leaf.FindLeafsRight(chunkData.OctoTreeLinks, chunkData.ChunkPosition);
                if (FindLeafsRight.Length > 0) { GenerateSideRight(FindLeafsRight, leaf, verts, tris, uvs, uv3s); }
            }
            else
            {
                Vector3Int positionNeaborn = Vector3Int.one + Vector3Int.right;
                var dataNeighbor = neighborChunkDatas[positionNeaborn.x, positionNeaborn.y, positionNeaborn.z];
                if (dataNeighbor != null)
                {
                    var FindLeafsRight = leaf.FindLeafsRight(dataNeighbor.OctoTreeLinks, dataNeighbor.ChunkPosition);
                    if (FindLeafsRight.Length > 0) { GenerateSideRight(FindLeafsRight, leaf, verts, tris, uvs, uv3s); }
                }
            }

            if (leaf.Position.x > 0)
            {
                var FindLeafsLeft = leaf.FindLeafsLeft(chunkData.OctoTreeLinks, chunkData.ChunkPosition);
                if (FindLeafsLeft.Length > 0) { GenerateSideLeft(FindLeafsLeft, leaf, verts, tris, uvs, uv3s); }
            }
            else
            {
                Vector3Int positionNeaborn = Vector3Int.one + Vector3Int.left;
                var dataNeighbor = neighborChunkDatas[positionNeaborn.x, positionNeaborn.y, positionNeaborn.z];
                if (dataNeighbor != null)
                {
                    var FindLeafsLeft = leaf.FindLeafsLeft(dataNeighbor.OctoTreeLinks, dataNeighbor.ChunkPosition);
                    if (FindLeafsLeft.Length > 0) { GenerateSideLeft(FindLeafsLeft, leaf, verts, tris, uvs, uv3s); }
                }
            }

            if (leaf.Position.y + leaf.Size < ChunkData.ChunkSize)
            {
                var FindLeafsUp = leaf.FindLeafsUp(chunkData.OctoTreeLinks, chunkData.ChunkPosition);
                if (FindLeafsUp.Length > 0) { GenerateSideUp(FindLeafsUp, leaf, verts, tris, uvs, uv3s); }
            }
            else
            {
                Vector3Int positionNeaborn = Vector3Int.one + Vector3Int.up;
                var dataNeighbor = neighborChunkDatas[positionNeaborn.x, positionNeaborn.y, positionNeaborn.z];

                if (dataNeighbor != null)
                {
                    var FindLeafsUp = leaf.FindLeafsUp(dataNeighbor.OctoTreeLinks, dataNeighbor.ChunkPosition);
                    if (FindLeafsUp.Length > 0) { GenerateSideUp(FindLeafsUp, leaf, verts, tris, uvs, uv3s); }
                }
            }

            if (leaf.Position.y > 0)
            {
                var FindLeafsDown = leaf.FindLeafsDown(chunkData.OctoTreeLinks, chunkData.ChunkPosition);
                if (FindLeafsDown.Length > 0) { GenerateSideDown(FindLeafsDown, leaf, verts, tris, uvs, uv3s); }
            }
            else
            {
                Vector3Int positionNeaborn = Vector3Int.one + Vector3Int.down;
                var dataNeighbor = neighborChunkDatas[positionNeaborn.x, positionNeaborn.y, positionNeaborn.z];
                if (dataNeighbor != null)
                {
                    var FindLeafsDown = leaf.FindLeafsDown(dataNeighbor.OctoTreeLinks, dataNeighbor.ChunkPosition);
                    if (FindLeafsDown.Length > 0) { GenerateSideDown(FindLeafsDown, leaf, verts, tris, uvs, uv3s); }
                }
            }

            if (leaf.Position.z + leaf.Size < ChunkData.ChunkSize)
            {
                var FindLeafsForward = leaf.FindLeafsForward(chunkData.OctoTreeLinks, chunkData.ChunkPosition);
                if (FindLeafsForward.Length > 0) { GenerateSideForward(FindLeafsForward, leaf, verts, tris, uvs, uv3s); }
            }
            else
            {
                Vector3Int positionNeaborn = Vector3Int.one + Vector3Int.forward;
                var dataNeighbor = neighborChunkDatas[positionNeaborn.x, positionNeaborn.y, positionNeaborn.z];
                if (dataNeighbor != null)
                {
                    var FindLeafsForward = leaf.FindLeafsForward(dataNeighbor.OctoTreeLinks, dataNeighbor.ChunkPosition);
                    if (FindLeafsForward.Length > 0) { GenerateSideForward(FindLeafsForward, leaf, verts, tris, uvs, uv3s); }
                }
            }

            if (leaf.Position.z > 0)
            {
                var FindLeafsBack = leaf.FindLeafsBack(chunkData.OctoTreeLinks, chunkData.ChunkPosition);
                if (FindLeafsBack.Length > 0) { GenerateSideBack(FindLeafsBack, leaf, verts, tris, uvs, uv3s); }
            }
            else
            {
                Vector3Int positionNeaborn = Vector3Int.one + Vector3Int.back;
                var dataNeighbor = neighborChunkDatas[positionNeaborn.x, positionNeaborn.y, positionNeaborn.z];
                if (dataNeighbor != null)
                {
                    var FindLeafsBack = leaf.FindLeafsBack(dataNeighbor.OctoTreeLinks, dataNeighbor.ChunkPosition);
                    if (FindLeafsBack.Length > 0) { GenerateSideBack(FindLeafsBack, leaf, verts, tris, uvs, uv3s); }
                }
            }
        }
        ChunkMeshData chunkMeshData = new ChunkMeshData();
        chunkMeshData.Vertices = verts.ToArray();
        chunkMeshData.Triangles = tris.ToArray();
        chunkMeshData.UVs = uvs.ToArray();
        chunkMeshData.ActiveVoxelCount = activeVoxels;
        chunkMeshData.UV3s = uv3s.ToArray();

        return chunkMeshData;
    }

    public void DisableChunk()
    {
        meshRenderer.enabled = false;
        meshCollider.enabled = false;
    }
    public void EnableChunk()
    {
        meshRenderer.enabled = true;
        meshCollider.enabled = true;
    }
    private void ApplyMeshData(ChunkMeshData data)
    {
        if (chunkData.Voxels == null)
        {
            DisableChunk();
            return;
        }

        if (data.ActiveVoxelCount <= 0 || data.Triangles.Length <= 0)
        {
            DisableChunk();
            return;
        }

        meshRenderer.enabled = true;
        meshCollider.enabled = true;

        chunkMesh.Clear();
        chunkMesh.vertices = data.Vertices;
        chunkMesh.triangles = data.Triangles;
        chunkMesh.uv = data.UVs;
        chunkMesh.SetUVs(2, data.UV3s);
        chunkMesh.RecalculateNormals();
        chunkMesh.bounds = new Bounds(
            ChunkData.ChunkSizeVector / 2,
            ChunkData.ChunkSizeVector
            );
        meshCollider.sharedMesh = chunkMesh;
        meshFilter.mesh = chunkMesh;

    }








    public async Task DeleteBlocksAsync(Vector3 worldHitPoint, float worldRadius)
    {
        if (chunkData.Voxels == null)
        {
            return;
        }
        Vector3 localPoint = transform.InverseTransformPoint(worldHitPoint);
        await _semaphore.WaitAsync();
        try
        {
            BlockType[,,] returnVoxel = await Task.Run(() =>
        {
            BlockType[,,] returnVoxel = new BlockType[ChunkData.ChunkSize, ChunkData.ChunkSize, ChunkData.ChunkSize];


            Vector3Int centerVoxelIndex = Vector3Int.FloorToInt(localPoint / ChunkData.VoxelScale);
            int radius = Mathf.CeilToInt(worldRadius / ChunkData.VoxelScale);

            float sqrRadius = radius * radius;


            int minX = Mathf.Max(0, centerVoxelIndex.x - radius);
            int maxX = Mathf.Min(ChunkData.ChunkSize - 1, centerVoxelIndex.x + radius);

            int minY = Mathf.Max(0, centerVoxelIndex.y - radius);
            int maxY = Mathf.Min(ChunkData.ChunkSize - 1, centerVoxelIndex.y + radius);

            int minZ = Mathf.Max(0, centerVoxelIndex.z - radius);
            int maxZ = Mathf.Min(ChunkData.ChunkSize - 1, centerVoxelIndex.z + radius);

            int deleted = 0;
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
                                returnVoxel[x, y, z] = chunkData.Voxels[x, y, z];
                                chunkData.Voxels[x, y, z] = BlockType.Air;
                                deleted++;

                            }

                        }

                    }
                }
            }
            chunkData.ActiveVoxelCount -= deleted;
            return returnVoxel;
        });
            return;
        }
        finally
        {
            _semaphore.Release();
        }
    }
    public async void DeleteBlocksAsyncRandom(Vector3 worldHitPoint, float worldRadius, int min, int max)
    {
        if (chunkData.Voxels == null)
        {
            return;
        }
        Dictionary<Vector3, BlockType> returnVoxel = new Dictionary<Vector3, BlockType>();
        Vector3 localPoint = transform.InverseTransformPoint(worldHitPoint);
        Vector3Int chunkSize = new Vector3Int(ChunkData.ChunkSize, ChunkData.ChunkSize, ChunkData.ChunkSize);
        System.Random random = new System.Random();
        await Task.Run(() =>
        {
            Vector3Int centerVoxelIndex = Vector3Int.CeilToInt(localPoint / ChunkData.VoxelScale);
            int radius = (int)(worldRadius / ChunkData.VoxelScale);

            List<Vector3> deletedVoxelWorldPositions = new List<Vector3>();
            float sqrRadius = radius * radius;

            int min = Mathf.Max(0, centerVoxelIndex.x - radius);
            int max = Mathf.Min(ChunkData.ChunkSize - 1, centerVoxelIndex.x + radius);



            for (int x = max; x <= max; x++)
            {
                for (int y = max; y <= max; y++)
                {
                    for (int z = max; z <= max; z++)
                    {
                        if (x < 0 || x >= ChunkData.ChunkSize ||
                            y < 0 || y >= ChunkData.ChunkSize ||
                            z < 0 || z >= ChunkData.ChunkSize)
                        {
                            continue;
                        }

                        int dx = x - centerVoxelIndex.x + random.Next(min, max);
                        int dy = y - centerVoxelIndex.y + random.Next(min, max);
                        int dz = z - centerVoxelIndex.z + random.Next(min, max);

                        if (dx * dx + dy * dy + dz * dz <= sqrRadius)
                        {
                            if (chunkData.Voxels[x, y, z] != BlockType.Air)
                            {
                                Vector3 voxelPosition = localPoint + new Vector3(x, y, z) * ChunkData.VoxelScale;
                                returnVoxel[voxelPosition] = chunkData.Voxels[x, y, z];
                                chunkData.Voxels[x, y, z] = BlockType.Air;
                                chunkData.ActiveVoxelCount -= 1;
                                //deletedVoxelWorldPositions.Add(ConvertIndexToWorldCoordinat(new Vector3(x, y, z)));

                            }

                        }

                    }
                }
            }

        });
    }
    public async Task BuildBlocksAsync(Vector3 worldHitPoint, float worldRadius)
    {
        if (chunkData.Voxels == null)
        {
            chunkData.Voxels = new BlockType[ChunkData.ChunkSize, ChunkData.ChunkSize, ChunkData.ChunkSize];
        }

        Vector3 localPoint = transform.InverseTransformPoint(worldHitPoint);
        await _semaphore.WaitAsync();
        try
        {
            BlockType[,,] returnVoxel = await Task.Run(() =>
            {
                BlockType[,,] returnVoxel = new BlockType[ChunkData.ChunkSize, ChunkData.ChunkSize, ChunkData.ChunkSize];

                Vector3Int centerVoxelIndex = Vector3Int.FloorToInt(localPoint / ChunkData.VoxelScale);
                int radius = Mathf.CeilToInt(worldRadius / ChunkData.VoxelScale);

                float sqrRadius = radius * radius;


                int minX = Mathf.Max(0, centerVoxelIndex.x - radius);
                int maxX = Mathf.Min(ChunkData.ChunkSize - 1, centerVoxelIndex.x + radius);

                int minY = Mathf.Max(0, centerVoxelIndex.y - radius);
                int maxY = Mathf.Min(ChunkData.ChunkSize - 1, centerVoxelIndex.y + radius);

                int minZ = Mathf.Max(0, centerVoxelIndex.z - radius);
                int maxZ = Mathf.Min(ChunkData.ChunkSize - 1, centerVoxelIndex.z + radius);

                int deleted = 0;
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
                                if (chunkData.Voxels[x, y, z] == BlockType.Air)
                                {
                                    Vector3 voxelPosition = localPoint + new Vector3(x, y, z) * ChunkData.VoxelScale;
                                    chunkData.Voxels[x, y, z] = BlockType.Stone;
                                    chunkData.ActiveVoxelCount += 1;
                                }

                            }

                        }
                    }
                }
                chunkData.ActiveVoxelCount -= deleted;
                return returnVoxel;
            });
            return;
        }
        finally
        {
            _semaphore.Release();
        }
    }


    private void GenerateSideRight(OctreeNode[] octreeNodes, OctreeNode target, List<Vector3> verts, List<int> tris, List<Vector2> uvs, List<Vector3> uv3s)
    {


        foreach (OctreeNode node in octreeNodes)
        {
            if (node.blockType == BlockType.Air || node.blockType == null)
            {
                if (node.Size < target.Size)
                {
                    verts.Add((new Vector3(0, 0, 0) * node.Size + GetItogPositionBig(node, target)) * ChunkData.VoxelScale);
                    verts.Add((new Vector3(0, 1, 0) * node.Size + GetItogPositionBig(node, target)) * ChunkData.VoxelScale);
                    verts.Add((new Vector3(0, 0, 1) * node.Size + GetItogPositionBig(node, target)) * ChunkData.VoxelScale);
                    verts.Add((new Vector3(0, 1, 1) * node.Size + GetItogPositionBig(node, target)) * ChunkData.VoxelScale);
                }
                else
                {
                    verts.Add((new Vector3(1, 0, 0) * target.Size + GetItogPositionSmall(node, target, Vector3Int.right)) * ChunkData.VoxelScale);
                    verts.Add((new Vector3(1, 1, 0) * target.Size + GetItogPositionSmall(node, target, Vector3Int.right)) * ChunkData.VoxelScale);
                    verts.Add((new Vector3(1, 0, 1) * target.Size + GetItogPositionSmall(node, target, Vector3Int.right)) * ChunkData.VoxelScale);
                    verts.Add((new Vector3(1, 1, 1) * target.Size + GetItogPositionSmall(node, target, Vector3Int.right)) * ChunkData.VoxelScale);
                }

                AddQuadTriangles(verts, tris, uvs);
            }
        }
    }
    private void GenerateSideLeft(OctreeNode[] octreeNodes, OctreeNode target, List<Vector3> verts, List<int> tris, List<Vector2> uvs, List<Vector3> uv3s)
    {


        foreach (OctreeNode node in octreeNodes)
        {
            if (node.blockType == BlockType.Air || node.blockType == null)
            {
                if (node.Size < target.Size)
                {
                    verts.Add((new Vector3(1, 0, 0) * node.Size + GetItogPositionBig(node, target)) * ChunkData.VoxelScale);
                    verts.Add((new Vector3(1, 0, 1) * node.Size + GetItogPositionBig(node, target)) * ChunkData.VoxelScale);
                    verts.Add((new Vector3(1, 1, 0) * node.Size + GetItogPositionBig(node, target)) * ChunkData.VoxelScale);
                    verts.Add((new Vector3(1, 1, 1) * node.Size + GetItogPositionBig(node, target)) * ChunkData.VoxelScale);
                }
                else
                {
                    verts.Add((new Vector3(0, 0, 0) * target.Size + GetItogPositionSmall(node, target, Vector3Int.zero)) * ChunkData.VoxelScale);
                    verts.Add((new Vector3(0, 0, 1) * target.Size + GetItogPositionSmall(node, target, Vector3Int.zero)) * ChunkData.VoxelScale);
                    verts.Add((new Vector3(0, 1, 0) * target.Size + GetItogPositionSmall(node, target, Vector3Int.zero)) * ChunkData.VoxelScale);
                    verts.Add((new Vector3(0, 1, 1) * target.Size + GetItogPositionSmall(node, target, Vector3Int.zero)) * ChunkData.VoxelScale);
                }
                AddQuadTriangles(verts, tris, uvs);
            }
        }
    }
    private void GenerateSideUp(OctreeNode[] octreeNodes, OctreeNode target, List<Vector3> verts, List<int> tris, List<Vector2> uvs, List<Vector3> uv3s)
    {



        foreach (OctreeNode node in octreeNodes)
        {
             if (node.blockType == BlockType.Air || node.blockType == null)
            {
                if (node.Size < target.Size)
                {
                    verts.Add((new Vector3(0, 0, 0) * node.Size + GetItogPositionBig(node, target)) * ChunkData.VoxelScale);
                    verts.Add((new Vector3(0, 0, 1) * node.Size + GetItogPositionBig(node, target)) * ChunkData.VoxelScale);
                    verts.Add((new Vector3(1, 0, 0) * node.Size + GetItogPositionBig(node, target)) * ChunkData.VoxelScale);
                    verts.Add((new Vector3(1, 0, 1) * node.Size + GetItogPositionBig(node, target)) * ChunkData.VoxelScale);
                }
                else
                {
                    verts.Add((new Vector3(0, 1, 0) * target.Size + GetItogPositionSmall(node, target, Vector3Int.up)) * ChunkData.VoxelScale);
                    verts.Add((new Vector3(0, 1, 1) * target.Size + GetItogPositionSmall(node, target, Vector3Int.up)) * ChunkData.VoxelScale);
                    verts.Add((new Vector3(1, 1, 0) * target.Size + GetItogPositionSmall(node, target, Vector3Int.up)) * ChunkData.VoxelScale);
                    verts.Add((new Vector3(1, 1, 1) * target.Size + GetItogPositionSmall(node, target, Vector3Int.up)) * ChunkData.VoxelScale);
                }
                AddQuadTriangles(verts, tris, uvs);
            }
        }
    }
    private void GenerateSideDown(OctreeNode[] octreeNodes, OctreeNode target, List<Vector3> verts, List<int> tris, List<Vector2> uvs, List<Vector3> uv3s)
    {


        foreach (OctreeNode node in octreeNodes)
        {
            if (node.blockType == BlockType.Air || node.blockType == null)
            {
                if (node.Size < target.Size)
                {
                    verts.Add((new Vector3(0, 1, 0) * node.Size + GetItogPositionBig(node, target)) * ChunkData.VoxelScale);
                    verts.Add((new Vector3(1, 1, 0) * node.Size + GetItogPositionBig(node, target)) * ChunkData.VoxelScale);
                    verts.Add((new Vector3(0, 1, 1) * node.Size + GetItogPositionBig(node, target)) * ChunkData.VoxelScale);
                    verts.Add((new Vector3(1, 1, 1) * node.Size + GetItogPositionBig(node, target)) * ChunkData.VoxelScale);
                }
                else
                {
                    verts.Add((new Vector3(0, 0, 0) * target.Size + GetItogPositionSmall(node, target, Vector3Int.zero)) * ChunkData.VoxelScale);
                    verts.Add((new Vector3(1, 0, 0) * target.Size + GetItogPositionSmall(node, target, Vector3Int.zero)) * ChunkData.VoxelScale);
                    verts.Add((new Vector3(0, 0, 1) * target.Size + GetItogPositionSmall(node, target, Vector3Int.zero)) * ChunkData.VoxelScale);
                    verts.Add((new Vector3(1, 0, 1) * target.Size + GetItogPositionSmall(node, target, Vector3Int.zero)) * ChunkData.VoxelScale);
                }
                AddQuadTriangles(verts, tris, uvs);
            }
        }
    }
    private void GenerateSideForward(OctreeNode[] octreeNodes, OctreeNode target, List<Vector3> verts, List<int> tris, List<Vector2> uvs, List<Vector3> uv3s)
    {


        foreach (OctreeNode node in octreeNodes)
        {
            if (node.blockType == BlockType.Air || node.blockType == null)
            {
                if (node.Size < target.Size)
                {
                    verts.Add((new Vector3(0, 0, 0) * node.Size + GetItogPositionBig(node, target)) * ChunkData.VoxelScale);
                    verts.Add((new Vector3(1, 0, 0) * node.Size + GetItogPositionBig(node, target)) * ChunkData.VoxelScale);
                    verts.Add((new Vector3(0, 1, 0) * node.Size + GetItogPositionBig(node, target)) * ChunkData.VoxelScale);
                    verts.Add((new Vector3(1, 1, 0) * node.Size + GetItogPositionBig(node, target)) * ChunkData.VoxelScale);
                }
                else
                {
                    verts.Add((new Vector3(0, 0, 1) * target.Size + GetItogPositionSmall(node, target, Vector3Int.forward)) * ChunkData.VoxelScale);
                    verts.Add((new Vector3(1, 0, 1) * target.Size + GetItogPositionSmall(node, target, Vector3Int.forward)) * ChunkData.VoxelScale);
                    verts.Add((new Vector3(0, 1, 1) * target.Size + GetItogPositionSmall(node, target, Vector3Int.forward)) * ChunkData.VoxelScale);
                    verts.Add((new Vector3(1, 1, 1) * target.Size + GetItogPositionSmall(node, target, Vector3Int.forward)) * ChunkData.VoxelScale);
                }
                AddQuadTriangles(verts, tris, uvs);
            }
        }
    }
    private void GenerateSideBack(OctreeNode[] octreeNodes, OctreeNode target, List<Vector3> verts, List<int> tris, List<Vector2> uvs, List<Vector3> uv3s)
    {

        foreach (OctreeNode node in octreeNodes)
        {
            if (node.blockType == BlockType.Air || node.blockType == null)
            {
                if (node.Size < target.Size)
                {
                    verts.Add((new Vector3(0, 0, 1) * node.Size + GetItogPositionBig(node, target)) * ChunkData.VoxelScale);
                    verts.Add((new Vector3(0, 1, 1) * node.Size + GetItogPositionBig(node, target)) * ChunkData.VoxelScale);
                    verts.Add((new Vector3(1, 0, 1) * node.Size + GetItogPositionBig(node, target)) * ChunkData.VoxelScale);
                    verts.Add((new Vector3(1, 1, 1) * node.Size + GetItogPositionBig(node, target)) * ChunkData.VoxelScale);
                }
                else
                {
                    verts.Add((new Vector3(0, 0, 0) * target.Size + GetItogPositionSmall(node, target, Vector3Int.zero)) * ChunkData.VoxelScale);
                    verts.Add((new Vector3(0, 1, 0) * target.Size + GetItogPositionSmall(node, target, Vector3Int.zero)) * ChunkData.VoxelScale);
                    verts.Add((new Vector3(1, 0, 0) * target.Size + GetItogPositionSmall(node, target, Vector3Int.zero)) * ChunkData.VoxelScale);
                    verts.Add((new Vector3(1, 1, 0) * target.Size + GetItogPositionSmall(node, target, Vector3Int.zero)) * ChunkData.VoxelScale);
                }
                AddQuadTriangles(verts, tris, uvs);
            }
        }
    }
    private Vector3Int GetItogPositionBig(OctreeNode node, OctreeNode target)
    {

        return node.Position + (node.ChunkPosition - target.ChunkPosition) * ChunkData.ChunkSize;
    }

    private Vector3Int GetItogPositionSmall(OctreeNode node, OctreeNode target, Vector3Int axis)
    {
        return target.Position;
    }
    private void AddQuadTriangles(List<Vector3> verts, List<int> tris, List<Vector2> uvs)
    {

        uvs.Add(new Vector2(0, 0));
        uvs.Add(new Vector2(0, 1));
        uvs.Add(new Vector2(1, 0));
        uvs.Add(new Vector2(1, 1));


        int vertexCount = verts.Count;
        tris.Add(vertexCount - 4);
        tris.Add(vertexCount - 3);
        tris.Add(vertexCount - 2);

        tris.Add(vertexCount - 3);
        tris.Add(vertexCount - 1);
        tris.Add(vertexCount - 2);
    }
    public bool Drawing = true;
    public int MaxDepth = 5;
    
    
    private void OnDrawGizmos()
    {
        if (chunkData.ChunkPosition != Vector3Int.zero) return;
        if (chunkData?.OctoTreeLinks == null) return;
        DrawLeaves(chunkData.OctoTreeLinks.Values);
    }

    private void DrawLeaves(IEnumerable<OctreeNode> leaves)
    {
        foreach (var leaf in leaves)
        {


            Gizmos.color = GetColorFor(leaf.blockType);

            Vector3 center = (Vector3)leaf.Position + Vector3.one * (leaf.Size / 2f);
            Gizmos.DrawWireCube(center * ChunkData.VoxelScale, Vector3.one * leaf.Size * ChunkData.VoxelScale);
        }
    }

    private Color GetColorFor(BlockType t)
    {
        return t switch
        {
            BlockType.Grass => Color.green,
            BlockType.Stone => Color.gray,
            BlockType.Air => Color.gray,
            _ => Color.white,
        };
    }
}
