using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "MissionChain", menuName = "Scriptable Objects/MissionChain")]
public class MissionChain : ScriptableObject
{
    public string chainName;
    public List<Mission> missions;
    
}
