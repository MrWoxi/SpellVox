using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static StructureFace;


public class TeastGeneration : MonoBehaviour
{
   [SerializeField] private StructureData[] DataObjects;
   [SerializeField] private Vector3Int StartPositions;
   [SerializeField] private ChunkManager chunkManager;
   [SerializeField] private Vector3Int Size;



    [ContextMenu("Spawn All Structure")]
    public void SpawnAllStructure()
    {



        for (int i = 0; i < DataObjects.Length; i++)
        {


            Vector3Int position = StartPositions +  Vector3Int.up * 16 * i;
            chunkManager.AddStructure(position, DataObjects[i]);

        }

    }
    [ContextMenu("Add Structure")]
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

    public static void XYZ(int index, out int x, out int y, out int z)
    {

        const int SHIFT = 4;
        const int MASK = 16 - 1;
        x = index & MASK;
        y = (index >> SHIFT) & MASK;
        z = (index >> (SHIFT * 2)) & MASK;
    }
    public int GetIndex(int x, int y, int z) => x + y * Size.x + z * Size.x*Size.y;

    private StructureData[] Generaite()
    {

        int count = Size.x * Size.y * Size.z;

        StructureData[] result = new StructureData[count];
        List<StructureData>[] variants = new List<StructureData>[count];
        bool[] not_resize = new bool[count];

        for (int i = 0; i < count; i++)
            variants[i] = new List<StructureData>(DataObjects);

        Queue<int> resize = new Queue<int>();

        for (int i = 0; i < count; i++)
        {
            XYZ(i, out int x, out int y, out int z);
            int before = variants[i].Count;

            variants[i].RemoveAll(s =>
                (x == 0 && !s.Faces.IsUniform(Face.NegX, false)) ||
                (x == Size.x - 1 && !s.Faces.IsUniform(Face.PosX, false)) ||
                (y == 0 && !s.Faces.IsUniform(Face.NegY, true)) ||   // пол
                (y == Size.y - 1 && !s.Faces.IsUniform(Face.PosY, false)) ||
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

            result[indexMinVariant] = GetRandomModule(variants[indexMinVariant]);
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

    private StructureData GetRandomModule(List<StructureData> modules) 
    {
        if(modules.Count == 1)
        {
            return modules[0];
        }
        else
        {
            int SumWeight = 0;
            for(int i = 0; i < modules.Count; i++)
            {
                SumWeight += modules[i].Weight;
            }
            int k = Random.Range(0, SumWeight);
            int LokalSum = 0;
            for (int i = 0; i < modules.Count; i++)
            {

                LokalSum += modules[i].Weight;

                if(LokalSum >= k)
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


 

