using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class DisplayPowerUpIcons : MonoBehaviour
{
   
    [SerializeField] private PowerUpList powerUpList;
    [SerializeField] private List<Image> iconImages;


    private void Awake()
    {
        // clear the power up list always on awake
        powerUpList.powerUps.Clear();
    }

    public void SetIconsSet()
    {
        // match the number of icons to the number of power-ups and dont exceed the power-up list size
        for (int i = 0; i < iconImages.Count; i++)
        {
            if (i < powerUpList.powerUps.Count)
            {
                // set the icon image to the power-up icon
                iconImages[i].sprite = powerUpList.powerUps[i].icon;
            }
           
        }
        
    }
}
