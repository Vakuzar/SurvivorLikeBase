using UnityEngine;

public class IntGameStatToMaxSlider : MonoBehaviour
{
    [SerializeField] private IntGameStat intGameStatVariable;
    [SerializeField] private UnityEngine.UI.Slider slider;

 
    private void Update()
    {
        slider.maxValue = intGameStatVariable.Evaluate();
    }
}
