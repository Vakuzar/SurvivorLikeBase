using UnityEngine;

public class AchivementReference : MonoBehaviour
{
    [SerializeField] private Achievement achievement;
    
    public void FlagAchievementMilestone()
    {
        achievement.FlagAchievementMilestone();
    }
}
