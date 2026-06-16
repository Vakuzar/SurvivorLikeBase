using System;
using UnityEngine;

public class PlaceTarget : MonoBehaviour
{
    [SerializeField] GameObject targetPrefab;
    [SerializeField] float maxDistance = 100f;
    [SerializeField] LayerMask pLayerMask;
    [SerializeField] private BoolVariable takeOffVariable;

    private void Awake()
    {
        //unparent the targetPrefab from the scene
        targetPrefab.transform.SetParent(null);
    }

    private void Update()
    {
        if (!takeOffVariable.Value)
            return;
        PlaceTargetAtMousePosition();
            
    }
    
   

    private void PlaceTargetAtMousePosition()
    {
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        if (Physics.Raycast(ray, out RaycastHit hit, maxDistance, pLayerMask))
        {
            //move the targetPrefab to the hit point
            targetPrefab.transform.position = hit.point;
            
        }
        else
        {
            // If the raycast didn't hit anything, you can place the target at a default position of the max distance from the camera
            Vector3 targetPosition = ray.GetPoint(maxDistance);
            targetPrefab.transform.position = targetPosition;
            
        }
    }
}
