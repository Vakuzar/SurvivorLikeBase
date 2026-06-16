using UnityEngine;

public class intVariableToTMP : MonoBehaviour
{ 
    [SerializeField] private string prefix ; 
    [SerializeField] private IntVariable intVariable; 
    [SerializeField] private TMPro.TextMeshProUGUI textMeshPro;
    [SerializeField] private string suffix;
    
    private void Update()
    {
        
        textMeshPro.text = $"{prefix}{intVariable.Value}{suffix}";
        
    }
   
   
}
