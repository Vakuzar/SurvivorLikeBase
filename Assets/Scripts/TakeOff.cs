using UnityEngine;
using DG.Tweening;
using UnityEngine.Events;

public class Takeoff : MonoBehaviour
{
    [SerializeField] private float takeoffHeight = 10f;
    [SerializeField] private float takeoffDuration = 2f;
    [SerializeField] private Ease takeoffEase = Ease.OutBack;
    [SerializeField] private BoolVariable takeOffVariable;
    [SerializeField] private UnityEvent takeOffDone;

    private bool _hasTakenOff;

    public void TakeOff()
    {
        if (_hasTakenOff) return;
        
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        _hasTakenOff = true;

        Vector3 targetPosition = transform.position + Vector3.up * takeoffHeight;
        transform.DOMoveY(targetPosition.y, takeoffDuration)
            .SetEase(takeoffEase)
            .OnComplete(() => 
            {
                takeOffDone?.Invoke();
                takeOffVariable.Value = true;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            })
            .SetUpdate(UpdateType.Normal, true);
    }
}