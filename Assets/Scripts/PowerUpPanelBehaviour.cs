using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class PowerUpPanelBehaviour : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PowerUpList powerUpList;

    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI descriptionText;
    [SerializeField] private Image iconImage;
    [SerializeField] private PowerUp powerUp;

    public void SetInfo (string title, Sprite icon, string description, string value)
    {
        if (titleText != null) titleText.text = title;
        if (descriptionText != null)
        {
            string resolvedDescription = description.Replace("*", value);

            if (powerUp.isAbility && powerUp.currentLevel == 0)
            {
                descriptionText.text = "unlock\n" + title + "\n\n" + resolvedDescription;

            }
            else
            {
                descriptionText.text = resolvedDescription;

            }
            
        }
        if (iconImage != null) iconImage.sprite = icon;
    }
    
  
    public void SetPowerUp(PowerUp powerUpSet)
    {
        powerUp = powerUpSet;
        
        if (powerUp != null)
        {
            string value = powerUp.NextValueAsString();
            SetInfo(powerUp.powerUpName, powerUp.icon, powerUp.description, value);
        }
    }
    
    public void ExecutePowerUp()
    {
        if (powerUp != null)
        {
            
            AddPowerUpToList();
            powerUp.ExecutePowerUp();
        }
    }
    
    public void AddPowerUpToList()
    {
        // Add the power-up to the PowerUpList if it is not already there
        if (powerUpList != null && !powerUpList.powerUps.Contains(powerUp))
        {
            powerUpList.AddPowerUp(powerUp);
        }
    }
}
