using UnityEngine;
using UnityEngine.Events;
public class UnityEventCaller : MonoBehaviour
{
    [SerializeField] private bool callOnStart;
    [SerializeField] private UnityEvent unityEvent;

    private void Start()
    {
        if (callOnStart)
        {
            CallEvent();
        }
    }
    public void CallEvent()
    {
        unityEvent.Invoke();
    }
}
