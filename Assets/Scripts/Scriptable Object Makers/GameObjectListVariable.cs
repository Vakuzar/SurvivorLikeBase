using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "GameObjectListVariable", menuName = "Scriptable Objects/GameObjectListVariable")]
public class GameObjectListVariable : ScriptableObject
{
    
    public List<GameObject> value = new List<GameObject>();
    
    //clear the list on enable
    private void OnEnable()
    {
        value.Clear();
    }
    
}
