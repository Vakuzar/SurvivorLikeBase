using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "IntPowerUp", menuName = "Scriptable Objects/PowerUp/IntPowerUpWithEvent")]


public class IntPowerUpWithEvent : PowerUp
{
    [Header("Int Power Up Settings")]
    [SerializeField] private List<int> powerUpValuesbyLevel;
    [SerializeField] private GameEvent powerUpExecutedEvent;
    [SerializeField] private BoolVariable activeVariable;
 

    public override void ExecutePowerUp()
    {
        if (powerUpValuesbyLevel.Count == 0)
        {
            maxLevelReached = true;
            currentLevel = 0;
            CheckMaxLevelAchievement();
            return;
        }
       
        powerUpExecutedEvent.Raise();
        if (activeVariable != null)
        {
            activeVariable.Value = true;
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
    
    public int GetCurrentValue()
    {
        if (currentLevel <= 0 || powerUpValuesbyLevel.Count == 0)
        {
            return 0;
        }

        int levelIndex = Mathf.Clamp(currentLevel - 1, 0, powerUpValuesbyLevel.Count - 1);
        return powerUpValuesbyLevel[levelIndex];
    }
   
}
