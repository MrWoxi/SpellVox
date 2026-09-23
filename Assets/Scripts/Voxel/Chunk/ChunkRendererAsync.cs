using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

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
        CountActiveBlocks();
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
            Vector3Int worldChunkPosition = chunkData.ChunkPosition + position * ChunkData.ChunkSize;

            if (parentChunks.ChunksData.TryGetValue(worldChunkPosition, out ChunkData neighborChunkData))
            {
                neighborChunkDatas[neighborOffset.x, neighborOffset.y, neighborOffset.z] = neighborChunkData;
            }
            else
            {
                neighborChunkDatas[neighborOffset.x, neighborOffset.y, neighborOffset.z] = null;
            }
        }
    }
    private void CountActiveBlocks()
    {
        chunkData.ActiveBlockCount = 0;

        if (chunkData.Blocks == null) return;

        for (int i = 0; i < ChunkData.CountBloks; i++)
        {
            if (chunkData.Blocks[i] != BlockType.Air)
            {
                chunkData.ActiveBlockCount++;
            }
        }

        if(chunkData.ActiveBlockCount == 0)
        {
            chunkData.Blocks = null;
        }
    }

    

    public async Task RenderingMeshAsync()
    {
        if (chunkData.Blocks == null)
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

        List<Vector4> uv3s = new List<Vector4>();
        var verts = new List<Vector3>();
        var tris = new List<int>();
        var uvs = new List<Vector2>();
        int activeBlocks = 0;

        if (chunkData.Blocks == null)
        {
            return new ChunkMeshData();
        }
        int index = -1;
        for (int z = 0; z < ChunkData.ChunkSize; z++)
        {
            for (int y = 0; y < ChunkData.ChunkSize; y++)
            {
                for (int x = 0; x < ChunkData.ChunkSize; x++)
                {
                    index++;
                    if (chunkData.Blocks[index] == BlockType.Air) { continue; }

                    Vector3Int position = new Vector3Int(x, y, z);
                    if (GetBlocksAtPosition(position + Right) == BlockType.Air) GenerateSideX_Right(position, verts, tris, uvs, uv3s, chunkData.Blocks[index]);
                    if (GetBlocksAtPosition(position + Left) == BlockType.Air) GenerateSideX_Left(position, verts, tris, uvs, uv3s, chunkData.Blocks[index]);
                    if (GetBlocksAtPosition(position + Up) == BlockType.Air) GenerateSideY_Up(position, verts, tris, uvs, uv3s, chunkData.Blocks[index]);
                    if (GetBlocksAtPosition(position + Down) == BlockType.Air) GenerateSideY_Down(position, verts, tris, uvs, uv3s, chunkData.Blocks[index]);
                    if (GetBlocksAtPosition(position + Forward) == BlockType.Air) GenerateSideZ_Forward(position, verts, tris, uvs, uv3s, chunkData.Blocks[index]);
                    if (GetBlocksAtPosition(position + Back) == BlockType.Air) GenerateSideZ_Back(position, verts, tris, uvs, uv3s, chunkData.Blocks[index]);

                    activeBlocks++;

                }
            }
        }
        ChunkMeshData chunkMeshData = new ChunkMeshData();
        chunkMeshData.Vertices = verts.ToArray();
        chunkMeshData.Triangles = tris.ToArray();
        chunkMeshData.UVs = uvs.ToArray();
        chunkMeshData.ActiveBlockCount = activeBlocks;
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
        if(chunkData.Blocks == null)
        {
            DisableChunk();
            return;
        }

        if (data.ActiveBlockCount <= 0 || data.Triangles.Length <= 0)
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
            ChunkData.ChunkSizeVector);
        meshCollider.sharedMesh = chunkMesh;
        meshFilter.mesh = chunkMesh;

    }



    private BlockType GetBlocksAtPosition(Vector3Int BlocksPosition)
    {
        int index = BlocksPosition.x + BlocksPosition.y * ChunkData.ChunkSize + BlocksPosition.z * ChunkData.ChunkSize * ChunkData.ChunkSize;
        if (chunkData.Blocks == null)
        {
            return BlockType.Grass;
        }
        if (BlocksPosition.x >= 0 && BlocksPosition.x < ChunkData.ChunkSize &&
           BlocksPosition.y >= 0 && BlocksPosition.y < ChunkData.ChunkSize &&
           BlocksPosition.z >= 0 && BlocksPosition.z < ChunkData.ChunkSize)
        {

            return chunkData.Blocks[index];
        }
        else
        {
            Vector3Int neighborOffset = new Vector3Int(1, 1, 1);
            if (BlocksPosition.x < 0)
            {
                neighborOffset.x--;
                BlocksPosition.x += ChunkData.ChunkSize;
            }
            else if (BlocksPosition.x >= ChunkData.ChunkSize)
            {
                neighborOffset.x++;
                BlocksPosition.x -= ChunkData.ChunkSize;
            }
            else if (BlocksPosition.y < 0)
            {
                neighborOffset.y--;
                BlocksPosition.y += ChunkData.ChunkSize;
            }
            else if (BlocksPosition.y >= ChunkData.ChunkSize)
            {
                neighborOffset.y++;
                BlocksPosition.y -= ChunkData.ChunkSize;
            }
            else if (BlocksPosition.z < 0)
            {
                neighborOffset.z--;
                BlocksPosition.z += ChunkData.ChunkSize;

            }
            else if (BlocksPosition.z >= ChunkData.ChunkSize)
            {
                neighborOffset.z++;
                BlocksPosition.z -= ChunkData.ChunkSize;
            }
            var neighbor = neighborChunkDatas[neighborOffset.x, neighborOffset.y, neighborOffset.z];
            int neighborIndex = BlocksPosition.x + BlocksPosition.y * ChunkData.ChunkSize + BlocksPosition.z * ChunkData.ChunkSize * ChunkData.ChunkSize;

            if (neighbor != null && neighbor.Blocks != null)
            {
                return neighbor.Blocks[neighborIndex];
            }
            else if (neighbor != null && neighbor.Blocks == null)
            {
                return BlockType.Air;
            }
            else if(neighbor == null)
            {
                return BlockType.Grass;
            }


            return BlockType.Grass;
        }
    }


    private void GenerateSideZ_Back(Vector3Int BlocksPosition, List<Vector3> verts, List<int> tris, List<Vector2> uvs, List<Vector4> uv3s, BlockType blockType)
    {
        float index = (float)blockType;  Vector4 color = BlockTypeExtensions.GetColor(blockType);
        uv3s.Add(color);
        uv3s.Add(color);
        uv3s.Add(color);
        uv3s.Add(color);

        verts.Add((new Vector3(0, 0, 0) + BlocksPosition));
        verts.Add((new Vector3(0, 1, 0) + BlocksPosition));
        verts.Add((new Vector3(1, 0, 0) + BlocksPosition));
        verts.Add((new Vector3(1, 1, 0) + BlocksPosition));

        AddQuadTriangles(verts, tris, uvs);
    }
    private void GenerateSideZ_Forward(Vector3Int BlocksPosition, List<Vector3> verts, List<int> tris, List<Vector2> uvs, List<Vector4> uv3s, BlockType blockType)
    {
        float index = (float)blockType; Vector4 color = BlockTypeExtensions.GetColor(blockType);
        uv3s.Add(color);
        uv3s.Add(color);
        uv3s.Add(color);
        uv3s.Add(color);

        verts.Add((new Vector3(0, 0, 1) + BlocksPosition) );
        verts.Add((new Vector3(1, 0, 1) + BlocksPosition) );
        verts.Add((new Vector3(0, 1, 1) + BlocksPosition) );
        verts.Add((new Vector3(1, 1, 1) + BlocksPosition) );
        AddQuadTriangles(verts, tris, uvs);
    }

    private void GenerateSideX_Left(Vector3Int BlocksPosition, List<Vector3> verts, List<int> tris, List<Vector2> uvs, List<Vector4> uv3s, BlockType blockType)
    {
        float index = (float)blockType; Vector4 color = BlockTypeExtensions.GetColor(blockType);
        uv3s.Add(color);
        uv3s.Add(color);
        uv3s.Add(color);
        uv3s.Add(color);
        verts.Add((new Vector3(0, 0, 0) + BlocksPosition) );
        verts.Add((new Vector3(0, 0, 1) + BlocksPosition) );
        verts.Add((new Vector3(0, 1, 0) + BlocksPosition) );
        verts.Add((new Vector3(0, 1, 1) + BlocksPosition) );

        AddQuadTriangles(verts, tris, uvs);
    }
    private void GenerateSideX_Right(Vector3Int BlocksPosition, List<Vector3> verts, List<int> tris, List<Vector2> uvs, List<Vector4> uv3s, BlockType blockType)
    {
        float index = (float)blockType; Vector4 color = BlockTypeExtensions.GetColor(blockType);
        uv3s.Add(color);
        uv3s.Add(color);
        uv3s.Add(color);
        uv3s.Add(color);
        verts.Add((new Vector3(1, 0, 0) + BlocksPosition) );
        verts.Add((new Vector3(1, 1, 0) + BlocksPosition) );
        verts.Add((new Vector3(1, 0, 1) + BlocksPosition) );
        verts.Add((new Vector3(1, 1, 1) + BlocksPosition) );

        AddQuadTriangles(verts, tris, uvs);
    }

    private void GenerateSideY_Down(Vector3Int BlocksPosition, List<Vector3> verts, List<int> tris, List<Vector2> uvs, List<Vector4> uv3s, BlockType blockType)
    {
        float index = (float)blockType; Vector4 color = BlockTypeExtensions.GetColor(blockType);
        uv3s.Add(color);
        uv3s.Add(color);
        uv3s.Add(color);
        uv3s.Add(color);
        verts.Add((new Vector3(0, 0, 0) + BlocksPosition) );
        verts.Add((new Vector3(1, 0, 0) + BlocksPosition) );
        verts.Add((new Vector3(0, 0, 1) + BlocksPosition) );
        verts.Add((new Vector3(1, 0, 1) + BlocksPosition) );

        AddQuadTriangles(verts, tris, uvs);
    }
    private void GenerateSideY_Up(Vector3Int BlocksPosition, List<Vector3> verts, List<int> tris, List<Vector2> uvs, List<Vector4> uv3s, BlockType blockType)
    {
        float index = (float)blockType; Vector4 color = BlockTypeExtensions.GetColor(blockType);
        uv3s.Add(color);
        uv3s.Add(color);
        uv3s.Add(color);
        uv3s.Add(color);
        verts.Add((new Vector3(0, 1, 0) + BlocksPosition) );
        verts.Add((new Vector3(0, 1, 1) + BlocksPosition) );
        verts.Add((new Vector3(1, 1, 0) + BlocksPosition) );
        verts.Add((new Vector3(1, 1, 1) + BlocksPosition) );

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
        if (chunkData.Blocks == null)
        {
            return;
        }
        Vector3 localPoint = transform.InverseTransformPoint(worldHitPoint);
        await _semaphore.WaitAsync(); 
        try
        {
            await Task.Run(() =>{

            Vector3Int centerBlocksIndex = Vector3Int.FloorToInt(localPoint);
            int radius = Mathf.CeilToInt(worldRadius);

            int minX = Mathf.Max(0, centerBlocksIndex.x - radius);
            int maxX = Mathf.Min(ChunkData.ChunkSize - 1, centerBlocksIndex.x + radius);

            int minY = Mathf.Max(0, centerBlocksIndex.y - radius);
            int maxY = Mathf.Min(ChunkData.ChunkSize - 1, centerBlocksIndex.y + radius);

            int minZ = Mathf.Max(0, centerBlocksIndex.z - radius);
            int maxZ = Mathf.Min(ChunkData.ChunkSize - 1, centerBlocksIndex.z + radius);

            int deleted = 0;
            int index;
                for (int z = minZ; z <= maxZ; z++)
                {
                    for (int y = minY; y <= maxY; y++)
                    {

                        for (int x = minX; x <= maxX; x++)
                        {

                            if (x < 0 || x >= ChunkData.ChunkSize ||
                                y < 0 || y >= ChunkData.ChunkSize ||
                                z < 0 || z >= ChunkData.ChunkSize)
                            {
                                continue;
                            }

                            
                            if (IntersectionFigure.IsIntersectionShereAndBlock(new Vector3Int(x,y,z) + chunkData.ChunkPosition, worldHitPoint, worldRadius))
                            {
                                index = x + y * ChunkData.ChunkSize + z * ChunkData.ChunkSize * ChunkData.ChunkSize;
                                if (chunkData.Blocks[index] != BlockType.Air)
                                {
                                    chunkData.Blocks[index] = BlockType.Air;
                                    deleted++;

                                }

                            }

                        }
                    }
                }
            chunkData.ActiveBlockCount -= deleted;
        });
            return;
        }
        finally
        {
            _semaphore.Release();
        }
    }
    
    public async Task BuildBlocksAsync(Vector3 worldHitPoint, float worldRadius)
    {
        if (chunkData.Blocks == null)
        {
            chunkData.Blocks = new BlockType[ChunkData.CountBloks];
        }

        Vector3 localPoint = transform.InverseTransformPoint(worldHitPoint);
        await _semaphore.WaitAsync();
        try
        {
            await Task.Run(() =>{
                
                Vector3Int centerBlocksIndex = Vector3Int.FloorToInt(localPoint);
                int radius = Mathf.CeilToInt(worldRadius);

                float sqrRadius = radius * radius;


                int minX = Mathf.Max(0, centerBlocksIndex.x - radius);
                int maxX = Mathf.Min(ChunkData.ChunkSize - 1, centerBlocksIndex.x + radius);

                int minY = Mathf.Max(0, centerBlocksIndex.y - radius);
                int maxY = Mathf.Min(ChunkData.ChunkSize - 1, centerBlocksIndex.y + radius);

                int minZ = Mathf.Max(0, centerBlocksIndex.z - radius);
                int maxZ = Mathf.Min(ChunkData.ChunkSize - 1, centerBlocksIndex.z + radius);

                int deleted = 0;
                int index;

                for (int z = minZ; z <= maxZ; z++)
                {
                    for (int y = minY; y <= maxY; y++)
                    {

                        for (int x = minX; x <= maxX; x++)
                        {
                            if (x < 0 || x >= ChunkData.ChunkSize ||
                                y < 0 || y >= ChunkData.ChunkSize ||
                                z < 0 || z >= ChunkData.ChunkSize)
                            {
                                continue;
                            }

                            int dx = x - centerBlocksIndex.x;
                            int dy = y - centerBlocksIndex.y;
                            int dz = z - centerBlocksIndex.z;

                            if (dx * dx + dy * dy + dz * dz <= sqrRadius)
                            {
                                index = x + y * ChunkData.ChunkSize + z * ChunkData.ChunkSize * ChunkData.ChunkSize;
                                if (chunkData.Blocks[index] == BlockType.Air)
                                {
                                    chunkData.Blocks[index] = BlockType.Stone;
                                    chunkData.ActiveBlockCount += 1;
                                }

                            }

                        }
                    }
                }
                chunkData.ActiveBlockCount -= deleted;
            });
            return;
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public void ReplaceOnStructure(Vector3Int StartPositionStructure, ChunkDataObject ChunkDataObject)
    {

        if (chunkData.Blocks == null)
        {
            chunkData.Blocks = new BlockType[ChunkData.CountBloks];
        }

        Vector3Int ChankWorldPosition = chunkData.ChunkPosition;

        int minX = Mathf.Max(0, StartPositionStructure.x - ChankWorldPosition.x);
        int maxX = Mathf.Min(ChunkData.ChunkSize, StartPositionStructure.x + ChunkDataObject.Size_X - ChankWorldPosition.x);

        int minY = Mathf.Max(0, StartPositionStructure.y - ChankWorldPosition.y);
        int maxY = Mathf.Min(ChunkData.ChunkSize, StartPositionStructure.y + ChunkDataObject.Size_Y - ChankWorldPosition.y);

        int minZ = Mathf.Max(0, StartPositionStructure.z - ChankWorldPosition.z);
        int maxZ = Mathf.Min(ChunkData.ChunkSize, StartPositionStructure.z + ChunkDataObject.Size_Z - ChankWorldPosition.z);


        int index_1;
        int index_2;

        for (int z = minZ; z < maxZ; z++)
        {
            for (int y = minY; y < maxY; y++)
            {
                for (int x = minX; x < maxX; x++)
                {
                    index_1 = x + y * ChunkData.ChunkSize +  z * ChunkData.ChunkSize * ChunkData.ChunkSize;
                    index_2 = (ChankWorldPosition.x + x - StartPositionStructure.x) + (ChankWorldPosition.y + y - StartPositionStructure.y) * ChunkDataObject.Size_X + (ChankWorldPosition.z + z - StartPositionStructure.z) * ChunkDataObject.Size_X * ChunkDataObject.Size_Y;
                    if (ChunkDataObject.Blocks[index_2] != BlockType.Air)
                        chunkData.Blocks[index_1] = ChunkDataObject.Blocks[index_2];

                }
            }
        }
    }

    public void AddStructure(Vector3Int StartPositionStructure, ChunkDataObject ChunkDataObject)
    {

        if (chunkData.Blocks == null)
        {
            chunkData.Blocks = new BlockType[ChunkData.CountBloks];
        }

        Vector3Int ChankWorldPosition = chunkData.ChunkPosition;

        int minX = Mathf.Max(0, StartPositionStructure.x - ChankWorldPosition.x);
        int maxX = Mathf.Min(ChunkData.ChunkSize, StartPositionStructure.x + ChunkDataObject.Size_X - ChankWorldPosition.x);

        int minY = Mathf.Max(0, StartPositionStructure.y - ChankWorldPosition.y);
        int maxY = Mathf.Min(ChunkData.ChunkSize, StartPositionStructure.y + ChunkDataObject.Size_Y - ChankWorldPosition.y);

        int minZ = Mathf.Max(0, StartPositionStructure.z - ChankWorldPosition.z);
        int maxZ = Mathf.Min(ChunkData.ChunkSize, StartPositionStructure.z + ChunkDataObject.Size_Z - ChankWorldPosition.z);

        int index_1;
        int index_2;

        for (int z = minZ; z < maxZ; z++)
        {
            for (int y = minY; y < maxY; y++)
            {
                for (int x = minX; x < maxX; x++)
                {
                    index_1 = x + y * ChunkData.ChunkSize + z * ChunkData.ChunkSize * ChunkData.ChunkSize;

                    index_2 = (ChankWorldPosition.x + x - StartPositionStructure.x) + (ChankWorldPosition.y + y - StartPositionStructure.y) * ChunkDataObject.Size_X + (ChankWorldPosition.z + z - StartPositionStructure.z) * ChunkDataObject.Size_X * ChunkDataObject.Size_Y;

                    if(chunkData.Blocks[index_1] == BlockType.Air)
                        chunkData.Blocks[index_1] = ChunkDataObject.Blocks[index_2];

                }
            }
        }
    }

}
