using UnityEngine;

public class MissleBehaviour : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float speed = 10f;
    [SerializeField] private float turnSpeed = 360f;
    [SerializeField] private float straightMoveTime = 0.7f;

    [Header("Lifetime")]
    [SerializeField] private float lifeTime = 5f;

    [Header("Seeking")]
    [SerializeField] private float seekRadius = 2f;
    [SerializeField] private float seekCastDistance = 12f;
    [SerializeField] private float seekRefreshRate = 0.1f;
    [SerializeField] private LayerMask enemyLayers;

    [Header("Curve Preference Over Lifetime")]
    [SerializeField] private AnimationCurve curveWillingnessOverLifetime = new AnimationCurve(
        new Keyframe(0f, 0f),
        new Keyframe(0.35f, 0.15f),
        new Keyframe(0.7f, 0.6f),
        new Keyframe(1f, 1f)
    );
    [SerializeField] private float targetPointHeightOffset = 0.75f;
    [SerializeField] private float maxLeadTime = 0.75f;

    [Header("Target Priority")]
    [SerializeField] private float lowCurveAnglePriorityWeight = 3f;
    [SerializeField] private float highCurveAnglePriorityWeight = 0.35f;
    [SerializeField] private float distancePriorityWeight = 0.25f;

    [Header("Hunt After Impact")]
    [SerializeField] private float huntRadius = 8f;

    [Header("Damage")]
    [SerializeField] private int damage = 10000;
    [SerializeField] private BoolVariable isBurningActive;
    [SerializeField] private BoolVariable isElectricActive;
    [SerializeField] private BoolVariable isFrostbiteActive;

    private readonly RaycastHit[] seekResults = new RaycastHit[32];
    private readonly Collider[] overlapResults = new Collider[32];

    private float currentLifeTime;
    private float currentStraightMoveTime;
    private float seekTimer;
    private bool isActive;
    private Transform currentTarget;
    private Rigidbody currentTargetRigidbody;
    private bool hasHitTarget;

    public void Initialize(Vector3 direction, Vector3 worldPosition)
    {
        ResetMissileState();

        transform.position = worldPosition;

        Vector3 startDirection = direction.normalized;
        if (startDirection.sqrMagnitude > 0.0001f)
        {
            transform.rotation = Quaternion.LookRotation(startDirection, Vector3.up);
        }

        currentLifeTime = lifeTime;
        currentStraightMoveTime = straightMoveTime;
        seekTimer = 0f;
        isActive = true;
        hasHitTarget = false;

        // Clean any physics state if the missile has a Rigidbody (good for pooling)
        if (TryGetComponent<Rigidbody>(out var rb))
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        gameObject.SetActive(true);
    }

    private void OnDisable()
    {
        ResetMissileState();
    }

    private void ResetMissileState()
    {
        isActive = false;
        currentLifeTime = 0f;
        currentStraightMoveTime = 0f;
        seekTimer = 0f;
        currentTarget = null;
        currentTargetRigidbody = null;
        hasHitTarget = false;
    }

    private void FixedUpdate()
    {
        if (!isActive)
        {
            return;
        }

        currentLifeTime -= Time.fixedDeltaTime;
        if (currentLifeTime <= 0f)
        {
            gameObject.SetActive(false);
            return;
        }

        if (currentStraightMoveTime > 0f)
        {
            currentStraightMoveTime -= Time.fixedDeltaTime;
            MoveForward();
            return;
        }

        seekTimer -= Time.fixedDeltaTime;
        if (seekTimer <= 0f)
        {
            seekTimer = seekRefreshRate;
            FindTarget();
        }

        UpdateRotation();
        MoveForward();
    }

    private void FindTarget()
    {
        int hitCount;
        bool useOverlapSphere = hasHitTarget;

        if (useOverlapSphere)
        {
            hitCount = Physics.OverlapSphereNonAlloc(
                transform.position,
                huntRadius,
                overlapResults,
                enemyLayers,
                QueryTriggerInteraction.Ignore);
        }
        else
        {
            hitCount = Physics.SphereCastNonAlloc(
                transform.position,
                seekRadius,
                transform.forward,
                seekResults,
                seekCastDistance,
                enemyLayers,
                QueryTriggerInteraction.Ignore);
        }

        float lifetimeProgress = 1f - (currentLifeTime / Mathf.Max(0.0001f, lifeTime));
        float curveWillingness = Mathf.Clamp01(curveWillingnessOverLifetime.Evaluate(lifetimeProgress));
        float anglePriorityWeight = Mathf.Lerp(
            lowCurveAnglePriorityWeight,
            highCurveAnglePriorityWeight,
            curveWillingness);

        float bestScore = float.MaxValue;
        float bestAngle = float.MaxValue;
        float bestDistanceSqr = float.MaxValue;

        Transform bestTarget = null;
        Rigidbody bestTargetRigidbody = null;

        for (int i = 0; i < hitCount; i++)
        {
            Collider hitCollider = useOverlapSphere ? overlapResults[i] : seekResults[i].collider;

            if (hitCollider == null)
            {
                continue;
            }

            HealthComponent healthComponent = hitCollider.GetComponentInParent<HealthComponent>();
            if (healthComponent == null)
            {
                continue;
            }

            Transform candidateTarget = healthComponent.transform;
            Rigidbody candidateRigidbody = hitCollider.attachedRigidbody != null
                ? hitCollider.attachedRigidbody
                : candidateTarget.GetComponentInParent<Rigidbody>();

            Vector3 predictedPosition = GetPredictedPosition(candidateTarget, candidateRigidbody);
            Vector3 toTarget = predictedPosition - transform.position;
            float distanceSqr = toTarget.sqrMagnitude;

            if (distanceSqr <= 0.0001f)
            {
                continue;
            }

            float angleToTarget = Vector3.Angle(transform.forward, toTarget.normalized);

            float maxDistSqrForNorm = useOverlapSphere
                ? huntRadius * huntRadius
                : seekCastDistance * seekCastDistance;
            float normalizedDistance = distanceSqr / Mathf.Max(0.0001f, maxDistSqrForNorm);

            float score = (angleToTarget * anglePriorityWeight) + (normalizedDistance * distancePriorityWeight);

            bool isBetterTarget = false;

            if (score < bestScore)
            {
                isBetterTarget = true;
            }
            else if (Mathf.Approximately(score, bestScore))
            {
                if (angleToTarget < bestAngle)
                {
                    isBetterTarget = true;
                }
                else if (Mathf.Approximately(angleToTarget, bestAngle) && distanceSqr < bestDistanceSqr)
                {
                    isBetterTarget = true;
                }
            }

            if (!isBetterTarget)
            {
                continue;
            }

            bestScore = score;
            bestAngle = angleToTarget;
            bestDistanceSqr = distanceSqr;
            bestTarget = candidateTarget;
            bestTargetRigidbody = candidateRigidbody;
        }

        currentTarget = bestTarget;
        currentTargetRigidbody = bestTargetRigidbody;
    }

    private void UpdateRotation()
    {
        if (currentTarget == null)
        {
            return;
        }

        Vector3 predictedTargetPosition = GetPredictedPosition(currentTarget, currentTargetRigidbody);
        Vector3 desiredDirection = predictedTargetPosition - transform.position;

        if (desiredDirection.sqrMagnitude <= 0.0001f)
        {
            currentTarget = null;
            currentTargetRigidbody = null;
            return;
        }

        Quaternion desiredRotation = Quaternion.LookRotation(desiredDirection.normalized, Vector3.up);
        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            desiredRotation,
            turnSpeed * Time.fixedDeltaTime);
    }

    private Vector3 GetPredictedPosition(Transform target, Rigidbody targetRigidbody)
    {
        Vector3 targetPosition = target.position + Vector3.up * targetPointHeightOffset;

        if (targetRigidbody == null || speed <= 0.0001f)
        {
            return targetPosition;
        }

        float distanceToTarget = Vector3.Distance(transform.position, targetPosition);
        float estimatedInterceptTime = distanceToTarget / speed;
        estimatedInterceptTime = Mathf.Min(estimatedInterceptTime, maxLeadTime);

        return targetPosition + targetRigidbody.linearVelocity * estimatedInterceptTime;
    }

    private void MoveForward()
    {
        transform.position += transform.forward * speed * Time.fixedDeltaTime;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!isActive)
        {
            return;
        }

        bool isEnemyLayer = ((1 << collision.gameObject.layer) & enemyLayers) != 0;

        if (isEnemyLayer)
        {
            HealthComponent healthComponent = collision.gameObject.GetComponentInParent<HealthComponent>();
            if (healthComponent != null)
            {
                Vector3 hitPoint = collision.contacts.Length > 0
                    ? collision.contacts[0].point
                    : collision.transform.position;

                healthComponent.TakeDamage(
                    damage,
                    hitPoint,
                    isBurningActive != null && isBurningActive.Value,
                    Color.white,
                    isElectricActive != null && isElectricActive.Value,
                    isFrostbiteActive != null && isFrostbiteActive.Value);

                if (currentTarget == healthComponent.transform)
                {
                    currentTarget = null;
                    currentTargetRigidbody = null;
                }

                hasHitTarget = true;
                seekTimer = 0f; // Force immediate re-targeting with overlap sphere
                return; // Continue flying and hunting — do NOT deactivate
            }
        }

        gameObject.SetActive(false);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;

        Vector3 origin = transform.position;
        Vector3 end = origin + transform.forward * seekCastDistance;

        Gizmos.DrawWireSphere(origin, seekRadius);
        Gizmos.DrawWireSphere(end, seekRadius);
        Gizmos.DrawLine(origin + transform.up * seekRadius, end + transform.up * seekRadius);
        Gizmos.DrawLine(origin - transform.up * seekRadius, end - transform.up * seekRadius);
        Gizmos.DrawLine(origin + transform.right * seekRadius, end + transform.right * seekRadius);
        Gizmos.DrawLine(origin - transform.right * seekRadius, end - transform.right * seekRadius);

        if (hasHitTarget)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, huntRadius);
        }

        if (currentTarget != null)
        {
            Gizmos.color = Color.yellow;
            Vector3 predictedPosition = GetPredictedPosition(currentTarget, currentTargetRigidbody);
            Gizmos.DrawLine(transform.position, predictedPosition);
            Gizmos.DrawWireSphere(predictedPosition, 0.2f);
        }
    }
}
