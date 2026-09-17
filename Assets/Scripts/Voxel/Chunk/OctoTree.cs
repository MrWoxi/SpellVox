using System.Collections.Generic;
using UnityEngine;
using UnityEngineInternal;

public readonly struct NodeKey : System.IEquatable<NodeKey>
{
    public readonly int X, Y, Z, Size;

    public NodeKey(int x, int y, int z, int size)
    {
        X = x; Y = y; Z = z; Size = size;
    }

    public bool Equals(NodeKey o) => X == o.X && Y == o.Y && Z == o.Z && Size == o.Size;
    public override bool Equals(object o) => o is NodeKey k && Equals(k);
    public override int GetHashCode() => System.HashCode.Combine(X, Y, Z, Size);
}

public class OctreeNode
{
    public int Size;
    public Vector3Int Position;
    public Vector3Int ChunkPosition;
    public bool IsLeaf;
    public BlockType blockType;
    public byte ChildMask;
    public OctreeNode[] Child;

    public int MinX => Position.x;
    public int MinY => Position.y;
    public int MinZ => Position.z;
    public int MaxX => Position.x + Size;
    public int MaxY => Position.y + Size;
    public int MaxZ => Position.z + Size;

    public OctreeNode()
    {
        InitEmpty(null);
    }

    public OctreeNode(int _Size, Vector3Int _Position, BlockType _blockType)
    {
        Size = _Size;
        Position = _Position;
        blockType = _blockType;
        IsLeaf = true;
        ChildMask = 0;
        Child = null;
    }

    public OctreeNode(BlockType[,,] ChunkBlokData, int _Size, Vector3Int _Position,
                      Dictionary<NodeKey, OctreeNode> OctoTreeLinks, Vector3Int _ChunkPosition)
    {
        Size = _Size;
        Position = _Position;
        ChunkPosition = _ChunkPosition;
        if (ChunkBlokData == null)
        {
            InitEmpty(OctoTreeLinks);
            return;
        }

        if (_Size < 2)
        {
            blockType = ChunkBlokData[Position.x, Position.y, Position.z];
            IsLeaf = true;
            ChildMask = 0;
            Child = null;
            Register(OctoTreeLinks);
            return;
        }

        int maxX = ChunkBlokData.GetLength(0);
        int maxY = ChunkBlokData.GetLength(1);
        int maxZ = ChunkBlokData.GetLength(2);

        if (Position.x < 0 || Position.y < 0 || Position.z < 0 ||
            Position.x + _Size > maxX ||
            Position.y + _Size > maxY ||
            Position.z + _Size > maxZ)
        {
            Debug.LogError($"OctreeNode out of bounds: pos={Position}, size={_Size}");
            InitEmpty(OctoTreeLinks);
            return;
        }

        BlockType defolt = ChunkBlokData[Position.x, Position.y, Position.z];
        bool allSame = true;

        for (int dx = 0; dx < _Size && allSame; dx++)
        {
            for (int dy = 0; dy < _Size && allSame; dy++)
            {
                for (int dz = 0; dz < _Size && allSame; dz++)
                {
                    if (ChunkBlokData[Position.x + dx, Position.y + dy, Position.z + dz] != defolt)
                        allSame = false;
                }
            }
        }

        if (allSame)
        {
            blockType = defolt;
            IsLeaf = true;
            ChildMask = 0;
            Child = null;
            Register(OctoTreeLinks);
            return;
        }

        IsLeaf = false;
        Child = new OctreeNode[8];
        ChildMask = 0;
        InitChildNode(ChunkBlokData, OctoTreeLinks);
    }

    private void InitEmpty(Dictionary<NodeKey, OctreeNode> OctoTreeLinks)
    {
        blockType = BlockType.Air;
        IsLeaf = true;
        ChildMask = 0;
        Child = null;
        Register(OctoTreeLinks);
    }

    private void InitChildNode(BlockType[,,] ChunkBlokData, Dictionary<NodeKey, OctreeNode> OctoTreeLinks)
    {
        int half = Size / 2;

        for (int i = 0; i < 8; i++)
        {
            int ox = ((i & 1) != 0) ? half : 0;
            int oy = ((i & 2) != 0) ? half : 0;
            int oz = ((i & 4) != 0) ? half : 0;

            Vector3Int childPosition = Position + new Vector3Int(ox, oy, oz);

            Child[i] = new OctreeNode(ChunkBlokData, half, childPosition, OctoTreeLinks, ChunkPosition);

            if (Child[i] != null)
                ChildMask |= (byte)(1 << i);
        }
    }

