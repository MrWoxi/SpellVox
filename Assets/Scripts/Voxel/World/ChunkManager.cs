using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

public class ChunkManager : MonoBehaviour
{

    [NonSerialized] public Dictionary<Vector3Int, ChunkData> ChunksData = new Dictionary<Vector3Int, ChunkData>();

    [NonSerialized] public Dictionary<Vector3Int, GameObject> ChunksGameObject = new Dictionary<Vector3Int, GameObject>();
    [NonSerialized] public Dictionary<Vector3Int, bool> ChunksIsActive = new Dictionary<Vector3Int, bool>();

    public GameObject ChunkPrefab;
    public GameObject MovingObjectPrefab;

    public async Task DestroyBlocksInChunks(float worldRadius, Vector3 worldHitPoint)
    {
        Vector3Int centerChunk = Vector3Int.FloorToInt(worldHitPoint);
        int chunkRadius = Mathf.CeilToInt(worldRadius);
        var deleteTasks = new List<Task>();

        for (int x = (centerChunk.x - chunkRadius) & ~(ChunkData.ChunkSize - 1); x <= centerChunk.x + chunkRadius; x += ChunkData.ChunkSize)
        {
            for (int y = (centerChunk.y - chunkRadius) & ~(ChunkData.ChunkSize - 1); y <= centerChunk.y + chunkRadius; y += ChunkData.ChunkSize)
            {
                for (int z = (centerChunk.z - chunkRadius) & ~(ChunkData.ChunkSize - 1); z <= centerChunk.z + chunkRadius; z += ChunkData.ChunkSize)
                {
                    Vector3Int chunkCoordinate = new Vector3Int(x, y, z);

                    if (ChunksGameObject.TryGetValue(chunkCoordinate, out GameObject chunk))
                    {
                        deleteTasks.Add(chunk.GetComponent<ChunkRendererAsync>().DeleteBlocksAsync(worldHitPoint, worldRadius));
                    }
                }
            }
        }

        await Task.WhenAll(deleteTasks);

        var renderTasks = new List<Task>();
        for (int x = (centerChunk.x - chunkRadius) & ~(ChunkData.ChunkSize - 1); x <= centerChunk.x + chunkRadius; x += ChunkData.ChunkSize)
        {
            for (int y = (centerChunk.y - chunkRadius) & ~(ChunkData.ChunkSize - 1); y <= centerChunk.y + chunkRadius; y += ChunkData.ChunkSize)
            {
                for (int z = (centerChunk.z - chunkRadius) & ~(ChunkData.ChunkSize - 1); z <= centerChunk.z + chunkRadius; z += ChunkData.ChunkSize)
                {
                    Vector3Int chunkCoordinate = new Vector3Int(x, y, z);

                    if (ChunksGameObject.TryGetValue(chunkCoordinate, out GameObject chunk))
                    {
                        renderTasks.Add(chunk.GetComponent<ChunkRendererAsync>().RenderingMeshAsync());
                    }
                }
            }
        }
        await Task.WhenAll(renderTasks);
    }

