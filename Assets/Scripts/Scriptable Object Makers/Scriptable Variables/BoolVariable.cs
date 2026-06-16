using UnityEngine;

[CreateAssetMenu(fileName = "BoolVariable", menuName = "Scriptable Objects/BoolVariable", order = 1)]

public class BoolVariable : ScriptableObject
{
    [SerializeField] private bool value;
    [SerializeField] private bool initialValue;
    
    private void OnEnable()
    {
        // Reset the value to the initial value when the scriptable object is enabled
        value = initialValue;
    }

    public bool Value
    {
        get => value;
        set => this.value = value;
    }

    public bool InitialValue => initialValue;

    // Method to toggle the boolean value
    public void Toggle()
    {
        value = !value;
    }
    
    // Method to reset the value to the initial value
    public void ResetValue()
    {
        value = initialValue;
    }
}