    private void Register(Dictionary<NodeKey, OctreeNode> OctoTreeLinks)
    {
        if (OctoTreeLinks == null) return;
        if (!IsLeaf) return;

        OctoTreeLinks[new NodeKey(Position.x, Position.y, Position.z, Size)] = this;
    }

    public OctreeNode[] FindLeafsRight(Dictionary<NodeKey, OctreeNode> OctoTreeLinks, Vector3Int ChunkPositionNeaborn)
    {
        List<OctreeNode> LinksOctoLeaf = new List<OctreeNode>();
        int TotalSize = Size * Size;
        int SumSize = 0;
        Vector3Int Distans = (ChunkPositionNeaborn - ChunkPosition) * ChunkData.ChunkSize;

        for (int s = ChunkData.ChunkSize; s >= 1 && SumSize <= TotalSize; s /= 2)
        {
            for (int py = 0; py < (float)Size / (float)s && SumSize <= TotalSize; py++)
            {
                for (int pz = 0; pz < (float)Size / (float)s && SumSize <= TotalSize; pz++)
                {
                    int ax, ay, az;

                    if (s > Size)
                    {
                        ax = (Position.x + Size - Distans.x) & ~(s - 1);
                        ay = (Position.y - Distans.y) & ~(s - 1);
                        az = (Position.z - Distans.z) & ~(s - 1);
                    }
                    else
                    {
                        ax = Position.x - Distans.x + Size;
                        ay = Position.y - Distans.y + py * s;
                        az = Position.z - Distans.z + pz * s;
                    }
                    if (OctoTreeLinks.TryGetValue(new NodeKey(ax, ay, az, s), out var n))
                    {
                        SumSize += s * s;
                        LinksOctoLeaf.Add(n);
                    }
                }
            }
        }
        return LinksOctoLeaf.ToArray();
    }

    public OctreeNode[] FindLeafsLeft(Dictionary<NodeKey, OctreeNode> OctoTreeLinks, Vector3Int ChunkPositionNeaborn)
    {
        List<OctreeNode> LinksOctoLeaf = new List<OctreeNode>();
        int TotalSize = Size * Size;
        int SumSize = 0;
        Vector3Int Distans = (ChunkPositionNeaborn - ChunkPosition) * ChunkData.ChunkSize;

        for (int s = ChunkData.ChunkSize; s >= 1 && SumSize <= TotalSize; s /= 2)
        {
            for (int py = 0; py < (float)Size / (float)s && SumSize <= TotalSize; py++)
            {
                for (int pz = 0; pz < (float)Size / (float)s && SumSize <= TotalSize; pz++)
                {
                    int ax, ay, az;

                    if (s > Size)
                    {
                        ax = (Position.x - s - Distans.x) & ~(s - 1);
                        ay = (Position.y - Distans.y) & ~(s - 1);
                        az = (Position.z - Distans.z) & ~(s - 1);
                    }
                    else
                    {
                        ax = Position.x - Distans.x - s;
                        ay = Position.y - Distans.y + py * s;
                        az = Position.z - Distans.z + pz * s;
                    }

                    if (OctoTreeLinks.TryGetValue(new NodeKey(ax, ay, az, s), out var n))
                    {
                        SumSize += s * s;
                        LinksOctoLeaf.Add(n);
                    }
                }
            }
        }
        return LinksOctoLeaf.ToArray();
    }

    public OctreeNode[] FindLeafsUp(Dictionary<NodeKey, OctreeNode> OctoTreeLinks, Vector3Int ChunkPositionNeaborn)
    {
        List<OctreeNode> LinksOctoLeaf = new List<OctreeNode>();
        int TotalSize = Size * Size;
        int SumSize = 0;
        Vector3Int Distans = (ChunkPositionNeaborn - ChunkPosition) * ChunkData.ChunkSize;
        for (int s = ChunkData.ChunkSize; s >= 1 && SumSize <= TotalSize; s /= 2)
        {
            for (int px = 0; px < (float)Size / (float)s && SumSize <= TotalSize; px++)
            {
                for (int pz = 0; pz < (float)Size / (float)s && SumSize <= TotalSize; pz++)
                {
                    int ax, ay, az;

                    if (s > Size)
                    {
                        ax = (Position.x - Distans.x) & ~(s - 1);
                        ay = (Position.y + Size - Distans.y) & ~(s - 1);
                        az = (Position.z - Distans.z) & ~(s - 1);
                    }
                    else
                    {
                        ax = Position.x - Distans.x + px * s;
                        ay = Position.y - Distans.y + Size;
                        az = Position.z - Distans.z + pz * s;
                    }
                    if (OctoTreeLinks.TryGetValue(new NodeKey(ax, ay, az, s), out var n))
                    {
                        SumSize += s * s;
                        LinksOctoLeaf.Add(n);
                    }
                }
            }
        }
        return LinksOctoLeaf.ToArray();
    }

