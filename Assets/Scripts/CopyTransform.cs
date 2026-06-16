using UnityEngine;

public class CopyTransform : MonoBehaviour
{
    [SerializeField] private GameobjectVariable targetTransform;
    [SerializeField] private Vector3 offset;

    private void LateUpdate()
    {
        
        if (targetTransform.Value == null)
        {
            return;
        }
        // Calculate the offset in world space relative to my rotation
        var localRotationOffset = transform.rotation * offset;
        
        // offset the target's position by the rotated offset in world space
        Vector3 targetPosition = targetTransform.Value.transform.position + localRotationOffset;
        
        // Apply the calculated position to this GameObject
        transform.position = targetPosition;
            
    }
}