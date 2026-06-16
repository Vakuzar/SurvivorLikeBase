using UnityEngine;
using UnityEngine.Events;

public class GameEventListener : MonoBehaviour
{
   
    [SerializeField] private GameEvent gameEvent;
    [SerializeField] private UnityEvent response;

    private void OnEnable()
    {
        if (gameEvent != null)
        {
            gameEvent.RegisterListener(this);
        }
    }

    private void OnDisable()
    {
        if (gameEvent != null)
        {
            gameEvent.UnregisterListener(this);
        }
    }

    public void OnEventRaised()
    {
        Debug.Log($"GameEventListener on gameobject {gameObject.name} received event: {gameEvent.name}");
        response.Invoke();
    }
}
