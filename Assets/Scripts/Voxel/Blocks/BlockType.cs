using UnityEngine;

public enum BlockType : byte
{
    Air = 0,
    Grass = 1,
    Stone = 2,
    Snow = 3,
}

public static class BlockTypeExtensions
{
    public static Vector4 GetColor(BlockType type)
    {
        return type switch
        {
            BlockType.Air => new Vector4(0, 0, 0, 0),
            BlockType.Grass => new Vector4(26, 107, 43, 255),
            BlockType.Stone => new Vector4(64, 64, 64, 255),
            BlockType.Snow => new Vector4(255, 255, 255, 255),

            _ => new Vector4(255, 0, 255, 255),
        };
    }
}