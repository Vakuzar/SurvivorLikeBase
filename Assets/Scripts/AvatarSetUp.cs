using UnityEngine;

public class AvatarSetUp : MonoBehaviour
{
    [SerializeField] private IntVariable avatarSpeed;
    [SerializeField] private IntVariable avatarAcceleration;
    [SerializeField] private IntVariable avatarHandling;
    [SerializeField] private IntVariable avatarMaxHealth;
    [SerializeField] private IntVariable avatarAttackPower;
    [SerializeField] private FloatVariable avatarRange;
    [SerializeField] private ElementVariable avatarElement;

    [Header("Character Set Up")] 
    [SerializeField] private IntVariable abilityStocks;
    [SerializeField] private SpriteVariable abilityIcon;
    [SerializeField] private FloatVariable replenishStockTime;
    [SerializeField] private FloatVariable abilityReloadTime;

    
    public void SetAvatarProperties(VehicleContainer vehicleContainer)
    {
        avatarSpeed.Value = vehicleContainer.avatarSpeed;
        avatarAcceleration.Value = vehicleContainer.avatarAcceleration;
        avatarHandling.Value = vehicleContainer.avatarHandling;
        avatarMaxHealth.Value = vehicleContainer.avatarHealth; // Assuming max health is the same as initial health
        avatarAttackPower.Value = vehicleContainer.avatarAttackPower;
        avatarRange.Value = vehicleContainer.avatarMagnetRange;
        avatarElement.Value = vehicleContainer.itemElement;
        
        abilityStocks.Value = vehicleContainer.abilityStocks;
        abilityIcon.Value = vehicleContainer.abilityIcon;
        replenishStockTime.Value = vehicleContainer.replenishStockTime;
        abilityReloadTime.Value = vehicleContainer.abilityReloadTime;
        
        
    }
    
}
