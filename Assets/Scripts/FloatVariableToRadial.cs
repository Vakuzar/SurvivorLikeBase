using UnityEngine;
using UnityEngine.UI;

public class FloatVariableToRadial : MonoBehaviour
{
    [SerializeField] FloatVariable maxEnergy;
    [SerializeField] FloatVariable currentEnergy;
    [SerializeField] private Image radialImage;
    
    private void Update()
    {
        radialImage.fillAmount = currentEnergy.Value / maxEnergy.Value;
    }
}
