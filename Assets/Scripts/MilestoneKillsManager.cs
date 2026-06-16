using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class MilestoneKillsManager : MonoBehaviour
{
   
    public IntListVariable milestoneKillsList;
    public IntVariable currentMilestoneKills;
    public StringVariable currentMilestoneAmount;
    public UnityEvent onMilestoneReached;
    private int nextMilestoneIndex = 0;
    private void Update()
    {
        // Check if currentMilestoneKills has reached the next milestone
        if (nextMilestoneIndex < milestoneKillsList.ValueList.Count && 
            currentMilestoneKills.Value >= milestoneKillsList.ValueList[nextMilestoneIndex])
        {
            
            // Update currentMilestoneAmount    
            
            currentMilestoneAmount.Value = milestoneKillsList.ValueList[nextMilestoneIndex].ToString();
            
            // Milestone reached
            onMilestoneReached.Invoke();
            nextMilestoneIndex++;
        }
    }
}
