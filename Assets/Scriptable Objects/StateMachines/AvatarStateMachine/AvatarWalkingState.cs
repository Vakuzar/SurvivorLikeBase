using System;
using DG.Tweening;
using UnityEngine;

public class AvatarWalkingState : AvatarBaseState
{
    private struct StepData
    {
        public Transform leg;
        public Transform visual;
        public bool isStepping;
        public bool canMove;
        public Vector3 localNormal; // Store normal in local space

        public StepData(Transform leg, Transform visual)
        {
            this.leg = leg;
            this.visual = visual;
            isStepping = false;
            canMove = true;
            localNormal = Vector3.up; // Default local normal
        }
    }

    private StepData[] steps;
    private int currentPairIndex = 0;

    private readonly int[][] diagonalPairs = new int[][]
    {
        new int[] { 0, 3 }, // topRight, bottomLeft
        new int[] { 1, 2 }  // topLeft, bottomRight
    };

    private readonly int[][] sameSidePairs = new int[][]
    {
        new int[] { 0, 2 }, // topRight, bottomRight
        new int[] { 1, 3 }  // topLeft, bottomLeft
    };
    
    private Tween positionTween;
    private Tween rotationTween;


    public override void EnterState(AvatarStateMachine a)
    {
        steps = new StepData[4];
        steps[0] = new StepData(a.topRightIKTarget, a.topRightRaycastResults);
        steps[1] = new StepData(a.topLeftIKTarget, a.topLeftRaycastResults);
        steps[2] = new StepData(a.bottomRightIKTarget, a.bottomRightRaycastResults);
        steps[3] = new StepData(a.bottomLeftIKTarget, a.bottomLeftRaycastResults);
        
        a.followingGameArt.transform.parent = a.originalArtParent;

        // Initialize targets and set IK positions to grounded positions to prevent sudden jumps
        PlaceTargets(a);
        for (int i = 0; i < steps.Length; i++)
        {
            if (steps[i].leg != null && steps[i].visual != null)
            {
                steps[i].leg.position = steps[i].visual.position + a.offset;
            }
        }
        
        a.isFlyingVariable.Value = false;
    }

    public override void UpdateState(AvatarStateMachine a)
    {
        PlaceTargets(a);
        UpdateIKSteps(a);
        CheckForTakeoff(a);
        ArtHandler(a);
    }

    public override void FixedUpdateState(AvatarStateMachine a)
    {
        HandleMovement(a);
        HandleHeightAndRotation(a);
    }

    public override void ExitState(AvatarStateMachine a)
    {
        for (int i = 0; i < steps.Length; i++)
        {
            steps[i].isStepping = false;
            steps[i].canMove = true;
        }
    }

    private void HandleMovement(AvatarStateMachine a)
    {
        // Read input in local space (x for strafing, y for forward/backward)
        Vector2 moveDelta = a.movementAction.ReadValue<Vector2>();

        // Compute movement direction relative to a.transform.forward and a.transform.right
        Vector3 moveDir = a.transform.right * moveDelta.x + a.transform.forward * moveDelta.y;

        float speed = a.walkSpeed;
        if (a.sprintAction.ReadValue<float>() > 0f)
        {
            speed *= a.sprintMultiplier;
        }

        // Calculate target position in world space
        Vector3 targetPos = a.rb.position + moveDir * speed * Time.fixedDeltaTime;

        // Apply movement to rigidbody
        a.rb.MovePosition(targetPos);
    }

    private void HandleHeightAndRotation(AvatarStateMachine a)
    {
        // Handle look rotation (local Y-axis)
        Vector2 lookDelta = a.lookAction.ReadValue<Vector2>();
        float rotation = lookDelta.x * a.rotationSpeedX * Time.fixedDeltaTime;
        Quaternion yRotation = Quaternion.Euler(0f, rotation, 0f);

        // Use IK targets for body height and rotation
        if (a.topRightIKTarget != null && a.topLeftIKTarget != null &&
            a.bottomRightIKTarget != null && a.bottomLeftIKTarget != null)
        {
            // Calculate average position for height
            Vector3 averagePosition =
                (a.topRightIKTarget.position +
                 a.topLeftIKTarget.position +
                 a.bottomRightIKTarget.position +
                 a.bottomLeftIKTarget.position) / 4f;

            // Calculate average normal in world space from local normals
            Vector3 averageWorldNormal = Vector3.zero;
            for (int i = 0; i < steps.Length; i++)
            {
                averageWorldNormal += a.transform.TransformDirection(steps[i].localNormal);
            }
            averageWorldNormal /= 4f;
            averageWorldNormal = averageWorldNormal.normalized;

            // Adjust height only along the average normal (generalized for any orientation)
            float currentHeight = Vector3.Dot(a.rb.position - averagePosition, averageWorldNormal);
            float targetHeight = a.heightOffset;
            float lerpedHeight = Mathf.Lerp(currentHeight, targetHeight, Time.fixedDeltaTime * a.heightDamping);
            float deltaHeight = lerpedHeight - currentHeight;
            Vector3 adjustment = deltaHeight * averageWorldNormal;
            a.rb.MovePosition(a.rb.position + adjustment);

            // Preserve current forward direction
            Vector3 currentForward = a.transform.forward;

            // Align up axis with average normal (affects X and Z axes in local space)
            Quaternion normalRotation = Quaternion.FromToRotation(a.transform.up, averageWorldNormal) * a.rb.rotation;

            // Recompute forward after normal alignment to preserve it
            Vector3 newForward = Vector3.ProjectOnPlane(currentForward, averageWorldNormal).normalized;
            if (newForward.sqrMagnitude < 0.01f) // Fallback if projection fails (e.g., normal aligns with forward)
            {
                newForward = Vector3.Cross(averageWorldNormal, a.transform.right).normalized;
            }
            Quaternion forwardPreservingRotation = Quaternion.LookRotation(newForward, averageWorldNormal);

            // Combine with Y-axis rotation from look input
            Quaternion targetRotation = forwardPreservingRotation * yRotation;

            // Smoothly interpolate to the target rotation
            a.rb.MoveRotation(Quaternion.Slerp(a.rb.rotation, targetRotation, Time.fixedDeltaTime * a.heightDamping * 2f));
        }
        else
        {
            // Apply only Y-axis rotation if IK targets are missing
            a.rb.MoveRotation(a.rb.rotation * yRotation);
        }
    }

