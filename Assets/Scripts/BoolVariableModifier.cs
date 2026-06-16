using UnityEngine;

public class BoolVariableModifier : MonoBehaviour
{
    [SerializeField] private BoolVariable boolVariable;
    
    public void SetTrue()
    {
       
        boolVariable.Value = true;
        
    }
    
    public void SetFalse()
    {
        
        boolVariable.Value = false;
        
    }
}
