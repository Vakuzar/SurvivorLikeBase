using UnityEngine;

public class IntVariableToSliderMax : MonoBehaviour
{
    [SerializeField] private IntVariable intVariable;
    [SerializeField] private UnityEngine.UI.Slider slider;

 
    private void Update()
    {
        slider.maxValue = intVariable.Value;
    }
}
