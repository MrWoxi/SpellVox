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

    public async Task<Vector3[]> ExplosionObjectChanks(float worldRadius, Vector3 worldHitPoint)
    {
        Vector3Int centerChunk = Vector3Int.FloorToInt(worldHitPoint / (ChankData.ChankSize * ChankData.VoxelSceil));
        int radiusChank = Mathf.CeilToInt(worldRadius / (ChankData.ChankSize * ChankData.VoxelSceil));
        List<Vector3> PositionDeleteVoxel = new List<Vector3>();
        var deleteTasks = new List<Task<(BlockType[,,], Vector3Int)>>();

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

        /*if (deleteTasks.Count > 0)
        {
            Vector3Int MinPosition = deleteTasks[0].GetAwaiter().GetResult().Item2;
            for (int i = 0; i < deleteTasks.Count; i++)
            {
                Vector3Int positionChank = deleteTasks[i].GetAwaiter().GetResult().Item2; // 10, 1, 0
                if (positionChank.x < MinPosition.x) { MinPosition.x = positionChank.x; }
                if (positionChank.y < MinPosition.y) { MinPosition.y = positionChank.y; }
                if (positionChank.z < MinPosition.z) { MinPosition.z = positionChank.z; }
            }
                float voxelWorldSize = ChankData.ChankSize * ChankData.VoxelSceil;
            Vector3 worldMin = new Vector3(
                MinPosition.x * voxelWorldSize,
                MinPosition.y * voxelWorldSize,
                MinPosition.z * voxelWorldSize
            );

            return GetWorldPositionDeleteVoxels(deleteTasks);
*//*            int countShards = 2000;
            List<MoveObjectData> Shards = GetShardsNoiseBased(deleteTasks, countShards);
            SpawnShards(Shards, worldMin);*//*



        }*/
        return new Vector3[0];

    }

    private void SpawnShards(List<MoveObjectData> shards, Vector3 worldOrigin)
    {
        GameObject[] ShardsObject = new GameObject[shards.Count];
        for(int i = 0; i < shards.Count; i++)
        {
            // Мировая позиция нижнего угла осколка
            Vector3 worldPos = worldOrigin + new Vector3(
                shards[i].offset.x * ChankData.VoxelSceil,
                shards[i].offset.y * ChankData.VoxelSceil,
                shards[i].offset.z * ChankData.VoxelSceil
            );

            GameObject newObject = Instantiate(MovingObjectPrefab, worldPos + Vector3.up, Quaternion.identity);
            ShardsObject[i] = newObject;
            var renderer = newObject.GetComponent<ObjectRendererAsink>();
            if (renderer != null)
                renderer.ObjectData = shards[i];
            else
                Debug.LogError("MovingObjectPrefab missing ObjectRendererAsink component!");
        }

        for (int i = 0; i < shards.Count; i++)
        {
            Rigidbody rb = ShardsObject[i].GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = false;
            }
        }

    }
    private Vector3[] GetWorldPositionDeleteVoxels(List<Task<(BlockType[,,], Vector3Int)>> deleteTasks)
    {
        var deleteResults = new List<(BlockType[,,], Vector3Int)>();
        foreach (var task in deleteTasks)
        {
            deleteResults.Add(task.GetAwaiter().GetResult());
            
        }

        List<Vector3> positionAllVoxel = new List<Vector3>();
        foreach (var Chank in deleteResults){
            var voxel = Chank.Item1;
            Vector3 PositionChankWorld = (Vector3)Chank.Item2 * (ChankData.ChankSize * ChankData.VoxelSceil);
            for (int x = 0; x < ChankData.ChankSize; x++)
                for (int y = 0; y < ChankData.ChankSize; y++)
                    for (int z = 0; z < ChankData.ChankSize; z++)
                        if (voxel[x,y,z] != BlockType.Air)
                        {
                            positionAllVoxel.Add(new Vector3(x, y, z) * ChankData.VoxelSceil + PositionChankWorld);
                        }
        }
        Vector3[] itog = positionAllVoxel.ToArray();
        return itog;
    }
    private List<MoveObjectData> GetShardsNoiseBased(
        List<Task<(BlockType[,,], Vector3Int)>> deleteTasks,
        int countShards,
        int seed = 0,
        float noiseFrequency = -1f,
        float noiseJitter = 0.4f)
    {
        // ===== 1. Объединяем все чанки в общий массив =====
        var deleteResults = new List<(BlockType[,,], Vector3Int)>();
        foreach (var task in deleteTasks)
            deleteResults.Add(task.GetAwaiter().GetResult());

        Vector3Int minChunk = deleteResults[0].Item2;
        Vector3Int maxChunk = deleteResults[0].Item2;
        foreach (var (_, chunkPos) in deleteResults)
        {
            minChunk = Vector3Int.Min(minChunk, chunkPos);
            maxChunk = Vector3Int.Max(maxChunk, chunkPos);
        }

        Vector3Int chunkSpan = maxChunk - minChunk + Vector3Int.one;
        Vector3Int totalSize = chunkSpan * ChankData.ChankSize;

        BlockType[,,] allVoxels = new BlockType[totalSize.x, totalSize.y, totalSize.z];
        for (int x = 0; x < totalSize.x; x++)
            for (int y = 0; y < totalSize.y; y++)
                for (int z = 0; z < totalSize.z; z++)
                    allVoxels[x, y, z] = BlockType.Air;

        foreach (var (blocks, chunkPos) in deleteResults)
        {
            Vector3Int offset = (chunkPos - minChunk) * ChankData.ChankSize;
            for (int x = 0; x < ChankData.ChankSize; x++)
                for (int y = 0; y < ChankData.ChankSize; y++)
                    for (int z = 0; z < ChankData.ChankSize; z++)
                        allVoxels[offset.x + x, offset.y + y, offset.z + z] = blocks[x, y, z];
        }

        // ===== 2. Удаляем внешний слой (для зазора от исходного объекта) =====
        // (опционально, можно оставить как есть)
        for (int x = 0; x < totalSize.x; x++)
            for (int y = 0; y < totalSize.y; y++)
                for (int z = 0; z < totalSize.z; z++)
                {
                    if (x == 0 || x == totalSize.x - 1 ||
                        y == 0 || y == totalSize.y - 1 ||
                        z == 0 || z == totalSize.z - 1)
                    {
                        allVoxels[x, y, z] = BlockType.Air;
                    }
                }

        // ===== 3. Автоматический расчёт частоты, если она не задана =====
        if (noiseFrequency <= 0f)
        {
            float worldVolume = (totalSize.x * ChankData.VoxelSceil) *
                                (totalSize.y * ChankData.VoxelSceil) *
                                (totalSize.z * ChankData.VoxelSceil);
            noiseFrequency = Mathf.Pow(countShards / worldVolume, 1f / 3f);
            noiseFrequency *= 2.0f;
        }

        // ===== 4. Настройка клеточного шума =====
        var noise = new FastNoiseLite(seed);
        noise.SetNoiseType(FastNoiseLite.NoiseType.Cellular);
        noise.SetCellularReturnType(FastNoiseLite.CellularReturnType.CellValue);
        noise.SetCellularDistanceFunction(FastNoiseLite.CellularDistanceFunction.Euclidean);
        noise.SetFrequency(noiseFrequency);
        noise.SetCellularJitter(noiseJitter);

        // ===== 5. Назначаем индексы осколков (без удаления по порогу) =====
        int[,,] shardIds = new int[totalSize.x, totalSize.y, totalSize.z];
        for (int x = 0; x < totalSize.x; x++)
            for (int y = 0; y < totalSize.y; y++)
                for (int z = 0; z < totalSize.z; z++)
                    shardIds[x, y, z] = -1; // -1 = воздух

        for (int x = 0; x < totalSize.x; x++)
        {
            float worldX = (x + 0.5f) * ChankData.VoxelSceil;
            for (int y = 0; y < totalSize.y; y++)
            {
                float worldY = (y + 0.5f) * ChankData.VoxelSceil;
                for (int z = 0; z < totalSize.z; z++)
                {
                    if (allVoxels[x, y, z] == BlockType.Air)
                        continue;

                    float worldZ = (z + 0.5f) * ChankData.VoxelSceil;
                    float noiseVal = noise.GetNoise(worldX, worldY, worldZ);
                    float t = (noiseVal + 1f) * 0.5f;
                    t = Mathf.Clamp01(t);

                    int shardIdx = Mathf.FloorToInt(t * countShards);
                    if (shardIdx >= countShards) shardIdx = countShards - 1;
                    if (shardIdx < 0) shardIdx = 0;

                    shardIds[x, y, z] = shardIdx;
                }
            }
        }

        // ===== 6. Определяем толщину границы (1–3 вокселя) =====
        // Можно настроить формулу под свои нужды, например:
        //   - линейный размер области: max(totalSize.x, totalSize.y, totalSize.z)
        //   - объём области: totalSize.x * totalSize.y * totalSize.z
        // Здесь используем средний линейный размер (кубический корень из объёма)
        float avgLinearSize = Mathf.Pow(totalSize.x * totalSize.y * totalSize.z, 1f / 3f);
        int borderThickness = Mathf.Clamp(Mathf.RoundToInt(avgLinearSize / 8f), 1, 3);
        // Альтернатива: borderThickness = Mathf.Clamp(Mathf.RoundToInt(Mathf.Max(totalSize.x, totalSize.y, totalSize.z) / 10f), 1, 3);
        // Можно оставить просто 2, если не нужна адаптивность.

        // ===== 7. Эрозия: удаляем воксели, соседствующие с другим осколком =====
        // На каждом проходе удаляется один слой с каждой стороны границы.
        for (int pass = 0; pass < borderThickness; pass++)
        {
            // Список координат, которые будут удалены на этом проходе
            List<Vector3Int> toDelete = new List<Vector3Int>();

            for (int x = 0; x < totalSize.x; x++)
            {
                for (int y = 0; y < totalSize.y; y++)
                {
                    for (int z = 0; z < totalSize.z; z++)
                    {
                        int currentId = shardIds[x, y, z];
                        if (currentId == -1) continue; // уже воздух

                        // Проверяем 6 соседей (можно заменить на 26 для более грубой границы)
                        bool hasDifferentNeighbor = false;
                        // +X
                        if (x + 1 < totalSize.x && shardIds[x + 1, y, z] != -1 && shardIds[x + 1, y, z] != currentId) hasDifferentNeighbor = true;
                        // -X
                        if (!hasDifferentNeighbor && x - 1 >= 0 && shardIds[x - 1, y, z] != -1 && shardIds[x - 1, y, z] != currentId) hasDifferentNeighbor = true;
                        // +Y
                        if (!hasDifferentNeighbor && y + 1 < totalSize.y && shardIds[x, y + 1, z] != -1 && shardIds[x, y + 1, z] != currentId) hasDifferentNeighbor = true;
                        // -Y
                        if (!hasDifferentNeighbor && y - 1 >= 0 && shardIds[x, y - 1, z] != -1 && shardIds[x, y - 1, z] != currentId) hasDifferentNeighbor = true;
                        // +Z
                        if (!hasDifferentNeighbor && z + 1 < totalSize.z && shardIds[x, y, z + 1] != -1 && shardIds[x, y, z + 1] != currentId) hasDifferentNeighbor = true;
                        // -Z
                        if (!hasDifferentNeighbor && z - 1 >= 0 && shardIds[x, y, z - 1] != -1 && shardIds[x, y, z - 1] != currentId) hasDifferentNeighbor = true;

                        if (hasDifferentNeighbor)
                            toDelete.Add(new Vector3Int(x, y, z));
                    }
                }
            }

            // Применяем удаление
            foreach (var voxel in toDelete)
                shardIds[voxel.x, voxel.y, voxel.z] = -1;
        }

        // ===== 8. Формируем списки вокселей для каждого осколка =====
        List<Vector3Int>[] shardVoxels = new List<Vector3Int>[countShards];
        for (int i = 0; i < countShards; i++)
            shardVoxels[i] = new List<Vector3Int>();

        for (int x = 0; x < totalSize.x; x++)
            for (int y = 0; y < totalSize.y; y++)
                for (int z = 0; z < totalSize.z; z++)
                {
                    int id = shardIds[x, y, z];
                    if (id >= 0)
                        shardVoxels[id].Add(new Vector3Int(x, y, z));
                }

        // ===== 9. Формируем MoveObjectData для каждого непустого осколка =====
        List<MoveObjectData> shards = new List<MoveObjectData>();
        for (int i = 0; i < countShards; i++)
        {
            if (shardVoxels[i].Count == 0)
                continue;

            Vector3Int min = new Vector3Int(int.MaxValue, int.MaxValue, int.MaxValue);
            Vector3Int max = new Vector3Int(int.MinValue, int.MinValue, int.MinValue);
            foreach (var voxel in shardVoxels[i])
            {
                if (voxel.x < min.x) min.x = voxel.x;
                if (voxel.y < min.y) min.y = voxel.y;
                if (voxel.z < min.z) min.z = voxel.z;
                if (voxel.x > max.x) max.x = voxel.x;
                if (voxel.y > max.y) max.y = voxel.y;
                if (voxel.z > max.z) max.z = voxel.z;
            }

            Vector3Int size = max - min + Vector3Int.one;
            BlockType[,,] subBlocks = new BlockType[size.x, size.y, size.z];
            for (int x = 0; x < size.x; x++)
                for (int y = 0; y < size.y; y++)
                    for (int z = 0; z < size.z; z++)
                        subBlocks[x, y, z] = BlockType.Air;

            foreach (var voxel in shardVoxels[i])
            {
                int localX = voxel.x - min.x;
                int localY = voxel.y - min.y;
                int localZ = voxel.z - min.z;
                subBlocks[localX, localY, localZ] = allVoxels[voxel.x, voxel.y, voxel.z];
            }

            shards.Add(new MoveObjectData(subBlocks, size, min));
        }

        return shards;
    }
}
