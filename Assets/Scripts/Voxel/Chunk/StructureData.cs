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
    public readonly long[] FaseBitMask64;

    private readonly StructureData data;
    public enum Face { PosX, NegX, PosY, NegY, PosZ, NegZ }
    public StructureFace(StructureData data, int size)
    {
        this.data = data;
        Size = size;
        FaseBitMask64 = new long[6];
        Build();
    }
    public bool IsUniform(Face face, bool solid)
    {

        if (solid)
        {
            return GetMask(face) == -1L;

        }
        else
        {
            return GetMask(face) == 0L;
        }
    }
    public void Build()
    {


        for (int a = Size / 4 ; a < Size / 4  + Size / 2; a++)
        {
            for (int b = Size / 4; b < Size / 4 + Size / 2; b++)
            {

                Set(Face.PosX, (a - Size / 4), (b - Size / 4), IsSolid(Size - 1, a, b));
                Set(Face.NegX, (a - Size / 4), (b - Size / 4), IsSolid(0, a, b));

                Set(Face.PosY, (a - Size / 4), (b - Size / 4), IsSolid(a, Size - 1, b));
                Set(Face.NegY, (a - Size / 4), (b - Size / 4), IsSolid(a, 0, b));

                Set(Face.PosZ, (a - Size / 4), (b - Size / 4), IsSolid(a, b, Size - 1));
                Set(Face.NegZ, (a - Size / 4), (b - Size / 4), IsSolid(a, b, 0));


            }
        }
    }
    public bool IsSolid(int x, int y, int z)
    {
        return BlockType.Air != data.Blocks[data.GetIndex(x, y, z)];
    }
    long GetMask(Face face)
    {
            return FaseBitMask64[(int)face];
    }
    void Set(Face face, int row, int bit, bool solid)
    {
        if (solid)
            FaseBitMask64[(int)face] |= 1L << bit + (Size / 2 * row);
    }

    public bool Accordance(Face myFace, StructureFace other, Face otherFace)
    {
        return GetMask(myFace) == other.GetMask(otherFace);
    }
}




