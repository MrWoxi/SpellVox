using System;
using System.Collections.Generic;
using System.Drawing;
using Unity.VisualScripting;
using UnityEngine;

[CreateAssetMenu(fileName = "StructureData", menuName = "Scriptable Objects/StructureData")]
public class StructureData : ScriptableObject
{
    [HideInInspector] public BlockType[] Blocks;

    [HideInInspector] public int Size_X, Size_Y, Size_Z;

    public int GetIndex(int x, int y, int z) => x + y * Size_X + z * Size_X * Size_Y;
    public int Weight = 100;
    private StructureFace faces;
    public StructureFace Faces
    {
        get
        {
            if (faces == null)
                faces = new StructureFace(this, 16);
            return faces;
        }
    }

}
public class StructureFace
{
    public readonly int Size;
    public readonly ushort[] FaseBitMask16;

    private readonly StructureData data;
    public enum Face { PosX, NegX, PosY, NegY, PosZ, NegZ }
    public ref ushort Row(int fase, int row) => ref FaseBitMask16[fase * Size + row];
    public StructureFace(StructureData data, int size)
    {
        this.data = data;
        Size = size;
        FaseBitMask16 = new ushort[6 * size];
        Build();
    }
    public bool IsUniform(Face face, bool solid)
    {
        int full = (1 << Size) - 1;
        int inner = full & ~1 & ~(1 << (Size - 1));   // биты 1..Size-2 (для 16 это 0x7FFE)
        int expected = solid ? inner : 0;

        for (int r = 1; r < Size - 1; r++)            // строки 1..Size-2
            if ((GetRow(face, r) & inner) != expected) return false;

        return true;
    }
    public void Build()
    {


        for (int a = 0; a < Size; a++)
        {
            for (int b = 0; b < Size; b++)
            {
                Set(Face.PosX, a, b, IsSolid(Size - 1, a, b));
                Set(Face.NegX, a, b, IsSolid(0, a, b));

                Set(Face.PosY, a, b, IsSolid(a, Size - 1, b));
                Set(Face.NegY, a, b, IsSolid(a, 0, b));

                Set(Face.PosZ, a, b, IsSolid(a, b, Size - 1));
                Set(Face.NegZ, a, b, IsSolid(a, b, 0));


            }
        }
    }
    public bool IsSolid(int x, int y, int z)
    {
        return BlockType.Air != data.Blocks[data.GetIndex(x, y, z)];
    }
    void Set(Face face, int row, int bit, bool solid)
    {
        if (solid)
            FaseBitMask16[(int)face * Size + row] |= (ushort)(1 << bit);
    }
    ushort GetRow(Face face, int row) => FaseBitMask16[(int)face * Size + row];

    public bool Accordance(Face myFace, StructureFace other, Face otherFace)
    {
        for(int r = 0; r < Size; r++)
        {
            int x = GetRow(myFace, r) ^ other.GetRow(otherFace, r);
            if (x != 0) return false;
        }
        return true;
    }
}




