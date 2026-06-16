using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Serialization;
using Random = UnityEngine.Random;

public class PowerUpPicker : MonoBehaviour
{
    [SerializeField] private List<PowerUp> statPowerUpPool;
    [SerializeField] private ElementVariable currentAvatarElement;

    [FormerlySerializedAs("abilityPowerUpPool")]
    [SerializeField] private List<PowerUp> flameAbilityPowerUpPool = new List<PowerUp>();
    [SerializeField] private List<PowerUp> frostAbilityPowerUpPool = new List<PowerUp>();
    [SerializeField] private List<PowerUp> stormAbilityPowerUpPool = new List<PowerUp>();
    [SerializeField] private int numberOfPowerUpsToPick = 3;

    [SerializeField] private List<PowerUpPanelBehaviour> powerUpPanels;

    private void Awake()
    {
        //reset all power-ups to level 0 
        foreach (var powerUp in statPowerUpPool)
        {
            powerUp.ResetPowerUp();
        }
    }


    public PowerUp PickPowerUps()
    {
        PowerUp selectedPowerUp = null;
     
        // select a random set of power-ups from the pools
        List<PowerUp> combinedPool = statPowerUpPool.Concat(GetCurrentAbilityPowerUpPool()).ToList();
        selectedPowerUp = combinedPool[Random.Range(0, combinedPool.Count)];
        
        // make sure it is not already max level
        if (selectedPowerUp.maxLevelReached)
        {
            // if it is, try again
            return PickPowerUps();
        }

        selectedPowerUp.discovered = true; // mark it as discovered
        
        return selectedPowerUp;

    }
    
    public void DisplayPowerUps()
    {
        List<PowerUp> availableStat = statPowerUpPool.Where(p => !p.maxLevelReached).ToList();
        List<PowerUp> availableAbility = GetCurrentAbilityPowerUpPool().Where(p => !p.maxLevelReached).ToList();
        List<PowerUp> chosen = new List<PowerUp>();

        bool canGuarantee = availableStat.Count > 0 && availableAbility.Count > 0 && numberOfPowerUpsToPick >= 2;

        if (canGuarantee)
        {
            // Pick one stat power-up
            int index = Random.Range(0, availableStat.Count);
            PowerUp powerUp = availableStat[index];
            chosen.Add(powerUp);
            availableStat.RemoveAt(index);
            powerUp.discovered = true;

            // Pick one ability power-up
            index = Random.Range(0, availableAbility.Count);
            powerUp = availableAbility[index];
            chosen.Add(powerUp);
            availableAbility.RemoveAt(index);
            powerUp.discovered = true;
        }

        List<PowerUp> availableAll = availableStat.Concat(availableAbility).ToList();
        int remaining = numberOfPowerUpsToPick - chosen.Count;

        for (int i = 0; i < remaining; i++)
        {
            if (availableAll.Count == 0) break;

            int index = Random.Range(0, availableAll.Count);
            PowerUp powerUp = availableAll[index];
            chosen.Add(powerUp);
            availableAll.RemoveAt(index);
            powerUp.discovered = true;
        }

        for (int i = 0; i < chosen.Count; i++)
        {
            if (i < powerUpPanels.Count)
            {
                powerUpPanels[i].SetPowerUp(chosen[i]);
            }
        }
    }

    private IEnumerable<PowerUp> GetCurrentAbilityPowerUpPool()
    {
        ElementType currentElement = currentAvatarElement != null ? currentAvatarElement.Value : ElementType.Flame;

        List<PowerUp> abilityPool = currentElement switch
        {
            ElementType.Frost => frostAbilityPowerUpPool,
            ElementType.Storm => stormAbilityPowerUpPool,
            _ => flameAbilityPowerUpPool,
        };

        return abilityPool ?? Enumerable.Empty<PowerUp>();
    }
}
