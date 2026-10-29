// =====================================================================
//  VoxImporter.cs
//  Положи файл сюда:  Assets/Editor/VoxImporter.cs
//
//  ПЕРЕД ИСПОЛЬЗОВАНИЕМ:
//    1) Добавь в enum BlockType значение Error (в самый КОНЕЦ списка).
//    2) Дай ему фиолетовый цвет в GetColor():
//           case BlockType.Error: return new Vector4(255, 0, 255, 255);
//       (предполагается, что GetColor() возвращает значения 0..255)
//
//  КАК ПОЛЬЗОВАТЬСЯ:
//    Tools -> VOX Importer      окно импорта (пути запоминаются)
//    Tools -> Print Block Colors   покажет цвета твоих блоков
// =====================================================================
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

// ---------------------------------------------------------------------
//  Данные, которые вытаскиваем из .vox
// ---------------------------------------------------------------------
public class VoxModel
{
    public int SizeX, SizeY, SizeZ;   // оси MagicaVoxel: Z = вверх
    public byte[] Indices;            // 0 = пусто, 1..255 = номер цвета
    public int[,] Rotation = VoxReader.Identity();   // поворот модели из сцены (nTRN)

    public VoxModel(int x, int y, int z)
    {
        SizeX = x; SizeY = y; SizeZ = z;
        Indices = new byte[x * y * z];
    }
}

public class VoxFile
{
    public List<VoxModel> Models = new List<VoxModel>();
    public Color32[] Palette = new Color32[256];   // Palette[i] = цвет с номером i+1
    public bool HasPalette;                         // была ли палитра в файле
}

// ---------------------------------------------------------------------
//  Читатель .vox
// ---------------------------------------------------------------------
public static class VoxReader
{
    // Узел сцены MagicaVoxel: 0 = nTRN (трансформ), 1 = nGRP (группа), 2 = nSHP (форма)
    class Node
    {
        public int Type;
        public int[,] Rot = Identity();
        public List<int> Children = new List<int>();   // для nTRN: один ребёнок, для nGRP: много
        public List<int> ModelIds = new List<int>();   // для nSHP
    }

    public static int[,] Identity()
    {
        var m = new int[3, 3];
        m[0, 0] = m[1, 1] = m[2, 2] = 1;
        return m;
    }

    static int[,] Mul(int[,] a, int[,] b)
    {
        var r = new int[3, 3];
        for (int i = 0; i < 3; i++)
            for (int j = 0; j < 3; j++)
                for (int k = 0; k < 3; k++)
                    r[i, j] += a[i, k] * b[k, j];
        return r;
    }

    // Байт _r: биты 0-1 = позиция ненулевого элемента в 1-й строке, биты 2-3 = во 2-й,
    // 3-я строка берёт оставшуюся позицию; биты 4, 5, 6 = знаки строк (1 = минус).
    // Возвращаем матрицу N, которая переводит локальные координаты модели в мировые.
    // Если вращение окажется в обратную сторону, замени тут n[i0, 0] на n[0, i0] и т.д. (транспонирование).
    static int[,] DecodeRotation(byte b)
    {
        int i0 = b & 3;
        int i1 = (b >> 2) & 3;
        int i2 = 3 - i0 - i1;
        int s0 = (b & 16) != 0 ? -1 : 1;
        int s1 = (b & 32) != 0 ? -1 : 1;
        int s2 = (b & 64) != 0 ? -1 : 1;

        var n = new int[3, 3];
        n[i0, 0] = s0;
        n[i1, 1] = s1;
        n[i2, 2] = s2;
        return n;
    }

    static string ReadVoxString(BinaryReader r)
    {
        int len = r.ReadInt32();
        return Encoding.ASCII.GetString(r.ReadBytes(len));
    }

    static Dictionary<string, string> ReadDict(BinaryReader r)
    {
        int n = r.ReadInt32();
        var d = new Dictionary<string, string>();
        for (int i = 0; i < n; i++)
        {
            string key = ReadVoxString(r);
            string value = ReadVoxString(r);
            d[key] = value;
        }
        return d;
    }

