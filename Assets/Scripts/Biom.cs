using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Biom", menuName = "Scriptable Objects/Biom")]
public class Biom : ScriptableObject
{
    [SerializeField] private List<TypeStructure> notValidStructure = new();
    [SerializeField] private List<TypeStructure> validStructure = new();
    [SerializeField] private List<WeightStructure> weightMultiplier = new();


    [NonSerialized] private HashSet<TypeStructure> notValidSet;
    [NonSerialized] private HashSet<TypeStructure> validSet;
    [NonSerialized] private Dictionary<TypeStructure, float> weightMultiplierDictionary;


    public HashSet<TypeStructure> NotValidStructure
        => notValidSet ??= new HashSet<TypeStructure>(notValidStructure);

    public HashSet<TypeStructure> ValidStructure
        => validSet ??= new HashSet<TypeStructure>(validStructure);

    public Dictionary<TypeStructure, float> WeightMultiplicator
    {
        get
        {
            if (weightMultiplierDictionary == null)
            {
                weightMultiplierDictionary = new Dictionary<TypeStructure, float>();
                foreach (WeightStructure w in weightMultiplier)
                    weightMultiplierDictionary[w.Type] = w.Multiplier;   
            }
            return weightMultiplierDictionary;
        }
    }

    private void OnValidate()
    {
        weightMultiplierDictionary = null;
        notValidSet = null;
        validSet = null;
    }

}
[Serializable]
public struct BiomRegion
{
    public Vector3Int Start;
    public Vector3Int End;
    public Biom Biom;
}

[Serializable]
public struct WeightStructure
{
    public TypeStructure Type;
    public float Multiplier;

}