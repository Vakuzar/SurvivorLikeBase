using System;
using UnityEngine;

public class TargetPlacer : MonoBehaviour
{
    [Header("Target references")]
    [SerializeField] private GameObject topRightTarget;
    [SerializeField] private GameObject topRightRaycastResults;
    [Space(10)]

    [SerializeField] private GameObject topLeftTarget;
    [SerializeField] private GameObject topLeftRaycastResults;
    [Space(10)]

    [SerializeField] private GameObject bottomRightTarget;
    [SerializeField] private GameObject bottomRightRaycastResults;
    [Space(10)]

    [SerializeField] private GameObject bottomLeftTarget;
    [SerializeField] private GameObject bottomLeftRaycastResults;
    [Space(10)]

    [Header("Target settings")]
    [SerializeField] private float targetHeight = 2f;
    [SerializeField] private float targetSize = 1f;
    [SerializeField] private LayerMask groundLayer;

    private void Start()
    {
        PlaceTargets();
    }
    
    private void Update()
    {
        PlaceTargets();  
    }


    private void PlaceTargets()
    {
        PlaceTarget(topRightTarget, topRightRaycastResults);
        PlaceTarget(topLeftTarget, topLeftRaycastResults);
        PlaceTarget(bottomRightTarget, bottomRightRaycastResults);
        PlaceTarget(bottomLeftTarget, bottomLeftRaycastResults);
    }
    
    private void PlaceTarget(GameObject target, GameObject targetVisual)
    {
      

        Vector3 origin = target.transform.position + Vector3.up * targetHeight;
        Vector3 direction = Vector3.down;


        if (Physics.SphereCast(origin, targetSize * 0.5f, direction, out RaycastHit hit, targetHeight * 2f, groundLayer))
        {
            targetVisual.transform.position = hit.point;
            targetVisual.transform.rotation = Quaternion.FromToRotation(Vector3.up, hit.normal);
        }
        else
        {
            targetVisual.transform.position = target.transform.position;
            targetVisual.transform.rotation = Quaternion.identity;

        }
    }
}