    public async Task BuildBlocksInChunks(float worldRadius, Vector3 worldHitPoint)
    {
        Vector3Int centerChunk = Vector3Int.FloorToInt(worldHitPoint);
        int chunkRadius = Mathf.CeilToInt(worldRadius);
        var buildTasks = new List<Task>();

        for (int x = (centerChunk.x - chunkRadius) & ~(ChunkData.ChunkSize - 1); x <= centerChunk.x + chunkRadius; x += ChunkData.ChunkSize)
        {
            for (int y = (centerChunk.y - chunkRadius) & ~(ChunkData.ChunkSize - 1); y <= centerChunk.y + chunkRadius; y += ChunkData.ChunkSize)
            {
                for (int z = (centerChunk.z - chunkRadius) & ~(ChunkData.ChunkSize - 1); z <= centerChunk.z + chunkRadius; z += ChunkData.ChunkSize)
                {
                    Vector3Int chunkCoordinate = new Vector3Int(x, y, z);

                    if (ChunksGameObject.TryGetValue(chunkCoordinate, out GameObject chunk))
                    {
                        buildTasks.Add(chunk.GetComponent<ChunkRendererAsync>().BuildBlocksAsync(worldHitPoint, worldRadius));
                    }
                }
            }
        }

        await Task.WhenAll(buildTasks);

        var renderTasks = new List<Task>();
        for (int x = (centerChunk.x - chunkRadius) & ~(ChunkData.ChunkSize - 1); x <= centerChunk.x + chunkRadius; x += ChunkData.ChunkSize)
        {
            for (int y = (centerChunk.y - chunkRadius) & ~(ChunkData.ChunkSize - 1); y <= centerChunk.y + chunkRadius; y += ChunkData.ChunkSize)
            {
                for (int z = (centerChunk.z - chunkRadius) & ~(ChunkData.ChunkSize - 1); z <= centerChunk.z + chunkRadius; z += ChunkData.ChunkSize)
                {
                    Vector3Int chunkCoordinate = new Vector3Int(x, y, z);

                    if (ChunksGameObject.TryGetValue(chunkCoordinate, out GameObject chunk))
                    {
                        renderTasks.Add(chunk.GetComponent<ChunkRendererAsync>().RenderingMeshAsync());
                    }
                }
            }
        }
        await Task.WhenAll(renderTasks);
    }

    public ChunkDataObject someStructureField;



    public void AddStructure(Vector3Int position, ChunkDataObject ChunkDataObject)
    {
        if (!ChunkDataObject || ChunkDataObject.Blocks == null) return;

        List<GameObject> Chunks = new List<GameObject>();

        for (int z = position.z & ~(ChunkData.ChunkSize - 1); z < position.z + ChunkDataObject.Size_Z; z += ChunkData.ChunkSize)
            for (int y = position.y & ~(ChunkData.ChunkSize - 1); y < position.y + ChunkDataObject.Size_Y; y += ChunkData.ChunkSize)
                for (int x = position.x & ~(ChunkData.ChunkSize - 1); x < position.x + ChunkDataObject.Size_X; x += ChunkData.ChunkSize)
                {
                    Vector3Int positionChank = new Vector3Int(x, y, z);
                    if(ChunksGameObject.TryGetValue(positionChank, out var ChankGameobject))
                        Chunks.Add(ChankGameobject);
                }

        foreach(var chunk in Chunks)
        {
            chunk.GetComponent<ChunkRendererAsync>().ReplaceOnStructure(position, ChunkDataObject);
        }

        foreach (var chunk in Chunks)
        {
            chunk.GetComponent<ChunkRendererAsync>().RenderingMeshAsync();
        }

    }

    public void ReplaceOnStructure(Vector3Int position, ChunkDataObject ChunkDataObject)
    {
        if (!ChunkDataObject || ChunkDataObject.Blocks == null) return;



        List<GameObject> Chunks = new List<GameObject>();

        for (int z = position.z & ~(ChunkData.ChunkSize - 1); z < position.z + ChunkDataObject.Size_Z; z += ChunkData.ChunkSize)
            for (int y = position.y & ~(ChunkData.ChunkSize - 1); y < position.y + ChunkDataObject.Size_Y; y += ChunkData.ChunkSize)
                for (int x = position.x & ~(ChunkData.ChunkSize - 1); x < position.x + ChunkDataObject.Size_X; x += ChunkData.ChunkSize)
                {
                    Vector3Int positionChank = new Vector3Int(x, y, z);
                    if (ChunksGameObject.TryGetValue(positionChank, out var ChankGameobject))
                        Chunks.Add(ChankGameobject);
                }

        foreach (var chunk in Chunks)
        {
            chunk.GetComponent<ChunkRendererAsync>().ReplaceOnStructure(position, ChunkDataObject);
        }

        foreach (var chunk in Chunks)
        {
            chunk.GetComponent<ChunkRendererAsync>().RenderingMeshAsync();
        }

    }
}
