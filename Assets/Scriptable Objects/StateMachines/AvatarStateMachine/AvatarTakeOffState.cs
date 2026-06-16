using UnityEngine;
using DG.Tweening;

public class AvatarTakeOffState : AvatarBaseState
{
    private Quaternion _startRotation;
    private Quaternion _targetUprightRotation;

    private Vector3 _startPosition;
    private Vector3 _targetWorldPosition;

    private float _speed;
    private float _elapsed;

    public override void EnterState(AvatarStateMachine avatar)
    {
        // Stop any tweens that might be controlling the art's transform
        if (avatar.followingGameArt != null)
        {
            avatar.followingGameArt.transform.DOKill(true);
            // Parent and snap to avatar so rotation follows
            avatar.followingGameArt.transform.SetParent(avatar.transform, worldPositionStays: false);
            avatar.followingGameArt.transform.localPosition = Vector3.zero;
            avatar.followingGameArt.transform.localRotation = Quaternion.identity;
        }

        // Stop any rotational carry-over
        avatar.rb.angularVelocity = Vector3.zero;

        // Cache positions
        _startPosition = avatar.transform.position;
        _targetWorldPosition = _startPosition + avatar.transform.up * avatar.takeoffHeight;

        // Cache rotations
        _startRotation = avatar.transform.rotation;

        // Build upright target rotation: keep heading (yaw), force up to world up
        Vector3 forwardFlat = Vector3.ProjectOnPlane(avatar.transform.forward, Vector3.up);
        if (forwardFlat.sqrMagnitude < 1e-6f)
        {
            forwardFlat = Vector3.ProjectOnPlane(avatar.transform.right, Vector3.up);
            if (forwardFlat.sqrMagnitude < 1e-6f) forwardFlat = Vector3.forward;
        }
        forwardFlat.Normalize();
        _targetUprightRotation = Quaternion.LookRotation(forwardFlat, Vector3.up);

        // Vertical motion setup
        _speed = avatar.takeoffHeight / Mathf.Max(0.0001f, avatar.takeoffDuration);
        _elapsed = 0f;

        avatar.isFlyingVariable.Value = true;
    }

    public override void FixedUpdateState(AvatarStateMachine avatar)
    {
        // Rotation and motion blended in Update for smooth visuals
    }

    public override void UpdateState(AvatarStateMachine avatar)
    {
        _elapsed += Time.deltaTime;

        if (avatar.followingGameArt != null)
        {
            // Keep art centered on the avatar (rotation follows via parenting)
            avatar.followingGameArt.transform.localPosition = Vector3.zero;
            avatar.followingGameArt.transform.localRotation = Quaternion.identity;
        }

        // Smoothly align rotation so avatar up == world up
        float tRot = Mathf.Clamp01(_elapsed / Mathf.Max(0.0001f, avatar.takeoffDuration));
        tRot = tRot * tRot * (3f - 2f * tRot); // SmoothStep
        Quaternion alignedRotation = Quaternion.Slerp(_startRotation, _targetUprightRotation, tRot);

        // Apply rotation and prevent physics spin during takeoff
        avatar.rb.angularVelocity = Vector3.zero;
        avatar.transform.rotation = alignedRotation;

        // Move vertically toward target height
        avatar.transform.position = Vector3.MoveTowards(
            avatar.transform.position,
            _targetWorldPosition,
            _speed * Time.deltaTime
        );

        // Handoff to flight when we reach height
        if (Vector3.Distance(avatar.transform.position, _targetWorldPosition) < 0.01f)
        {
            avatar.transform.rotation = _targetUprightRotation;
            avatar.rb.angularVelocity = Vector3.zero;
            avatar.ChangeState(avatar.flyingState);
        }
    }

    public override void ExitState(AvatarStateMachine avatar)
    {
        if (avatar.followingGameArt != null)
        {
            avatar.followingGameArt.transform.DOKill(true);
            avatar.followingGameArt.transform.SetParent(avatar.transform, worldPositionStays: false);
            avatar.followingGameArt.transform.localPosition = Vector3.zero;
            avatar.followingGameArt.transform.localRotation = Quaternion.identity;
        }

        avatar.rb.angularVelocity = Vector3.zero;
    }
}
