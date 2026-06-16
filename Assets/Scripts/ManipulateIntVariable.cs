using UnityEngine;

public class ManipulateIntVariable : MonoBehaviour
{
    public IntVariable intVariable;
    
    public void IncrementVariable(int amount = 1)
    {
        if (intVariable != null)
        {
            intVariable.Increment(amount);
        }
    }
}
