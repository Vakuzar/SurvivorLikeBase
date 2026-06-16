using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class GridUpgradeBehavior : MonoBehaviour
{
    public TMP_Text upgradeName;
    public Button button;
    public Image selectedImage;
    public Image iconImage;
    
    public Image[] upgradeCheckBoxes = new Image[5];
    public Image[] upgradeChecks = new Image[5];
    
    
    public void SetCheckBoxAmount(int amount)
    {

   
        
        for (int i = 0; i < upgradeCheckBoxes.Length; i++)
        {
            if (i < amount)
            {
                upgradeCheckBoxes[i].gameObject.SetActive(true);
            }
            else
            {
                upgradeCheckBoxes[i].gameObject.SetActive(false);
            }
        }
    }
    
    public void SetCheckAmount(int amount)
    {
        for (int i = 0; i < upgradeChecks.Length; i++)
        {
            if (i < amount)
            {
                upgradeChecks[i].gameObject.SetActive(true);
            }
            else
            {
                upgradeChecks[i].gameObject.SetActive(false);
            }
        }
    }
}