    // Идём от корня сцены вниз, перемножая повороты, и записываем итоговый поворот каждой модели
    static void Walk(Dictionary<int, Node> nodes, int id, int[,] acc, VoxFile file, HashSet<int> done, int depth)
    {
        if (depth > 64 || !nodes.TryGetValue(id, out Node node)) return;

        switch (node.Type)
        {
            case 0: // nTRN
                foreach (int child in node.Children)
                    Walk(nodes, child, Mul(acc, node.Rot), file, done, depth + 1);
                break;
            case 1: // nGRP
                foreach (int child in node.Children)
                    Walk(nodes, child, acc, file, done, depth + 1);
                break;
            case 2: // nSHP
                foreach (int modelId in node.ModelIds)
                {
                    if (modelId < 0 || modelId >= file.Models.Count) continue;
                    if (done.Add(modelId))                       // берём первое вхождение модели
                        file.Models[modelId].Rotation = acc;
                }
                break;
        }
    }

    public static VoxFile Read(byte[] data)
    {
        using var ms = new MemoryStream(data);
        using var r = new BinaryReader(ms, Encoding.ASCII);

        if (new string(r.ReadChars(4)) != "VOX ")
            throw new Exception("Это не .vox файл");
        r.ReadInt32();                                   // версия формата

        if (new string(r.ReadChars(4)) != "MAIN")
            throw new Exception("Нет чанка MAIN");
        int mainContent = r.ReadInt32();
        r.ReadInt32();                                   // размер вложенных чанков
        ms.Position += mainContent;

        var file = new VoxFile();
        var nodes = new Dictionary<int, Node>();
        int sx = 0, sy = 0, sz = 0;

        while (ms.Position + 12 <= ms.Length)
        {
            string id = new string(r.ReadChars(4));
            int content = r.ReadInt32();
            int children = r.ReadInt32();
            long next = ms.Position + content + children;

            switch (id)
            {
                case "SIZE":
                    sx = r.ReadInt32(); sy = r.ReadInt32(); sz = r.ReadInt32();
                    break;

                case "XYZI":
                    {
                        int n = r.ReadInt32();
                        var model = new VoxModel(sx, sy, sz);
                        for (int i = 0; i < n; i++)
                        {
                            byte x = r.ReadByte(), y = r.ReadByte(), z = r.ReadByte(), c = r.ReadByte();
                            if (x < sx && y < sy && z < sz)
                                model.Indices[x + y * sx + z * sx * sy] = c;
                        }
                        file.Models.Add(model);
                        break;
                    }

                case "nTRN":
                    {
                        int nodeId = r.ReadInt32();
                        ReadDict(r);                              // имя, hidden
                        int child = r.ReadInt32();
                        r.ReadInt32();                            // reserved
                        r.ReadInt32();                            // layer id
                        int frames = r.ReadInt32();

                        int[,] rot = Identity();
                        for (int f = 0; f < frames; f++)
                        {
                            var d = ReadDict(r);                  // _r (поворот), _t (сдвиг)
                            if (f == 0 && d.TryGetValue("_r", out string rs) && byte.TryParse(rs, out byte rb))
                                rot = DecodeRotation(rb);
                        }

                        var node = new Node { Type = 0, Rot = rot };
                        node.Children.Add(child);
                        nodes[nodeId] = node;
                        break;
                    }

                case "nGRP":
                    {
                        int nodeId = r.ReadInt32();
                        ReadDict(r);
                        int n = r.ReadInt32();

                        var node = new Node { Type = 1 };
                        for (int i = 0; i < n; i++) node.Children.Add(r.ReadInt32());
                        nodes[nodeId] = node;
                        break;
                    }

                case "nSHP":
                    {
                        int nodeId = r.ReadInt32();
                        ReadDict(r);
                        int n = r.ReadInt32();

                        var node = new Node { Type = 2 };
                        for (int i = 0; i < n; i++)
                        {
                            node.ModelIds.Add(r.ReadInt32());
                            ReadDict(r);
                        }
                        nodes[nodeId] = node;
                        break;
                    }

                case "RGBA":
                    for (int i = 0; i < 256; i++)
                        file.Palette[i] = new Color32(r.ReadByte(), r.ReadByte(), r.ReadByte(), r.ReadByte());
                    file.HasPalette = true;
                    break;
            }
            ms.Position = next;                          // прыгаем на следующий чанк
        }

        // Раздаём моделям их повороты из сцены (корень сцены = узел 0)
        if (nodes.Count > 0)
            Walk(nodes, 0, Identity(), file, new HashSet<int>(), 0);

        return file;
    }
}