    private void PlaceTargets(AvatarStateMachine a)
    {
        PlaceTarget(a.topRightTarget, a.topRightRaycastResults, 0, a);
        PlaceTarget(a.topLeftTarget, a.topLeftRaycastResults, 1, a);
        PlaceTarget(a.bottomRightTarget, a.bottomRightRaycastResults, 2, a);
        PlaceTarget(a.bottomLeftTarget, a.bottomLeftRaycastResults, 3, a);
    }

    private void PlaceTarget(GameObject target, Transform targetVisual, int stepIndex, AvatarStateMachine a)
    {
        if (target == null || targetVisual == null) return;

        Vector3 origin = target.transform.position + a.transform.up * a.targetHeight;
        Vector3 downDirection = -a.transform.up;
        bool hitSurface = false;
        RaycastHit hit = new RaycastHit(); // Initialize to avoid uninitialized access

        // Start with previous normal in world space
        Vector3 hitNormal = a.transform.TransformDirection(steps[stepIndex].localNormal);

        // For front legs (indices 0 and 1), check for walls first
        if (stepIndex <= 1) // topRight (0) or topLeft (1)
        {
            // Wall check: cast forward using a.transform.forward
            Vector3 moveDirection = a.transform.forward; // Use avatar's forward direction
            float castDistance = a.targetHeight;
            Vector3 wallOrigin = target.transform.position + a.transform.up * (a.targetHeight) - moveDirection * castDistance;

            // Visualize wall sphere cast
            Debug.DrawRay(wallOrigin, moveDirection * castDistance * 1.4f, Color.red, 0.1f);
            Debug.DrawRay(wallOrigin + Vector3.up * a.targetSize, moveDirection * castDistance * 2f, Color.red, 0.1f);
            Debug.DrawRay(wallOrigin - Vector3.up * a.targetSize, moveDirection * castDistance * 2f, Color.red, 0.1f);

            hitSurface = Physics.SphereCast(wallOrigin, a.targetSize, moveDirection, out hit, castDistance * 2f, a.groundLayer);

            if (hitSurface)
            {
                // Place IK target on wall with slight offset for grip
                targetVisual.position = hit.point + hit.normal * 0.1f;
                targetVisual.rotation = Quaternion.FromToRotation(a.transform.up, hit.normal) * a.transform.rotation;
                hitNormal = hit.normal;

                // Visualize hit point and normal
                Debug.DrawRay(hit.point, hit.normal * 0.5f, Color.yellow, 0.1f);
            }
        }

        // If no wall hit (or not a front leg), try downward cast
        if (!hitSurface)
        {
            // Visualize downward sphere cast
            Debug.DrawRay(origin, downDirection * a.targetHeight * 2f, Color.blue, 0.1f);
            Debug.DrawRay(origin + a.transform.right * a.targetSize * 0.5f, downDirection * a.targetHeight * 2f, Color.blue, 0.1f);
            Debug.DrawRay(origin - a.transform.right * a.targetSize * 0.5f, downDirection * a.targetHeight * 2f, Color.blue, 0.1f);

            hitSurface = Physics.SphereCast(origin, a.targetSize * 0.5f, downDirection, out hit, a.targetHeight * 2f, a.groundLayer);
            if (hitSurface)
            {
                targetVisual.position = hit.point;
                targetVisual.rotation = Quaternion.FromToRotation(a.transform.up, hit.normal) * a.transform.rotation;
                hitNormal = hit.normal;

                // Visualize hit point and normal
                Debug.DrawRay(hit.point, hit.normal * 0.5f, Color.green, 0.1f);
            }
            // No else: if no hit, keep targetVisual as is, and hitNormal remains previous
        }

        // Store normal in local space
        StepData step = steps[stepIndex];
        step.localNormal = a.transform.InverseTransformDirection(hitNormal).normalized;
        steps[stepIndex] = step;
    }

