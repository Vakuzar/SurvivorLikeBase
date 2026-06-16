using System;
using UnityEngine;

public class TurnToFaceCamera : MonoBehaviour
{
    
    private Camera mainCamera;
    
    
    private void Start()
    {
        mainCamera = Camera.main;
    }

    void Update()
    {
      
        if (mainCamera != null)
        {
            Vector3 directionToCamera = mainCamera.transform.position - transform.position;
            directionToCamera.y = 0; // Keep only horizontal rotation
            if (directionToCamera != Vector3.zero)
            {
                Quaternion targetRotation = Quaternion.LookRotation(directionToCamera);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * 5f);
            }
        }
    }
}