// ---------------------------------------------------------------------
//  Конвертер и сохранение в ассет
// ---------------------------------------------------------------------
// Задача на импорт одного файла: путь + какие оси вращать
public class VoxJob
{
    public string Path;
    public bool RotX, RotY, RotZ;
}

// Один вариант фигуры (исходный или повёрнутый)
public class VoxVariant
{
    public BlockType[] Blocks;
    public int SizeX, SizeY, SizeZ;
    public string Suffix;   // "" для исходной, "_X", "_Y", "_XY" ... для повёрнутых
}

public static class VoxImporter
{
    static int Pack(int r, int g, int b) => (r << 16) | (g << 8) | b;

    // Таблица "цвет -> тип блока", собранная из твоих блоков
    static Dictionary<int, BlockType> BuildColorTable()
    {
        var table = new Dictionary<int, BlockType>();
        foreach (BlockType t in Enum.GetValues(typeof(BlockType)))
        {
            if (t == BlockType.Air || t == BlockType.Error) continue;

            Vector4 c = t.GetColor();                    // ожидаем 0..255
            int key = Pack(Mathf.RoundToInt(c.x), Mathf.RoundToInt(c.y), Mathf.RoundToInt(c.z));

            if (table.ContainsKey(key))
                Debug.LogWarning($"VOX: у блоков {table[key]} и {t} одинаковый цвет, будет использован {table[key]}");
            else
                table.Add(key, t);
        }
        return table;
    }

    // -----------------------------------------------------------------
    //  МЕТОД 1: байты .vox -> массив блоков
    //  Размер массива = sizeX * sizeY * sizeZ, где Y = высота.
    //  Индекс блока: x + y * sizeX + z * sizeX * sizeY
    //  Если цвет вокселя не найден среди блоков, ставится BlockType.Error.
    //  table можно передать готовую (при пакетном импорте), иначе соберётся сама.
    // -----------------------------------------------------------------
    public static BlockType[] ConvertToBlocks(byte[] voxBytes, out int sizeX, out int sizeY, out int sizeZ,
                                              Dictionary<int, BlockType> table = null)
    {
        VoxFile file = VoxReader.Read(voxBytes);
        if (file.Models.Count == 0)
            throw new Exception("В файле нет моделей");
        if (!file.HasPalette)
            Debug.LogWarning("VOX: в файле нет палитры, все цвета будут прочитаны как чёрные и станут Error");

        VoxModel m = file.Models[0];                     // берём первую модель

        // Поворот модели из сцены MagicaVoxel: размеры после поворота
        int[,] rot = m.Rotation;
        int[] size = { m.SizeX, m.SizeY, m.SizeZ };
        int[] ns = new int[3];
        for (int i = 0; i < 3; i++)
            for (int j = 0; j < 3; j++)
                ns[i] += Mathf.Abs(rot[i, j]) * size[j];

        // В MagicaVoxel вверх идёт Z, у нас Y, поэтому Y и Z меняем местами
        sizeX = ns[0];
        sizeY = ns[2];
        sizeZ = ns[1];

        var blocks = new BlockType[sizeX * sizeY * sizeZ];
        Array.Fill(blocks, BlockType.Air);

        if (table == null) table = BuildColorTable();
        int errors = 0;

        for (int vz = 0; vz < m.SizeZ; vz++)
            for (int vy = 0; vy < m.SizeY; vy++)
                for (int vx = 0; vx < m.SizeX; vx++)
                {
                    byte c = m.Indices[vx + vy * m.SizeX + vz * m.SizeX * m.SizeY];
                    if (c == 0) continue;                        // пусто

                    Color32 col = file.Palette[c - 1];

                    BlockType type;
                    if (!table.TryGetValue(Pack(col.r, col.g, col.b), out type))
                    {
                        type = BlockType.Error;
                        errors++;
                    }

                    // удвоенные координаты относительно центра модели (чтобы не работать с дробями)
                    int px = 2 * vx + 1 - m.SizeX;
                    int py = 2 * vy + 1 - m.SizeY;
                    int pz = 2 * vz + 1 - m.SizeZ;

                    // поворот
                    int rx = rot[0, 0] * px + rot[0, 1] * py + rot[0, 2] * pz;
                    int ry = rot[1, 0] * px + rot[1, 1] * py + rot[1, 2] * pz;
                    int rz = rot[2, 0] * px + rot[2, 1] * py + rot[2, 2] * pz;

                    // обратно в обычные координаты внутри повёрнутой модели
                    int wx = (rx + ns[0] - 1) / 2;
                    int wy = (ry + ns[1] - 1) / 2;
                    int wz = (rz + ns[2] - 1) / 2;

                    // MagicaVoxel (Z вверх) -> Unity (Y вверх)
                    int x = wx;
                    int y = wz;
                    int z = wy;
                    blocks[x + y * sizeX + z * sizeX * sizeY] = type;
                }

        if (errors > 0)
            Debug.LogWarning($"VOX: {errors} вокселей с неизвестным цветом стали блоком Error (фиолетовые)");

        return blocks;
    }

