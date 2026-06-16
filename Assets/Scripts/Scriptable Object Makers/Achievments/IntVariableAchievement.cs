using UnityEngine;

[CreateAssetMenu(fileName = "IntVariableAchievement", menuName = "Scriptable Objects/IntVariableAchievement")]


public class IntVariableAchievement : Achievement
{
    [Header("Int Variable Achievement Settings")]
    [SerializeField] private int targetValue;
    [SerializeField] private IntVariable intVariable;

    public override void FlagAchievementMilestone()
    {
        if (intVariable.Value >= targetValue)
        {
            isAchieved = true;
        }
    }
    
    public override void EvaluateAchievementProgress()
    {
        if (intVariable.Value >= targetValue)
        {
            isAchieved = true;
        }
    }
}