    private void UpdateIKSteps(AvatarStateMachine a)
    {
        if (GetActiveStepCount() != 0) return;

        int[] pair = diagonalPairs[currentPairIndex];
        bool anyStepped = false;

        for (int i = 0; i < pair.Length; i++)
        {
            int legIndex = pair[i];
            StepData step = steps[legIndex];

            if (!step.canMove || step.isStepping || step.leg == null || step.visual == null)
                continue;

            AvatarStateMachine.StepSettings settings = GetSettingsForLeg(legIndex, a);
            float distance = Vector3.Distance(step.leg.position, step.visual.position + a.offset);

            if (distance >= settings.maxDistance)
            {
                // Prevent the other leg on the same side from moving
                int oppositeLegIndex = GetOppositeLegOnSameSide(legIndex);
                if (oppositeLegIndex != -1)
                {
                    SetLegCanMove(oppositeLegIndex, false);
                }

                StartStep(legIndex, settings, a);
                anyStepped = true;
            }
        }

        if (anyStepped)
        {
            currentPairIndex = (currentPairIndex + 1) % diagonalPairs.Length;
        }
    }

    private void StartStep(int legIndex, AvatarStateMachine.StepSettings settings, AvatarStateMachine a)
    {
        StepData step = steps[legIndex];
        if (step.leg == null || step.visual == null) return;

        Vector3 start = step.leg.position;
        Vector3 end = step.visual.position + a.offset;

        Vector3 mid = Vector3.Lerp(start, end, 0.5f);
        mid += a.transform.up * settings.stepHeight;

        step.isStepping = true;
        steps[legIndex] = step;

        float halfDuration = Mathf.Max(0.0001f, settings.stepDuration * 0.5f);

        Sequence sequence = DOTween.Sequence();
        sequence.Append(step.leg.DOMove(mid, halfDuration).SetEase(a.stepEase));
        sequence.Append(step.leg.DOMove(end, halfDuration).SetEase(a.stepEase));
        sequence.OnComplete(() =>
        {
            StepData finishedStep = steps[legIndex];
            finishedStep.isStepping = false;
            steps[legIndex] = finishedStep;

            // Re-enable movement for the opposite leg on the same side
            int oppositeLegIndex = GetOppositeLegOnSameSide(legIndex);
            if (oppositeLegIndex != -1)
            {
                SetLegCanMove(oppositeLegIndex, true);
            }
        });
    }

    private int GetActiveStepCount()
    {
        int count = 0;
        for (int i = 0; i < steps.Length; i++)
        {
            if (steps[i].isStepping) count++;
        }
        return count;
    }

    public void SetLegCanMove(int legIndex, bool canMove)
    {
        if (legIndex < 0 || legIndex >= steps.Length) return;

        StepData step = steps[legIndex];
        step.canMove = canMove;
        steps[legIndex] = step;
    }

    private int GetOppositeLegOnSameSide(int legIndex)
    {
        foreach (var pair in sameSidePairs)
        {
            if (pair[0] == legIndex) return pair[1];
            if (pair[1] == legIndex) return pair[0];
        }
        return -1; // Invalid index
    }

    private AvatarStateMachine.StepSettings GetSettingsForLeg(int legIndex, AvatarStateMachine a)
    {
        return legIndex <= 1 ? a.frontSettings : a.backSettings;
    }
    
    private void CheckForTakeoff(AvatarStateMachine a)
    {
        if (a.takeoffAction.triggered)
        {
            
            // raycast local up direction to check for clearance, if hit, do not take off
            Vector3 origin = a.transform.position + a.transform.up * (a.takeoffHeight + 1f);
            Vector3 direction = a.transform.up;
            float distance = a.takeoffHeight;
            Debug.DrawRay(origin, direction * distance, Color.magenta, 1f);
            
            if (Physics.Raycast(origin, direction, distance, a.groundLayer))
            {
                Debug.Log("Takeoff blocked by obstacle above.");
                return;
            }
            
            
            a.ChangeState(a.takeOffState);
        }
    }
    
    private void ArtHandler(AvatarStateMachine a)
    {
        if (a.followingGameArt == null) return;

        Vector3 targetPosition = a.transform.position + a.artOffset;
        Quaternion targetRotation = a.transform.rotation;

        // Smoothly move the art object to the target position
        if (positionTween != null && positionTween.IsActive())
        {
            positionTween.Kill();
        }
        positionTween = a.followingGameArt.transform.DOMove(targetPosition, a.moveDuration).SetEase(a.moveEase);

        // Smoothly rotate the art object to the target rotation
        if (rotationTween != null && rotationTween.IsActive())
        {
            rotationTween.Kill();
        }
        rotationTween = a.followingGameArt.transform.DORotateQuaternion(targetRotation, a.rotationDuration).SetEase(a.rotationEase);
    }
}