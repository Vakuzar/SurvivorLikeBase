using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "IntListVariable", menuName = "Scriptable Objects/IntListVariable")]
public class IntListVariable : ScriptableObject
{
    
    [SerializeField] private List<int> valueList = new List<int>();
    public List<int> ValueList
    {
        get => valueList;
        set => valueList = value;
    }
    
}
