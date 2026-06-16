// FlyingBossPatrolState.cs
using UnityEngine;

public class FlyingBossPatrolState : FlyingBossBaseState
{
    private Vector3 patrolTarget;
    private float patrolTimer;
    private const float TARGET_CHANGE_INTERVAL = 5f; // Change target every 5 seconds
    private const float WOBBLE_STRENGTH = 0.2f; // Reduced for less wobble

    public override void EnterState(FlyingBossStateMachine flyingBossStateMachine)
    {
        flyingBossStateMachine.currentSpeed = 1f;
        GenerateNewPatrolTarget(flyingBossStateMachine);
    }

    public override void UpdateState(FlyingBossStateMachine flyingBossStateMachine)
    {
        float distToPlayer = flyingBossStateMachine.DistanceToPlayer();

        if (distToPlayer <= flyingBossStateMachine.detectionRadius)
        {
            flyingBossStateMachine.ChangeState(flyingBossStateMachine.chaseState);
            return;
        }

        patrolTimer += Time.deltaTime;
        if (patrolTimer >= TARGET_CHANGE_INTERVAL)
        {
            GenerateNewPatrolTarget(flyingBossStateMachine);
            patrolTimer = 0f;
        }

        // Base direction with gentle wobble
        Vector3 directionToTarget = (patrolTarget - flyingBossStateMachine.transform.position).normalized;
        Vector3 wobble = new Vector3(
            Mathf.PerlinNoise(Time.time * 0.3f, 0f) - 0.5f,
            Mathf.PerlinNoise(0f, Time.time * 0.3f) - 0.5f,
            Mathf.PerlinNoise(Time.time * 0.3f, Time.time * 0.3f) - 0.5f
        ) * WOBBLE_STRENGTH;
        Vector3 baseDir = (directionToTarget + wobble).normalized;

        // Get avoidance
        Vector3 avoid = flyingBossStateMachine.GetAvoidanceVector();
        float maxSpeed = flyingBossStateMachine.baseSpeed * flyingBossStateMachine.currentSpeed;

        if (avoid != Vector3.zero)
        {
            float urgency = avoid.magnitude;
            Vector3 avoidDir = avoid.normalized;
            Vector3 combined = baseDir + avoidDir * (urgency * flyingBossStateMachine.avoidanceWeight);
            flyingBossStateMachine.desiredVelocity = (combined.magnitude > 0 ? combined.normalized : baseDir) * maxSpeed;
        }
        else
        {
            flyingBossStateMachine.desiredVelocity = baseDir * maxSpeed;
        }
    }

    public override void FixedUpdateState(FlyingBossStateMachine flyingBossStateMachine)
    {
        flyingBossStateMachine.ClampToSphere();
    }

    public override void ExitState(FlyingBossStateMachine flyingBossStateMachine)
    {
        // No specific exit logic
    }

    private void GenerateNewPatrolTarget(FlyingBossStateMachine sm)
    {
        // Generate random point on sphere surface
        float theta = Random.Range(0f, 2f * Mathf.PI);
        float phi = Random.Range(0f, Mathf.PI);
        patrolTarget = sm.patrolCenter + new Vector3(
            Mathf.Sin(phi) * Mathf.Cos(theta),
            Mathf.Sin(phi) * Mathf.Sin(theta),
            Mathf.Cos(phi)
        ) * sm.maxRadius * Random.Range(0.7f, 1f); // Slightly inside for variety
    }
}