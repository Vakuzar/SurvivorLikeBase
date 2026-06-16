using System;
using UnityEngine;

[CreateAssetMenu(fileName = "ElementVariable", menuName = "Scriptable Objects/ElementVariable")]

public class ElementVariable : ScriptableObject
{
    
    public ElementType Value;
    
}

[Serializable]
public enum ElementType
{
    Flame,
    Frost,
    Storm,
}
