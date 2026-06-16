using UnityEngine;
using UnityEngine.InputSystem;

public class SetButtonInput : MonoBehaviour
{
    [Header("Input Settings")]
    [SerializeField] private BoolVariable inputVariable;
    [SerializeField] private string inputName;
    private InputAction _inputAction;
    
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Awake()
    {
        _inputAction = InputSystem.actions.FindAction(inputName);
        
     
    }

    // Update is called once per frame
    void Update()
    {
        // Check if the input action is triggered
        if (_inputAction.IsPressed())
        {
              // If the input action is triggered, set the variable to true
              inputVariable.Value = true;
        }
        else
        {
            // If the input action is not triggered, set the variable to false
            inputVariable.Value = false;
        }
    }
    
}
