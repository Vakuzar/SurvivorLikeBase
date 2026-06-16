using Unity.VisualScripting;
using UnityEngine;

public class CheckEndGameAchivements : MonoBehaviour
{
   [SerializeField] private BoolVariable gameWon;
   [SerializeField] private SelectedVehicle selectedVehicle;
   [SerializeField] private VehicleContainer vehicleContainerA;
   [SerializeField] private VehicleContainer vehicleContainerB;
   [SerializeField] private VehicleContainer vehicleContainerC;
   [SerializeField] private VehicleContainer vehicleContainerD;
   [SerializeField] private VehicleContainer vehicleContainerE;

   [SerializeField] private Achievement levelWon;
   [SerializeField] private Achievement unlockAchievementA;
   [SerializeField] private Achievement unlockAchievementB;
   [SerializeField] private Achievement unlockAchievementC;
   [SerializeField] private Achievement unlockAchievementD;
   [SerializeField] private Achievement unlockAchievementE;


   public void CheckAchivements()
   {
    
      if (!gameWon.Value)
      {
         return;
      }
      levelWon.FlagAchievementMilestone();
      
      var selected = selectedVehicle.selectedVehicle;
      if (selected == vehicleContainerA)
      {
         unlockAchievementA.FlagAchievementMilestone();
      }
      else if (selected == vehicleContainerB)
      {
         unlockAchievementB.FlagAchievementMilestone();
      }
      else if (selected == vehicleContainerC)
      {
         unlockAchievementC.FlagAchievementMilestone();
      }
      else if (selected == vehicleContainerD)
      {
         unlockAchievementD.FlagAchievementMilestone();
      }
      else if (selected == vehicleContainerE)
      {
         unlockAchievementE.FlagAchievementMilestone();
      }
   }
}