using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Rendering;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(VoxelCollider))]
public class ObjectRendererAsink : MonoBehaviour
{
    private static readonly SemaphoreSlim _semaphore = new SemaphoreSlim(Environment.ProcessorCount);

    [NonSerialized]
    public MoveObjectData ObjectData = new MoveObjectData();
    Mesh chankMesh;

    private MeshFilter meshFilter;
    private MeshRenderer meshRenderer;
    private VoxelCollider voxelCollider;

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
        voxelCollider = GetComponent<VoxelCollider>();
    }
    private void Start()
    {
        SumCountVoxel();
        RenderingMeshAsync();
    }

    
    private void SumCountVoxel()
    {
        ObjectData.CountActiveVoxel = 0;
        for (int x = 0; x < ObjectData.Size.x; x++)
        {
            for (int y = 0; y < ObjectData.Size.y; y++)
            {
                for (int z = 0; z < ObjectData.Size.z; z++)
                {
                    if (ObjectData.Voxel[x, y, z] != BlockType.Air)
                        ObjectData.CountActiveVoxel += 1;
                }
            }
        }
    }

    

    public async Task RenderingMeshAsync()
    {
        await _semaphore.WaitAsync();
        try
        {
            ChankMeshData data = await Task.Run(() => GenerateMeshData());
            ApplyMeshData(data); 
        }
        finally
        {
            _semaphore.Release();
        }

    }
    private ChankMeshData GenerateMeshData()
    {
        var verts = new List<Vector3>();
        var tris = new List<int>();
        var uvs = new List<Vector2>();
        int activeVoxels = 0;

        for (int x = 0; x < ObjectData.Size.x; x++)
        {
            for (int y = 0; y < ObjectData.Size.y; y++)
            {
                for (int z = 0; z < ObjectData.Size.z; z++)
                {
                    if (ObjectData.Voxel[x, y, z] == BlockType.Air) { continue; }
                    activeVoxels++;
                    Vector3Int position = new Vector3Int(x, y, z);
                    if (GetVoxelAtPosition(position + Right) == BlockType.Air) GenerateSideX_Right(position, verts, tris, uvs);
                    ;
                    if (GetVoxelAtPosition(position + Left) == BlockType.Air) GenerateSideX_Left(position, verts, tris, uvs);
                    if (GetVoxelAtPosition(position + Up) == BlockType.Air) GenerateSideY_Up(position, verts, tris, uvs);
                    if (GetVoxelAtPosition(position + Down) == BlockType.Air) GenerateSideY_Down(position, verts, tris, uvs);
                    if (GetVoxelAtPosition(position + Forward) == BlockType.Air) GenerateSideZ_Forward(position, verts, tris, uvs);
                    if (GetVoxelAtPosition(position + Back) == BlockType.Air) GenerateSideZ_Back(position, verts, tris, uvs);
                }
            }
        }
        ChankMeshData chankMeshData = new ChankMeshData();
        chankMeshData.Vertices = verts.ToArray();
        chankMeshData.Triangles = tris.ToArray();
        chankMeshData.UVs = uvs.ToArray();
        chankMeshData.CountActiveVoxel = activeVoxels;
        return chankMeshData;
    }

    public void DisableChank()
    {
        meshRenderer.enabled = false;
        voxelCollider.enabled = false;
    }
    public void EnableChank()
    {
        meshRenderer.enabled = true;
        voxelCollider.enabled = true;
    }
    private void ApplyMeshData(ChankMeshData data)
    {
        if (data.CountActiveVoxel <= 0 || data.Triangles.Length <= 0)
        {
            DisableChank();
            return;
        }

        meshRenderer.enabled = true;
        voxelCollider.enabled = true;

        chankMesh.Clear();
        chankMesh.vertices = data.Vertices;
        chankMesh.triangles = data.Triangles;
        chankMesh.uv = data.UVs;
        chankMesh.RecalculateNormals();
        chankMesh.RecalculateBounds();
        meshFilter.mesh = chankMesh;
        meshFilter.sharedMesh = chankMesh;
        voxelCollider.Bake();

    }



    private BlockType GetVoxelAtPosition(Vector3Int positionVoxel)
    {

        if (positionVoxel.x >= 0 && positionVoxel.x < ObjectData.Size.x &&
           positionVoxel.y >= 0 && positionVoxel.y < ObjectData.Size.y &&
           positionVoxel.z >= 0 && positionVoxel.z < ObjectData.Size.z)
        {
            return ObjectData.Voxel[positionVoxel.x, positionVoxel.y, positionVoxel.z];
        }
        
            return BlockType.Air;
        
    }


    private void GenerateSideZ_Back(Vector3Int voxelPositint, List<Vector3> verts, List<int> tris, List<Vector2> uvs)
    {

        verts.Add((new Vector3(0, 0, 0) + voxelPositint) * ObjectData.VoxelSceil);
        verts.Add((new Vector3(0, 1, 0) + voxelPositint) * ObjectData.VoxelSceil);
        verts.Add((new Vector3(1, 0, 0) + voxelPositint) * ObjectData.VoxelSceil);
        verts.Add((new Vector3(1, 1, 0) + voxelPositint) * ObjectData.VoxelSceil);

        AddLastVerticiesTringls(verts, tris, uvs);
    }
    private void GenerateSideZ_Forward(Vector3Int voxelPositint, List<Vector3> verts, List<int> tris, List<Vector2> uvs)
    {

        verts.Add((new Vector3(0, 0, 1) + voxelPositint) * ObjectData.VoxelSceil);
        verts.Add((new Vector3(1, 0, 1) + voxelPositint) * ObjectData.VoxelSceil);
        verts.Add((new Vector3(0, 1, 1) + voxelPositint) * ObjectData.VoxelSceil);
        verts.Add((new Vector3(1, 1, 1) + voxelPositint) * ObjectData.VoxelSceil);
        AddLastVerticiesTringls(verts, tris, uvs);
    }

    private void GenerateSideX_Left(Vector3Int voxelPositint, List<Vector3> verts, List<int> tris, List<Vector2> uvs)
    {

        verts.Add((new Vector3(0, 0, 0) + voxelPositint) * ObjectData.VoxelSceil);
        verts.Add((new Vector3(0, 0, 1) + voxelPositint) * ObjectData.VoxelSceil);
        verts.Add((new Vector3(0, 1, 0) + voxelPositint) * ObjectData.VoxelSceil);
        verts.Add((new Vector3(0, 1, 1) + voxelPositint) * ObjectData.VoxelSceil);

        AddLastVerticiesTringls(verts, tris, uvs);
    }
    private void GenerateSideX_Right(Vector3Int voxelPositint, List<Vector3> verts, List<int> tris, List<Vector2> uvs)
    {
        verts.Add((new Vector3(1, 0, 0) + voxelPositint) * ObjectData.VoxelSceil);
        verts.Add((new Vector3(1, 1, 0) + voxelPositint) * ObjectData.VoxelSceil);
        verts.Add((new Vector3(1, 0, 1) + voxelPositint) * ObjectData.VoxelSceil);
        verts.Add((new Vector3(1, 1, 1) + voxelPositint) * ObjectData.VoxelSceil);

        AddLastVerticiesTringls(verts, tris, uvs);
    }

    private void GenerateSideY_Down(Vector3Int voxelPositint, List<Vector3> verts, List<int> tris, List<Vector2> uvs)
    {

        verts.Add((new Vector3(0, 0, 0) + voxelPositint) * ObjectData.VoxelSceil);
        verts.Add((new Vector3(1, 0, 0) + voxelPositint) * ObjectData.VoxelSceil);
        verts.Add((new Vector3(0, 0, 1) + voxelPositint) * ObjectData.VoxelSceil);
        verts.Add((new Vector3(1, 0, 1) + voxelPositint) * ObjectData.VoxelSceil);

        AddLastVerticiesTringls(verts, tris, uvs);
    }
    private void GenerateSideY_Up(Vector3Int voxelPositint, List<Vector3> verts, List<int> tris, List<Vector2> uvs)
    {
        verts.Add((new Vector3(0, 1, 0) + voxelPositint) * ObjectData.VoxelSceil);
        verts.Add((new Vector3(0, 1, 1) + voxelPositint) * ObjectData.VoxelSceil);
        verts.Add((new Vector3(1, 1, 0) + voxelPositint) * ObjectData.VoxelSceil);
        verts.Add((new Vector3(1, 1, 1) + voxelPositint) * ObjectData.VoxelSceil);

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
    public async Task<BlockType[,,]> DeleteBlocksAsync(Vector3 worldHitPoint, float worldRadius)
    {
        Vector3 localPoint = transform.InverseTransformPoint(worldHitPoint);
        await _semaphore.WaitAsync(); 
        try
        {
            BlockType[,,] returnVoxel = await Task.Run(() =>
        {
            BlockType[,,] returnVoxel = new BlockType[ObjectData.Size.x, ObjectData.Size.y, ObjectData.Size.z];
            for (int x = 0; x < ObjectData.Size.x; x++)
            {
                for (int y = 0; y < ObjectData.Size.y; y++)
                {
                    for (int z = 0; z < ObjectData.Size.z; z++)
                    {
                        returnVoxel[x, y, z] = BlockType.Air;
                    }
                }
            }

            Vector3Int indexPoint = Vector3Int.FloorToInt(localPoint / ObjectData.VoxelSceil);
            int radius = Mathf.CeilToInt(worldRadius / ObjectData.VoxelSceil);

            float sqrRadius = radius * radius;


            int minX = Mathf.Max(0, indexPoint.x - radius);
            int maxX = Mathf.Min(ObjectData.Size.x - 1, indexPoint.x + radius);

            int minY = Mathf.Max(0, indexPoint.y - radius);
            int maxY = Mathf.Min(ObjectData.Size.y - 1, indexPoint.y + radius);

            int minZ = Mathf.Max(0, indexPoint.z - radius);
            int maxZ = Mathf.Min(ObjectData.Size.z - 1, indexPoint.z + radius);

            int deleted = 0;
            for (int x = minX; x <= maxX; x++)
            {
                for (int y = minY; y <= maxY; y++)
                {
                    for (int z = minZ; z <= maxZ; z++)
                    {
                        if (x < 0 || x >= ObjectData.Size.x ||
                            y < 0 || y >= ObjectData.Size.y ||
                            z < 0 || z >= ObjectData.Size.z)
                        {
                            continue;
                        }

                        int dx = x - indexPoint.x;
                        int dy = y - indexPoint.y;
                        int dz = z - indexPoint.z;

                        if (dx * dx + dy * dy + dz * dz <= sqrRadius)
                        {
                            if (ObjectData.Voxel[x, y, z] != BlockType.Air)
                            {
                                returnVoxel[x, y, z] = ObjectData.Voxel[x, y, z];
                                ObjectData.Voxel[x, y, z] = BlockType.Air;
                                deleted++;

                            }

                        }

                    }
                }
            }
            ObjectData.CountActiveVoxel -= deleted;
            return returnVoxel;
        });
            return returnVoxel;
        }
        finally
        {
            _semaphore.Release();
        }
    }
    /*public async void ExplosionObjectChanks(float worldRadius, Vector3 worldHitPoint)
    {
        Vector3Int centerChunk = Vector3Int.FloorToInt(worldHitPoint / (ChankData.ChankSize * ChankData.VoxelSceil));
        int radiusChank = Mathf.CeilToInt(worldRadius / (ChankData.ChankSize * ChankData.VoxelSceil));
        List<Vector3> PositionDeleteVoxel = new List<Vector3>();
        var deleteTasks = new List<Task<BlockType[,,]>>();

        deleteTasks.Add(DeleteBlocksAsync(worldHitPoint, worldRadius));


        await Task.WhenAll(deleteTasks);


        var renderTasks = new List<Task>();




        renderTasks.Add(RenderingMeshAsync());
                    
        await Task.WhenAll(renderTasks);

        if (deleteTasks.Count > 0)
        {

            Vector3 MinPosition = gameObject.transform.position - ObjectData.Size/2;
            Vector3Int MaxPosition = gameObject.transform.position - ObjectData.Size / 2;
            
            Vector3Int Size = (MaxPosition - MinPosition + Vector3Int.one) * ChankData.ChankSize;
            BlockType[,,] allDeletedVoxels = new BlockType[Size.x, Size.y, Size.z];
            for (int x = 0; x < Size.x; x++)
            {
                for (int y = 0; y < Size.y; y++)
                {
                    for (int z = 0; z < Size.z; z++)
                    {
                        allDeletedVoxels[x, y, z] = BlockType.Air;
                    }
                }
            }

            for (int i = 0; i < deleteTasks.Count; i++)
            {
                var Data = deleteTasks[i].GetAwaiter().GetResult();

                Vector3Int positionChank = Data.Item2 - MinPosition;
                for (int x = 0; x < ChankData.ChankSize; x++)
                {
                    for (int y = 0; y < ChankData.ChankSize; y++)
                    {
                        for (int z = 0; z < ChankData.ChankSize; z++)
                        {
                            allDeletedVoxels[x + positionChank.x * ChankData.ChankSize, y + positionChank.y * ChankData.ChankSize, z + positionChank.z * ChankData.ChankSize] = Data.Item1[x, y, z];
                        }
                    }
                }
            }

            MoveObjectData newObjectData = new MoveObjectData(allDeletedVoxels, Size);

            GameObject newObject = Instantiate(MovingObjectPrefab, (MaxPosition + MinPosition) * ChankData.ChankSize / 2, Quaternion.identity);
            newObject.GetComponent<ObjectRendererAsink>().ObjectData = newObjectData;

        }*/

    }
