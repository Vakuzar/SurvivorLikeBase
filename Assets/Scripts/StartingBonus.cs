using UnityEngine;

public class StartingBonus : MonoBehaviour
{
    [SerializeField] private SelectedVehicle selectedVehicle;
    
    
    public void ActivateStartingBonus()
    {
        selectedVehicle.selectedVehicle.startingPowerUp.ExecutePowerUp();
    }
}
