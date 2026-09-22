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

                    if (ChunksGameObject.TryGetValue(chunkCoordinate, out GameObject chunk))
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

                    if (ChunksGameObject.TryGetValue(chunkCoordinate, out GameObject chunk))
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

    [ContextMenu("test AddTestStructure()")]
    private void AddTestStructure()
    {
        for(int x = -10; x < 10; x++)
            for (int z = -10; z < 10; z++)
                if(ChunksGameObject.TryGetValue(new Vector3Int(x, 0, z), out var r))
                {
                    AddStructure(new Vector3Int(x * ChunkData.ChunkSize, 0, z * ChunkData.ChunkSize), someStructureField);

                }
    }
    public void AddStructure(Vector3Int position, ChunkDataObject ChunkDataObject)
    {
        if (!ChunkDataObject || ChunkDataObject.Blocks == null) return;

        List<Vector3Int> ChunksPosition = new List<Vector3Int>();

        for (int z = position.z & ~(ChunkData.ChunkSize - 1); z < position.z + ChunkDataObject.Size_Z; z += ChunkData.ChunkSize)
            for (int y = position.y & ~(ChunkData.ChunkSize - 1); y < position.y + ChunkDataObject.Size_Y; y += ChunkData.ChunkSize)
                for (int x = position.x & ~(ChunkData.ChunkSize - 1); x < position.x + ChunkDataObject.Size_X; x += ChunkData.ChunkSize)
                {
                    Vector3Int positionChank = new Vector3Int(x/ ChunkData.ChunkSize, y / ChunkData.ChunkSize, z / ChunkData.ChunkSize);
                    ChunksPosition.Add(positionChank);
                }

        foreach(var chunk in ChunksPosition)
        {
            ChunksGameObject[chunk].GetComponent<ChunkRendererAsync>().AddStructure(position, ChunkDataObject);
        }

        foreach (var chunk in ChunksPosition)
        {
            ChunksGameObject[chunk].GetComponent<ChunkRendererAsync>().RenderingMeshAsync();
        }

    }
}
