using System;
using UnityEngine;

public class SpriteVariableToImage : MonoBehaviour
{
    [SerializeField] private SpriteVariable spriteVariable;
    [SerializeField] private UnityEngine.UI.Image targetImage;

    private void Update()
    {
        
        targetImage.sprite = spriteVariable.Value;
        
    }
}
