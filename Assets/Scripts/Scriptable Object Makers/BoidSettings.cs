using UnityEngine;

[CreateAssetMenu(menuName = "Boids/Boid Settings")]
public class BoidSettings : ScriptableObject
{
    [Header("Perception")]
    [Tooltip("Radius within which boids can perceive neighbors for flocking behaviors.")]
    [SerializeField] private float perceptionRadius = 2.5f;
    [Tooltip("Radius within which boids avoid collisions with neighbors.")]
    [SerializeField] private float avoidanceRadius = 1.0f;

    [Header("Weights")]
    [Tooltip("Strength of the force pulling boids towards the average position of neighbors.")]
    [SerializeField] private float cohesionWeight = 1.0f;
    [Tooltip("Strength of the force aligning boids with the average velocity of neighbors.")]
    [SerializeField] private float alignmentWeight = 1.0f;
    [Tooltip("Strength of the force pushing boids away from close neighbors.")]
    [SerializeField] private float separationWeight = 1.5f;

    [Header("Boid Movement")]
    [Tooltip("Maximum speed at which boids can move.")]
    [SerializeField] private float maxSpeed = 5.0f;
    [Tooltip("Maximum force that can be applied to steer the boid.")]
    [SerializeField] private float maxSteerForce = 0.5f;

    [Header("Momentum")]
    [Tooltip("Maximum rate, in degrees per second, that boids can rotate their velocity. Lower values make them overshoot sharp turns.")]
    [SerializeField] private float maxTurnRate = 115f;
    [Tooltip("Multiplier for how much steering force can be used to slow or reverse velocity. Lower values make boids carry more speed through turns.")]
    [SerializeField] private float brakingSteerMultiplier = 0.75f;

    [Header("Boid Movement Extras")]
    [Tooltip("Strength of random wandering force for exploration.")]
    [SerializeField] private float wanderStrength = 0.2f;
    [Tooltip("Maximum height boids are allowed to reach.")]
    [SerializeField] private float maxHeight = 10f;
    [Tooltip("Strength of the downward pull when exceeding max height.")]
    [SerializeField] private float heightPullStrength = 0.75f;
    [Tooltip("Strength of constant pull towards the flock center (always active).")]
    [SerializeField] private float constantCenterPullStrength = 0.1f;
    [Tooltip("Maximum number of close neighbors before triggering panic flee.")]
    [SerializeField] private int maxCloseCount = 14;

    public float PerceptionRadius { get => perceptionRadius; set => perceptionRadius = value; }
    public float AvoidanceRadius { get => avoidanceRadius; set => avoidanceRadius = value; }
    public float CohesionWeight { get => cohesionWeight; set => cohesionWeight = value; }
    public float AlignmentWeight { get => alignmentWeight; set => alignmentWeight = value; }
    public float SeparationWeight { get => separationWeight; set => separationWeight = value; }
    public float MaxSpeed { get => maxSpeed; set => maxSpeed = value; }
    public float MaxSteerForce { get => maxSteerForce; set => maxSteerForce = value; }
    public float MaxTurnRate { get => maxTurnRate > 0f ? maxTurnRate : 115f; set => maxTurnRate = value; }
    public float BrakingSteerMultiplier { get => brakingSteerMultiplier > 0f ? brakingSteerMultiplier : 0.75f; set => brakingSteerMultiplier = value; }
    public float WanderStrength { get => wanderStrength; set => wanderStrength = value; }
    public float MaxHeight { get => maxHeight; set => maxHeight = value; }
    public float HeightPullStrength { get => heightPullStrength; set => heightPullStrength = value; }
    public float ConstantCenterPullStrength { get => constantCenterPullStrength; set => constantCenterPullStrength = value; }
    public int MaxCloseCount { get => maxCloseCount; set => maxCloseCount = value; }
}
