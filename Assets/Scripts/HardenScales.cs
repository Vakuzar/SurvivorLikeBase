using System;
using UnityEngine;

public class HardenScales : MonoBehaviour
{
    [SerializeField] private FloatPowerUpWithEvent powerUpArmor;
    [SerializeField] private BoolVariable hardenScalesActive;
    [SerializeField] private GameObjectListVariable hardenedList;
    [SerializeField] private GameObject hardenedVisuals;
    [SerializeField] private float armorDuration = 10f;
    private bool timerIsLocked = true;
    private float _timer;
    

    private void Update()
    {
        if (timerIsLocked) return;
        
        _timer += Time.deltaTime;
        if (_timer >= powerUpArmor.CurrentValue())
        {
            ApplyArmor();
        }
    }

    public void ApplyArmor()
    {
        Invoke("ResetHardenScales", armorDuration);
        hardenScalesActive.Value = true;
        timerIsLocked = true;
        if (!hardenedList.value.Contains(hardenedVisuals))
        {
            hardenedList.value.Add(hardenedVisuals);
        }
    }
    
    private void ResetHardenScales()
    {
        hardenScalesActive.Value = false;
        timerIsLocked = false;
        hardenedList.value.Remove(hardenedVisuals);
        _timer = 0f;

    }
}