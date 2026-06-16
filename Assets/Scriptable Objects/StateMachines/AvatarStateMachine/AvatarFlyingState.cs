using UnityEngine;
using UnityEngine.InputSystem;

public class AvatarFlyingState : AvatarBaseState
{
    private float _pitch;
    private float _yaw;
    private float _currentPitch;
    private float _currentYaw;

    private Vector3 _currentVelocity;

    // Soft handoff controls
    private float _handoffTimer;
    private const float _handoffDuration = 0.25f; // seconds to fade in rotation + mouse influence
    private Vector2 _initialMouseOffsetN;         // normalized initial mouse offset captured on enter

    public override void EnterState(AvatarStateMachine avatar)
    {
        // Zero angular velocity to avoid physics-driven spins on entry
        avatar.rb.angularVelocity = Vector3.zero;

        // Start rotation from current attitude (clamped pitch)
        Vector3 euler = avatar.rb.rotation.eulerAngles;
        // Convert Unity's [0,360) to [-180,180)
        float rawPitch = (euler.x > 180f) ? euler.x - 360f : euler.x;
        _yaw = euler.y;
        _pitch = Mathf.Clamp(rawPitch, -89f, 89f);

        _currentYaw = _yaw;
        _currentPitch = _pitch;

        // Keep art centered
        avatar.followingGameArt.transform.localPosition = Vector3.zero;
        avatar.followingGameArt.transform.localEulerAngles = avatar.flightRotationOffset;

        // Capture the current mouse offset so we can neutralize it smoothly
        Vector2 cursor = Mouse.current != null ? Mouse.current.position.ReadValue() : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        Vector2 center = avatar._screenCenter; // assuming this is (Screen.width/2, Screen.height/2)
        _initialMouseOffsetN = (cursor - center) / center;
        _initialMouseOffsetN = Vector2.ClampMagnitude(_initialMouseOffsetN, 1f);

        _handoffTimer = 0f;
    }

    public override void FixedUpdateState(AvatarStateMachine avatar)
    {
        ApplyMovement(avatar);
        ApplyRotation(avatar);
    }

    public override void UpdateState(AvatarStateMachine avatar)
    {
        _handoffTimer += Time.deltaTime;
        HandleMouseInput(avatar);
        CheckIfWallIsInFront(avatar);
    }

    public override void ExitState(AvatarStateMachine avatar)
    {
        // Nothing special; velocity is managed elsewhere
    }

    private void HandleMouseInput(AvatarStateMachine avatar)
    {
        Vector2 cursorPos = Mouse.current != null ? Mouse.current.position.ReadValue() : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        Vector2 offsetN = (cursorPos - avatar._screenCenter) / avatar._screenCenter; // normalized -1..1
        offsetN = Vector2.ClampMagnitude(offsetN, 1f);

        // During handoff, cancel the initial mouse offset and fade mouse authority in
        float t = Mathf.Clamp01(_handoffTimer / _handoffDuration);
        Vector2 compensated = offsetN - Vector2.Lerp(_initialMouseOffsetN, Vector2.zero, t);

        _yaw += compensated.x * avatar.sensitivity * Time.deltaTime;
        _pitch -= compensated.y * avatar.sensitivity * Time.deltaTime;
        _pitch = Mathf.Clamp(_pitch, -89f, 89f);
    }

    private void ApplyRotation(AvatarStateMachine avatar)
    {
        // Ease rotation responsiveness in over the handoff window
        float t = Mathf.Clamp01(_handoffTimer / _handoffDuration);
        float responsiveness = Mathf.Lerp(0.2f, 1f, t);

        _currentYaw = Mathf.LerpAngle(_currentYaw, _yaw, avatar.rotationAcceleration * responsiveness * Time.fixedDeltaTime);
        _currentPitch = Mathf.LerpAngle(_currentPitch, _pitch, avatar.rotationAcceleration * responsiveness * Time.fixedDeltaTime);

        Quaternion targetRotation = Quaternion.Euler(_currentPitch, _currentYaw, 0f);

        float slerpRate = avatar.agilityGameStat.Evaluate() * responsiveness * Time.fixedDeltaTime;
        avatar.rb.rotation = Quaternion.Slerp(avatar.rb.rotation, targetRotation, slerpRate);
    }

    private void ApplyMovement(AvatarStateMachine avatar)
    {
        Vector2 input = avatar.movementAction.ReadValue<Vector2>();
        Vector3 desiredVelocity = (input.y * avatar.speedGameStat.Evaluate() * avatar.transform.forward) +
                                  (input.x * avatar.strafeSpeed * avatar.transform.right);

        float maxStamina = avatar.avatarMaxStamina.Evaluate();
        float currentStamina = maxStamina + avatar.deplatedStamina.Value;

        if (currentStamina > 0 && !avatar.staminaDepleted.Value)
        {
            if (avatar.accelerateVariable.Value)
            {
                avatar.isBoosting.Value = true;
                avatar.deplatedStamina.Value -= Time.fixedDeltaTime * 0.5f;
                desiredVelocity *= avatar.boostGameStat.Evaluate();

                currentStamina = maxStamina + avatar.deplatedStamina.Value;
                if (currentStamina <= 0)
                {
                    avatar.staminaDepleted.Value = true;
                }
            }
            else
            {
                avatar.isBoosting.Value = false;
                avatar.deplatedStamina.Value += Time.fixedDeltaTime * 0.2f;
                if (avatar.deplatedStamina.Value > 0) avatar.deplatedStamina.Value = 0;
            }
        }
        else
        {
            avatar.isBoosting.Value = false;
            avatar.staminaDepleted.Value = true;
            avatar.deplatedStamina.Value += Time.fixedDeltaTime * 0.2f;

            if (avatar.deplatedStamina.Value >= 0)
            {
                avatar.staminaDepleted.Value = false;
                avatar.deplatedStamina.Value = 0;
            }
        }

        _currentVelocity = Vector3.Lerp(_currentVelocity, desiredVelocity, avatar.accelerationGameStat.Evaluate() * Time.fixedDeltaTime);
        avatar.rb.linearVelocity = _currentVelocity;
    }

    private void CheckIfWallIsInFront(AvatarStateMachine avatar)
    {
        float _ = 0f; // kept to mirror your original structure
        if (Physics.SphereCast(avatar.transform.position, 0.5f, avatar.transform.forward, out avatar.crashLandingHitPoint, avatar.breakDistance, avatar.groundLayer))
        {
            Debug.DrawLine(avatar.transform.position, avatar.crashLandingHitPoint.point, Color.red);

            if (avatar.crashLandingHitPoint.distance < avatar.crashLandDistance)
            {
                avatar.rb.linearVelocity = Vector3.zero;
                avatar.rb.angularVelocity = Vector3.zero;
                avatar.ChangeState(avatar.crashLandingState);
            }
        }
    }
}
