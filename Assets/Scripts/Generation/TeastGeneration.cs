using System;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using Random = UnityEngine.Random;

public class TeastGeneration : MonoBehaviour
{
    
/*    public float BaseHeight;
    public NoiseOctaveSettings[] Octaves;
    private FastNoiseLite[] noiseOctaves;

    [Serializable]
    public class NoiseOctaveSettings
    {
        public FastNoiseLite.NoiseType NoiseType;
        public float Frequency = 0.2f;
        public float Amplitude = 1f;
    }
    public void Awake()
    {
        UpdateNoise();
    }
    public void UpdateNoise()
    {
        noiseOctaves = new FastNoiseLite[Octaves.Length];
        for (int i = 0; i < Octaves.Length; i++)
        {
            noiseOctaves[i] = new FastNoiseLite();
            noiseOctaves[i].SetNoiseType(Octaves[i].NoiseType);
            noiseOctaves[i].SetFrequency(Octaves[i].Frequency);

        }
    }
    private float GetHeight(float worldX, float worldZ)
    {
        float height = 0;
        for (int i = 0; i < Octaves.Length; i++)
        {
            float noise = noiseOctaves[i].GetNoise(worldX, worldZ);
            height += noise * noise * Octaves[i].Amplitude / 2;
        }
        return height + BaseHeight;
    }*/

   [SerializeField] private StructureData[] DataObjects;
   [SerializeField] private Vector3Int StartPositions;
   [SerializeField] private ChunkManager chunkManager;
   [SerializeField] private Vector3Int Size;

    [SerializeField] private List<BiomRegion> BiomRegions; 


    [ContextMenu("Generation and Spawn Structure")]
    public void AddStructure()
    {
        StructureData[] ResultGeneration;
        int countAttempt = 5;
        int i = 0;
        while (true)
        {
            ResultGeneration = Generaite();
            if (ResultGeneration != null) break;
            if (countAttempt <= 0) break;
            countAttempt--;

        }
        if(ResultGeneration == null)
        {
            Debug.Log("Не удалось создать структуру");
            return;
        }

        for (int z = 0; z < Size.z; z++)
        {
            for (int y = 0; y < Size.y; y++)
            {
                for (int x = 0; x < Size.x; x++)
                {

                    Vector3Int position = StartPositions + new Vector3Int(x, y, z) * 16;
                    chunkManager.ReplaceOnStructure(position, ResultGeneration[i]);
                    i++;
                }
            }
        }
        
    }
    private static readonly Vector3Int[] Dirs =
{
    new Vector3Int( 1, 0, 0), new Vector3Int(-1, 0, 0),
    new Vector3Int( 0, 1, 0), new Vector3Int( 0,-1, 0),
    new Vector3Int( 0, 0, 1), new Vector3Int( 0, 0,-1),
};
    public static Face DirToFace(Vector3Int dir)
    {
        for (int i = 0; i < Dirs.Length; i++)
            if (Dirs[i] == dir)
                return (Face)i;

        throw new System.ArgumentException($"Неизвестное направление: {dir}");
    }
    public static Face OppositeFace(Vector3Int dir)
    {
        return DirToFace(-dir);
    }

    public void XYZ(int index, out int x, out int y, out int z)
    {
        x = index % Size.x;
        y = (index / Size.x) % Size.y;
        z = index / (Size.x * Size.y);
    }
    public int GetIndex(int x, int y, int z) => x + y * Size.x + z * Size.x*Size.y;

    private void FillAllStructure(List<StructureData>[] variants, int count)
    {
        for (int i = 0; i < count; i++)
            variants[i] = new List<StructureData>(DataObjects);
    }
    private void UpdateStructureMatchBioms(List<StructureData>[] variants)
    {
        foreach (BiomRegion region in BiomRegions)
        {
            Biom biom = region.Biom;
            int minX = Mathf.Max(region.Start.x, 0);
            int maxX = Mathf.Min(region.End.x, Size.x);   

            int minY = Mathf.Max(region.Start.y, 0);
            int maxY = Mathf.Min(region.End.y, Size.y);

            int minZ = Mathf.Max(region.Start.z, 0);
            int maxZ = Mathf.Min(region.End.z, Size.z);

            for (int z = minZ; z < maxZ; z++)
                for (int y = minY; y < maxY; y++)
                    for (int x = minX; x < maxX; x++)
                    {
                        List<StructureData> list = variants[GetIndex(x, y, z)];
                        for (int i = list.Count - 1; i >= 0; i--)
                        {
                            if (!IsAllowed(list[i].Types, biom))
                                list.RemoveAt(i);
                        }
                    }
        }
            
        
    }

