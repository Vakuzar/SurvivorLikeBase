using System;
using System.Collections.Generic;
using UnityEngine;



[CreateAssetMenu(fileName = "UpgradesContainer", menuName = "Scriptable Objects/UpgradesContainer")]
public class UpgradesContainer : ScriptableObject
{
    public Sprite itemImage;
    public string itemName;
    public string itemDescription;
    public string itemProperties;
    public bool discovered;

    public List<UpgradeLevel> upgradeLevels;
    public Achievement associatedAchievement;
    public int currentLevel;
    

    // set the Description to the item to say how much the next upgrade improves the item
    public void GetNextUpgradeDescription()
    {

        if (currentLevel < upgradeLevels.Count - 1)
        {
            UpgradeLevel nextUpgrade = upgradeLevels[currentLevel + 1];
            itemDescription = GetUpgradeDescription(nextUpgrade.value);
        }
        else
        {
            itemDescription = GetBaseDescription() + "\n\nstatus\nmax level reached";
        }
    }

    private string GetUpgradeDescription(float nextValue)
    {
        return GetBaseDescription() + "\n\nnext upgrade\n+" + nextValue + " " + GetUnitLabel();
    }

    private string GetBaseDescription()
    {
        switch (itemName)
        {
            case "Acceleration":
                return "acceleration\nRegain speed faster after sharp turns, slowdown, and recovery.";
            case "Agility":
                return "agility\nTighter steering for dodging dense swarms and lining up attack runs with less drift.";
            case "Attack Power":
                return "attack power\nRaise core damage so breath attacks, shots, collisions, and damage checks hit harder.";
            case "Boost":
                return "boost\nStronger stamina bursts for escapes, repositioning, and attack passes.";
            case "Health":
                return "health\nMore maximum health, giving you more room to survive before the run ends.";
            case "Health Regen":
                return "health regen\nRecover missing health over time between heavier fights.";
            case "Luck":
                return "luck\nImprove reward and drop rolls so pickups and run rewards swing in your favor more often.";
            case "Magnet Range":
                return "magnet range\nPull coins, exp, and drops from farther away without breaking course.";
            case "Speed":
                return "speed\nHigher top speed for traversal, kiting, and escaping pressure.";
            case "Stamina":
                return "stamina\nMore maximum stamina so you can boost longer before running dry.";
            default:
                return "Improves " + itemName + ".";
        }
    }

    private string GetUnitLabel()
    {
        switch (itemName)
        {
            case "Acceleration":
                return "acceleration";
            case "Agility":
                return "agility";
            case "Attack Power":
                return "attack power";
            case "Boost":
                return "boost strength";
            case "Health":
                return "max health";
            case "Health Regen":
                return "health per second";
            case "Luck":
                return "luck";
            case "Magnet Range":
                return "magnet range";
            case "Speed":
                return "top speed";
            case "Stamina":
                return "max stamina";
            default:
                return itemName;
        }
    }

    public float CurrentValue()
    {
        if (currentLevel < upgradeLevels.Count)
        {
            return upgradeLevels[currentLevel].value;
        }
        
        return 0;
    }
    
    public void ExecuteUpgrade()
    {
        currentLevel++;
        if (currentLevel >= upgradeLevels.Count)
        {
            currentLevel = upgradeLevels.Count; // cap at max level
        }
        
        HitMaxLevelAchievement();
        GetNextUpgradeDescription();

    }
    
    public void HitMaxLevelAchievement()
    {
        if (associatedAchievement != null && currentLevel >= upgradeLevels.Count - 1)
        {
            Debug.Log("Flagging achievement for " + itemName);
            associatedAchievement.FlagAchievementMilestone();
        }
    }
}



[Serializable]
public class UpgradeLevel
{
    public float value;
    public int cost;
}
