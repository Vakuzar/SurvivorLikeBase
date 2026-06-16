using System;
using UnityEngine;
using TMPro;

public class StatContainerBehaviour : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI statNameText;
    [SerializeField] private TextMeshProUGUI statValueText;
    [SerializeField] private IntVariable statValueVariable;
    [SerializeField] private FloatVariable statFloatValueVariable;

    private void Start()
    {
        if (statFloatValueVariable != null)
        {
            SetStatValue(statFloatValueVariable.Value.ToString("F2"));
            SetStatName(statFloatValueVariable.name);
            return;
        }
        
        SetStatValue(statValueVariable.Value.ToString());
        SetStatName(statValueVariable.name);
    }

    public void SetStatName(string statName)
    {
        statNameText.text = statName + " : ";
    }

    public void SetStatValue(string statValue)
    {
        statValueText.text = statValue;
    }
    
}
