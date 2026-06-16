using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

[Serializable]
public class EnergyPair
{
    public BoolVariable condition;
    public float energyCost;
}

public class EnergyManager : MonoBehaviour
{
   [SerializeField] private FloatVariable maxEnergy;
   [SerializeField] private FloatVariable currentEnergy;
   [SerializeField] private IntVariable multiplierCount;
   
   [SerializeField] private List<EnergyPair> multipliers;
   
   [SerializeField] private StringVariable deathReason;
   [SerializeField] private GameEvent onEnergyDepleted;
   
   
   private void Start()
   {
       currentEnergy.Value = maxEnergy.Value;
   }

   private void Update()
   {
       
       var multiplier = 1f;
       
       // check all bool variables in multipliers list, if any is true, add 1 to multiplier
         foreach (var energy in multipliers)
         {
              if (energy.condition.Value)
              {
                multiplier += energy.energyCost;
              }
         }
         
       
         //every frame reduce energy 
         currentEnergy.Value -= Time.deltaTime * multiplier; // reduce energy by 2 units per second
         multiplierCount.Value = (int)multiplier;

         // clamp energy to be between 0 and maxEnergy
         currentEnergy.Value = Mathf.Clamp(currentEnergy.Value, 0, maxEnergy.Value);
         
         if (currentEnergy.Value <= 0)
         {
             deathReason.Value = "Out of Energy";
             onEnergyDepleted.Raise();
         }
   }
   
   public void AddEnergy(float amount)
   {
       currentEnergy.Value += amount;
       if (currentEnergy.Value > maxEnergy.Value)
       {
           currentEnergy.Value = maxEnergy.Value;
       }
   }
}
