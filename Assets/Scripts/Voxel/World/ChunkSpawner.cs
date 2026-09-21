using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

public class ChunkSpawner : MonoBehaviour
{
    [SerializeField] int ChunkViewRadiusY = 10;
    [SerializeField] int ChunkViewRadiusXZ = 4;

    [SerializeField] GameObject player;
    [SerializeField] ChunkManager worldChunks;
    [SerializeField] TerrainGenerator terrainGenerator;

    Vector3Int previousPlayerChunkPosition;

    float chunkWorldSize = ChunkData.ChunkSize * ChunkData.VoxelScale;

    private void Awake()
    {
        worldChunks = GetComponent<ChunkManager>();

        previousPlayerChunkPosition = new Vector3Int(0, 0, 0);
    }
    private void FixedUpdate()
    {
        if (player == null) return;

        Vector3 playerPosition = player.transform.position;
        Vector3Int playerChunkPosition = Vector3Int.CeilToInt(playerPosition / chunkWorldSize);
        if (previousPlayerChunkPosition == playerChunkPosition) return;

        previousPlayerChunkPosition = playerChunkPosition;
        SpawnNewChunks(playerChunkPosition);
        //DisableChunks(playerChunkPosition);
    }

    private void DisableChunks(Vector3Int playerChunkPosition)
    {
        foreach (KeyValuePair<Vector3Int, GameObject> pair in worldChunks.ChunkGameObjects)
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

    private async void SpawnNewChunks(Vector3Int playerChunkPosition)
    {
        for (int x = playerChunkPosition.x - ChunkViewRadiusXZ; x < playerChunkPosition.x + ChunkViewRadiusXZ; x++)
        {
            for (int y = playerChunkPosition.y - ChunkViewRadiusY; y < playerChunkPosition.y + ChunkViewRadiusY; y++)
            {
                for (int z = playerChunkPosition.z - ChunkViewRadiusXZ; z < playerChunkPosition.z + ChunkViewRadiusXZ; z++)
                {
                    Vector3Int chunkPosition = new Vector3Int(x, y, z);

                    if (worldChunks.ChunkGameObjects.TryGetValue(chunkPosition, out GameObject existingChunk)) continue;

                    ChunkData chunkData = new ChunkData();

                    chunkData.Voxels = terrainGenerator.GenerateChunkData(chunkPosition);
                    chunkData.ChunkPosition = chunkPosition;


                    GameObject newChunk = Instantiate(
                        worldChunks.ChunkPrefab,
                        new Vector3(x * chunkWorldSize, y * chunkWorldSize, z * chunkWorldSize),
                        Quaternion.identity,
                        gameObject.transform);


                    newChunk.GetComponent<ChunkRendererAsync>().chunkData = chunkData;
                    worldChunks.ChunkDatas.Add(chunkPosition, chunkData);
                    worldChunks.ChunkGameObjects.Add(chunkPosition, newChunk);
                    worldChunks.ChunkIsActive.Add(chunkPosition, false);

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

                    if (worldChunks.ChunkIsActive[chunkPosition] == false)
                    {
                        worldChunks.ChunkIsActive[chunkPosition] = true;
                        renderTasks.Add(worldChunks.ChunkGameObjects[chunkPosition].GetComponent<ChunkRendererAsync>().RenderingMeshAsync());
                        


                    }
                }
            }
        }
        await Task.WhenAll(renderTasks);

       
    }
}
