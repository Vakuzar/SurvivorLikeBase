using UnityEngine;

[CreateAssetMenu(fileName = "IntAchievement", menuName = "Scriptable Objects/IntAchievement")]
public class IntAchievement : Achievement
{
    
    [Header("Int Achievement Settings")]
    [SerializeField] private int targetValue;
    [SerializeField] private int currentValue;

    public override void FlagAchievementMilestone()
    {
        currentValue++;
        
        if (currentValue >= targetValue)
        {
            currentValue = targetValue; // cap at target value
            isAchieved = true;
        }
    }
    
    public override void EvaluateAchievementProgress()
    {
        // This method can be used to evaluate progress if needed
     
        if (currentValue >= targetValue)
        {
            isAchieved = true;
        }
    }
    
    
}
