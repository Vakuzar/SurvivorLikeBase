using UnityEngine;

[CreateAssetMenu(fileName = "Mission", menuName = "Scriptable Objects/Mission")]
public class Mission : ScriptableObject
{
    public bool isActive = false;
    public string missionName;
    public string missionDescription;
    public int timeLimit; // in seconds
    public float timeLeft; // in seconds
    public Sprite icon;
    
    public bool useNegativePoints = false;
    public int points = 0;
    public int pointsNeededToComplete = 7;
    public GameEvent missionActivateEvent;
    public GameEvent missionFailEvent;
    
    // clear points on enable
    private void OnEnable()
    {
        points = 0;
        timeLeft = timeLimit;
    }

}
