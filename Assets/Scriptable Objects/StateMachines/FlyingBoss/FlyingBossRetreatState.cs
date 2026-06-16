// FlyingBossRetreatState.cs
using UnityEngine;

public class FlyingBossRetreatState : FlyingBossBaseState
{
    private Vector3 retreatStartPos;
    private float retreatTimer;
    private const float RETREAT_DURATION = 2f; // Minimum time before checking return

    public override void EnterState(FlyingBossStateMachine flyingBossStateMachine)
    {
        flyingBossStateMachine.currentSpeed = 1f;
        retreatStartPos = flyingBossStateMachine.transform.position;
        retreatTimer = 0f;
        Debug.Log("Boss entering Retreat state.");
    }

    public override void UpdateState(FlyingBossStateMachine flyingBossStateMachine)
    {
        float distToPlayer = flyingBossStateMachine.DistanceToPlayer();

        // Base retreat direction
        Vector3 baseDir = (flyingBossStateMachine.transform.position - flyingBossStateMachine.player.Value.transform.position).normalized;

        // Get avoidance
        Vector3 avoid = flyingBossStateMachine.GetAvoidanceVector();
        float maxSpeed = flyingBossStateMachine.baseSpeed * flyingBossStateMachine.currentSpeed * 1.2f;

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

        retreatTimer += Time.deltaTime;

        // Check if retreated enough distance or time elapsed
        if (distToPlayer >= flyingBossStateMachine.retreatDistance || retreatTimer >= RETREAT_DURATION)
        {
            // Decide next state
            if (distToPlayer <= flyingBossStateMachine.detectionRadius)
            {
                flyingBossStateMachine.ChangeState(flyingBossStateMachine.chaseState);
            }
            else
            {
                flyingBossStateMachine.ChangeState(flyingBossStateMachine.patrolState);
            }
        }
    }

    public override void FixedUpdateState(FlyingBossStateMachine flyingBossStateMachine)
    {
        flyingBossStateMachine.ClampToSphere(); // Still respect boundaries
    }

    public override void ExitState(FlyingBossStateMachine flyingBossStateMachine)
    {
        // No specific exit logic
    }
}