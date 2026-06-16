using UnityEngine;

public class FloatVariableToTMP : MonoBehaviour
{
    [SerializeField] private FloatVariable floatVariable;
    [SerializeField] private TMPro.TextMeshProUGUI textMeshPro;
    [SerializeField] private string prefix = "";
    [SerializeField] private string suffix = "";
    [SerializeField] private string format = "F2";

    private void Update()
    {
        if (floatVariable != null && textMeshPro != null)
        {
            textMeshPro.text = prefix + floatVariable.Value.ToString(format) + suffix;
        }
    }
}
