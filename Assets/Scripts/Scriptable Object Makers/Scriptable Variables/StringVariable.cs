using UnityEngine;

[CreateAssetMenu(fileName = "StringVariable", menuName = "Scriptable Objects/StringVariable")]
public class StringVariable : ScriptableObject
{
    [SerializeField] private string initialValue;
    [SerializeField] private string value;

    public string Value
    {
        get => value;
        set => this.value = value;
    }

    public string InitialValue => initialValue ?? string.Empty;
    public void SetValue(string newValue)
    {
        value = newValue;
    }
    public void Append(string additionalValue)
    {
        value += additionalValue;
    }
    public void Clear()
    {
        value = string.Empty;
    }
    
}
