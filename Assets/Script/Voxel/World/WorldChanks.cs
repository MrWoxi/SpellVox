using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;



public class WorldChanks : MonoBehaviour
{
    public static List<TKey> GetRandomItems<TKey, TValue>(
     IDictionary<TKey, TValue> dict, int count)
    {
        var rnd = new System.Random();
        var result = new List<TKey>(count);
        int i = 0;

        foreach (var item in dict.Keys)
        {
            if (i < count)
            {
                result.Add(item);
            }
            else
            {
                int j = rnd.Next(i + 1);
                if (j < count)
                    result[j] = item;
            }
            i++;
        }

        return result;
    }
    [NonSerialized] public Dictionary<Vector3Int, ChankData> ChankDatas = new Dictionary<Vector3Int, ChankData>();

    [NonSerialized] public Dictionary<Vector3Int, GameObject> ChankGameObjects = new Dictionary<Vector3Int, GameObject>();
    [NonSerialized] public Dictionary<Vector3Int, bool> ChankIsActive = new Dictionary<Vector3Int, bool>();

    public GameObject ChankPrebaf;
    public GameObject MovingObjectPrefab;

    public async Task ExplosionBlockChanks(float worldRadius, Vector3 worldHitPoint)
    {
        Vector3Int centerChunk = Vector3Int.FloorToInt(worldHitPoint / (ChankData.ChankSize * ChankData.VoxelSceil));
        int radiusChank = Mathf.CeilToInt(worldRadius / (ChankData.ChankSize * ChankData.VoxelSceil));
        List<Vector3> PositionDeleteVoxel = new List<Vector3>();
        var deleteTasks = new List<Task>();

        for (int x = centerChunk.x - radiusChank; x <= centerChunk.x + radiusChank; x++)
        {
            for (int y = centerChunk.y - radiusChank; y <= centerChunk.y + radiusChank; y++)
            {
                for (int z = centerChunk.z - radiusChank; z <= centerChunk.z + radiusChank; z++)
                {
                    Vector3Int chunkCoord = new Vector3Int(x, y, z);


                    if (ChankGameObjects.TryGetValue(chunkCoord, out GameObject chank))
                    {
                        deleteTasks.Add(chank.GetComponent<ChankRendererAsink>().DeleteBlocksAsync(worldHitPoint, worldRadius));
                    }

                }
            }
        }

        await Task.WhenAll(deleteTasks);


        var renderTasks = new List<Task>();
        for (int x = centerChunk.x - radiusChank; x <= centerChunk.x + radiusChank; x++)
        {
            for (int y = centerChunk.y - radiusChank; y <= centerChunk.y + radiusChank; y++)
            {
                for (int z = centerChunk.z - radiusChank; z <= centerChunk.z + radiusChank; z++)
                {
                    Vector3Int chunkCoord = new Vector3Int(x, y, z);


                    if (ChankGameObjects.TryGetValue(chunkCoord, out GameObject chank))
                    {
                        renderTasks.Add(chank.GetComponent<ChankRendererAsink>().RenderingMeshAsync());
                    }

                }
            }
        }
        await Task.WhenAll(renderTasks);

     

    }

    public async Task BuildBlockChanks(float worldRadius, Vector3 worldHitPoint)
    {
        Vector3Int centerChunk = Vector3Int.FloorToInt(worldHitPoint / (ChankData.ChankSize * ChankData.VoxelSceil));
        int radiusChank = Mathf.CeilToInt(worldRadius / (ChankData.ChankSize * ChankData.VoxelSceil));
        List<Vector3> PositionDeleteVoxel = new List<Vector3>();
        var buildTasks = new List<Task>();

        for (int x = centerChunk.x - radiusChank; x <= centerChunk.x + radiusChank; x++)
        {
            for (int y = centerChunk.y - radiusChank; y <= centerChunk.y + radiusChank; y++)
            {
                for (int z = centerChunk.z - radiusChank; z <= centerChunk.z + radiusChank; z++)
                {
                    Vector3Int chunkCoord = new Vector3Int(x, y, z);


                    if (ChankGameObjects.TryGetValue(chunkCoord, out GameObject chank))
                    {
                        buildTasks.Add(chank.GetComponent<ChankRendererAsink>().BuildBlocksAsync(worldHitPoint, worldRadius));
                    }

                }
            }
        }

        await Task.WhenAll(buildTasks);


        var renderTasks = new List<Task>();
        for (int x = centerChunk.x - radiusChank; x <= centerChunk.x + radiusChank; x++)
        {
            for (int y = centerChunk.y - radiusChank; y <= centerChunk.y + radiusChank; y++)
            {
                for (int z = centerChunk.z - radiusChank; z <= centerChunk.z + radiusChank; z++)
                {
                    Vector3Int chunkCoord = new Vector3Int(x, y, z);


                    if (ChankGameObjects.TryGetValue(chunkCoord, out GameObject chank))
                    {
                        renderTasks.Add(chank.GetComponent<ChankRendererAsink>().RenderingMeshAsync());
                    }

                }
            }
        }
        await Task.WhenAll(renderTasks);



    }
}