    // -----------------------------------------------------------------
    //  МЕТОД 2: массив блоков -> ассет StructureData
    //  assetPath, например: "Assets/Structures/Castle.asset"
    //  Если ассет уже есть, он обновляется, а не дублируется.
    //  saveNow = false нужен при пакетном импорте: сохранение делается один раз в конце.
    // -----------------------------------------------------------------
    public static StructureData SaveToAsset(BlockType[] blocks, int sizeX, int sizeY, int sizeZ,
                                            string assetPath, bool saveNow = true)
    {
        string dir = Path.GetDirectoryName(assetPath);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

        var obj = AssetDatabase.LoadAssetAtPath<StructureData>(assetPath);
        bool isNew = obj == null;
        if (isNew) obj = ScriptableObject.CreateInstance<StructureData>();

        obj.Blocks = blocks;
        obj.Size_X = sizeX;
        obj.Size_Y = sizeY;
        obj.Size_Z = sizeZ;

        if (isNew) AssetDatabase.CreateAsset(obj, assetPath);
        else EditorUtility.SetDirty(obj);

        if (saveNow)
        {
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }
        return obj;
    }

    // -----------------------------------------------------------------
    //  Обёртка: путь к .vox -> готовый ассет за один вызов
    // -----------------------------------------------------------------
    public static StructureData Import(string voxFilePath, string assetPath,
                                       Dictionary<int, BlockType> table = null, bool saveNow = true)
    {
        BlockType[] blocks = ConvertToBlocks(File.ReadAllBytes(voxFilePath),
                                             out int sx, out int sy, out int sz, table);
        var asset = SaveToAsset(blocks, sx, sy, sz, assetPath, saveNow);
        Debug.Log($"VOX сохранён: {assetPath} ({sx}x{sy}x{sz})");
        return asset;
    }

    // -----------------------------------------------------------------
    //  Повороты на 90 градусов
    //  Из исходной фигуры перебираются все ориентации, достижимые поворотами
    //  вокруг отмеченных осей. Одинаковые по содержимому результаты не добавляются
    //  (симметричная фигура не даст копий).
    // -----------------------------------------------------------------
    public static List<VoxVariant> BuildRotations(BlockType[] blocks, int sx, int sy, int sz,
                                                  bool rotX, bool rotY, bool rotZ)
    {
        var result = new List<VoxVariant>
        {
            new VoxVariant { Blocks = blocks, SizeX = sx, SizeY = sy, SizeZ = sz, Suffix = "" }
        };

        var axes = new List<char>();
        if (rotX) axes.Add('X');
        if (rotY) axes.Add('Y');
        if (rotZ) axes.Add('Z');

        // result растёт во время обхода, поэтому это обход в ширину
        for (int i = 0; i < result.Count; i++)
        {
            VoxVariant cur = result[i];
            foreach (char axis in axes)
            {
                BlockType[] rotated = Rotate90(cur.Blocks, cur.SizeX, cur.SizeY, cur.SizeZ, axis,
                                               out int nx, out int ny, out int nz);

                if (ContainsSame(result, rotated, nx, ny, nz)) continue;   // дубликат

                result.Add(new VoxVariant
                {
                    Blocks = rotated,
                    SizeX = nx,
                    SizeY = ny,
                    SizeZ = nz,
                    Suffix = cur.Suffix.Length == 0 ? "_" + axis : cur.Suffix + axis
                });
            }
        }
        return result;
    }

