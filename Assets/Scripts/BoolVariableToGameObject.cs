using UnityEngine;

public class BoolVariableToGameObject : MonoBehaviour
{
    [SerializeField] private BoolVariable boolVariable;
    [SerializeField] private CanvasGroup targetGameObject;

    private void Update()
    {
        
       // if its true fade in the gameobject, if false fade it out
       
       if (boolVariable.Value)
       {
           targetGameObject.alpha = Mathf.Min(targetGameObject.alpha + Time.deltaTime * 2, 1);
        
       }
       else
       {
           targetGameObject.alpha = Mathf.Max(targetGameObject.alpha - Time.deltaTime * 2, 0);
         
       }
        
    }
}
