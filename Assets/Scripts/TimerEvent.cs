using System;
using UnityEngine;
using UnityEngine.Events;

public class TimerEvent : MonoBehaviour
{
    [SerializeField] GameEvent onTimerCompleted;
    [SerializeField] float timerDuration = 5f;   
    [SerializeField] bool startOnAwake = true;
    private float _timer;
    private bool _isTimerActive;

    private void Awake()
    {
        if (startOnAwake)
            StartTimer();
    }


    public void StartTimer()
    {
        _timer = timerDuration;
        _isTimerActive = true;
    }

    void Update()
    {
        if (_isTimerActive)
        {
            _timer -= Time.deltaTime;
            if (_timer <= 0f)
            {
                TimerCompleted();
                _isTimerActive = false;
            }
        }
    }

    void TimerCompleted()
    {
        onTimerCompleted.Raise();
    }
}