    static BlockType[] Rotate90(BlockType[] src, int sx, int sy, int sz, char axis,
                                out int nx, out int ny, out int nz)
    {
        switch (axis)
        {
            case 'X': nx = sx; ny = sz; nz = sy; break;
            case 'Y': nx = sz; ny = sy; nz = sx; break;
            default: nx = sy; ny = sx; nz = sz; break;   // 'Z'
        }

        var dst = new BlockType[src.Length];
        for (int z = 0; z < sz; z++)
            for (int y = 0; y < sy; y++)
                for (int x = 0; x < sx; x++)
                {
                    int X, Y, Z;
                    switch (axis)
                    {
                        case 'X': X = x; Y = sz - 1 - z; Z = y; break;
                        case 'Y': X = z; Y = y; Z = sx - 1 - x; break;
                        default: X = sy - 1 - y; Y = x; Z = z; break;
                    }
                    dst[X + Y * nx + Z * nx * ny] = src[x + y * sx + z * sx * sy];
                }
        return dst;
    }

    static bool ContainsSame(List<VoxVariant> list, BlockType[] blocks, int sx, int sy, int sz)
    {
        foreach (VoxVariant v in list)
        {
            if (v.SizeX != sx || v.SizeY != sy || v.SizeZ != sz) continue;

            bool same = true;
            for (int i = 0; i < blocks.Length; i++)
                if (v.Blocks[i] != blocks[i]) { same = false; break; }

            if (same) return true;
        }
        return false;
    }

