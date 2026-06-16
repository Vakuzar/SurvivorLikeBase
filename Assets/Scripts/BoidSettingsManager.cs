using UnityEngine;
using System.Collections.Generic;

public class BoidSettingsManager : MonoBehaviour
{
    [SerializeField] private BoidSettings main;
    [SerializeField] private List<BoidSettings> variations = new List<BoidSettings>();
    [SerializeField] private float transitionDuration = 1f;

    [System.Serializable]
    public struct BoidValues
    {
        public float perceptionRadius;
        public float avoidanceRadius;
        public float cohesionWeight;
        public float alignmentWeight;
        public float separationWeight;
        public float maxSpeed;
        public float maxSteerForce;
        public float wanderStrength;
        public float maxHeight;
        public float heightPullStrength;
        public float constantCenterPullStrength;
        public int maxCloseCount;
    }

    private BoidValues originalValues;
    private BoidValues fromValues;
    private BoidValues toValues;
    private float transitionProgress = 1f;
    private int currentIndex = -1;

    private void Awake()
    {
        if (variations.Count > 0)
        {
            originalValues = GetValues(variations[0]);
            SetValues(main, originalValues);
        }
        else
        {
            originalValues = GetValues(main);
        }
        fromValues = originalValues;
        toValues = originalValues;
    }

    private void Update()
    {
        if (transitionProgress < 1f)
        {
            transitionProgress += Time.deltaTime / transitionDuration;
            transitionProgress = Mathf.Clamp01(transitionProgress);
            BoidValues lerped = LerpValues(fromValues, toValues, transitionProgress);
            SetValues(main, lerped);
        }
    }

    public void SetCurrentSettings(int index)
    {
        if (index == currentIndex) return;
        fromValues = GetValues(main);
        if (index < 0 || index >= variations.Count)
        {
            toValues = originalValues;
            currentIndex = -1;
        }
        else
        {
            toValues = GetValues(variations[index]);
            currentIndex = index;
        }
        transitionProgress = 0f;
    }

    private BoidValues GetValues(BoidSettings settings)
    {
        return new BoidValues
        {
            perceptionRadius = settings.PerceptionRadius,
            avoidanceRadius = settings.AvoidanceRadius,
            cohesionWeight = settings.CohesionWeight,
            alignmentWeight = settings.AlignmentWeight,
            separationWeight = settings.SeparationWeight,
            maxSpeed = settings.MaxSpeed,
            maxSteerForce = settings.MaxSteerForce,
            wanderStrength = settings.WanderStrength,
            maxHeight = settings.MaxHeight,
            heightPullStrength = settings.HeightPullStrength,
            constantCenterPullStrength = settings.ConstantCenterPullStrength,
            maxCloseCount = settings.MaxCloseCount
        };
    }

    private void SetValues(BoidSettings settings, BoidValues values)
    {
        settings.PerceptionRadius = values.perceptionRadius;
        settings.AvoidanceRadius = values.avoidanceRadius;
        settings.CohesionWeight = values.cohesionWeight;
        settings.AlignmentWeight = values.alignmentWeight;
        settings.SeparationWeight = values.separationWeight;
        settings.MaxSpeed = values.maxSpeed;
        settings.MaxSteerForce = values.maxSteerForce;
        settings.WanderStrength = values.wanderStrength;
        settings.MaxHeight = values.maxHeight;
        settings.HeightPullStrength = values.heightPullStrength;
        settings.ConstantCenterPullStrength = values.constantCenterPullStrength;
        settings.MaxCloseCount = values.maxCloseCount;
    }

    private BoidValues LerpValues(BoidValues a, BoidValues b, float t)
    {
        return new BoidValues
        {
            perceptionRadius = Mathf.Lerp(a.perceptionRadius, b.perceptionRadius, t),
            avoidanceRadius = Mathf.Lerp(a.avoidanceRadius, b.avoidanceRadius, t),
            cohesionWeight = Mathf.Lerp(a.cohesionWeight, b.cohesionWeight, t),
            alignmentWeight = Mathf.Lerp(a.alignmentWeight, b.alignmentWeight, t),
            separationWeight = Mathf.Lerp(a.separationWeight, b.separationWeight, t),
            maxSpeed = Mathf.Lerp(a.maxSpeed, b.maxSpeed, t),
            maxSteerForce = Mathf.Lerp(a.maxSteerForce, b.maxSteerForce, t),
            wanderStrength = Mathf.Lerp(a.wanderStrength, b.wanderStrength, t),
            maxHeight = Mathf.Lerp(a.maxHeight, b.maxHeight, t),
            heightPullStrength = Mathf.Lerp(a.heightPullStrength, b.heightPullStrength, t),
            constantCenterPullStrength = Mathf.Lerp(a.constantCenterPullStrength, b.constantCenterPullStrength, t),
            maxCloseCount = Mathf.RoundToInt(Mathf.Lerp(a.maxCloseCount, b.maxCloseCount, t))
        };
    }
}