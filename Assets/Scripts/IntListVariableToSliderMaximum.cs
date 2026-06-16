using System;
using UnityEngine;

public class IntListVariableToSliderMaximum : MonoBehaviour
{
    
    [SerializeField] private IntListVariable intListVariable;
    [SerializeField] private IntVariable intVariable;
    [SerializeField] private UnityEngine.UI.Slider slider;

    private void Update()
    {
        slider.maxValue = intListVariable.ValueList[intVariable.Value];
        if (intVariable.Value == 0)
        {
            return;
        }
        slider.minValue = intListVariable.ValueList[intVariable.Value - 1];
    }
    
 
}
