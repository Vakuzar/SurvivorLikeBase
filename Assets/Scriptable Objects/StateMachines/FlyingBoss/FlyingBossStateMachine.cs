// FlyingBossStateMachine.cs
using UnityEngine;
using System;
using System.Collections.Generic;

public class FlyingBossStateMachine : MonoBehaviour
{
    [Header("Boss Configuration")]
    public Vector3 patrolCenter = Vector3.zero;
    public float maxRadius = 20f;
    public GameobjectVariable player;
    public float baseSpeed = 5f;
    public float detectionRadius = 15f;
    public float retreatDistance = 8f;
    public float raycastDistance = 30f;
    public float avoidanceWeight = 3f;
    public LayerMask obstacleLayer = 1; // Default layer for obstacles

    [Header("Movement")]
    public float acceleration = 20f;
    public float rotationSpeed = 720f; // Degrees per second, faster turns

    [Header("Collision")]
    public float bossRadius = 1f;
    public float emergencyBuffer = 0.1f;

    [Header("Combat")]
    public float hitDistance = 1f;

    [Header("States")]
    public FlyingBossBaseState currentState;

    public FlyingBossPatrolState patrolState;
    public FlyingBossChaseState chaseState;
    public FlyingBossRetreatState retreatState;

    public float currentSpeed { get; set; } = 1f; // Multiplier for speed (1x base, 1.5x chase)
    public Vector3 desiredVelocity { get; set; }

    private Vector3 currentVelocity = Vector3.zero;
    private Vector3 lastPlayerPos = Vector3.zero;
    public Vector3 playerVelocity { get; private set; } = Vector3.zero;
    private float stunnedUntil;
    private float slowedUntil;
    private float slowMultiplier = 1f;

    void Start()
    {
        if (player != null && player.Value != null)
        {
            lastPlayerPos = player.Value.transform.position;
        }

        // Initialize states
        patrolState = new FlyingBossPatrolState();
        chaseState = new FlyingBossChaseState();
        retreatState = new FlyingBossRetreatState();

        // Set initial state
        currentState = patrolState;
        currentState.EnterState(this);
    }

    void Update()
    {
        if (player == null || player.Value == null) return; // Safety check

        // Update player velocity
        Vector3 currPlayerPos = player.Value.transform.position;
        if (lastPlayerPos != Vector3.zero)
        {
            playerVelocity = (currPlayerPos - lastPlayerPos) / Time.deltaTime;
        }
        lastPlayerPos = currPlayerPos;

        if (IsStunned())
        {
            desiredVelocity = Vector3.zero;
            return;
        }

        currentState.UpdateState(this);

        if (IsSlowed())
        {
            desiredVelocity *= slowMultiplier;
        }
    }

