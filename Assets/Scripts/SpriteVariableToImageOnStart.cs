using UnityEngine;

public class SpriteVariableToImageOnStart : MonoBehaviour
{
    [SerializeField] private SpriteVariable spriteVariable;
    [SerializeField] private UnityEngine.UI.Image targetImage;
    [SerializeField] private float delayTime = 1; // Delay time in seconds

    private void Start()
    {
        
        // Start the delayed sprite update
        Invoke(nameof(SetSpriteWithDelay), delayTime);
        
    }
    
    private void SetSpriteWithDelay()
    {
        targetImage.sprite = spriteVariable.Value;
    }
}
