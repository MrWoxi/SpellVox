using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Rendering;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider))]
public class ChankRendererAsink : MonoBehaviour
{
    private static readonly SemaphoreSlim _semaphore = new SemaphoreSlim(Environment.ProcessorCount);

    [NonSerialized]
    public ChankData chankData = new ChankData();

    ChankData[,,] neighborsChankDatas = new ChankData[3, 3, 3];

    Mesh chankMesh;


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
        if(chankData.Voxel == null)
        {
            chankData.CountActiveVoxel = 0;
            return;
        }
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
        if(chankData.CountActiveVoxel == 0)
        {
            chankData.Voxel = null;
        }
    }

    

    public async Task RenderingMeshAsync()
    {
        if (chankData.Voxel == null)
        {
            return;
        }
        CashChanks();
        await _semaphore.WaitAsync();
        try
        {
            ChankMeshData data = await Task.Run(() => GenerateMeshData());
            ApplyMeshData(data); // ApplyMeshData выполняется в главном потоке!
        }
        finally
        {
            _semaphore.Release();
        }

    }
    private ChankMeshData GenerateMeshData()
    {

        List<Vector3> uv3s = new List<Vector3>();
        var verts = new List<Vector3>();
        var tris = new List<int>();
        var uvs = new List<Vector2>();
        int activeVoxels = 0;

        if (chankData.Voxel == null)
        {
            return new ChankMeshData();
        }

        for (int x = 0; x < ChankData.ChankSize; x++)
        {
            for (int y = 0; y < ChankData.ChankSize; y++)
            {
                for (int z = 0; z < ChankData.ChankSize; z++)
                {
                    if (chankData.Voxel[x, y, z] == BlockType.Air) { continue; }
                    activeVoxels++;
                    Vector3Int position = new Vector3Int(x, y, z);
                    if (GetVoxelAtPosition(position + Right) == BlockType.Air) GenerateSideX_Right(position, verts, tris, uvs, uv3s, chankData.Voxel[x, y, z]);
                    if (GetVoxelAtPosition(position + Left) == BlockType.Air) GenerateSideX_Left(position, verts, tris, uvs, uv3s, chankData.Voxel[x, y, z]);
                    if (GetVoxelAtPosition(position + Up) == BlockType.Air) GenerateSideY_Up(position, verts, tris, uvs, uv3s, chankData.Voxel[x, y, z]);
                    if (GetVoxelAtPosition(position + Down) == BlockType.Air) GenerateSideY_Down(position, verts, tris, uvs, uv3s, chankData.Voxel[x, y, z]);
                    if (GetVoxelAtPosition(position + Forward) == BlockType.Air) GenerateSideZ_Forward(position, verts, tris, uvs, uv3s, chankData.Voxel[x, y, z]);
                    if (GetVoxelAtPosition(position + Back) == BlockType.Air) GenerateSideZ_Back(position, verts, tris, uvs, uv3s, chankData.Voxel[x, y, z]);
                }
            }
        }
        ChankMeshData chankMeshData = new ChankMeshData();
        chankMeshData.Vertices = verts.ToArray();
        chankMeshData.Triangles = tris.ToArray();
        chankMeshData.UVs = uvs.ToArray();
        chankMeshData.CountActiveVoxel = activeVoxels;
        chankMeshData.UV3s = uv3s.ToArray();

        return chankMeshData;
    }

    public void DisableChank()
    {
        meshRenderer.enabled = false;
        meshCollider.enabled = false;
    }
    public void EnableChank()
    {
        meshRenderer.enabled = true;
        meshCollider.enabled = true;
    }
    private void ApplyMeshData(ChankMeshData data)
    {
        if(chankData.Voxel == null)
        {
            DisableChank();
            return;
        }

        if (data.CountActiveVoxel <= 0 || data.Triangles.Length <= 0)
        {
            DisableChank();
            return;
        }

        meshRenderer.enabled = true;
        meshCollider.enabled = true;

        chankMesh.Clear();
        chankMesh.vertices = data.Vertices;
        chankMesh.triangles = data.Triangles;
        chankMesh.uv = data.UVs;
        chankMesh.SetUVs(2, data.UV3s);
        chankMesh.RecalculateNormals();
        chankMesh.bounds = new Bounds(
            ChankData.ChankSizeVector / 2,
            ChankData.ChankSizeVector
            );
        meshCollider.sharedMesh = chankMesh;
        meshFilter.mesh = chankMesh;

    }



    private BlockType GetVoxelAtPosition(Vector3Int positionVoxel)
    {
        if(chankData.Voxel == null)
        {
            return BlockType.Grass;
        }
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

            var neighbor = neighborsChankDatas[newChankPosition.x, newChankPosition.y, newChankPosition.z];

            if (neighbor != null && neighbor.Voxel != null)
            {
                return neighbor.Voxel[positionVoxel.x, positionVoxel.y, positionVoxel.z];
            }

            return BlockType.Grass;
        }
    }


    private void GenerateSideZ_Back(Vector3Int voxelPositint, List<Vector3> verts, List<int> tris, List<Vector2> uvs, List<Vector3> uv3s, BlockType blockType)
    {
        float index = (float)blockType;
        uv3s.Add(new Vector3(index, 0f, 0f));
        uv3s.Add(new Vector3(index, 0f, 0f));
        uv3s.Add(new Vector3(index, 0f, 0f));
        uv3s.Add(new Vector3(index, 0f, 0f));

        verts.Add((new Vector3(0, 0, 0) + voxelPositint) * ChankData.VoxelSceil);
        verts.Add((new Vector3(0, 1, 0) + voxelPositint) * ChankData.VoxelSceil);
        verts.Add((new Vector3(1, 0, 0) + voxelPositint) * ChankData.VoxelSceil);
        verts.Add((new Vector3(1, 1, 0) + voxelPositint) * ChankData.VoxelSceil);

        AddLastVerticiesTringls(verts, tris, uvs);
    }
    private void GenerateSideZ_Forward(Vector3Int voxelPositint, List<Vector3> verts, List<int> tris, List<Vector2> uvs, List<Vector3> uv3s, BlockType blockType)
    {
        float index = (float)blockType;
        uv3s.Add(new Vector3(index, 0f, 0f));
        uv3s.Add(new Vector3(index, 0f, 0f));
        uv3s.Add(new Vector3(index, 0f, 0f));
        uv3s.Add(new Vector3(index, 0f, 0f));

        verts.Add((new Vector3(0, 0, 1) + voxelPositint) * ChankData.VoxelSceil);
        verts.Add((new Vector3(1, 0, 1) + voxelPositint) * ChankData.VoxelSceil);
        verts.Add((new Vector3(0, 1, 1) + voxelPositint) * ChankData.VoxelSceil);
        verts.Add((new Vector3(1, 1, 1) + voxelPositint) * ChankData.VoxelSceil);
        AddLastVerticiesTringls(verts, tris, uvs);
    }

    private void GenerateSideX_Left(Vector3Int voxelPositint, List<Vector3> verts, List<int> tris, List<Vector2> uvs, List<Vector3> uv3s, BlockType blockType)
    {
        float index = (float)blockType;
        uv3s.Add(new Vector3(index, 0f, 0f));
        uv3s.Add(new Vector3(index, 0f, 0f));
        uv3s.Add(new Vector3(index, 0f, 0f));
        uv3s.Add(new Vector3(index, 0f, 0f));
        verts.Add((new Vector3(0, 0, 0) + voxelPositint) * ChankData.VoxelSceil);
        verts.Add((new Vector3(0, 0, 1) + voxelPositint) * ChankData.VoxelSceil);
        verts.Add((new Vector3(0, 1, 0) + voxelPositint) * ChankData.VoxelSceil);
        verts.Add((new Vector3(0, 1, 1) + voxelPositint) * ChankData.VoxelSceil);

        AddLastVerticiesTringls(verts, tris, uvs);
    }
    private void GenerateSideX_Right(Vector3Int voxelPositint, List<Vector3> verts, List<int> tris, List<Vector2> uvs, List<Vector3> uv3s, BlockType blockType)
    {
        float index = (float)blockType;
        uv3s.Add(new Vector3(index, 0f, 0f));
        uv3s.Add(new Vector3(index, 0f, 0f));
        uv3s.Add(new Vector3(index, 0f, 0f));
        uv3s.Add(new Vector3(index, 0f, 0f));
        verts.Add((new Vector3(1, 0, 0) + voxelPositint) * ChankData.VoxelSceil);
        verts.Add((new Vector3(1, 1, 0) + voxelPositint) * ChankData.VoxelSceil);
        verts.Add((new Vector3(1, 0, 1) + voxelPositint) * ChankData.VoxelSceil);
        verts.Add((new Vector3(1, 1, 1) + voxelPositint) * ChankData.VoxelSceil);

        AddLastVerticiesTringls(verts, tris, uvs);
    }

    private void GenerateSideY_Down(Vector3Int voxelPositint, List<Vector3> verts, List<int> tris, List<Vector2> uvs, List<Vector3> uv3s, BlockType blockType)
    {
        float index = (float)blockType;
        uv3s.Add(new Vector3(index, 0f, 0f));
        uv3s.Add(new Vector3(index, 0f, 0f));
        uv3s.Add(new Vector3(index, 0f, 0f));
        uv3s.Add(new Vector3(index, 0f, 0f));
        verts.Add((new Vector3(0, 0, 0) + voxelPositint) * ChankData.VoxelSceil);
        verts.Add((new Vector3(1, 0, 0) + voxelPositint) * ChankData.VoxelSceil);
        verts.Add((new Vector3(0, 0, 1) + voxelPositint) * ChankData.VoxelSceil);
        verts.Add((new Vector3(1, 0, 1) + voxelPositint) * ChankData.VoxelSceil);

        AddLastVerticiesTringls(verts, tris, uvs);
    }
    private void GenerateSideY_Up(Vector3Int voxelPositint, List<Vector3> verts, List<int> tris, List<Vector2> uvs, List<Vector3> uv3s, BlockType blockType)
    {
        float index = (float)blockType;
        uv3s.Add(new Vector3(index, 0f, 0f));
        uv3s.Add(new Vector3(index, 0f, 0f));
        uv3s.Add(new Vector3(index, 0f, 0f));
        uv3s.Add(new Vector3(index, 0f, 0f));
        verts.Add((new Vector3(0, 1, 0) + voxelPositint) * ChankData.VoxelSceil);
        verts.Add((new Vector3(0, 1, 1) + voxelPositint) * ChankData.VoxelSceil);
        verts.Add((new Vector3(1, 1, 0) + voxelPositint) * ChankData.VoxelSceil);
        verts.Add((new Vector3(1, 1, 1) + voxelPositint) * ChankData.VoxelSceil);

        AddLastVerticiesTringls(verts, tris, uvs);
    }
    private void AddLastVerticiesTringls(List<Vector3> verts, List<int> tris, List<Vector2> uvs)
    {
        
        uvs.Add(new Vector2(0, 0));
        uvs.Add(new Vector2(0, 1));
        uvs.Add(new Vector2(1, 0));
        uvs.Add(new Vector2(1, 1));


        int countVerticies = verts.Count;
        tris.Add(countVerticies - 4);
        tris.Add(countVerticies - 3);
        tris.Add(countVerticies - 2);

        tris.Add(countVerticies - 3);
        tris.Add(countVerticies - 1);
        tris.Add(countVerticies - 2);
    }
    public async Task DeleteBlocksAsync(Vector3 worldHitPoint, float worldRadius)
    {
        if (chankData.Voxel == null)
        {
            return;
        }
        Vector3 localPoint = transform.InverseTransformPoint(worldHitPoint);
        await _semaphore.WaitAsync(); 
        try
        {
            BlockType[,,] returnVoxel = await Task.Run(() =>
        {
            BlockType[,,] returnVoxel = new BlockType[ChankData.ChankSize, ChankData.ChankSize, ChankData.ChankSize];


            Vector3Int indexPoint = Vector3Int.FloorToInt(localPoint / ChankData.VoxelSceil);
            int radius = Mathf.CeilToInt(worldRadius / ChankData.VoxelSceil);

            float sqrRadius = radius * radius;


            int minX = Mathf.Max(0, indexPoint.x - radius);
            int maxX = Mathf.Min(ChankData.ChankSize - 1, indexPoint.x + radius);

            int minY = Mathf.Max(0, indexPoint.y - radius);
            int maxY = Mathf.Min(ChankData.ChankSize - 1, indexPoint.y + radius);

            int minZ = Mathf.Max(0, indexPoint.z - radius);
            int maxZ = Mathf.Min(ChankData.ChankSize - 1, indexPoint.z + radius);

            int deleted = 0;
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
                                returnVoxel[x, y, z] = chankData.Voxel[x, y, z];
                                chankData.Voxel[x, y, z] = BlockType.Air;
                                deleted++;

                            }

                        }

                    }
                }
            }
            chankData.CountActiveVoxel -= deleted;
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
        if(chankData.Voxel == null)
        {
            return;
        }
        Dictionary<Vector3, BlockType> returnVoxel = new Dictionary<Vector3, BlockType>();
        Vector3 localPoint = transform.InverseTransformPoint(worldHitPoint);
        Vector3Int chankSize = new Vector3Int(ChankData.ChankSize, ChankData.ChankSize, ChankData.ChankSize);
        System.Random random = new System.Random();
        await Task.Run(() =>
        {
            Vector3Int indexPoint = Vector3Int.CeilToInt(localPoint / ChankData.VoxelSceil);
            int radius = (int)(worldRadius / ChankData.VoxelSceil);

            List<Vector3> PositionWorldDelete = new List<Vector3>();
            float sqrRadius = radius * radius;

            int min = Mathf.Max(0, indexPoint.x - radius);
            int max = Mathf.Min(ChankData.ChankSize - 1, indexPoint.x + radius);



            for (int x = max; x <= max; x++)
            {
                for (int y = max; y <= max; y++)
                {
                    for (int z = max; z <= max; z++)
                    {
                        if (x < 0 || x >= ChankData.ChankSize ||
                            y < 0 || y >= ChankData.ChankSize ||
                            z < 0 || z >= ChankData.ChankSize)
                        {
                            continue;
                        }

                        int dx = x - indexPoint.x + random.Next(min, max);
                        int dy = y - indexPoint.y + random.Next(min, max);
                        int dz = z - indexPoint.z + random.Next(min, max);

                        if (dx * dx + dy * dy + dz * dz <= sqrRadius)
                        {
                            if (chankData.Voxel[x, y, z] != BlockType.Air)
                            {
                                Vector3 voxelPosition = localPoint + new Vector3(x, y, z) * ChankData.VoxelSceil;
                                returnVoxel[voxelPosition] = chankData.Voxel[x, y, z];
                                chankData.Voxel[x, y, z] = BlockType.Air;
                                chankData.CountActiveVoxel -= 1;
                                //PositionWorldDelete.Add(ConvertIndexToWorldCordinat(new Vector3(x, y, z)));

                            }

                        }

                    }
                }
            }

        });
    }
    public async Task BuildBlocksAsync(Vector3 worldHitPoint, float worldRadius)
    {
        if (chankData.Voxel == null)
        {
            chankData.Voxel = new BlockType[ChankData.ChankSize, ChankData.ChankSize, ChankData.ChankSize];
        }

        Vector3 localPoint = transform.InverseTransformPoint(worldHitPoint);
        await _semaphore.WaitAsync();
        try
        {
            BlockType[,,] returnVoxel = await Task.Run(() =>
            {
                BlockType[,,] returnVoxel = new BlockType[ChankData.ChankSize, ChankData.ChankSize, ChankData.ChankSize];

                Vector3Int indexPoint = Vector3Int.FloorToInt(localPoint / ChankData.VoxelSceil);
                int radius = Mathf.CeilToInt(worldRadius / ChankData.VoxelSceil);

                float sqrRadius = radius * radius;


                int minX = Mathf.Max(0, indexPoint.x - radius);
                int maxX = Mathf.Min(ChankData.ChankSize - 1, indexPoint.x + radius);

                int minY = Mathf.Max(0, indexPoint.y - radius);
                int maxY = Mathf.Min(ChankData.ChankSize - 1, indexPoint.y + radius);

                int minZ = Mathf.Max(0, indexPoint.z - radius);
                int maxZ = Mathf.Min(ChankData.ChankSize - 1, indexPoint.z + radius);

                int deleted = 0;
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
                                if (chankData.Voxel[x, y, z] == BlockType.Air)
                                {
                                    Vector3 voxelPosition = localPoint + new Vector3(x, y, z) * ChankData.VoxelSceil;
                                    chankData.Voxel[x, y, z] = BlockType.Stoun;
                                    chankData.CountActiveVoxel += 1;
                                }

                            }

                        }
                    }
                }
                chankData.CountActiveVoxel -= deleted;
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
