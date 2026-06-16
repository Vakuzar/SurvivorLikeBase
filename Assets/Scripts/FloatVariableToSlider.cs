using UnityEngine;

public class FloatVariableToSlider : MonoBehaviour
{
    [SerializeField] private FloatVariable floatVariable;
    [SerializeField] private UnityEngine.UI.Slider slider;

    // Update is called once per frame
    void Update()
    {
        slider.value = floatVariable.Value;
    }
}
