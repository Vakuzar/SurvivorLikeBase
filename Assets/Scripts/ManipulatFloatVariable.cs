using UnityEngine;

public class ManipulatFloatVariable : MonoBehaviour
{
    public FloatVariable floatVariable;
    
    public void IncrementVariable(float amount)
    {
        if (floatVariable != null)
        {
            floatVariable.Add(amount);
        }
    }
    
    public void DecrementVariable(float amount)
    {
        if (floatVariable != null)
        {
            floatVariable.Add(-amount);
        }
    }
    
    public void SetVariable(float value)
    {
        if (floatVariable != null)
        {
            floatVariable.Value = value;
        }
    }
}
