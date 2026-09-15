using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Rendering;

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
        if(chunkData.Voxels == null)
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
        if(chunkData.ActiveVoxelCount == 0)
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
            ApplyMeshData(data); // ApplyMeshData выполняется в главном потоке!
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

        for (int x = 0; x < ChunkData.ChunkSize; x++)
        {
            for (int y = 0; y < ChunkData.ChunkSize; y++)
            {
                for (int z = 0; z < ChunkData.ChunkSize; z++)
                {
                    if (chunkData.Voxels[x, y, z] == BlockType.Air) { continue; }
                    activeVoxels++;
                    Vector3Int position = new Vector3Int(x, y, z);
                    if (GetVoxelAtPosition(position + Right) == BlockType.Air) GenerateSideX_Right(position, verts, tris, uvs, uv3s, chunkData.Voxels[x, y, z]);
                    if (GetVoxelAtPosition(position + Left) == BlockType.Air) GenerateSideX_Left(position, verts, tris, uvs, uv3s, chunkData.Voxels[x, y, z]);
                    if (GetVoxelAtPosition(position + Up) == BlockType.Air) GenerateSideY_Up(position, verts, tris, uvs, uv3s, chunkData.Voxels[x, y, z]);
                    if (GetVoxelAtPosition(position + Down) == BlockType.Air) GenerateSideY_Down(position, verts, tris, uvs, uv3s, chunkData.Voxels[x, y, z]);
                    if (GetVoxelAtPosition(position + Forward) == BlockType.Air) GenerateSideZ_Forward(position, verts, tris, uvs, uv3s, chunkData.Voxels[x, y, z]);
                    if (GetVoxelAtPosition(position + Back) == BlockType.Air) GenerateSideZ_Back(position, verts, tris, uvs, uv3s, chunkData.Voxels[x, y, z]);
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
        if(chunkData.Voxels == null)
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



    private BlockType GetVoxelAtPosition(Vector3Int voxelPosition)
    {
        if(chunkData.Voxels == null)
        {
            return BlockType.Grass;
        }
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

            var neighbor = neighborChunkDatas[neighborOffset.x, neighborOffset.y, neighborOffset.z];

            if (neighbor != null && neighbor.Voxels != null)
            {
                return neighbor.Voxels[voxelPosition.x, voxelPosition.y, voxelPosition.z];
            }

            return BlockType.Grass;
        }
    }


    private void GenerateSideZ_Back(Vector3Int voxelPosition, List<Vector3> verts, List<int> tris, List<Vector2> uvs, List<Vector3> uv3s, BlockType blockType)
    {
        float index = (float)blockType;
        uv3s.Add(new Vector3(index, 0f, 0f));
        uv3s.Add(new Vector3(index, 0f, 0f));
        uv3s.Add(new Vector3(index, 0f, 0f));
        uv3s.Add(new Vector3(index, 0f, 0f));

        verts.Add((new Vector3(0, 0, 0) + voxelPosition) * ChunkData.VoxelScale);
        verts.Add((new Vector3(0, 1, 0) + voxelPosition) * ChunkData.VoxelScale);
        verts.Add((new Vector3(1, 0, 0) + voxelPosition) * ChunkData.VoxelScale);
        verts.Add((new Vector3(1, 1, 0) + voxelPosition) * ChunkData.VoxelScale);

        AddQuadTriangles(verts, tris, uvs);
    }
    private void GenerateSideZ_Forward(Vector3Int voxelPosition, List<Vector3> verts, List<int> tris, List<Vector2> uvs, List<Vector3> uv3s, BlockType blockType)
    {
        float index = (float)blockType;
        uv3s.Add(new Vector3(index, 0f, 0f));
        uv3s.Add(new Vector3(index, 0f, 0f));
        uv3s.Add(new Vector3(index, 0f, 0f));
        uv3s.Add(new Vector3(index, 0f, 0f));

        verts.Add((new Vector3(0, 0, 1) + voxelPosition) * ChunkData.VoxelScale);
        verts.Add((new Vector3(1, 0, 1) + voxelPosition) * ChunkData.VoxelScale);
        verts.Add((new Vector3(0, 1, 1) + voxelPosition) * ChunkData.VoxelScale);
        verts.Add((new Vector3(1, 1, 1) + voxelPosition) * ChunkData.VoxelScale);
        AddQuadTriangles(verts, tris, uvs);
    }

    private void GenerateSideX_Left(Vector3Int voxelPosition, List<Vector3> verts, List<int> tris, List<Vector2> uvs, List<Vector3> uv3s, BlockType blockType)
    {
        float index = (float)blockType;
        uv3s.Add(new Vector3(index, 0f, 0f));
        uv3s.Add(new Vector3(index, 0f, 0f));
        uv3s.Add(new Vector3(index, 0f, 0f));
        uv3s.Add(new Vector3(index, 0f, 0f));
        verts.Add((new Vector3(0, 0, 0) + voxelPosition) * ChunkData.VoxelScale);
        verts.Add((new Vector3(0, 0, 1) + voxelPosition) * ChunkData.VoxelScale);
        verts.Add((new Vector3(0, 1, 0) + voxelPosition) * ChunkData.VoxelScale);
        verts.Add((new Vector3(0, 1, 1) + voxelPosition) * ChunkData.VoxelScale);

        AddQuadTriangles(verts, tris, uvs);
    }
    private void GenerateSideX_Right(Vector3Int voxelPosition, List<Vector3> verts, List<int> tris, List<Vector2> uvs, List<Vector3> uv3s, BlockType blockType)
    {
        float index = (float)blockType;
        uv3s.Add(new Vector3(index, 0f, 0f));
        uv3s.Add(new Vector3(index, 0f, 0f));
        uv3s.Add(new Vector3(index, 0f, 0f));
        uv3s.Add(new Vector3(index, 0f, 0f));
        verts.Add((new Vector3(1, 0, 0) + voxelPosition) * ChunkData.VoxelScale);
        verts.Add((new Vector3(1, 1, 0) + voxelPosition) * ChunkData.VoxelScale);
        verts.Add((new Vector3(1, 0, 1) + voxelPosition) * ChunkData.VoxelScale);
        verts.Add((new Vector3(1, 1, 1) + voxelPosition) * ChunkData.VoxelScale);

        AddQuadTriangles(verts, tris, uvs);
    }

    private void GenerateSideY_Down(Vector3Int voxelPosition, List<Vector3> verts, List<int> tris, List<Vector2> uvs, List<Vector3> uv3s, BlockType blockType)
    {
        float index = (float)blockType;
        uv3s.Add(new Vector3(index, 0f, 0f));
        uv3s.Add(new Vector3(index, 0f, 0f));
        uv3s.Add(new Vector3(index, 0f, 0f));
        uv3s.Add(new Vector3(index, 0f, 0f));
        verts.Add((new Vector3(0, 0, 0) + voxelPosition) * ChunkData.VoxelScale);
        verts.Add((new Vector3(1, 0, 0) + voxelPosition) * ChunkData.VoxelScale);
        verts.Add((new Vector3(0, 0, 1) + voxelPosition) * ChunkData.VoxelScale);
        verts.Add((new Vector3(1, 0, 1) + voxelPosition) * ChunkData.VoxelScale);

        AddQuadTriangles(verts, tris, uvs);
    }
    private void GenerateSideY_Up(Vector3Int voxelPosition, List<Vector3> verts, List<int> tris, List<Vector2> uvs, List<Vector3> uv3s, BlockType blockType)
    {
        float index = (float)blockType;
        uv3s.Add(new Vector3(index, 0f, 0f));
        uv3s.Add(new Vector3(index, 0f, 0f));
        uv3s.Add(new Vector3(index, 0f, 0f));
        uv3s.Add(new Vector3(index, 0f, 0f));
        verts.Add((new Vector3(0, 1, 0) + voxelPosition) * ChunkData.VoxelScale);
        verts.Add((new Vector3(0, 1, 1) + voxelPosition) * ChunkData.VoxelScale);
        verts.Add((new Vector3(1, 1, 0) + voxelPosition) * ChunkData.VoxelScale);
        verts.Add((new Vector3(1, 1, 1) + voxelPosition) * ChunkData.VoxelScale);

        AddQuadTriangles(verts, tris, uvs);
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
        if(chunkData.Voxels == null)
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
    
}