    // -----------------------------------------------------------------
    //  Пакетный импорт: много файлов за раз, с вариантами поворота
    //  sourceRoot нужен, чтобы сохранить структуру подпапок в папке назначения
    // -----------------------------------------------------------------
    public static void ImportMany(IList<VoxJob> jobs, string sourceRoot, string destFolder)
    {
        var table = BuildColorTable();       // строим один раз на все файлы
        int ok = 0, failed = 0, assetCount = 0;

        AssetDatabase.StartAssetEditing();   // откладываем перезагрузку ассетов до конца
        try
        {
            for (int i = 0; i < jobs.Count; i++)
            {
                VoxJob job = jobs[i];
                string voxPath = job.Path.Replace('\\', '/');
                string name = Path.GetFileNameWithoutExtension(voxPath);

                EditorUtility.DisplayProgressBar("Импорт VOX", name, (float)i / jobs.Count);

                // подпапка относительно корня источника
                string relDir = Path.GetDirectoryName(voxPath).Replace('\\', '/');
                relDir = relDir.Length > sourceRoot.Length
                    ? relDir.Substring(sourceRoot.Length).Trim('/')
                    : "";

                string baseAssetPath = relDir.Length > 0
                    ? $"{destFolder}/{relDir}/{name}"
                    : $"{destFolder}/{name}";

                try
                {
                    BlockType[] blocks = ConvertToBlocks(File.ReadAllBytes(voxPath),
                                                         out int sx, out int sy, out int sz, table);

                    List<VoxVariant> variants = BuildRotations(blocks, sx, sy, sz,
                                                               job.RotX, job.RotY, job.RotZ);

                    foreach (VoxVariant v in variants)
                    {
                        SaveToAsset(v.Blocks, v.SizeX, v.SizeY, v.SizeZ,
                                    baseAssetPath + v.Suffix + ".asset", saveNow: false);
                        assetCount++;
                    }

                    Debug.Log($"VOX: {name}: вариантов {variants.Count} ({sx}x{sy}x{sz})");
                    ok++;
                }
                catch (Exception e)
                {
                    failed++;
                    Debug.LogError($"VOX: не удалось импортировать {name}: {e.Message}");
                }
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
            EditorUtility.ClearProgressBar();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        Debug.Log($"VOX: импорт завершён. Файлов: {ok}, ассетов создано: {assetCount}, с ошибкой: {failed}");
    }

    // Подсказка: какими цветами рисовать в MagicaVoxel
    [MenuItem("Tools/Print Block Colors")]
    static void PrintBlockColors()
    {
        foreach (BlockType t in Enum.GetValues(typeof(BlockType)))
        {
            Vector4 c = t.GetColor();
            int r = Mathf.RoundToInt(c.x), g = Mathf.RoundToInt(c.y), b = Mathf.RoundToInt(c.z);
            Debug.Log($"{t}: RGB({r}, {g}, {b})   HEX #{r:X2}{g:X2}{b:X2}");
        }
    }
}

// ---------------------------------------------------------------------
//  Окно импорта: две запоминаемые папки + выбор нескольких файлов
// ---------------------------------------------------------------------
public class VoxImporterWindow : EditorWindow
{
    class Entry
    {
        public string Path;       // полный путь к .vox
        public string Display;    // путь относительно папки-источника
        public bool Selected;
        public bool RotX, RotY, RotZ;   // делать повёрнутые варианты вокруг оси
    }

    // Ключи зависят от проекта, чтобы настройки разных проектов не смешивались
    static string Key(string name) => $"VoxImporter.{Application.dataPath}.{name}";

    string sourceFolder = "";     // откуда берём .vox (полный путь)
    string destFolder = "";       // куда кладём ассеты (внутри проекта: Assets/...)
    bool includeSubfolders = true;

    readonly List<Entry> entries = new List<Entry>();
    Vector2 scroll;

    [MenuItem("Tools/VOX Importer")]
    static void Open()
    {
        var w = GetWindow<VoxImporterWindow>("VOX Importer");
        w.minSize = new Vector2(420, 360);
    }

    void OnEnable()
    {
        sourceFolder = EditorPrefs.GetString(Key("source"), "");
        destFolder = EditorPrefs.GetString(Key("dest"), "");
        includeSubfolders = EditorPrefs.GetBool(Key("sub"), true);
        RefreshList();
    }

    void OnGUI()
    {
        // ---- папка-источник ----
        EditorGUILayout.LabelField("Откуда (папка с .vox)", EditorStyles.boldLabel);
        using (new EditorGUILayout.HorizontalScope())
        {
            EditorGUILayout.SelectableLabel(
                string.IsNullOrEmpty(sourceFolder) ? "— не выбрано —" : sourceFolder,
                EditorStyles.textField, GUILayout.Height(EditorGUIUtility.singleLineHeight));
            if (GUILayout.Button("Выбрать...", GUILayout.Width(90)))
                PickSource();
        }

        // ---- папка назначения ----
        EditorGUILayout.Space(4);
        EditorGUILayout.LabelField("Куда (папка в проекте)", EditorStyles.boldLabel);
        using (new EditorGUILayout.HorizontalScope())
        {
            EditorGUILayout.SelectableLabel(
                string.IsNullOrEmpty(destFolder) ? "— не выбрано —" : destFolder,
                EditorStyles.textField, GUILayout.Height(EditorGUIUtility.singleLineHeight));
            if (GUILayout.Button("Выбрать...", GUILayout.Width(90)))
                PickDest();
        }

        // ---- настройки и список ----
        EditorGUILayout.Space(6);
        EditorGUI.BeginChangeCheck();
        includeSubfolders = EditorGUILayout.ToggleLeft("Искать в подпапках", includeSubfolders);
        if (EditorGUI.EndChangeCheck())
        {
            EditorPrefs.SetBool(Key("sub"), includeSubfolders);
            RefreshList();
        }

        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Обновить")) RefreshList();
            if (GUILayout.Button("Выбрать все")) SetAll(true);
            if (GUILayout.Button("Снять все")) SetAll(false);
        }

        int selectedCount = 0;
        foreach (var e in entries) if (e.Selected) selectedCount++;
        EditorGUILayout.LabelField($"Файлов: {entries.Count}, выбрано: {selectedCount}   (галочки X Y Z справа: делать повороты)");

        scroll = EditorGUILayout.BeginScrollView(scroll, GUI.skin.box);
        if (entries.Count == 0)
        {
            EditorGUILayout.HelpBox(
                string.IsNullOrEmpty(sourceFolder)
                    ? "Выбери папку с .vox файлами."
                    : "В этой папке нет .vox файлов.",
                MessageType.Info);
        }
        foreach (var e in entries)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                e.Selected = EditorGUILayout.ToggleLeft(e.Display, e.Selected);
                e.RotX = EditorGUILayout.ToggleLeft(new GUIContent("X", "Варианты с поворотом вокруг оси X"), e.RotX, GUILayout.Width(36));
                e.RotY = EditorGUILayout.ToggleLeft(new GUIContent("Y", "Варианты с поворотом вокруг оси Y"), e.RotY, GUILayout.Width(36));
                e.RotZ = EditorGUILayout.ToggleLeft(new GUIContent("Z", "Варианты с поворотом вокруг оси Z"), e.RotZ, GUILayout.Width(36));
            }
        }
        EditorGUILayout.EndScrollView();

