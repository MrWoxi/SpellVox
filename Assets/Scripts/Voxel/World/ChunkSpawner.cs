using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using static Index;

public class ChunkSpawner : MonoBehaviour
{

    bool _spawning = false;
    [SerializeField] int ChunkViewRadiusY = 10;
    [SerializeField] int ChunkViewRadiusXZ = 4;

    [SerializeField] GameObject player;
    [SerializeField] ChunkManager chunkManager;
    [SerializeField] TerrainGenerator terrainGenerator;
    Vector3Int previousPlayerChunkPosition = new Vector3Int(int.MinValue, int.MinValue, int.MinValue);

    private Rigidbody playerBody;
    private bool initialSpawnReady;

    private void Start()
    {
        if (player == null) return;

        playerBody = player.GetComponent<Rigidbody>();
        if (playerBody == null) return;

        playerBody.linearVelocity = Vector3.zero;
        playerBody.useGravity = false;
        playerBody.isKinematic = true;
    }

    private async void FixedUpdate()
    {
        if (player == null) return;

        Vector3Int playerPosition = Vector3Int.FloorToInt(player.transform.position);
        Vector3Int playerChunkPosition = new Vector3Int(
            playerPosition.x & ~(ChunkData.ChunkSize - 1),
            playerPosition.y & ~(ChunkData.ChunkSize - 1),
            playerPosition.z & ~(ChunkData.ChunkSize - 1));
        if (previousPlayerChunkPosition == playerChunkPosition) return;


        if (_spawning) return;    
        _spawning = true;

        previousPlayerChunkPosition = playerChunkPosition;
        try
        {
            await SpawnNewChunks(playerChunkPosition);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
        }
        finally
        {
            _spawning = false;
        }
    }

    private void DisableChunks(Vector3Int playerChunkPosition)
    {
        foreach (KeyValuePair<Vector3Int, GameObject> pair in chunkManager.ChunksGameObject)
        {
            Vector3Int position = pair.Key;
            GameObject chunk = pair.Value;
            bool isVisibleToPlayer =
                Mathf.Abs(position.x - playerChunkPosition.x) <= ChunkViewRadiusXZ * ChunkData.ChunkSize &&
                Mathf.Abs(position.z - playerChunkPosition.z) <= ChunkViewRadiusXZ * ChunkData.ChunkSize;

            if (!isVisibleToPlayer)
            {
                chunk.GetComponent<ChunkRendererAsync>().DisableChunk();
            }
            else
            {
                chunk.GetComponent<ChunkRendererAsync>().EnableChunk();
            }
        }
    }

    public void SpawnChunk(Vector3Int chunkPosition)
    {
        ChunkData chunkData = terrainGenerator.GenerateChunkData(chunkPosition);


            GameObject newChunk = Instantiate(
            chunkManager.ChunkPrefab,
            chunkData.ChunkPosition,
            Quaternion.identity,
            gameObject.transform);

            newChunk.GetComponent<ChunkRendererAsync>().chunkData = chunkData;
            chunkManager.ChunksData.Add(chunkData.ChunkPosition, chunkData);
            chunkManager.ChunksGameObject.Add(chunkData.ChunkPosition, newChunk);
            chunkManager.ChunksIsActive.Add(chunkData.ChunkPosition, false);
        

    }
    public void SpawnChunk(ChunkData chunkData)
    {
        GameObject newChunk = Instantiate(
            chunkManager.ChunkPrefab,
            chunkData.ChunkPosition,
            Quaternion.identity,
            gameObject.transform);

        newChunk.GetComponent<ChunkRendererAsync>().chunkData = chunkData;
        chunkManager.ChunksData.Add(chunkData.ChunkPosition, chunkData);
        chunkManager.ChunksGameObject.Add(chunkData.ChunkPosition, newChunk);
        chunkManager.ChunksIsActive.Add(chunkData.ChunkPosition, false);
    }
    private ChunkData[] GenerateChunksData(Vector3Int playerChunkPosition)
    {
        
        List <ChunkData> AddChunks = new List<ChunkData>();
        for (int x = playerChunkPosition.x - ChunkViewRadiusXZ * ChunkData.ChunkSize; x < playerChunkPosition.x + ChunkViewRadiusXZ * ChunkData.ChunkSize; x += ChunkData.ChunkSize)
        {
            for (int y = playerChunkPosition.y - ChunkViewRadiusY * ChunkData.ChunkSize; y < playerChunkPosition.y + ChunkViewRadiusY * ChunkData.ChunkSize; y += ChunkData.ChunkSize)
            {
                for (int z = playerChunkPosition.z - ChunkViewRadiusXZ * ChunkData.ChunkSize; z < playerChunkPosition.z + ChunkViewRadiusXZ * ChunkData.ChunkSize; z += ChunkData.ChunkSize)
                {
                    Vector3Int positionChunk = new Vector3Int(x, y, z);
                    if (chunkManager.ChunksGameObject.TryGetValue(positionChunk, out GameObject existingChunk)) continue;

                    ChunkData chunkData = terrainGenerator.GenerateChunkData(positionChunk);
                    AddChunks.Add(chunkData);
                    
                }
            }
        }
        return AddChunks.ToArray();
    }
    private void SpawnGameObjectChunks(ChunkData[] chunksData)
    {
        foreach(var chunk in chunksData)
        {
            SpawnChunk(chunk);
        }
    }
    private async Task RenderNewChunks(ChunkData [] chunksData)
    {
        var renderTasks = new List<Task>();
        foreach (var chunk in chunksData)
        {
            renderTasks.Add(chunkManager.ChunksGameObject[chunk.ChunkPosition].GetComponent<ChunkRendererAsync>().RenderingMeshAsync());
        }
        await Task.WhenAll(renderTasks);
    }
    private async Task SpawnNewChunks(Vector3Int playerChunkPosition)
    {
        if (!initialSpawnReady)
        {
            await PrepareSafeSpawn(playerChunkPosition);
            initialSpawnReady = true;
        }

        var TaskGenerateChunksData = Task.Run(() => GenerateChunksData(playerChunkPosition));

        ChunkData[] ChunksData = await TaskGenerateChunksData;

        SpawnGameObjectChunks(ChunksData);
        await RenderNewChunks(ChunksData);
    }

