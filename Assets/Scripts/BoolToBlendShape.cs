using System;
using UnityEngine;

public class BoolVariableToBlendShape : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private BoolVariable boolVariable;
    [SerializeField] private SkinnedMeshRenderer skinnedMeshRenderer;
    [SerializeField] private int blendShapeIndex = 0;

    [Header("Animation Settings")]
    [SerializeField] private bool invert = false;
    [SerializeField] private float animationSpeed = 1f;


    private void Start()
    {
        if (boolVariable == null)
        {
            enabled = false;
            return;
        }

        if (skinnedMeshRenderer == null)
        {
            enabled = false;
            return;
        }

        if (blendShapeIndex < 0 || blendShapeIndex >= skinnedMeshRenderer.sharedMesh.blendShapeCount)
        {
            enabled = false;
            return;
        }

    }

    private void Update()
    {
        if (boolVariable == null || skinnedMeshRenderer == null) return;

        float currentWeight = skinnedMeshRenderer.GetBlendShapeWeight(blendShapeIndex);
        bool rawBool = boolVariable.Value;
        bool targetBool = rawBool ^ invert;
        float targetWeight = targetBool ? 100f : 0f;

        float delta = animationSpeed * Time.deltaTime * 100f;

        bool weightChanged = false;
        if (currentWeight < targetWeight)
        {
            currentWeight = Mathf.Min(currentWeight + delta, 100f);
            weightChanged = true;
        }
        else if (currentWeight > targetWeight)
        {
            currentWeight = Mathf.Max(currentWeight - delta, 0f);
            weightChanged = true;
        }

        skinnedMeshRenderer.SetBlendShapeWeight(blendShapeIndex, currentWeight);

   
    }
}