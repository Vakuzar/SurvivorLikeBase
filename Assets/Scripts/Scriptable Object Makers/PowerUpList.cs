using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "PowerUpList", menuName = "Scriptable Objects/PowerUpList")]
public class PowerUpList : ScriptableObject
{
    [Header("Power Up List Settings")]
    public List<PowerUp> powerUps;

    private void OnEnable()
    {
        if (powerUps == null)
        {
            powerUps = new List<PowerUp>();
        }
    }
    public void AddPowerUp(PowerUp powerUp)
    {
        Debug.Log($"Adding PowerUp: {powerUp.powerUpName}");
        powerUps.Add(powerUp);
    }
}
