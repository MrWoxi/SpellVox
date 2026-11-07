using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "StructureData", menuName = "Scriptable Objects/StructureData")]
public class StructureData : ScriptableObject
{
    [HideInInspector] public BlockType[] Blocks;

    [HideInInspector] public int Size_X, Size_Y, Size_Z;

    public int GetIndex(int x, int y, int z) => x + y * Size_X + z * Size_X * Size_Y;
    public float Weight = 100;

    private List<TypeStructure> types;

    public  List<TypeStructure> Types
    {
        get
        {
            if (types == null)
            {
                DetermineType();
            }
                
                return types;
            
        }
    }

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
    private void DetermineType()
    {
        types = new List<TypeStructure>();
        TypeMask Up = DetermineTypeMask(Face.PosY);
        TypeMask Down = DetermineTypeMask(Face.NegY);


        if (Down == TypeMask.Full) { types.Add(TypeStructure.Base); }
        if (Up == TypeMask.Empty && Down != TypeMask.Empty) { types.Add(TypeStructure.Top); }
        if (Up != TypeMask.Empty && Down != TypeMask.Empty) { types.Add(TypeStructure.Middle); }
        if (Up == TypeMask.Empty && Down == TypeMask.Empty) { types.Add(TypeStructure.Air); }
        if (Up != TypeMask.Empty && Down == TypeMask.Empty) { types.Add(TypeStructure.Hanging); }
        if (Up == TypeMask.Full) { types.Add(TypeStructure.InversBase); }

    }
    private TypeMask DetermineTypeMask(Face face) 
    {
        if(Faces.IsUniformFull(face, true)) return TypeMask.Full;
        if (Faces.IsUniformFull(face, false)) return TypeMask.Empty;
        return TypeMask.NoEmpty;
    }

    private void OnEnable() { faces = null; types = null; }
    private void OnValidate() { faces = null; types = null; }
}
public class StructureFace
{
    public readonly int Size;
    public readonly ushort[] FaseBitMask16;
    private readonly StructureData data;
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
        ushort full = (ushort)((1 << Size - 1) - 2);
        ushort expected = solid ? full : (ushort)0;

        for (int r = 1; r < Size - 1; r++)            
            if ((GetRow(face, r) & full) != expected) return false;

        return true;
    }
    public bool IsUniformFull(Face face, bool solid)
    {
        ushort full = (ushort)((1 << Size) - 1);
        ushort expected = solid ? full : (ushort)0;

        for (int r = 0; r < Size; r++)
            if ((GetRow(face, r) & full) != expected) return false;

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

public enum Face { PosX, NegX, PosY, NegY, PosZ, NegZ }
public enum TypeStructure { Air, Base, Middle, Top, Hanging, InversBase}
public enum TypeMask { Empty, Full, NoEmpty}





