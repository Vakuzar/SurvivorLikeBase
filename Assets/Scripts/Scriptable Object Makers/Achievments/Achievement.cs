using UnityEngine;

public abstract class Achievement : ScriptableObject
{
    
    [Header("Achievement Details")]
    public string achievementName;
    public Sprite icon;
    public bool isAchieved;
    public string rewardDescription;
    
    
    public abstract void FlagAchievementMilestone();
    
    public abstract void EvaluateAchievementProgress();
}
