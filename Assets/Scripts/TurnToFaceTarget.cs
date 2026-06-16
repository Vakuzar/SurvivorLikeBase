using UnityEngine;

public class TurnToFaceTarget : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private float rotationSpeed = 5f;

    [SerializeField] private BoolVariable takeOffVariable;


  

    private void Update()
    {
        if (!takeOffVariable.Value)
            return;

        Vector3 direction = target.position - transform.position;
        if (direction.sqrMagnitude < 0.001f) return;

        Quaternion lookRotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
        Quaternion smoothedRotation = Quaternion.Slerp(transform.rotation, lookRotation, rotationSpeed * Time.deltaTime);

        // Convert to local rotation relative to parent
        Quaternion localRotation = Quaternion.Inverse(transform.parent.rotation) * smoothedRotation;

        Vector3 localEuler = localRotation.eulerAngles;

        // Normalize to [-180, 180]
        localEuler.y = NormalizeAngle(localEuler.y);

        // Clamp local Y to [-90, 90]
        localEuler.y = Mathf.Clamp(localEuler.y, -90f, 90f);

        // Lock local Z to 0 to avoid roll
        localEuler.z = 0f;

        transform.localRotation = Quaternion.Euler(localEuler);
    }

    private float NormalizeAngle(float angle)
    {
        angle %= 360f;
        if (angle > 180f) angle -= 360f;
        return angle;
    }
}