using UnityEngine;

public class MissionPointGiver : MonoBehaviour
{
    [SerializeField] private Mission mission;
    [SerializeField] private int pointsToGive = 1;
    
    public void  GiveMissionPoints()
    {
        if (mission.isActive)
            mission.points += pointsToGive;
        
    }
}
