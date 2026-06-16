using System;
using UnityEngine;
using UnityEngine.Events;

public class BoolVariableToEvent : MonoBehaviour
{
    [SerializeField] private BoolVariable boolVariable;
    [SerializeField] private UnityEvent onTrueEvent;
    [SerializeField] private UnityEvent onFalseEvent;
    private bool previousValue;
    
    private void Update()
    {
        if (boolVariable.Value != previousValue)
        {
            if (boolVariable.Value)
            {
                Debug.Log("BoolVariableToEvent: " + boolVariable.name + " changed to true, invoking onTrueEvent.");
                onTrueEvent.Invoke();
            }
            else
            {
                Debug.Log("BoolVariableToEvent: " + boolVariable.name + " changed to false, invoking onFalseEvent.");
                onFalseEvent.Invoke();
            }
            previousValue = boolVariable.Value;
        }
        
    }
}