    void FixedUpdate()
    {
        if (IsStunned())
        {
            desiredVelocity = Vector3.zero;
            currentVelocity = Vector3.zero;
            return;
        }

        currentState.FixedUpdateState(this);

        // Smooth velocity towards desired
        currentVelocity = Vector3.MoveTowards(currentVelocity, desiredVelocity, acceleration * Time.fixedDeltaTime);

        // Emergency spherecast collision check with reflection
        if (currentVelocity.magnitude > 0.01f)
        {
            Vector3 dir = currentVelocity.normalized;
            float moveDist = currentVelocity.magnitude * Time.fixedDeltaTime;
            RaycastHit hit;
            if (Physics.SphereCast(transform.position, bossRadius, dir, out hit, moveDist + emergencyBuffer, obstacleLayer))
            {
                // Ignore player
                if (player != null && player.Value != null && hit.collider != null && hit.collider.gameObject == player.Value.gameObject)
                {
                    transform.position += currentVelocity * Time.fixedDeltaTime;
                }
                else
                {
                    // Move to safe point
                    float safeDist = Mathf.Max(0f, hit.distance - emergencyBuffer);
                    transform.position += dir * safeDist;

                    // Reflect velocity for graceful bounce, bias upward
                    Vector3 reflectVel = Vector3.Reflect(currentVelocity, hit.normal);
                    reflectVel = Vector3.Lerp(reflectVel, reflectVel + Vector3.up * currentVelocity.magnitude * 0.3f, 0.5f);
                    currentVelocity = reflectVel.normalized * currentVelocity.magnitude;
                }
            }
            else
            {
                // No collision, full move
                transform.position += currentVelocity * Time.fixedDeltaTime;
            }
        }

        // Rotate to face movement direction
        if (currentVelocity.magnitude > 0.1f)
        {
            Quaternion targetRot = Quaternion.LookRotation(currentVelocity);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, rotationSpeed * Time.fixedDeltaTime);
        }
    }

    public void ChangeState(FlyingBossBaseState newState)
    {
        currentState.ExitState(this);
        currentState = newState;
        currentState.EnterState(this);
    }

    public void Stun(float duration)
    {
        if (duration <= 0f) return;

        stunnedUntil = Mathf.Max(stunnedUntil, Time.time + duration);
        desiredVelocity = Vector3.zero;
        currentVelocity = Vector3.zero;
    }

    public void Slow(float multiplier, float duration)
    {
        if (duration <= 0f) return;

        float clampedMultiplier = Mathf.Clamp(multiplier, 0.01f, 1f);
        if (IsSlowed())
        {
            slowMultiplier = Mathf.Min(slowMultiplier, clampedMultiplier);
            slowedUntil = Mathf.Max(slowedUntil, Time.time + duration);
        }
        else
        {
            slowMultiplier = clampedMultiplier;
            slowedUntil = Time.time + duration;
        }

        float maxSpeed = baseSpeed * currentSpeed * slowMultiplier;
        if (currentVelocity.magnitude > maxSpeed)
        {
            currentVelocity = currentVelocity.normalized * maxSpeed;
        }
    }

    private bool IsStunned()
    {
        return Time.time < stunnedUntil;
    }

    private bool IsSlowed()
    {
        return Time.time < slowedUntil;
    }

    // Utility for multi-raycast avoidance steering
    public Vector3 GetAvoidanceVector()
    {
        if (desiredVelocity.magnitude < 0.1f) return Vector3.zero;

        Vector3 forward = desiredVelocity.normalized;
        RaycastHit hit;
        Vector3 totalAvoid = Vector3.zero;
        float closestDist = raycastDistance;
        int hitCount = 0;

        // Wider set of rays for better anticipation
        List<Vector3> rayOffsets = new List<Vector3>
        {
            Vector3.zero, // Center
            transform.right * 0.3f, transform.right * 0.6f, transform.right * 1f, // Right variations
            -transform.right * 0.3f, -transform.right * 0.6f, -transform.right * 1f, // Left
            transform.up * 0.3f, transform.up * 0.6f, transform.up * 1f, // Up
            -transform.up * 0.3f, -transform.up * 0.6f, -transform.up * 1f, // Down
            (transform.right * 0.5f + transform.up * 0.5f).normalized * 0.4f,
            (transform.right * 0.5f - transform.up * 0.5f).normalized * 0.4f,
            (-transform.right * 0.5f + transform.up * 0.5f).normalized * 0.4f,
            (-transform.right * 0.5f - transform.up * 0.5f).normalized * 0.4f,
            (transform.right + transform.up).normalized * 0.7f,
            (transform.right - transform.up).normalized * 0.7f,
            (-transform.right + transform.up).normalized * 0.7f,
            (-transform.right - transform.up).normalized * 0.7f
        };

        foreach (Vector3 offset in rayOffsets)
        {
            Vector3 rayDir = (forward + offset).normalized;
            if (Physics.Raycast(transform.position, rayDir, out hit, raycastDistance, obstacleLayer))
            {
                if (player != null && player.Value != null && hit.collider != null && hit.collider.gameObject == player.Value.gameObject)
                {
                    continue;
                }

                closestDist = Mathf.Min(closestDist, hit.distance);
                float weight = Mathf.Pow(1f - (hit.distance / raycastDistance), 2f);
                totalAvoid += hit.normal * weight;
                hitCount++;
            }
        }

        if (hitCount > 0)
        {
            float urgency = Mathf.Clamp01(1f - (closestDist / raycastDistance));
            return totalAvoid.normalized * urgency;
        }

        return Vector3.zero;
    }

    // Utility to check distance to player
    public float DistanceToPlayer()
    {
        if (player == null || player.Value == null) return float.MaxValue;
        return Vector3.Distance(transform.position, player.Value.transform.position);
    }

    // Clamp position to sphere
    public void ClampToSphere()
    {
        float dist = Vector3.Distance(transform.position, patrolCenter);
        if (dist > maxRadius)
        {
            Vector3 dirFromCenter = (transform.position - patrolCenter).normalized;
            transform.position = patrolCenter + dirFromCenter * maxRadius;
            Vector3 inwardDirection = -dirFromCenter.normalized * baseSpeed * currentSpeed * 0.5f;
            currentVelocity = Vector3.MoveTowards(currentVelocity, inwardDirection, acceleration * Time.fixedDeltaTime);
        }
    }

    void OnDrawGizmosSelected()
    {
        // Visualize patrol sphere
        Gizmos.color = Color.blue;
        Gizmos.DrawWireSphere(patrolCenter, maxRadius);

        // Visualize detection radius
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, detectionRadius);

        // Visualize hit distance
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(transform.position, hitDistance);

        // Visualize raycast distance
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, raycastDistance);

        // Visualize boss radius
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, bossRadius);

        // Draw avoidance rays
        if (desiredVelocity.magnitude > 0.1f)
        {
            Vector3 forward = desiredVelocity.normalized;
            List<Vector3> rayOffsets = new List<Vector3>
            {
                Vector3.zero,
                transform.right * 0.3f, transform.right * 0.6f, transform.right * 1f,
                -transform.right * 0.3f, -transform.right * 0.6f, -transform.right * 1f,
                transform.up * 0.3f, transform.up * 0.6f, transform.up * 1f,
                -transform.up * 0.3f, -transform.up * 0.6f, -transform.up * 1f,
                (transform.right * 0.5f + transform.up * 0.5f).normalized * 0.4f,
                (transform.right * 0.5f - transform.up * 0.5f).normalized * 0.4f,
                (-transform.right * 0.5f + transform.up * 0.5f).normalized * 0.4f,
                (-transform.right * 0.5f - transform.up * 0.5f).normalized * 0.4f,
                (transform.right + transform.up).normalized * 0.7f,
                (transform.right - transform.up).normalized * 0.7f,
                (-transform.right + transform.up).normalized * 0.7f,
                (-transform.right - transform.up).normalized * 0.7f
            };

            foreach (Vector3 offset in rayOffsets)
            {
                Vector3 rayDir = (forward + offset).normalized;
                Gizmos.color = Color.yellow;
                Gizmos.DrawRay(transform.position, rayDir * raycastDistance);
            }
        }
    }
}
