using UnityEngine;

[CreateAssetMenu(fileName = "IntVariable", menuName = "Scriptable Objects/Variables/Int Variable")]
public class IntVariable : ScriptableObject
{
    
    [SerializeField] private int initialValue;
    [SerializeField] private int value;
    [SerializeField] private bool nonPersistentRuntimeValue;

    public int Value
    {
        get => value;
        set => this.value = value;
    }

    public int InitialValue => initialValue;
    public bool SaveToProfile => !nonPersistentRuntimeValue;
    
    private void OnEnable()
    {
        ResetValue();
    }

    public void ResetValue()
    {
        value = initialValue;
    }

    public void Increment(int amount = 1)
    {
        value += amount;
    }

    public void Decrement(int amount = 1)
    {
        value -= amount;
    }
}