        // ---- кнопка импорта ----
        EditorGUILayout.Space(4);
        bool canImport = selectedCount > 0 && !string.IsNullOrEmpty(destFolder);
        using (new EditorGUI.DisabledScope(!canImport))
        {
            if (GUILayout.Button($"Импортировать выбранные ({selectedCount})", GUILayout.Height(30)))
                ImportSelected();
        }
        if (selectedCount > 0 && string.IsNullOrEmpty(destFolder))
            EditorGUILayout.HelpBox("Выбери папку назначения.", MessageType.Warning);
    }

    // ----------------------------------------------------------------
    void PickSource()
    {
        string start = string.IsNullOrEmpty(sourceFolder) ? "" : sourceFolder;
        string path = EditorUtility.OpenFolderPanel("Папка с .vox файлами", start, "");
        if (string.IsNullOrEmpty(path)) return;

        sourceFolder = path.Replace('\\', '/');
        EditorPrefs.SetString(Key("source"), sourceFolder);
        RefreshList();
    }

    void PickDest()
    {
        string start = Application.dataPath;
        if (!string.IsNullOrEmpty(destFolder) && Directory.Exists(destFolder))
            start = destFolder;

        string path = EditorUtility.OpenFolderPanel("Папка для ассетов (внутри Assets)", start, "");
        if (string.IsNullOrEmpty(path)) return;

        path = path.Replace('\\', '/');
        string data = Application.dataPath.Replace('\\', '/');   // .../Project/Assets

        if (path != data && !path.StartsWith(data + "/"))
        {
            EditorUtility.DisplayDialog("Не та папка",
                "Папка назначения должна быть внутри папки Assets проекта.", "Ок");
            return;
        }

        destFolder = "Assets" + path.Substring(data.Length);     // относительный путь
        EditorPrefs.SetString(Key("dest"), destFolder);
    }

    void RefreshList()
    {
        // запоминаем, что было отмечено, чтобы обновление не сбрасывало выбор
        var old = new Dictionary<string, Entry>();
        foreach (var e in entries) old[e.Path] = e;

        entries.Clear();
        if (string.IsNullOrEmpty(sourceFolder) || !Directory.Exists(sourceFolder))
        {
            Repaint();
            return;
        }

        var option = includeSubfolders ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
        string[] files = Directory.GetFiles(sourceFolder, "*.vox", option);
        Array.Sort(files, StringComparer.OrdinalIgnoreCase);

        foreach (string f in files)
        {
            string full = f.Replace('\\', '/');
            string display = full.Length > sourceFolder.Length
                ? full.Substring(sourceFolder.Length).TrimStart('/')
                : full;
            old.TryGetValue(full, out Entry prev);
            entries.Add(new Entry
            {
                Path = full,
                Display = display,
                Selected = prev != null && prev.Selected,
                RotX = prev != null && prev.RotX,
                RotY = prev != null && prev.RotY,
                RotZ = prev != null && prev.RotZ
            });
        }
        Repaint();
    }

    void SetAll(bool value)
    {
        foreach (var e in entries) e.Selected = value;
    }

    void ImportSelected()
    {
        var jobs = new List<VoxJob>();
        foreach (var e in entries)
            if (e.Selected)
                jobs.Add(new VoxJob { Path = e.Path, RotX = e.RotX, RotY = e.RotY, RotZ = e.RotZ });
        if (jobs.Count == 0) return;

        VoxImporter.ImportMany(jobs, sourceFolder, destFolder);
    }
}
#endif