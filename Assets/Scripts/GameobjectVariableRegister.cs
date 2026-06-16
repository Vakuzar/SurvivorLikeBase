using UnityEngine;

public class GameobjectVariableRegister : MonoBehaviour
{
    [SerializeField] private GameobjectVariable variable;
    
    void Awake()
    {
        variable.Value = gameObject;
    }
}
