using System;
using UnityEngine;

public class SetHeight : MonoBehaviour
{
    [SerializeField] private Rigidbody rb;
    
    [SerializeField] private GameObject topRightTargetLeg;
    [SerializeField] private GameObject topLeftTargetLeg;
    [SerializeField] private GameObject bottomRightTargetLeg;
    [SerializeField] private GameObject bottomLeftTargetLeg;

    [SerializeField] private float heightOffset = 2f;
    [SerializeField] private float heightDamping = 5f;

    void Update()
    {
        Vector3 averagePosition = (topRightTargetLeg.transform.position + topLeftTargetLeg.transform.position +
                                   bottomRightTargetLeg.transform.position + bottomLeftTargetLeg.transform.position) / 4f;

        float targetY = averagePosition.y + heightOffset;
        Vector3 currentPosition = transform.position;

        // Smoothly move the rigidbody to the target height
        Vector3 newPosition = new Vector3(currentPosition.x, Mathf.Lerp(currentPosition.y, targetY, Time.deltaTime * heightDamping), currentPosition.z);
        rb.MovePosition(newPosition);
    }
}