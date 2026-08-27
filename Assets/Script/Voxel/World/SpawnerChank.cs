using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.VisualScripting;
using UnityEngine;

public class SpawnerChank : MonoBehaviour
{
    [SerializeField] int ChankLookRadiusY = 10;
    [SerializeField] int ChankLookRadiusXZ = 4;

    [SerializeField] GameObject player;
    [SerializeField] WorldChanks worldChanks;
    [SerializeField] TireinGenerator tireinGenerator;
    Vector3Int pastPlayerChankPosition;

    float SizeChank = ChankData.ChankSize * ChankData.VoxelSceil;

    private void Awake()
    {
        worldChanks = GetComponent<WorldChanks>();
        
        pastPlayerChankPosition = new Vector3Int(0,0,0);
    }
    private void FixedUpdate()
    {
        if (player == null) return;

        Vector3 positionPlayer = player.transform.position;
        Vector3Int PlayerChankPosition = Vector3Int.CeilToInt(positionPlayer / SizeChank);
        if (pastPlayerChankPosition == PlayerChankPosition) return;

        pastPlayerChankPosition = PlayerChankPosition;
        SpanwNewChank(PlayerChankPosition);
        //DisableChanks(PlayerChankPosition);

    }
    private async void DisableChanks(Vector3Int PlayerChankPosition)
    {
        var renderTasks = new List<Task>();

        foreach (KeyValuePair<Vector3Int, GameObject> pair in worldChanks.GetComponent<WorldChanks>().ChankGameObjects)
        {
            Vector3Int position = pair.Key;
            GameObject chank = pair.Value;
            bool IsPlayerVision =
                Mathf.Abs(position.x - PlayerChankPosition.x) <= ChankLookRadiusXZ &&
                Mathf.Abs(position.z - PlayerChankPosition.z) <= ChankLookRadiusXZ;
            if (!IsPlayerVision)
            {
                chank.GetComponent<ChankRendererAsink>().DisableChank();
            }
            else
            {
                chank.GetComponent<ChankRendererAsink>().EnableChank();

            }


        }



    }
    private async void SpanwNewChank(Vector3Int PlayerChankPosition)
    {
        for (int x = PlayerChankPosition.x - ChankLookRadiusXZ; x < PlayerChankPosition.x + ChankLookRadiusXZ; x++)
        {
            for (int y = PlayerChankPosition.y - ChankLookRadiusY; y < PlayerChankPosition.y + ChankLookRadiusY; y++)
            {
                for (int z = PlayerChankPosition.z - ChankLookRadiusXZ; z < PlayerChankPosition.z + ChankLookRadiusXZ; z++)
                {
                    Vector3Int positionVoxel = new Vector3Int(x, y, z);

                    if (worldChanks.ChankGameObjects.TryGetValue(positionVoxel, out GameObject chank)) continue;

                    ChankData chankData = new ChankData();

                    chankData.Voxel = tireinGenerator.DetachChankData(positionVoxel);
                    chankData.chankPosition = positionVoxel;
                    GameObject newChank = Instantiate(worldChanks.ChankPrebaf, new Vector3(x * SizeChank, y * SizeChank, z * SizeChank), Quaternion.identity, gameObject.transform);
                    newChank.GetComponent<ChankRendererAsink>().chankData = chankData;
                    worldChanks.ChankDatas.Add(positionVoxel, chankData);
                    worldChanks.ChankGameObjects.Add(positionVoxel, newChank);
                    worldChanks.ChankIsActive.Add(positionVoxel, false);
                }
            }
        }

        var renderTasks = new List<Task>();

        for (int x = PlayerChankPosition.x - ChankLookRadiusXZ; x < PlayerChankPosition.x + ChankLookRadiusXZ; x++)
        {
            for (int y = PlayerChankPosition.y - ChankLookRadiusY; y < PlayerChankPosition.y + ChankLookRadiusY; y++)
            {
                for (int z = PlayerChankPosition.z - ChankLookRadiusXZ; z < PlayerChankPosition.z + ChankLookRadiusXZ; z++)
                {
                    Vector3Int positionChank = new Vector3Int(x, y, z);

                    if (worldChanks.ChankIsActive[positionChank] == false)
                    {
                        worldChanks.ChankIsActive[positionChank] = true;
                        renderTasks.Add(worldChanks.ChankGameObjects[positionChank].GetComponent<ChankRendererAsink>().RenderingMeshAsync());
                    }
                }
            }
        }
    }
}
