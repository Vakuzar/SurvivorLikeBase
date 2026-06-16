using UnityEngine;

public class InvokeGameEvent : MonoBehaviour
{
   
    [SerializeField] private GameEvent gameEvent; // The GameEvent to invoke

    // Method to invoke the GameEvent
    public void Invoke()
    {
        Debug.Log($"Invoking GameEvent: {gameEvent.name}");
        gameEvent.Raise();
    }
}
