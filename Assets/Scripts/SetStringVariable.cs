using UnityEngine;

public class SetStringVariable : MonoBehaviour
{
    [SerializeField] private StringVariable stringVariable;
    
    
    public void SetString(string value)
    {
        if (stringVariable != null)
        {
            stringVariable.Value = value;
        }
    }
}
