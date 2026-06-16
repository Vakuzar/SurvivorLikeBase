using System;
using UnityEngine;

public class AimAtPlayer : MonoBehaviour
{
    [SerializeField] private GameobjectVariable player; // assuming this exposes .Value as GameObject

    [SerializeField] private float turnSpeedDegPerSec = 360f; // tweakable
    [SerializeField] private float idleDotThreshold = 0.9995f; // ~1.7°; skip tiny rotations
    //[SerializeField] private float maxAimingDistance = 60f;    // optional gate

    private Transform _self;
    private Transform _playerT;

    private static readonly Vector3 Up = Vector3.up;

    private void Awake()
    {
        _self = transform;
    }

    private void OnEnable()
    {
        _playerT = player != null && player.Value != null ? player.Value.transform : null;
    }

    private void Start()
    {
        InvokeRepeating("UpdateRotation", 0f, 0.1f);
    }

    private void UpdateRotation()
    {
        if (_playerT == null) return;

        // Optional cheap distance gate:
        // Vector3 d = _playerT.position - _self.position;
        // if (d.sqrMagnitude > maxAimingDistance * maxAimingDistance) return;

        // Horizontal direction only
        Vector3 direction = Vector3.ProjectOnPlane(_playerT.position - _self.position, Up);
        if (direction.sqrMagnitude < 1e-6f) return; // no work if basically on top

        // Skip if almost facing target (dot ≈ 1 means small angle)
        Vector3 fwd = _self.forward;
        float dot = Vector3.Dot(fwd, direction.normalized);
        if (dot >= idleDotThreshold) return;

        // Cheaper than Slerp for this: constant angular speed, fewer ops
        Quaternion target = Quaternion.LookRotation(direction, Up);
        _self.rotation = Quaternion.RotateTowards(
            _self.rotation,
            target,
            turnSpeedDegPerSec * Time.deltaTime
        );
    }
}