using UnityEngine;

public class FloatVariableToSliderMax : MonoBehaviour
{
    [SerializeField] private FloatVariable floatVariable;
    [SerializeField] private UnityEngine.UI.Slider slider;

    // Update is called once per frame
    void Update()
    {
        slider.maxValue = floatVariable.Value;
    }
}