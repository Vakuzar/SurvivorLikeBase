using UnityEngine;
using System.Collections.Generic;

public class SpikeShooter : MonoBehaviour
{
    [Header("Setup")]
    [SerializeField] private GameObject spikePrefab;
    [SerializeField] private int amountOfSpikes = 14;
    [SerializeField] private GameobjectVariable target;
    [SerializeField] private float minActivationDistance = 210f;

    [Header("Timing")]
    [SerializeField] private float shootInterval = 5f;
    [SerializeField] private float restAmount = 2f;
    [SerializeField] private float flightDuration = 2f;

    [Header("Spike Orientation")]
    [SerializeField] private Vector3 spawnRotationOffset = new Vector3(0f, 0f, 0f);

    [Header("Debug")]
    [SerializeField] private float shootTimer;
    [SerializeField] private float restTimer;
    [SerializeField] private float flightTimer;
    [SerializeField] private ShooterState state;

    private CapsuleCollider capsuleCollider;
    private List<Spike> spikes = new List<Spike>();

    public enum ShooterState
    {
        Resting,
        WaitingToShoot,
        SpikesFlying
    }

    public Transform CurrentTargetTransform
    {
        get
        {
            if (target == null || target.Value == null)
            {
                return null;
            }

            return target.Value.transform;
        }
    }

    private void Awake()
    {
        capsuleCollider = GetComponent<CapsuleCollider>();
        if (capsuleCollider == null)
        {
            Debug.LogError("SpikeShooter requires a CapsuleCollider.");
            enabled = false;
            return;
        }

        InitializePool();
        PositionSpikes();

        state = ShooterState.Resting;
        restTimer = 0f;
        shootTimer = 0f;
        flightTimer = 0f;
    }

    private void InitializePool()
    {
        spikes.Clear();

        for (int i = 0; i < amountOfSpikes; i++)
        {
            GameObject obj = Instantiate(spikePrefab, transform);
            Spike spike = obj.GetComponent<Spike>();
            if (spike == null)
            {
                spike = obj.AddComponent<Spike>();
            }

            spike.Initialize(this);
            spikes.Add(spike);
        }
    }

    private void Update()
    {
        float dt = Time.deltaTime;

        switch (state)
        {
            case ShooterState.Resting:
                restTimer += dt;
                if (restTimer >= restAmount)
                {
                    restTimer = 0f;
                    shootTimer = 0f;
                    state = ShooterState.WaitingToShoot;
                }
                break;

            case ShooterState.WaitingToShoot:
                shootTimer += dt;

                if (shootTimer >= shootInterval && TargetIsClose())
                {
                    shootTimer = 0f;
                    ShootAll();
                }
                break;

            case ShooterState.SpikesFlying:
                flightTimer += dt;
                if (flightTimer >= flightDuration)
                {
                    flightTimer = 0f;
                    ResetAllSpikes();
                }
                break;
        }
    }

    private bool TargetIsClose()
    {
        Transform targetTransform = CurrentTargetTransform;
        if (targetTransform == null)
        {
            return true;
        }

        float dist = Vector3.Distance(targetTransform.position, transform.position);
        return dist <= minActivationDistance;
    }

    private void ShootAll()
    {
        for (int i = 0; i < spikes.Count; i++)
        {
            spikes[i].Shoot();
        }

        state = ShooterState.SpikesFlying;
        flightTimer = 0f;
    }

    private void ResetAllSpikes()
    {
        for (int i = 0; i < spikes.Count; i++)
        {
            spikes[i].ResetState();
        }

        PositionSpikes();

        state = ShooterState.Resting;
        restTimer = 0f;
    }

    private void PositionSpikes()
    {
        float height = capsuleCollider.height;
        float radius = capsuleCollider.radius;
        Vector3 center = capsuleCollider.center;

        float cylinderHeight = Mathf.Max(0f, height - 2f * radius);

        float cylinderArea = 2f * Mathf.PI * radius * cylinderHeight;
        float capsArea = 4f * Mathf.PI * radius * radius;
        float totalArea = cylinderArea + capsArea;
        float areaPerSpike = totalArea / amountOfSpikes;

        Vector3 axisLocal =
            capsuleCollider.direction == 0 ? Vector3.right :
            capsuleCollider.direction == 2 ? Vector3.forward :
            Vector3.up;

        Vector3 arbitrary = Mathf.Abs(Vector3.Dot(axisLocal, Vector3.up)) > 0.9f
            ? Vector3.right
            : Vector3.up;
        Vector3 tangent1 = Vector3.Cross(axisLocal, arbitrary).normalized;
        Vector3 tangent2 = Vector3.Cross(axisLocal, tangent1).normalized;

        Vector3 cylStart = center - axisLocal * (cylinderHeight * 0.5f);
        Vector3 topHem = center + axisLocal * (cylinderHeight * 0.5f);
        Vector3 botHem = center - axisLocal * (cylinderHeight * 0.5f);

        float golden = Mathf.PI * (3f - Mathf.Sqrt(5f));

        for (int i = 0; i < amountOfSpikes; i++)
        {
            float areaPos = areaPerSpike * (i + 0.5f);
            float theta = i * golden;

            Vector3 normal;
            Vector3 posLocal;

            if (areaPos < cylinderArea && cylinderHeight > 0f)
            {
                float t = areaPos / cylinderArea;
                float h = t * cylinderHeight;
                Vector3 axisPoint = cylStart + axisLocal * h;

                Vector3 radial = (Mathf.Cos(theta) * tangent1 + Mathf.Sin(theta) * tangent2).normalized;
                normal = radial;
                posLocal = axisPoint + radial * radius;
            }
            else
            {
                float capsStart = Mathf.Max(0f, areaPos - cylinderArea);
                float hemiArea = 2f * Mathf.PI * radius * radius;
                bool top = capsStart >= hemiArea;
                float hemiPos = top ? capsStart - hemiArea : capsStart;

                float u = Mathf.Clamp01(hemiPos / hemiArea);
                float cosPhi = 1f - u;
                float sinPhi = Mathf.Sqrt(Mathf.Max(0f, 1f - cosPhi * cosPhi));

                Vector3 axisDir = top ? axisLocal : -axisLocal;
                Vector3 ring = (Mathf.Cos(theta) * tangent1 + Mathf.Sin(theta) * tangent2).normalized;

                normal = (cosPhi * axisDir + sinPhi * ring).normalized;

                Vector3 hemCenter = top ? topHem : botHem;
                posLocal = hemCenter + normal * radius;
            }

            Spike spike = spikes[i];

            Transform tr = spike.transform;
            tr.SetParent(transform, false);
            tr.localPosition = posLocal;

            Quaternion baseRotation = Quaternion.LookRotation(normal, axisLocal);
            Quaternion offsetRotation = Quaternion.Euler(spawnRotationOffset);
            tr.localRotation = baseRotation * offsetRotation;

            spike.OnPlacedOnShooter();
        }
    }
}
