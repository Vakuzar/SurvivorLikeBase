using UnityEngine;

public class IntGameStatPlusIntVariableSlider : MonoBehaviour
{
    [SerializeField] private IntGameStat intGameStatVariable;
    [SerializeField] private IntVariable intVariable;
    [SerializeField] private UnityEngine.UI.Slider slider;

 
    private void Update()
    {
        slider.value = intGameStatVariable.Evaluate() + intVariable.Value;
    }
}
