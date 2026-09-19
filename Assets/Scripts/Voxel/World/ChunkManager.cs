using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

public class ChunkManager : MonoBehaviour
{

    [NonSerialized] public Dictionary<Vector3Int, ChunkData> ChunkDatas = new Dictionary<Vector3Int, ChunkData>();

    [NonSerialized] public Dictionary<Vector3Int, GameObject> ChunkGameObjects = new Dictionary<Vector3Int, GameObject>();
    [NonSerialized] public Dictionary<Vector3Int, bool> ChunkIsActive = new Dictionary<Vector3Int, bool>();

    public GameObject ChunkPrefab;
    public GameObject MovingObjectPrefab;

    public async Task DestroyBlocksInChunks(float worldRadius, Vector3 worldHitPoint)
    {
        Vector3Int centerChunk = Vector3Int.FloorToInt(worldHitPoint / ChunkData.ChunkSize);
        int chunkRadius = Mathf.CeilToInt(worldRadius / ChunkData.ChunkSize);
        var deleteTasks = new List<Task>();

        for (int x = centerChunk.x - chunkRadius; x <= centerChunk.x + chunkRadius; x++)
        {
            for (int y = centerChunk.y - chunkRadius; y <= centerChunk.y + chunkRadius; y++)
            {
                for (int z = centerChunk.z - chunkRadius; z <= centerChunk.z + chunkRadius; z++)
                {
                    Vector3Int chunkCoordinate = new Vector3Int(x, y, z);

                    if (ChunkGameObjects.TryGetValue(chunkCoordinate, out GameObject chunk))
                    {
                        deleteTasks.Add(chunk.GetComponent<ChunkRendererAsync>().DeleteBlocksAsync(worldHitPoint, worldRadius));
                    }
                }
            }
        }

        await Task.WhenAll(deleteTasks);

        var renderTasks = new List<Task>();
        for (int x = centerChunk.x - chunkRadius; x <= centerChunk.x + chunkRadius; x++)
        {
            for (int y = centerChunk.y - chunkRadius; y <= centerChunk.y + chunkRadius; y++)
            {
                for (int z = centerChunk.z - chunkRadius; z <= centerChunk.z + chunkRadius; z++)
                {
                    Vector3Int chunkCoordinate = new Vector3Int(x, y, z);

                    if (ChunkGameObjects.TryGetValue(chunkCoordinate, out GameObject chunk))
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
        Vector3Int centerChunk = Vector3Int.FloorToInt(worldHitPoint / ChunkData.ChunkSize);
        int chunkRadius = Mathf.CeilToInt(worldRadius / ChunkData.ChunkSize);
        var buildTasks = new List<Task>();

        for (int x = centerChunk.x - chunkRadius; x <= centerChunk.x + chunkRadius; x++)
        {
            for (int y = centerChunk.y - chunkRadius; y <= centerChunk.y + chunkRadius; y++)
            {
                for (int z = centerChunk.z - chunkRadius; z <= centerChunk.z + chunkRadius; z++)
                {
                    Vector3Int chunkCoordinate = new Vector3Int(x, y, z);

                    if (ChunkGameObjects.TryGetValue(chunkCoordinate, out GameObject chunk))
                    {
                        buildTasks.Add(chunk.GetComponent<ChunkRendererAsync>().BuildBlocksAsync(worldHitPoint, worldRadius));
                    }
                }
            }
        }

        await Task.WhenAll(buildTasks);

        var renderTasks = new List<Task>();
        for (int x = centerChunk.x - chunkRadius; x <= centerChunk.x + chunkRadius; x++)
        {
            for (int y = centerChunk.y - chunkRadius; y <= centerChunk.y + chunkRadius; y++)
            {
                for (int z = centerChunk.z - chunkRadius; z <= centerChunk.z + chunkRadius; z++)
                {
                    Vector3Int chunkCoordinate = new Vector3Int(x, y, z);

                    if (ChunkGameObjects.TryGetValue(chunkCoordinate, out GameObject chunk))
                    {
                        renderTasks.Add(chunk.GetComponent<ChunkRendererAsync>().RenderingMeshAsync());
                    }
                }
            }
        }
        await Task.WhenAll(renderTasks);
    }
}