    public OctreeNode[] FindLeafsDown(Dictionary<NodeKey, OctreeNode> OctoTreeLinks, Vector3Int ChunkPositionNeaborn)
    {
        List<OctreeNode> LinksOctoLeaf = new List<OctreeNode>();
        int TotalSize = Size * Size;
        int SumSize = 0;
        Vector3Int Distans = (ChunkPositionNeaborn - ChunkPosition) * ChunkData.ChunkSize;

        for (int s = ChunkData.ChunkSize; s >= 1 && SumSize <= TotalSize; s /= 2)
        {
            for (int px = 0; px < (float)Size / (float)s && SumSize <= TotalSize; px++)
            {
                for (int pz = 0; pz < (float)Size / (float)s && SumSize <= TotalSize; pz++)
                {
                    int ax, ay, az;

                    if (s > Size)
                    {
                        ax = (Position.x - Distans.x) & ~(s - 1);
                        ay = (Position.y - s- Distans.y) & ~(s - 1);
                        az = (Position.z - Distans.z) & ~(s - 1);
                    }
                    else
                    {
                        ax = Position.x - Distans.x + px * s;
                        ay = Position.y - Distans.y - s;
                        az = Position.z - Distans.z + pz * s;
                    }

                    if (OctoTreeLinks.TryGetValue(new NodeKey(ax, ay, az, s), out var n))
                    {
                        SumSize += s * s;
                        LinksOctoLeaf.Add(n);
                    }
                }
            }
        }
        return LinksOctoLeaf.ToArray();
    }

    public OctreeNode[] FindLeafsForward(Dictionary<NodeKey, OctreeNode> OctoTreeLinks, Vector3Int ChunkPositionNeaborn)
    {
        List<OctreeNode> LinksOctoLeaf = new List<OctreeNode>();
        int TotalSize = Size * Size;
        int SumSize = 0;
        Vector3Int Distans = (ChunkPositionNeaborn - ChunkPosition) * ChunkData.ChunkSize;

        for (int s = ChunkData.ChunkSize; s >= 1 && SumSize <= TotalSize; s /= 2)
        {
            for (int px = 0; px < (float)Size / (float)s && SumSize <= TotalSize; px++)
            {
                for (int py = 0; py < (float)Size / (float)s && SumSize <= TotalSize; py++)
                {
                    int ax, ay, az;

                    if (s > Size)
                    {
                        ax = (Position.x - Distans.x) & ~(s - 1);
                        ay = (Position.y - Distans.y) & ~(s - 1);
                        az = (Position.z + Size - Distans.z) & ~(s - 1);
                    }
                    else
                    {
                        ax = Position.x - Distans.x + px * s;
                        ay = Position.y - Distans.y + py * s;
                        az = Position.z - Distans.z + Size;
                    }

                    if (OctoTreeLinks.TryGetValue(new NodeKey(ax, ay, az, s), out var n))
                    {
                        SumSize += s * s;
                        LinksOctoLeaf.Add(n);
                    }
                }
            }
        }
        return LinksOctoLeaf.ToArray();
    }

    public OctreeNode[] FindLeafsBack(Dictionary<NodeKey, OctreeNode> OctoTreeLinks, Vector3Int ChunkPositionNeaborn)
    {
        List<OctreeNode> LinksOctoLeaf = new List<OctreeNode>();
        int TotalSize = Size * Size;
        int SumSize = 0;
        Vector3Int Distans = (ChunkPositionNeaborn - ChunkPosition) * ChunkData.ChunkSize;

        for (int s = ChunkData.ChunkSize; s >= 1 && SumSize <= TotalSize; s /= 2)
        {
            for (int px = 0; px < (float)Size / (float)s && SumSize <= TotalSize; px++)
            {
                for (int py = 0; py < (float)Size / (float)s && SumSize <= TotalSize; py++)
                {
                    int ax, ay, az;

                    if (s > Size)
                    {
                        ax = (Position.x - Distans.x) & ~(s - 1);
                        ay = (Position.y - Distans.y) & ~(s - 1);
                        az = (Position.z - s - Distans.z) & ~(s - 1);
                    }
                    else
                    {
                        ax = Position.x - Distans.x + px * s;
                        ay = Position.y - Distans.y + py * s;
                        az = Position.z - Distans.z - s;
                    }

                    if (OctoTreeLinks.TryGetValue(new NodeKey(ax, ay, az, s), out var n))
                    {
                        SumSize += s * s;
                        LinksOctoLeaf.Add(n);
                    }
                }
            }
        }
        return LinksOctoLeaf.ToArray();
    }

}