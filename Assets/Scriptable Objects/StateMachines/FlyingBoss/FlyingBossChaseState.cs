// FlyingBossChaseState.cs
using UnityEngine;

public class FlyingBossChaseState : FlyingBossBaseState
{
    private float speedBoostTimer;
    private const float SPEED_BOOST_RAMP_TIME = 0.2f;

    public override void EnterState(FlyingBossStateMachine flyingBossStateMachine)
    {
        flyingBossStateMachine.currentSpeed = 1f; // Start ramping from 1x
        speedBoostTimer = 0f;
        Debug.Log("Boss entering Chase state.");
    }

    public override void UpdateState(FlyingBossStateMachine flyingBossStateMachine)
    {
        float distToPlayer = flyingBossStateMachine.DistanceToPlayer();

        // Check for hit based on distance
        if (distToPlayer < flyingBossStateMachine.hitDistance)
        {
            flyingBossStateMachine.ChangeState(flyingBossStateMachine.retreatState);
            return;
        }

        // Ramp up speed to higher value
        speedBoostTimer += Time.deltaTime;
        flyingBossStateMachine.currentSpeed = Mathf.Lerp(1f, 2f, speedBoostTimer / SPEED_BOOST_RAMP_TIME);
        if (speedBoostTimer >= SPEED_BOOST_RAMP_TIME)
        {
            flyingBossStateMachine.currentSpeed = 2f;
        }

        // Predict player position
        Vector3 targetPos = flyingBossStateMachine.player.Value.transform.position;
        if (flyingBossStateMachine.playerVelocity.magnitude > 0.1f)
        {
            float timeToReach = distToPlayer / (flyingBossStateMachine.baseSpeed * flyingBossStateMachine.currentSpeed);
            targetPos += flyingBossStateMachine.playerVelocity * timeToReach;
        }

        // Base direction to predicted position
        Vector3 baseDir = (targetPos - flyingBossStateMachine.transform.position).normalized;

        // Get avoidance
        Vector3 avoid = flyingBossStateMachine.GetAvoidanceVector();
        float maxSpeed = flyingBossStateMachine.baseSpeed * flyingBossStateMachine.currentSpeed;

        float avoidMult = 1f;
        if (distToPlayer < 5f)
        {
            avoidMult = 0.2f; // Less avoidance when close to player
        }

        if (avoid != Vector3.zero)
        {
            float urgency = avoid.magnitude;
            Vector3 avoidDir = avoid.normalized;
            Vector3 combined = baseDir + avoidDir * (urgency * flyingBossStateMachine.avoidanceWeight * avoidMult);
            flyingBossStateMachine.desiredVelocity = (combined.magnitude > 0 ? combined.normalized : baseDir) * maxSpeed;
        }
        else
        {
            flyingBossStateMachine.desiredVelocity = baseDir * maxSpeed;
        }

        // If player out of range, return to patrol
        if (distToPlayer > flyingBossStateMachine.detectionRadius)
        {
            flyingBossStateMachine.ChangeState(flyingBossStateMachine.patrolState);
        }
    }

    public override void FixedUpdateState(FlyingBossStateMachine flyingBossStateMachine)
    {
        // No clamping during chase, allow it to pursue outside sphere
    }

    public override void ExitState(FlyingBossStateMachine flyingBossStateMachine)
    {
        // Reset speed on exit
        flyingBossStateMachine.currentSpeed = 1f;
    }
}