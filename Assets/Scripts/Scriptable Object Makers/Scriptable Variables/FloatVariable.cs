using UnityEngine;

[CreateAssetMenu(fileName = "FloatVariable", menuName = "Scriptable Objects/FloatVariable")]
public class FloatVariable : ScriptableObject
{
    [SerializeField]
    private float initialValue;

    [SerializeField]
    private float value;

    public float Value
    {
        get => value;
        set => this.value = value;
    }

    public float InitialValue => initialValue;

    public void SetValue(float newValue)
    {
        value = newValue;
    }

    public void Add(float amount)
    {
        value += amount;
    }

    public void Subtract(float amount)
    {
        value -= amount;
    }
    
}
