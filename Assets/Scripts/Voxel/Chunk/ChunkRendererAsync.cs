using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using static UnityEditor.Recorder.OutputPath;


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
        chunkData.CountActiveVoxels();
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




    public async Task RenderingMeshAsync()
    {

        if (chunkData.OctoTreeLinks == null || chunkData.OctoTreeLinks.Count == 0)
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

        if (chunkData.Root == null)
        {
            return new ChunkMeshData();
        }


        foreach (var leaf in chunkData.OctoTreeLinks.Values)
        {
            if (leaf.blockType == BlockType.Air) continue;

            activeVoxels += leaf.Size * leaf.Size * leaf.Size;

            if (leaf.Position.x + leaf.Size < ChunkData.ChunkSize)
            {
                var FindLeafs = leaf.FindLeafs(chunkData.OctoTreeLinks, chunkData.ChunkPosition, Vector3Int.right);
                if (FindLeafs.Length > 0) { GenerateSideRight(FindLeafs, leaf, verts, tris, uvs, uv3s); }
            }
            else
            {
                Vector3Int positionNeaborn = Vector3Int.one + Vector3Int.right;
                var dataNeighbor = neighborChunkDatas[positionNeaborn.x, positionNeaborn.y, positionNeaborn.z];
                if (dataNeighbor != null)
                {
                    var FindLeafs = leaf.FindLeafs(dataNeighbor.OctoTreeLinks, dataNeighbor.ChunkPosition, Vector3Int.right);
                    if (FindLeafs.Length > 0) { GenerateSideRight(FindLeafs, leaf, verts, tris, uvs, uv3s); }
                }
            }

            if (leaf.Position.x > 0)
            {
                var FindLeafs = leaf.FindLeafs(chunkData.OctoTreeLinks, chunkData.ChunkPosition, Vector3Int.left);
                if (FindLeafs.Length > 0) { GenerateSideLeft(FindLeafs, leaf, verts, tris, uvs, uv3s); }
            }
            else
            {
                Vector3Int positionNeaborn = Vector3Int.one + Vector3Int.left;
                var dataNeighbor = neighborChunkDatas[positionNeaborn.x, positionNeaborn.y, positionNeaborn.z];
                if (dataNeighbor != null)
                {
                    var FindLeafs = leaf.FindLeafs(dataNeighbor.OctoTreeLinks, dataNeighbor.ChunkPosition, Vector3Int.left);
                    if (FindLeafs.Length > 0) { GenerateSideLeft(FindLeafs, leaf, verts, tris, uvs, uv3s); }
                }
            }

            if (leaf.Position.y + leaf.Size < ChunkData.ChunkSize)
            {
                var FindLeafs = leaf.FindLeafs(chunkData.OctoTreeLinks, chunkData.ChunkPosition, Vector3Int.up);
                if (FindLeafs.Length > 0) { GenerateSideUp(FindLeafs, leaf, verts, tris, uvs, uv3s); }
            }
            else
            {
                Vector3Int positionNeaborn = Vector3Int.one + Vector3Int.up;
                var dataNeighbor = neighborChunkDatas[positionNeaborn.x, positionNeaborn.y, positionNeaborn.z];

                if (dataNeighbor != null)
                {
                    var FindLeafs = leaf.FindLeafs(dataNeighbor.OctoTreeLinks, dataNeighbor.ChunkPosition, Vector3Int.up);
                    if (FindLeafs.Length > 0) { GenerateSideUp(FindLeafs, leaf, verts, tris, uvs, uv3s); }
                }
            }

            if (leaf.Position.y > 0)
            {
                var FindLeafs = leaf.FindLeafs(chunkData.OctoTreeLinks, chunkData.ChunkPosition, Vector3Int.down);
                if (FindLeafs.Length > 0) { GenerateSideDown(FindLeafs, leaf, verts, tris, uvs, uv3s); }
            }
            else
            {
                Vector3Int positionNeaborn = Vector3Int.one + Vector3Int.down;
                var dataNeighbor = neighborChunkDatas[positionNeaborn.x, positionNeaborn.y, positionNeaborn.z];
                if (dataNeighbor != null)
                {
                    var FindLeafs = leaf.FindLeafs(dataNeighbor.OctoTreeLinks, dataNeighbor.ChunkPosition, Vector3Int.down);
                    if (FindLeafs.Length > 0) { GenerateSideDown(FindLeafs, leaf, verts, tris, uvs, uv3s); }
                }
            }

            if (leaf.Position.z + leaf.Size < ChunkData.ChunkSize)
            {
                var FindLeafs = leaf.FindLeafs(chunkData.OctoTreeLinks, chunkData.ChunkPosition, Vector3Int.forward);
                if (FindLeafs.Length > 0) { GenerateSideForward(FindLeafs, leaf, verts, tris, uvs, uv3s); }
            }
            else
            {
                Vector3Int positionNeaborn = Vector3Int.one + Vector3Int.forward;
                var dataNeighbor = neighborChunkDatas[positionNeaborn.x, positionNeaborn.y, positionNeaborn.z];
                if (dataNeighbor != null)
                {
                    var FindLeafs = leaf.FindLeafs(dataNeighbor.OctoTreeLinks, dataNeighbor.ChunkPosition, Vector3Int.forward);
                    if (FindLeafs.Length > 0) { GenerateSideForward(FindLeafs, leaf, verts, tris, uvs, uv3s); }
                }
            }

            if (leaf.Position.z > 0)
            {
                var FindLeafs = leaf.FindLeafs(chunkData.OctoTreeLinks, chunkData.ChunkPosition, Vector3Int.back);
                if (FindLeafs.Length > 0) { GenerateSideBack(FindLeafs, leaf, verts, tris, uvs, uv3s); }
            }
            else
            {
                Vector3Int positionNeaborn = Vector3Int.one + Vector3Int.back;
                var dataNeighbor = neighborChunkDatas[positionNeaborn.x, positionNeaborn.y, positionNeaborn.z];
                if (dataNeighbor != null)
                {
                    var FindLeafs = leaf.FindLeafs(dataNeighbor.OctoTreeLinks, dataNeighbor.ChunkPosition, Vector3Int.back);
                    if (FindLeafs.Length > 0) { GenerateSideBack(FindLeafs, leaf, verts, tris, uvs, uv3s); }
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
        if (chunkData.OctoTreeLinks == null || chunkData.OctoTreeLinks.Count == 0)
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
        if (chunkData.Root == null) return;
        if (chunkData.ActiveVoxelCount <= 0) return;

        await _semaphore.WaitAsync();
        try
        {
            await Task.Run(() =>
            {
                float sqrRadius = worldRadius * worldRadius;

                Vector3 chunkWorldPos = (Vector3)chunkData.ChunkPosition
                    * ChunkData.ChunkSize * ChunkData.VoxelScale;
                chunkData.ActiveVoxelCount = ChunkData.ChunkSize * ChunkData.ChunkSize * ChunkData.ChunkSize;
                int deleted = 0;
                Queue<OctreeNode> queue = new Queue<OctreeNode>();

                queue.Enqueue(chunkData.Root);
                chunkData.OctoTreeLinks.Clear();
                while (queue.Count > 0)
                {
                    var node = queue.Dequeue();


                    if (node.blockType == BlockType.Air && node.IsLeaf)
                    {
                        chunkData.OctoTreeLinks.Add(new NodeKey(node), node);
                        continue;
                    }   

                    Vector3 centerLocal = (Vector3)node.Position + Vector3.one * (node.Size * 0.5f);
                    Vector3 centerWorld = chunkWorldPos + centerLocal * ChunkData.VoxelScale;

                    float h = node.Size * 0.5f * ChunkData.VoxelScale;

                    float dx = worldHitPoint.x - centerWorld.x;
                    float dy = worldHitPoint.y - centerWorld.y;
                    float dz = worldHitPoint.z - centerWorld.z;

                    float ax = Mathf.Abs(dx);
                    float ay = Mathf.Abs(dy);
                    float az = Mathf.Abs(dz);

                    float nx = Mathf.Max(0, ax - h);
                    float ny = Mathf.Max(0, ay - h);
                    float nz = Mathf.Max(0, az - h);
                    float minDist2 = nx * nx + ny * ny + nz * nz;

                    float fx = ax + h;
                    float fy = ay + h;
                    float fz = az + h;
                    float maxDist2 = fx * fx + fy * fy + fz * fz;

                    if (minDist2 > sqrRadius) {
                        if(node.IsLeaf)
                        {
                            chunkData.OctoTreeLinks.Add(new NodeKey(node), node);
                        }
                        else
                        {
                            Queue<OctreeNode> queueLokal = new Queue<OctreeNode>();
                            queueLokal.Enqueue(node);
                            while (queueLokal.Count > 0)
                            {
                                OctreeNode lokalnode = queueLokal.Dequeue();
                                if (lokalnode.IsLeaf)
                                {
                                    chunkData.OctoTreeLinks.Add(new NodeKey(lokalnode), lokalnode);
                                    continue;
                                }

                                foreach (OctreeNode child in lokalnode.Child)
                                {
                                    queueLokal.Enqueue(child);
                                }

                            }
                        }

                        continue;
                    }
                    

                    if (maxDist2 <= sqrRadius)
                    {
                        node.blockType = BlockType.Air;
                        node.Child = null;
                        node.IsLeaf = true;
                        chunkData.OctoTreeLinks.Add(new NodeKey(node), node);
                        deleted += node.Size * node.Size * node.Size;
                        continue;
                    }

                    if (node.Size == 1)
                    {
                        if (dx * dx + dy * dy + dz * dz <= sqrRadius)
                        {
                            chunkData.OctoTreeLinks.Add(new NodeKey(node), node);
                            node.Child = null;
                            node.IsLeaf = true;
                            node.blockType = BlockType.Air;
                            deleted += 1;
                        }
                        else
                        {
                            node.Child = null;
                            node.IsLeaf = true;
                            chunkData.OctoTreeLinks.Add(new NodeKey(node), node);
                        }
                        continue;
                    }

                    OctreeNode[] childs;
                    if (node.IsLeaf)
                    {
                        childs = node.CrashNodeInChildren();
                    }
                    else
                    {
                        childs = node.Child;
                    }

                    foreach (OctreeNode child in childs)
                    {
                        queue.Enqueue(child);
                    }
                }

                chunkData.ActiveVoxelCount -= deleted;
            });
        }
        finally
        {
            _semaphore.Release();
        }
    }
    public async Task BuildBlocksAsync(Vector3 worldHitPoint, float worldRadius, BlockType blockType)
    {
        if (chunkData.Root == null)
        {
            chunkData.Root =  new OctreeNode(ChunkData.ChunkSize, Vector3Int.zero, blockType, chunkData.ChunkPosition);
        }

        await _semaphore.WaitAsync();
        try
        {
            await Task.Run(() =>
            {
                float sqrRadius = worldRadius * worldRadius;

                Vector3 chunkWorldPos = (Vector3)chunkData.ChunkPosition
                    * ChunkData.ChunkSize * ChunkData.VoxelScale;
                chunkData.ActiveVoxelCount = 0;
                int AddBlockCount = 0;
                Queue<OctreeNode> queue = new Queue<OctreeNode>();

                queue.Enqueue(chunkData.Root);
                chunkData.OctoTreeLinks.Clear();
                while (queue.Count > 0)
                {
                    var node = queue.Dequeue();


                    if (node.blockType != BlockType.Air && node.IsLeaf)
                    {
                        chunkData.OctoTreeLinks.Add(new NodeKey(node), node);
                        continue;
                    }

                    Vector3 centerLocal = (Vector3)node.Position + Vector3.one * (node.Size * 0.5f);
                    Vector3 centerWorld = chunkWorldPos + centerLocal * ChunkData.VoxelScale;

                    float h = node.Size * 0.5f * ChunkData.VoxelScale;

                    float dx = worldHitPoint.x - centerWorld.x;
                    float dy = worldHitPoint.y - centerWorld.y;
                    float dz = worldHitPoint.z - centerWorld.z;

                    float ax = Mathf.Abs(dx);
                    float ay = Mathf.Abs(dy);
                    float az = Mathf.Abs(dz);

                    float nx = Mathf.Max(0, ax - h);
                    float ny = Mathf.Max(0, ay - h);
                    float nz = Mathf.Max(0, az - h);
                    float minDist2 = nx * nx + ny * ny + nz * nz;

                    float fx = ax + h;
                    float fy = ay + h;
                    float fz = az + h;
                    float maxDist2 = fx * fx + fy * fy + fz * fz;

                    if (minDist2 > sqrRadius)
                    {
                        if (node.IsLeaf)
                        {
                            chunkData.OctoTreeLinks.Add(new NodeKey(node), node);
                        }
                        else
                        {
                            Queue<OctreeNode> queueLokal = new Queue<OctreeNode>();
                            queueLokal.Enqueue(node);
                            while (queueLokal.Count > 0)
                            {
                                OctreeNode lokalnode = queueLokal.Dequeue();
                                if (lokalnode.IsLeaf)
                                {
                                    chunkData.OctoTreeLinks.Add(new NodeKey(lokalnode), lokalnode);
                                    continue;
                                }

                                foreach (OctreeNode child in lokalnode.Child)
                                {
                                    queueLokal.Enqueue(child);
                                }

                            }
                        }

                        continue;
                    }


                    if (maxDist2 <= sqrRadius)
                    {
                        node.blockType = blockType;
                        node.Child = null;
                        node.IsLeaf = true;
                        chunkData.OctoTreeLinks.Add(new NodeKey(node), node);
                        AddBlockCount += node.Size * node.Size * node.Size;
                        continue;
                    }

                    if (node.Size == 1)
                    {
                        if (dx * dx + dy * dy + dz * dz <= sqrRadius)
                        {
                            chunkData.OctoTreeLinks.Add(new NodeKey(node), node);
                            node.Child = null;
                            node.IsLeaf = true;
                            node.blockType = blockType;
                            AddBlockCount += 1;
                        }
                        else
                        {
                            node.Child = null;
                            node.IsLeaf = true;
                            chunkData.OctoTreeLinks.Add(new NodeKey(node), node);
                        }
                        continue;
                    }

                    OctreeNode[] childs;
                    if (node.IsLeaf)
                    {
                        childs = node.CrashNodeInChildren();
                    }
                    else
                    {
                        childs = node.Child;
                    }

                    foreach (OctreeNode child in childs)
                    {
                        queue.Enqueue(child);
                    }
                }

                chunkData.ActiveVoxelCount += AddBlockCount;
            });
        }
        finally
        {
            _semaphore.Release();
        }
    }
    /*public async Task BuildBlocksAsync(Vector3 worldHitPoint, float worldRadius)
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

                int AddBloksCount = 0;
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
                chunkData.ActiveVoxelCount -= AddBloksCount;
                return returnVoxel;
            });
            return;
        }
        finally
        {
            _semaphore.Release();
        }
    }*/


    private void GenerateSideRight(OctreeNode[] octreeNodes, OctreeNode target, List<Vector3> verts, List<int> tris, List<Vector2> uvs, List<Vector3> uv3s)
    {


        foreach (OctreeNode node in octreeNodes)
        {
            if (node.blockType == BlockType.Air )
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
            if (node.blockType == BlockType.Air )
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
             if (node.blockType == BlockType.Air )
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
            if (node.blockType == BlockType.Air )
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
            if (node.blockType == BlockType.Air )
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
            if (node.blockType == BlockType.Air )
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

/*    private void GenerateSide(OctreeNode[] octreeNodes, OctreeNode target, List<Vector3> verts, List<int> tris, List<Vector2> uvs, List<Vector3> uv3s, Vector3Int axis)
    {

        foreach (OctreeNode node in octreeNodes)
        {
            if (node.blockType == BlockType.Air )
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
    }*/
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


    private void OnDrawGizmosSelected()
    {
        if (chunkData?.OctoTreeLinks == null) return;
        DrawLeaves(chunkData.OctoTreeLinks.Values);
    }

    private void DrawLeaves(IEnumerable<OctreeNode> leaves)
    {
        foreach (var leaf in leaves)
        {


            Gizmos.color = GetColorFor(leaf.blockType);

            Vector3 center = (Vector3)leaf.Position + Vector3.one * (leaf.Size / 2f) + chunkData.ChunkPosition*ChunkData.ChunkSize;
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
