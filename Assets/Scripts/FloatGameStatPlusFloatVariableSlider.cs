using UnityEngine;

public class FloatGameStatPlusFloatVariableSlider : MonoBehaviour
{
    [SerializeField] private FloatGameStat floatGameStatVariable;
    [SerializeField] private FloatVariable floatVariable;
    [SerializeField] private UnityEngine.UI.Slider slider;

 
    private void Update()
    {
        slider.value = floatGameStatVariable.Evaluate() + floatVariable.Value;
    }
}
