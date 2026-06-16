using UnityEngine;

[CreateAssetMenu(fileName = "VehicleContainer", menuName = "Scriptable Objects/VehicleContainer")]
public class VehicleContainer : ScriptableObject
{
    
    public Sprite itemImage;
    public string itemName;
    public ElementType itemElement;
    public string itemDescription;
    public string itemProperties;
    public bool discovered = false;
    public BoolAchievement unlockAchievement;
    public int itemPrice;
    public bool isOwned = false;
    
    public PowerUp startingPowerUp;
    
    [Header("MountProperties")]
    public AvatarSetUp avatarPrefab;
    public int avatarSpeed;
    public int avatarAcceleration;
    public int avatarHandling;
    public int avatarHealth;
    public int avatarAttackPower;
    public float avatarMagnetRange;
    
    
    
    [Header("CharacterProperties")]
    public int abilityStocks;
    public Sprite abilityIcon;
    public float replenishStockTime;
    public float abilityReloadTime;
    
    public void SetAvatarProperties(AvatarSetUp avatarSetUp)
    {
        avatarSetUp.SetAvatarProperties(this);
    }
    
    
}
