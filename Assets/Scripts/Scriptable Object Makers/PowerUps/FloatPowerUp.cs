using System;
using System.Collections.Generic;
using UnityEngine;


[CreateAssetMenu(fileName = "FloatPowerUp", menuName = "Scriptable Objects/PowerUp/FloatPowerUp")]

public class FloatPowerUp : PowerUp
{
    [Header("Float Power Up Settings")]
    [SerializeField] private List<float> powerUpValuesbyLevel;
 
    public float CurrentValue()
    {
        if (currentLevel <= 0 || powerUpValuesbyLevel.Count == 0)
        {
            return 0f;
        }

        int levelIndex = Mathf.Clamp(currentLevel - 1, 0, powerUpValuesbyLevel.Count - 1);
        return powerUpValuesbyLevel[levelIndex];
    }

    public override void ExecutePowerUp()
    {
        if (powerUpValuesbyLevel.Count == 0)
        {
            maxLevelReached = true;
            currentLevel = 0;
            CheckMaxLevelAchievement();
            return;
        }

        currentLevel++;
       
        if (currentLevel >= powerUpValuesbyLevel.Count)
        {
            maxLevelReached = true;
            currentLevel = powerUpValuesbyLevel.Count;
        }
        
        CheckMaxLevelAchievement();
                
    }
    
    public override string NextValueAsString()
    {
        if (currentLevel < powerUpValuesbyLevel.Count)
        {
            return powerUpValuesbyLevel[currentLevel].ToString();
        }
      
        return "Max Level Reached";
        
    }
}
