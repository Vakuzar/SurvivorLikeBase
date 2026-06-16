using UnityEngine;
using UnityEngine.Events;

public class GameEventCallerDelayed : MonoBehaviour
{
    [SerializeField] private bool callOnStart;
    [SerializeField] private float delaySeconds = 1f;

    [SerializeField] private UnityEvent unityEvent;

    private void Start()
    {
        if (callOnStart)
        {
            Invoke(nameof(CallEvent), delaySeconds);
        }
    }
    public void CallEvent()
    {
        unityEvent.Invoke();
    }
}
