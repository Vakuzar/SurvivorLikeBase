using UnityEngine;

[CreateAssetMenu(fileName = "Emblem", menuName = "Scriptable Objects/Emblem")]
public class Emblem : ScriptableObject
{
    
    public Sprite emblemImage;
    public bool isEquipped = false;
    public string emblemName;
    public string emblemDescription;
    public bool isDiscovered = false;
    public BoolAchievement unlockAchievement;
    public int value;

    public bool IsUnlocked => unlockAchievement == null || unlockAchievement.isAchieved;
}
