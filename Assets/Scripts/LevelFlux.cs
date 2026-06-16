using UnityEngine;
using System.Collections;

public abstract class Levelflux : MonoBehaviour
{
    [Header("Shift Timers (in minutes from level start)")]
    [SerializeField] private float minutesToFirstShift = 5f;
    [SerializeField] private float minutesToSecondShift = 15f;
    [SerializeField] private float minutesToThirdShift = 25f;

    public  void Start()
    {
        StartCoroutine(ShiftTimerRoutine());
    }

    private IEnumerator ShiftTimerRoutine()
    {
        // First Shift
        yield return new WaitForSeconds(minutesToFirstShift * 60f);
        FirstShift();

        // Second Shift (wait the remaining time)
        float timeToSecond = Mathf.Max(0f, (minutesToSecondShift - minutesToFirstShift) * 60f);
        if (timeToSecond > 0f)
            yield return new WaitForSeconds(timeToSecond);
        SecondShift();

        // Third Shift (wait the remaining time)
        float timeToThird = Mathf.Max(0f, (minutesToThirdShift - minutesToSecondShift) * 60f);
        if (timeToThird > 0f)
            yield return new WaitForSeconds(timeToThird);
        ThirdShift();
    }

    // === OVERRIDE THESE IN YOUR SUBCLASSES ===
    public abstract void FirstShift();
    public abstract void SecondShift();
    public abstract void ThirdShift();
}