    private static bool IsAllowed(IReadOnlyList<TypeStructure> types, Biom biom)
    {
        foreach(TypeStructure t in types)
            if (biom.NotValidStructure.Contains(t)) return false;

        if (biom.ValidStructure.Count == 0) return true;

        foreach (TypeStructure t in types)
            if (biom.ValidStructure.Contains(t)) return true;

        return false;
    }
    private StructureData[] Generaite()
    {

        int count = Size.x * Size.y * Size.z;

        StructureData[] result = new StructureData[count];
        List<StructureData>[] variants = new List<StructureData>[count];
        bool[] not_resize = new bool[count];

        FillAllStructure(variants, count);
        UpdateStructureMatchBioms(variants);


        Queue<int> resize = new Queue<int>();

        for (int i = 0; i < count; i++)
        {
            XYZ(i, out int x, out int y, out int z);
            int before = variants[i].Count;

            variants[i].RemoveAll(s =>
                (x == 0 && !s.Faces.IsUniform(Face.NegX, false)) ||
                (x == Size.x - 1 && !s.Faces.IsUniform(Face.PosX, false)) ||
                (z == 0 && !s.Faces.IsUniform(Face.NegZ, false)) ||
                (z == Size.z - 1 && !s.Faces.IsUniform(Face.PosZ, false)));

            if (variants[i].Count == 0) return null;
            if (variants[i].Count != before) resize.Enqueue(i);
        }

        while (true)
        {


            int countMinVariant = int.MaxValue;
            int indexMinVariant = -1;
            for (int i = 0; i < count; i++)
                if (!not_resize[i])
                {
                    if (variants[i].Count < countMinVariant)
                    {
                        countMinVariant = variants[i].Count;
                        indexMinVariant = i;

                    }
                }
            if (countMinVariant == 0) return null;
            if (indexMinVariant == -1) break;

            result[indexMinVariant] = GetRandomModule(variants[indexMinVariant], indexMinVariant);
            variants[indexMinVariant].Clear();
            variants[indexMinVariant].Add(result[indexMinVariant]);
            not_resize[indexMinVariant] = true;
            resize.Enqueue(indexMinVariant);


            while (resize.Count > 0)
            {
                var currentIndex = resize.Dequeue();
                XYZ(currentIndex, out int xL, out int yL, out int zL);

                foreach (Vector3Int dir in Dirs)
                {
                    int xN = xL + dir.x;
                    int yN = yL + dir.y;
                    int zN = zL + dir.z;


                    if (xN < 0 || xN >= Size.x ||
                        yN < 0 || yN >= Size.y ||
                        zN < 0 || zN >= Size.z)
                        continue;

                    int index = GetIndex(xN, yN, zN);

                    Face myFace = DirToFace(dir);
                    Face theirFace = OppositeFace(dir);

                    List<StructureData> neighborVariants = variants[index];
                    List<StructureData> resultVariant = new List<StructureData>();

                    foreach (StructureData neighbor in neighborVariants)
                    {
                        foreach (StructureData current in variants[currentIndex])
                        {
                            if (current.Faces.Accordance(myFace, neighbor.Faces, theirFace))
                            {
                                resultVariant.Add(neighbor);
                                break;   
                            }
                        }
                    }
                    if (countMinVariant == 0) return null;
                    if (resultVariant.Count != neighborVariants.Count)
                    {
                        variants[index] = resultVariant;  
                        resize.Enqueue(index);            
                    }
                }
            }
        }

        return result;
    }
    private bool InRegion(BiomRegion r, int index)
    {
        XYZ(index,out int x, out int y, out int z);
        bool InRegion = x >= r.Start.x && x < r.End.x &&
       y >= r.Start.y && y < r.End.y &&
       z >= r.Start.z && z < r.End.z;
        return InRegion;
    }
    

    private StructureData GetRandomModule(List<StructureData> modules, int index) 
    {
        if(modules.Count == 1)
        {
            return modules[0];
        }
        else
        {

            float[] Weight = new float[modules.Count];

            {

                int i = 0;
                foreach (StructureData m in modules)
                {
                    Weight[i] = m.Weight;
                    foreach (BiomRegion region in BiomRegions)
                    {

                        if (!InRegion(region, index)) continue;
                        
                        foreach (TypeStructure t in m.Types)
                        {
                            if (region.Biom.WeightMultiplicator.TryGetValue(t, out float multiplier))
                                    Weight[i] *= multiplier;
                        }

                    }
                    i++;
                }
            }


            float SumWeight = 0;
            for(int i = 0; i < modules.Count; i++)
            {
                SumWeight += Weight[i];
            }
            float k = Random.Range(0, SumWeight);
            float LokalSum = 0;
            for (int i = 0; i < modules.Count; i++)
            {

                LokalSum += Weight[i];

                if(LokalSum > k)
                {
                    return modules[i];
                }
            }
        }
        int n = Random.Range(0, modules.Count);
        return modules[n];
    }



#if UNITY_EDITOR
    [Header("Загрузка из папки")]
    [SerializeField] private DefaultAsset structuresFolder;   // перетащи папку из Project
    [SerializeField] private string nameFilter = "";          // необязательно: только имена с этим текстом

    [ContextMenu("Load structures from folder")]
    private void LoadFromFolder()
    {
        if (structuresFolder == null)
        {
            Debug.LogWarning("Перетащи папку со структурами в поле Structures Folder");
            return;
        }

        string folder = AssetDatabase.GetAssetPath(structuresFolder);
        string[] guids = AssetDatabase.FindAssets("t:StructureData", new[] { folder });

        var list = new List<StructureData>();
        foreach (string guid in guids)
        {
            var asset = AssetDatabase.LoadAssetAtPath<StructureData>(AssetDatabase.GUIDToAssetPath(guid));
            if (asset == null) continue;
            if (nameFilter != "" && !asset.name.Contains(nameFilter)) continue;
            list.Add(asset);
        }

        Undo.RecordObject(this, "Load structures");
        DataObjects = list.ToArray();
        EditorUtility.SetDirty(this);
        Debug.Log($"Загружено структур: {list.Count}");
    }
#endif
}



