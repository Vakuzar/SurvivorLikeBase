using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "PowerUpList", menuName = "Scriptable Objects/PowerUpList")]

public abstract class PowerUp : ScriptableObject
{
    [Header("Power Up Details")]
    public string powerUpName;
    public string description;
    public Sprite icon;
    public string powerUpProperties;
    
    [Header("Power Up Settings")]
    public bool discovered;
    public int currentLevel;
    public bool maxLevelReached;
    
    [Header("Power Up Ability")]

    public bool isAbility;
    
    [Header("Achievement Settings")]
    [SerializeField] public BoolAchievement associatedAchievement;
    
    
    
    public abstract void ExecutePowerUp();
    public abstract string NextValueAsString();
    
    public void CheckMaxLevelAchievement()
    {
        if (maxLevelReached && associatedAchievement != null)
        {
            associatedAchievement.FlagAchievementMilestone();
        }
    }
    
    
    public void ResetPowerUp()
    {
        currentLevel = 0;
        maxLevelReached = false;
    }
    
    private void OnEnable()
    {
        currentLevel = 0;
        maxLevelReached = false;
        
    }
}
