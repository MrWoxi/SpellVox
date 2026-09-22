using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

public class ChunkSpawner : MonoBehaviour
{
    public ChunkDataObject Tree;
    [SerializeField] int ChunkViewRadiusY = 10;
    [SerializeField] int ChunkViewRadiusXZ = 4;

    [SerializeField] GameObject player;
    [SerializeField] ChunkManager worldChunks;
    [SerializeField] TerrainGenerator terrainGenerator;

    Vector3Int previousPlayerChunkPosition;

    float chunkWorldSize = ChunkData.ChunkSize;

    private void Awake()
    {
        worldChunks = GetComponent<ChunkManager>();

        previousPlayerChunkPosition = new Vector3Int(0, 0, 0);
    }
    private void FixedUpdate()
    {
        if (player == null) return;

        Vector3 playerPosition = player.transform.position;
        Vector3Int playerChunkPosition = Vector3Int.FloorToInt(playerPosition / chunkWorldSize);
        if (previousPlayerChunkPosition == playerChunkPosition) return;

        previousPlayerChunkPosition = playerChunkPosition;
        SpawnNewChunks(playerChunkPosition);
        //DisableChunks(playerChunkPosition);
    }

    private void DisableChunks(Vector3Int playerChunkPosition)
    {
        foreach (KeyValuePair<Vector3Int, GameObject> pair in worldChunks.ChunksGameObject)
        {
            Vector3Int position = pair.Key;
            GameObject chunk = pair.Value;
            bool isVisibleToPlayer =
                Mathf.Abs(position.x - playerChunkPosition.x) <= ChunkViewRadiusXZ &&
                Mathf.Abs(position.z - playerChunkPosition.z) <= ChunkViewRadiusXZ;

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

    private void SpawnNewChunks(Vector3Int playerChunkPosition)
    {
        for (int x = playerChunkPosition.x - ChunkViewRadiusXZ; x < playerChunkPosition.x + ChunkViewRadiusXZ; x++)
        {
            for (int y = playerChunkPosition.y - ChunkViewRadiusY; y < playerChunkPosition.y + ChunkViewRadiusY; y++)
            {
                for (int z = playerChunkPosition.z - ChunkViewRadiusXZ; z < playerChunkPosition.z + ChunkViewRadiusXZ; z++)
                {
                    Vector3Int chunkPosition = new Vector3Int(x, y, z);

                    if (worldChunks.ChunksGameObject.TryGetValue(chunkPosition, out GameObject existingChunk)) continue;

                    ChunkData chunkData = terrainGenerator.GenerateChunkData(chunkPosition);

                    GameObject newChunk = Instantiate(
                        worldChunks.ChunkPrefab,
                        chunkData.ChunkPosition * ChunkData.ChunkSize,
                        Quaternion.identity,
                        gameObject.transform);

                    newChunk.GetComponent<ChunkRendererAsync>().chunkData = chunkData;
                    worldChunks.ChunksData.Add(chunkPosition, chunkData);
                    worldChunks.ChunksGameObject.Add(chunkPosition, newChunk);
                    worldChunks.ChunksIsActive.Add(chunkPosition, false);

                    if(newChunk.GetComponent<ChunkRendererAsync>().chunkData.Blocks != null)
                    {
                        int xBloks, yBloks, zBloks;
                        xBloks = 1;
                        zBloks = 1;

                        yBloks = 1;

                        int index = xBloks + yBloks * ChunkData.ChunkSize + zBloks*ChunkData.ChunkSize * ChunkData.ChunkSize;
                        int index_2 = xBloks + (yBloks + 1) * ChunkData.ChunkSize + zBloks * ChunkData.ChunkSize * ChunkData.ChunkSize;

                    }
                }
            }
        }

        var renderTasks = new List<Task>();

        for (int x = playerChunkPosition.x - ChunkViewRadiusXZ; x < playerChunkPosition.x + ChunkViewRadiusXZ; x++)
        {
            for (int y = playerChunkPosition.y - ChunkViewRadiusY; y < playerChunkPosition.y + ChunkViewRadiusY; y++)
            {
                for (int z = playerChunkPosition.z - ChunkViewRadiusXZ; z < playerChunkPosition.z + ChunkViewRadiusXZ; z++)
                {
                    Vector3Int chunkPosition = new Vector3Int(x, y, z);

                    if (worldChunks.ChunksIsActive[chunkPosition] == false)
                    {
                        worldChunks.ChunksIsActive[chunkPosition] = true;
                        renderTasks.Add(worldChunks.ChunksGameObject[chunkPosition].GetComponent<ChunkRendererAsync>().RenderingMeshAsync());
                    }
                }
            }
        }
    }
}
