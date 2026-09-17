/*using System.Collections.Generic;
using UnityEngine;

public class TestOctoTree : MonoBehaviour
{
    OctreeNode Root;
    Dictionary<NodeKey, OctreeNode> OctoTreeLinks;
    public bool Drawing = true;
    public int MaxDepth = 5;

    private void Start()
    {

        BlockType[,,] data = new BlockType[ChunkData.ChunkSize, ChunkData.ChunkSize, ChunkData.ChunkSize];

        data[17, 15, 15] = BlockType.Stone;

        OctoTreeLinks = new Dictionary<NodeKey, OctreeNode>();
        Root = new OctreeNode(data, ChunkData.ChunkSize, Vector3Int.zero, OctoTreeLinks);


        
    }
    void DrawNeighbors(OctreeNode target, OctreeNode[] neighbors)
    {
        if (!Drawing || target == null || neighbors == null) return;

        Vector3 offset = transform.position;

        // сам узел — жёлтый каркас (без заливки, чтобы видеть соседей)
        Gizmos.color = new Color(1f, 0.8f, 0f, 0.9f);
        Gizmos.DrawWireCube(
            new Vector3(
                target.Position.x + target.Size * 0.5f,
                target.Position.y + target.Size * 0.5f,
                target.Position.z + target.Size * 0.5f) + offset,
            Vector3.one * target.Size);

        // каждый сосед — свой куб, своим цветом
        foreach (var nb in neighbors)
        {
            Color c = ColorBySize(nb.Size);

            Vector3 center = new Vector3(
                nb.Position.x + nb.Size * 0.5f,
                nb.Position.y + nb.Size * 0.5f,
                nb.Position.z + nb.Size * 0.5f) + offset;

            // заливка (полупрозрачная)
            Gizmos.color = new Color(c.r, c.g, c.b, 0.25f);
            Gizmos.DrawCube(center, Vector3.one * nb.Size);

            // каркас (яркий)
            Gizmos.color = c;
            Gizmos.DrawWireCube(center, Vector3.one * nb.Size);
        }
    }
    Color ColorBySize(int size)
    {
        int i = Mathf.RoundToInt(Mathf.Log(size, 2));
        Color[] palette =
        {
        new Color(1f, 0f, 0f, 0.9f),      // 1
        new Color(1f, 0.5f, 0f, 0.9f),    // 2
        new Color(1f, 1f, 0f, 0.9f),      // 4
        new Color(0f, 1f, 0f, 0.9f),      // 8
        new Color(0f, 1f, 1f, 0.9f),      // 16
        new Color(0.2f, 0.2f, 1f, 0.9f),  // 32
        new Color(0.6f, 0f, 1f, 0.9f),    // 64
    };
        return palette[Mathf.Clamp(i, 0, palette.Length - 1)];
    }
    void OnDrawGizmos()
    {
        if (OctoTreeLinks == null) return;
        if (OctoTreeLinks.TryGetValue(new NodeKey(0, 0, 0, 16), out var n))
        {
            DrawNeighbors(n, n.FindLeafsRight(OctoTreeLinks));
            DrawNeighbors(n, n.FindLeafsBack(OctoTreeLinks));
            DrawNeighbors(n, n.FindLeafsDown(OctoTreeLinks));
            DrawNeighbors(n, n.FindLeafsForward(OctoTreeLinks));
            DrawNeighbors(n, n.FindLeafsLeft(OctoTreeLinks));
            DrawNeighbors(n, n.FindLeafsUp(OctoTreeLinks));

        }
        if (Root == null) return;
        Draw(Root, 0);
    }

    void Draw(OctreeNode node, int depth)
    {
        if (node == null || depth > MaxDepth) return;
        if (!Drawing) { return; }

        float t = depth / (float)MaxDepth;
        Gizmos.color = Color.black + new Color(t, t, t, 0.2f);
        Gizmos.DrawWireCube((node.Position + Vector3.one * node.Size / 2) + transform.position, Vector3.one * node.Size);

        if (node.IsLeaf) return;

        for (int i = 0; i < 8; i++)
            Draw(node.Child[i], depth + 1);
    }
}
*/