using UnityEngine;

public class AvatarCrashLandingState : AvatarBaseState
{
    private float crashLandingTimer;
    private bool hasLanded;
    
    private Vector3 _crashStartPos;
    private Quaternion _crashStartRot;
    private float _landingLerp;
    private Quaternion targetRotation;
    [SerializeField] private float crashLandingDuration = 1f; // Duration in seconds for the crash landing animation

    public override void EnterState(AvatarStateMachine avatar)
    {
        // Initialize starting position and rotation
        _crashStartPos = avatar.transform.position;
        _crashStartRot = avatar.transform.rotation;
        _landingLerp = 0f;
        crashLandingTimer = 0f;
        
        // Calculate target rotation to align player's "belly" (Vector3.up) with crash surface normal
        targetRotation = Quaternion.LookRotation(
            Vector3.Cross(avatar.crashLandingHitPoint.normal, -avatar.transform.right),
            avatar.crashLandingHitPoint.normal
        );
    }

    public override void FixedUpdateState(AvatarStateMachine avatar)
    {
        // FixedUpdate can be used for physics-related updates if needed
    }

    public override void UpdateState(AvatarStateMachine avatar)
    {
        // Increment timer and calculate lerp progress based on duration
        crashLandingTimer += Time.deltaTime;
        _landingLerp = Mathf.Clamp01(crashLandingTimer / crashLandingDuration);

        // Smoothly interpolate position to crash landing point
        avatar.transform.position = Vector3.Lerp(
            _crashStartPos, 
            avatar.crashLandingHitPoint.point, 
            _landingLerp
        );

        // Smoothly interpolate rotation to target rotation
        avatar.transform.rotation = Quaternion.Lerp(
            _crashStartRot, 
            targetRotation, 
            _landingLerp
        );

        // Transition to walking state when crash landing animation completes
        if (_landingLerp >= 1f)
        {
            avatar.ChangeState(avatar.walkingState);
        }
    }

    public override void ExitState(AvatarStateMachine avatar)
    {
        // Reset crash landing variables
        crashLandingTimer = 0f;
        hasLanded = false;
    }
}