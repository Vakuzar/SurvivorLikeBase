using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class AccelerationSails : MonoBehaviour
{
    [SerializeField] private BoolVariable staminaDepleted;
    [SerializeField] private BoolVariable accelerateVariable;
    [SerializeField] private int maxAngle = 90;
    [SerializeField] private int minAngle = 0;
    [SerializeField] private float rotationSpeed = 1f;
    [SerializeField] private List<GameObject> sailsUp;
    [SerializeField] private List<GameObject> sailsDown;
    [SerializeField] private List<GameObject> accelerationVisuals;
    
    [SerializeField] private BoolVariable takeOffVariable;



    // Update is called once per frame
    void Update()
    {
        
        if (!takeOffVariable.Value)
            return;
        
        if (accelerateVariable.Value && !staminaDepleted.Value)
        {
            RotateSails(maxAngle);
            SetAccelerationVisualsActive(true);
            
        }
        else
        {
            RotateSails(minAngle);
            SetAccelerationVisualsActive(false);
        }
        
    }
    
    private void RotateSails(int targetAngle)
    {
        foreach (var sail in sailsUp)
        {
            sail.transform.localRotation = Quaternion.RotateTowards(sail.transform.localRotation, 
                Quaternion.Euler(targetAngle, 0, 0), rotationSpeed * Time.deltaTime);
        }
        
        foreach (var sail in sailsDown)
        {
            sail.transform.localRotation = Quaternion.RotateTowards(sail.transform.localRotation, 
                Quaternion.Euler(-targetAngle, 0, 0), rotationSpeed * Time.deltaTime);
        }
    }
    
    public void SetAccelerationVisualsActive(bool isActive)
    {
        foreach (var visual in accelerationVisuals)
        {
            visual.SetActive(isActive);
        }
    }
}
