using UnityEngine;
using UnityEngine.Events;

public class TimedEvent : MonoBehaviour
{
    [SerializeField] private float duration = 5f; // Duration of the event in seconds
    [SerializeField] private UnityEvent onActivate; // Event to invoke when the timer starts
    
    public void StartEventWithDelay()
    {
        Invoke(nameof(ActivateEvent), duration);
    }
    
    private void ActivateEvent()
    {
        onActivate?.Invoke(); // Invoke the event
    }
} 
