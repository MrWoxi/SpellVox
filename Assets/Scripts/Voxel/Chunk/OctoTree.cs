using System;
using System.Collections.Generic;
using Unity.Burst;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.SocialPlatforms;
using UnityEngine.UIElements;
using static UnityEngine.Rendering.DebugUI;




public readonly struct NodeKey : System.IEquatable<NodeKey>
{

    public readonly int X, Y, Z, Size;

    public NodeKey(int x, int y, int z, int size)
    {
        X = x; Y = y; Z = z; Size = size;
    }

    public NodeKey(OctreeNode node)
    {
        X = node.Position.x;
        Y = node.Position.y;
        Z = node.Position.z;
        Size = node.Size;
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

    public OctreeNode(int _Size, Vector3Int _Position, BlockType _blockType, Vector3Int _ChunkPosition)
    {
        Size = _Size;
        Position = _Position;
        ChunkPosition = _ChunkPosition;
        blockType = _blockType;
        IsLeaf = true;
        Child = null;
    }

    public OctreeNode(NativeArray<BlockType> ChunkBlokData, int _Size, Vector3Int _Position,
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

            blockType = ChunkBlokData[Position.z * ChunkData.ChunkSize * ChunkData.ChunkSize + Position.y * ChunkData.ChunkSize + Position.x];
            IsLeaf = true;
            Child = null;
            Register(OctoTreeLinks);
            return;
        }



        int index = Position.z * ChunkData.ChunkSize * ChunkData.ChunkSize + Position.y * ChunkData.ChunkSize + Position.x;
        BlockType defolt = ChunkBlokData[index];

        bool allSame = AllEqualBurst(ChunkBlokData, defolt, Position, Size);

        if (allSame)
        {
            blockType = defolt;
            IsLeaf = true;
            Child = null;
            Register(OctoTreeLinks);
            return;
        }

        IsLeaf = false;
        Child = new OctreeNode[8];
        InitChildNode(ChunkBlokData, OctoTreeLinks);
    }

    private void InitEmpty(Dictionary<NodeKey, OctreeNode> OctoTreeLinks)
    {
        blockType = BlockType.Air;
        IsLeaf = true;
        Child = null;
        Register(OctoTreeLinks);
    }

    private void InitChildNode(NativeArray<BlockType> ChunkBlokData, Dictionary<NodeKey, OctreeNode> OctoTreeLinks)
    {
        int half = Size / 2;

        for (int i = 0; i < 8; i++)
        {
            int ox = ((i & 1) != 0) ? half : 0;
            int oy = ((i & 2) != 0) ? half : 0;
            int oz = ((i & 4) != 0) ? half : 0;

            Vector3Int childPosition = Position + new Vector3Int(ox, oy, oz);

            Child[i] = new OctreeNode(ChunkBlokData, half, childPosition, OctoTreeLinks, ChunkPosition);


        }
    }

    public OctreeNode[] CrashNodeInChildren()
    {
        int half = Size / 2;
        IsLeaf = false;
        Child = new OctreeNode[8];

        for (int i = 0; i < 8; i++)
        {
            int ox = ((i & 1) != 0) ? half : 0;
            int oy = ((i & 2) != 0) ? half : 0;
            int oz = ((i & 4) != 0) ? half : 0;

            Vector3Int childPosition = Position + new Vector3Int(ox, oy, oz);
            Child[i] = new OctreeNode(half, childPosition,blockType, ChunkPosition);

        }
        return Child;
    }

    private void Register(Dictionary<NodeKey, OctreeNode> OctoTreeLinks)
    {
        if (OctoTreeLinks == null) return;
        if (!IsLeaf) return;

        OctoTreeLinks[new NodeKey(Position.x, Position.y, Position.z, Size)] = this;
    }

    [BurstCompile]
    static bool AllEqualBurst(NativeArray<BlockType> array, BlockType value, Vector3Int Position, int Size)
    {
        
        for (int x = Position.x; x < Position.x + Size; x++)
        {
            for (int y = Position.y; y < Position.y + Size; y++)
            {
                for (int z = Position.z; z < Position.z + Size; z++)
                {
                    int index = z * ChunkData.ChunkSize * ChunkData.ChunkSize + y * ChunkData.ChunkSize + x;
                    if (array[index] != value)
                        return false;
                }
            }
        }
        return true;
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
                        ax = (Position.x - Size - Distans.x) & ~(s - 1);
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
                        ay = (Position.y - Size - Distans.y) & ~(s - 1);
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
                        az = (Position.z - Size - Distans.z) & ~(s - 1);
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
    public OctreeNode[] FindLeafs(Dictionary<NodeKey, OctreeNode> OctoTreeLinks,
                              Vector3Int ChunkPositionNeaborn, Vector3Int axis)
    {
        int axisSum = axis.x + axis.y + axis.z;
        if (axisSum != 1 && axisSum != -1)
        {
            Debug.LogError($"FindLeafs: axis={axis}");
            return new OctreeNode[0];
        }

        List<OctreeNode> LinksOctoLeaf = new List<OctreeNode>();
        HashSet<OctreeNode> seen = new HashSet<OctreeNode>();
        int TotalSize = Size * Size;
        int SumSize = 0;
        Vector3Int Distans = (ChunkPositionNeaborn - ChunkPosition) * ChunkData.ChunkSize;

        for (int s = ChunkData.ChunkSize; s >= 1 && SumSize <= TotalSize; s /= 2)
        {
            int steps = Size / s;
            if (steps < 1) steps = 1;

            for (int px = 0; px < steps && SumSize <= TotalSize; px++)
            {
                for (int py = 0; py < steps && SumSize <= TotalSize; py++)
                {
                    for (int pz = 0; pz < steps && SumSize <= TotalSize; pz++)
                    {
                        int ax, ay, az;

                        if (axisSum == -1)
                        {
                            if (s > Size)
                            {
                                ax = (Position.x + Size * axis.x - Distans.x) & ~(s - 1);
                                ay = (Position.y + Size * axis.y - Distans.y) & ~(s - 1);
                                az = (Position.z + Size * axis.z - Distans.z) & ~(s - 1);
                            }
                            else
                            {
                                ax = Position.x + s * axis.x - Distans.x + px * s * (1 + axis.x);
                                ay = Position.y + s * axis.y - Distans.y + py * s * (1 + axis.y);
                                az = Position.z + s * axis.z - Distans.z + pz * s * (1 + axis.z);
                            }
                        }
                        else
                        {
                            if (s > Size)
                            {
                                ax = (Position.x + Size * axis.x - Distans.x) & ~(s - 1);
                                ay = (Position.y + Size * axis.y - Distans.y) & ~(s - 1);
                                az = (Position.z + Size * axis.z - Distans.z) & ~(s - 1);
                            }
                            else
                            {
                                ax = Position.x + Size * axis.x - Distans.x + px * s * (1 - axis.x);
                                ay = Position.y + Size * axis.y - Distans.y + py * s * (1 - axis.y);
                                az = Position.z + Size * axis.z - Distans.z + pz * s * (1 - axis.z);
                            }
                        }

                        if (OctoTreeLinks.TryGetValue(new NodeKey(ax, ay, az, s), out var n))
                        {
                            if (seen.Add(n))
                            {
                                SumSize += s * s;
                                LinksOctoLeaf.Add(n);
                            }
                        }
                    }
                }
            }
        }
        return LinksOctoLeaf.ToArray();
    }
}