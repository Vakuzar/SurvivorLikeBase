using UnityEngine;
using UnityEngine.InputSystem;

public class AvatarFlyingFlyingState : AvatarFlyingBaseState
{
    private float _pitch;
    private float _yaw;
    private float _currentPitch;
    private float _currentYaw;

    private Vector3 _currentVelocity;
    private float _fallAccelerationValue;

    private float _handoffTimer;
    private const float _handoffDuration = 0.25f;
    private Vector2 _initialMouseOffsetN;
    private float _lastCrashDamageTime = -999f;

    public override void EnterState(AvatarFlyingStateMachine avatar)
    {
        if (avatar.followingGameArt != null)
        {
            avatar.followingGameArt.transform.SetParent(avatar.transform, worldPositionStays: false);
            avatar.followingGameArt.transform.localPosition = Vector3.zero;
            avatar.followingGameArt.transform.localRotation = Quaternion.identity;
            avatar.followingGameArt.transform.localEulerAngles = avatar.flightRotationOffset;
        }

        if (avatar.rb != null)
        {
            avatar.rb.angularVelocity = Vector3.zero;
            _currentVelocity = avatar.rb.linearVelocity;

            Vector3 euler = avatar.rb.rotation.eulerAngles;
            float rawPitch = (euler.x > 180f) ? euler.x - 360f : euler.x;

            _yaw = euler.y;
            _pitch = Mathf.Clamp(rawPitch, -89f, 89f);

            _currentYaw = _yaw;
            _currentPitch = _pitch;
        }

        Vector2 cursor = Mouse.current != null
            ? Mouse.current.position.ReadValue()
            : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);

        Vector2 center = avatar._screenCenter;
        _initialMouseOffsetN = (cursor - center) / center;
        _initialMouseOffsetN = Vector2.ClampMagnitude(_initialMouseOffsetN, 1f);

        _handoffTimer = 0f;
        _lastCrashDamageTime = -999f;
        SetFallAcceleration(avatar, 0f);

