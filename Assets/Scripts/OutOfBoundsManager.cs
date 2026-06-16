using System;
using UnityEngine;

public class OutOfBoundsManager : MonoBehaviour
{
    [SerializeField] private GameobjectVariable playerOutOfBoundsVariable;
    [SerializeField] private GameObject centerPoint;
    [SerializeField] private float boundaryRadius = 500f;
    [SerializeField] private BoolVariable isPlayerOutOfBounds;
    [SerializeField] private FloatVariable outOfBoundsTimer;
    [SerializeField] private float maxOutOfBoundsTime = 10f;
    [SerializeField] private GameEvent gameOverEvent;

    private void Start()
    {
        outOfBoundsTimer.Value = maxOutOfBoundsTime;
    }

    private void Update()
    {

        float distanceFromCenter = Vector3.Distance(playerOutOfBoundsVariable.Value.transform.position, centerPoint.transform.position);
        if (distanceFromCenter > boundaryRadius)
        {
            // Player is out of bounds
            isPlayerOutOfBounds.Value = true;
            outOfBoundsTimer.Value -= Time.deltaTime;

            if (outOfBoundsTimer.Value <= 0)
            {
                gameOverEvent.Raise();
            }
        }
        else
        {
            // Player is within bounds
            isPlayerOutOfBounds.Value = false;
            outOfBoundsTimer.Value = 10f;
        }

    }
}
