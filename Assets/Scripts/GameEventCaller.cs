using UnityEngine;

public class GameEventCaller : MonoBehaviour
{
    [SerializeField] private bool callOnStart = false;
    [SerializeField] private GameEvent gameEvent;

    private void Start()
    {
        if (callOnStart)
        {
            CallEvent();
        }
    }
    public void CallEvent()
    {
        gameEvent.Raise();
    }
}