        if (avatar.isFlyingVariable != null) avatar.isFlyingVariable.Value = true;
    }

    public override void FixedUpdateState(AvatarFlyingStateMachine avatar)
    {
        ApplyMovement(avatar);
        ApplyRotation(avatar);
    }

    public override void UpdateState(AvatarFlyingStateMachine avatar)
    {
        _handoffTimer += Time.deltaTime;
        HandleMouseInput(avatar);
    }

    public override void ExitState(AvatarFlyingStateMachine avatar)
    {
        SetFallAcceleration(avatar, 0f);
    }

    private void HandleMouseInput(AvatarFlyingStateMachine avatar)
    {
        Vector2 cursorPos = Mouse.current != null
            ? Mouse.current.position.ReadValue()
            : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);

        Vector2 offsetN = (cursorPos - avatar._screenCenter) / avatar._screenCenter;
        offsetN = Vector2.ClampMagnitude(offsetN, 1f);

        float t = Mathf.Clamp01(_handoffTimer / _handoffDuration);
        Vector2 compensated = offsetN - Vector2.Lerp(_initialMouseOffsetN, Vector2.zero, t);

        float turnMultiplier = avatar.GetTurnMultiplier();

        _yaw   += compensated.x * avatar.sensitivity * turnMultiplier * Time.deltaTime;
        _pitch -= compensated.y * avatar.sensitivity * turnMultiplier * Time.deltaTime;
        _pitch = Mathf.Clamp(_pitch, -89f, 89f);
    }

    private void ApplyRotation(AvatarFlyingStateMachine avatar)
    {
        if (avatar.rb == null) return;

        float t = Mathf.Clamp01(_handoffTimer / _handoffDuration);
        float responsiveness = Mathf.Lerp(0.2f, 1f, t);

        _currentYaw = Mathf.LerpAngle(_currentYaw, _yaw, avatar.rotationAcceleration * responsiveness * Time.fixedDeltaTime);
        _currentPitch = Mathf.LerpAngle(_currentPitch, _pitch, avatar.rotationAcceleration * responsiveness * Time.fixedDeltaTime);

        float agility = avatar.agilityGameStat.Evaluate();
        float slerpRate = agility * responsiveness * Time.fixedDeltaTime;

        avatar.rb.rotation = Quaternion.Slerp(avatar.rb.rotation, Quaternion.Euler(_currentPitch, _currentYaw, 0f), slerpRate);
    }

    private void ApplyMovement(AvatarFlyingStateMachine avatar)
    {
        if (avatar.rb == null || avatar.movementAction == null) return;

        Vector2 input = avatar.movementAction.ReadValue<Vector2>();

        float speed = avatar.speedGameStat.Evaluate();

        float forwardInput = input.y;
        float strafeInput = input.x;

        float fallMomentum = UpdateFallAcceleration(avatar, forwardInput);
        float diveSpeed = Mathf.Lerp(0f, Mathf.Max(0f, avatar.maxFallMomentumSpeed), fallMomentum);

        Vector3 desiredVelocity =
            (forwardInput * speed * avatar.transform.forward) +
            (strafeInput * avatar.strafeSpeed * avatar.transform.right);

        // === CLEAN STAMINA LOGIC ===
        float maxStamina = avatar.avatarMaxStamina.Evaluate();
        float currentStamina = maxStamina + avatar.deplatedStamina.Value;

        bool wantsBoost = avatar.accelerateVariable.Value;

        if (currentStamina > 0f)
        {
            if (wantsBoost)
            {
                avatar.isBoosting.Value = true;
                avatar.staminaDepleted.Value = false;

                avatar.deplatedStamina.Value -= Time.fixedDeltaTime * 0.5f;

                float boost = avatar.boostGameStat.Evaluate();
                desiredVelocity *= boost + 0.1f;   // add small constant to ensure some boost even at 0 boost stat
            }
            else
            {
                avatar.isBoosting.Value = false;

                avatar.deplatedStamina.Value += Time.fixedDeltaTime * 0.2f;
                if (avatar.deplatedStamina.Value > 0f) avatar.deplatedStamina.Value = 0f;
            }
        }
        else
        {
            avatar.isBoosting.Value = false;
            avatar.staminaDepleted.Value = true;

            avatar.deplatedStamina.Value += Time.fixedDeltaTime * 0.2f;
            if (avatar.deplatedStamina.Value >= 0f)
            {
                avatar.deplatedStamina.Value = 0f;
                avatar.staminaDepleted.Value = false;
            }
        }
        // === END CLEAN STAMINA LOGIC ===

        desiredVelocity += forwardInput * diveSpeed * avatar.transform.forward;

        desiredVelocity = ApplyForwardAvoidance(avatar, desiredVelocity, forwardInput);

        float accel = avatar.accelerationGameStat.Evaluate();
        _currentVelocity = Vector3.Lerp(_currentVelocity, desiredVelocity, accel * Time.fixedDeltaTime);
        _currentVelocity = ResolveCrashAndSlide(avatar, _currentVelocity);

        avatar.rb.linearVelocity = _currentVelocity;
    }

    private float UpdateFallAcceleration(AvatarFlyingStateMachine avatar, float forwardInput)
    {
        float threshold = Mathf.Max(0f, avatar.fallAccelerationInputThreshold);
        if (forwardInput <= threshold)
        {
            SetFallAcceleration(avatar, 0f);
            return 0f;
        }

        Vector3 forward = avatar.transform.forward.normalized;
        float diveAlignment = Mathf.Clamp01(Vector3.Dot(forward, Vector3.down));
        float climbAlignment = Mathf.Clamp01(Vector3.Dot(forward, Vector3.up));
        float current = GetFallAcceleration(avatar);

        if (diveAlignment > 0f)
        {
            current += avatar.fallAccelerationBuildRate * diveAlignment * Time.fixedDeltaTime;
        }
        else if (climbAlignment > 0f)
        {
            current -= avatar.fallAccelerationSpendRate * climbAlignment * Time.fixedDeltaTime;
        }

        current = Mathf.Clamp01(current);
        SetFallAcceleration(avatar, current);
        return current;
    }

    private float GetFallAcceleration(AvatarFlyingStateMachine avatar)
    {
        return avatar.fallAcceleration != null
            ? Mathf.Clamp01(avatar.fallAcceleration.Value)
            : _fallAccelerationValue;
    }

    private void SetFallAcceleration(AvatarFlyingStateMachine avatar, float value)
    {
        _fallAccelerationValue = Mathf.Clamp01(value);

        if (avatar.fallAcceleration != null)
        {
            avatar.fallAcceleration.Value = _fallAccelerationValue;
        }
    }

    private Vector3 ApplyForwardAvoidance(
        AvatarFlyingStateMachine avatar,
        Vector3 desiredVelocity,
        float forwardInput)
    {
        if (forwardInput <= 0f || desiredVelocity.sqrMagnitude <= 0.0001f)
        {
            return desiredVelocity;
        }

        if (!TryFindForwardHit(avatar, avatar.breakDistance, out RaycastHit hit))
        {
            return desiredVelocity;
        }

        float breakDist = Mathf.Max(0.01f, avatar.breakDistance);
        float stopDist = Mathf.Clamp(avatar.stopDistance, 0.01f, breakDist - 0.01f);
        float blockFactor = Mathf.InverseLerp(stopDist, breakDist, hit.distance);
        blockFactor = Mathf.Clamp01(blockFactor);

        Vector3 normalComponent = Vector3.Project(desiredVelocity, -hit.normal);
        if (Vector3.Dot(normalComponent, -hit.normal) <= 0f)
        {
            return desiredVelocity;
        }

        Vector3 tangentVelocity = desiredVelocity - normalComponent;
        return tangentVelocity + normalComponent * blockFactor;
    }

    private Vector3 ResolveCrashAndSlide(AvatarFlyingStateMachine avatar, Vector3 velocity)
    {
        if (velocity.sqrMagnitude <= 0.0001f)
        {
            return velocity;
        }

        float speed = velocity.magnitude;
        float castDistance = speed * Time.fixedDeltaTime + Mathf.Max(0f, avatar.collisionSkinWidth);
        if (!TryFindVelocityHit(avatar, velocity / speed, castDistance, out RaycastHit hit))
        {
            return velocity;
        }

        float intoSurfaceSpeed = Mathf.Max(0f, -Vector3.Dot(velocity, hit.normal));
        if (intoSurfaceSpeed <= 0.01f)
        {
            return velocity;
        }

        ApplyCrashDamage(avatar, hit, speed, intoSurfaceSpeed);

        Vector3 tangentVelocity = Vector3.ProjectOnPlane(velocity, hit.normal);
        float directness = Mathf.Clamp01(intoSurfaceSpeed / Mathf.Max(speed, 0.01f));
        float impactBlend = directness * directness;

        if (tangentVelocity.sqrMagnitude <= 0.0001f)
        {
            return hit.normal * avatar.wallSlideNormalPush;
        }

        float retainedSpeed = Mathf.Lerp(
            speed * avatar.slideMomentumRetention,
            tangentVelocity.magnitude * avatar.headOnMomentumRetention,
            impactBlend);

        Vector3 slideVelocity = tangentVelocity.normalized * retainedSpeed;
        Vector3 normalPush = hit.normal * avatar.wallSlideNormalPush * Mathf.Clamp01(intoSurfaceSpeed / Mathf.Max(avatar.minCrashDamageSpeed, 0.01f));

        return slideVelocity + normalPush;
    }

    private void ApplyCrashDamage(
        AvatarFlyingStateMachine avatar,
        RaycastHit hit,
        float speed,
        float intoSurfaceSpeed)
    {
        if (avatar.maxCrashDamage <= 0 || intoSurfaceSpeed < avatar.minCrashDamageSpeed)
        {
            return;
        }

        if (Time.time < _lastCrashDamageTime + Mathf.Max(0f, avatar.crashDamageCooldown))
        {
            return;
        }

        ScriptableHealthComponent health = GetPlayerHealth(avatar);
        if (health == null)
        {
            return;
        }

        float speedScale = Mathf.InverseLerp(avatar.minCrashDamageSpeed, avatar.fullCrashDamageSpeed, intoSurfaceSpeed);
        float directness = Mathf.Clamp01(intoSurfaceSpeed / Mathf.Max(speed, 0.01f));
        float angleScale = Mathf.Lerp(avatar.glancingCrashDamageMultiplier, 1f, directness);
        int damage = Mathf.Max(1, Mathf.RoundToInt(avatar.maxCrashDamage * speedScale * angleScale));

        health.TakeDamage(damage, hit.normal);
        _lastCrashDamageTime = Time.time;
    }

    private ScriptableHealthComponent GetPlayerHealth(AvatarFlyingStateMachine avatar)
    {
        if (avatar.playerHealth != null)
        {
            return avatar.playerHealth;
        }

        avatar.playerHealth = avatar.GetComponent<ScriptableHealthComponent>();
        if (avatar.playerHealth != null)
        {
            return avatar.playerHealth;
        }

        avatar.playerHealth = avatar.GetComponentInParent<ScriptableHealthComponent>();
        if (avatar.playerHealth != null)
        {
            return avatar.playerHealth;
        }

        avatar.playerHealth = avatar.GetComponentInChildren<ScriptableHealthComponent>();
        return avatar.playerHealth;
    }

    private bool TryFindForwardHit(AvatarFlyingStateMachine avatar, float distance, out RaycastHit hit)
    {
        Vector3 origin = avatar.transform.position;

        Quaternion offsetRot = Quaternion.Euler(avatar.flightRotationOffset);
        Vector3 dir = (avatar.transform.rotation * offsetRot) * Vector3.forward;

        return Physics.SphereCast(
            origin,
            Mathf.Max(0.01f, avatar.collisionProbeRadius),
            dir,
            out hit,
            Mathf.Max(0.01f, distance),
            avatar.groundLayer,
            QueryTriggerInteraction.Ignore);
    }

    private bool TryFindVelocityHit(
        AvatarFlyingStateMachine avatar,
        Vector3 direction,
        float distance,
        out RaycastHit hit)
    {
        return Physics.SphereCast(
            avatar.transform.position,
            Mathf.Max(0.01f, avatar.collisionProbeRadius),
            direction,
            out hit,
            Mathf.Max(0.01f, distance),
            avatar.groundLayer,
            QueryTriggerInteraction.Ignore);
    }
}