    private async Task PrepareSafeSpawn(Vector3Int playerChunkPosition)
    {
        Vector3Int lowerChunkPosition = new Vector3Int(playerChunkPosition.x, -ChunkData.ChunkSize, playerChunkPosition.z);
        Vector3Int surfaceChunkPosition = new Vector3Int(playerChunkPosition.x, 0, playerChunkPosition.z);

        ChunkData[] spawnChunks = await Task.Run(() => new[]
        {
            terrainGenerator.GenerateChunkData(lowerChunkPosition),
            terrainGenerator.GenerateChunkData(surfaceChunkPosition)
        });

        var chunksToRender = new List<ChunkData>();
        foreach (ChunkData chunkData in spawnChunks)
        {
            if (chunkManager.ChunksGameObject.ContainsKey(chunkData.ChunkPosition))
                continue;

            SpawnChunk(chunkData);
            chunksToRender.Add(chunkData);
        }

        if (chunksToRender.Count > 0)
            await RenderNewChunks(chunksToRender.ToArray());

        Physics.SyncTransforms();
        PlacePlayerOnSurface();
    }

    private void PlacePlayerOnSurface()
    {
        if (player == null || playerBody == null) return;

        Vector3 rayOrigin = new Vector3(player.transform.position.x, 128f, player.transform.position.z);
        Collider playerCollider = player.GetComponent<Collider>();
        float halfHeight = playerCollider != null ? playerCollider.bounds.extents.y : 1f;
        bool colliderWasEnabled = playerCollider != null && playerCollider.enabled;
        if (playerCollider != null) playerCollider.enabled = false;
        Physics.SyncTransforms();

        if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, 512f, ~0, QueryTriggerInteraction.Ignore))
            player.transform.position = hit.point + Vector3.up * (halfHeight + 0.15f);

        if (playerCollider != null) playerCollider.enabled = colliderWasEnabled;

        playerBody.linearVelocity = Vector3.zero;
        playerBody.isKinematic = false;
        playerBody.useGravity = true;
    }
    [ContextMenu("Update Lokarion")]
    public void ReSpawnChunk()
    {
        foreach(GameObject chunk in chunkManager.ChunksGameObject.Values)
        {
            Destroy(chunk);
        }
        chunkManager.ChunksData.Clear();
        chunkManager.ChunksGameObject.Clear();
        chunkManager.ChunksIsActive.Clear();
        terrainGenerator.UpdateNoise();
        previousPlayerChunkPosition = new Vector3Int(int.MinValue, int.MinValue, int.MinValue);
        initialSpawnReady = false;

    }
}
