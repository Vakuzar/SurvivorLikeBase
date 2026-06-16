using UnityEngine;

[CreateAssetMenu(fileName = "MapLevel", menuName = "Scriptable Objects/MapLevel")]
public class MapLevel : ScriptableObject
{
    public int tier;
    public string mapName;
    public Sprite mapIcon;
    public string mapDescription;
    public int highScore;
    public string speedRunRecord;
}
