using UnityEngine;

[CreateAssetMenu(fileName = "BoolAchievement", menuName = "Scriptable Objects/BoolAchievement")]
public class BoolAchievement : Achievement
{
    
    public override void FlagAchievementMilestone()
    {
        isAchieved = true;

    }
    
    public override void EvaluateAchievementProgress()
    {
        // This method can be used to evaluate progress if needed
    }
}
