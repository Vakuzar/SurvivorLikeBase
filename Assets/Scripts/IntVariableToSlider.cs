using UnityEngine;

public class IntVariableToSlider : MonoBehaviour
{
    
    [SerializeField] private IntVariable intVariable;
    [SerializeField] private UnityEngine.UI.Slider slider;

    // Update is called once per frame
    void Update()
    {
        slider.value = intVariable.Value;
    }
}
