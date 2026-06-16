using UnityEngine;
using UnityEngine.UI;

public class SliderFollowBehavior : MonoBehaviour
{
    [SerializeField] private Slider slider;
    [SerializeField] private Slider targetSlider;
    [SerializeField] private float followSpeed = 0.1f;
    [SerializeField] private float tolerance = 0.01f;
    
    
    private void Update()
    {
        float targetValue = targetSlider.value;
        float currentValue = slider.value;

        if (Mathf.Abs(currentValue - targetValue) > tolerance)
        {
            slider.value = Mathf.Lerp(currentValue, targetValue, followSpeed * Time.deltaTime);
        }
    }


}
