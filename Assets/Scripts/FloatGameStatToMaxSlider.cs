using UnityEngine;

public class FloatGameStatToMaxSlider : MonoBehaviour
{
    [SerializeField] private FloatGameStat floatGameStatVariable;
    [SerializeField] private UnityEngine.UI.Slider slider;
    

 
    private void Update()
    {
        slider.maxValue = floatGameStatVariable.Evaluate();
    }
}
