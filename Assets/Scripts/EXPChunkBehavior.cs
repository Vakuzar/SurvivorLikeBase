using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class EXPChunkBehavior : MonoBehaviour
{
    [SerializeField] Renderer chunkRenderer;
    [SerializeField] IntVariable playerExperience;
    [SerializeField] GameobjectVariable playerGameObjectVariable;

    [Header("Burst")]
    [SerializeField] float minBurstDistance = 24f;
    [SerializeField] float maxBurstDistance = 46f;
    [SerializeField] float upwardBias = 0.45f;

    [Header("Vacuum")]
    [SerializeField] float sequenceDuration = 1f;
    [SerializeField] float vacuumStartPercent = 0.35f;
    [SerializeField] float curveHeight = 14f;
    [SerializeField] float curveSideways = 10f;

    [Header("Visuals")]
    [SerializeField] float spinSpeed = 1080f;

    [Header("Arrival Punch")]
    [SerializeField] AudioSource arrivalAudioSource;
    [SerializeField] AudioClip arrivalAudioClip;
    [SerializeField] GameEvent onChunkArrived;
    [SerializeField] UnityEvent onArrivedUnityEvent;
    [SerializeField] float arrivalPunchDuration = 0.08f;
    [SerializeField] float arrivalPunchScale = 1.35f;
    [SerializeField] float arrivalFlashMultiplier = 1.8f;

    MaterialPropertyBlock materialProperties;
    TrailRenderer trailRenderer;
    int expValue;
    float collectionStagger;
    Vector3 baseLocalScale = Vector3.one;
    ClusterPreset activePreset;

    void Awake()
    {
        if (chunkRenderer == null)
            chunkRenderer = GetComponentInChildren<Renderer>();

        trailRenderer = GetComponent<TrailRenderer>();

        if (trailRenderer == null)
            trailRenderer = gameObject.AddComponent<TrailRenderer>();

        trailRenderer.time = 0.28f;
        trailRenderer.startWidth = 0.8f;
        trailRenderer.endWidth = 0f;
        trailRenderer.emitting = false;
        baseLocalScale = transform.localScale;
    }

    public void Launch(Vector3 origin, int chunkExpValue, ClusterPreset preset, GameobjectVariable playerReference, IntVariable experienceTarget, float arrivalStagger = 0f)
    {
        StopAllCoroutines();

        expValue = Mathf.Max(0, chunkExpValue);
        collectionStagger = Mathf.Max(0f, arrivalStagger);
        activePreset = preset;
        transform.position = origin;
        transform.localScale = baseLocalScale;
        trailRenderer.Clear();
        trailRenderer.emitting = true;

        if (playerReference != null)
            playerGameObjectVariable = playerReference;

        if (experienceTarget != null)
            playerExperience = experienceTarget;

        ApplyPresetVisuals(preset);
        StartCoroutine(LaunchRoutine());
    }

    IEnumerator LaunchRoutine()
    {
        Vector3 burstDirection = Random.onUnitSphere;
        burstDirection.y = Mathf.Abs(burstDirection.y) + upwardBias;
        burstDirection.Normalize();

        Vector3 startPosition = transform.position;
        Vector3 burstPoint = startPosition + burstDirection * Random.Range(minBurstDistance, maxBurstDistance);
        Vector3 sideDirection = Vector3.Cross(burstDirection, Random.onUnitSphere).normalized;

        if (sideDirection == Vector3.zero)
            sideDirection = Vector3.right;

        Vector3 sidePoint = burstPoint + sideDirection * Random.Range(-curveSideways, curveSideways);
        Vector3 outwardControl = burstPoint + burstDirection * minBurstDistance * 0.35f + Vector3.up * curveHeight;
        float elapsed = 0f;
        Vector3 spinAxis = Random.onUnitSphere;
        float duration = Mathf.Max(0.05f, sequenceDuration + collectionStagger);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float deltaTime = Time.deltaTime;
            float sequence01 = Mathf.Clamp01(elapsed / duration);
            float vacuum01 = Mathf.InverseLerp(vacuumStartPercent, 1f, sequence01);
            Vector3 nextPosition;

            if (sequence01 < vacuumStartPercent)
            {
                float burst01 = Mathf.Clamp01(sequence01 / Mathf.Max(0.01f, vacuumStartPercent));
                nextPosition = Vector3.Lerp(startPosition, burstPoint, EaseOutCubic(burst01));
                nextPosition += Vector3.up * Mathf.Sin(burst01 * Mathf.PI) * curveHeight * 0.25f;
            }
            else
            {
                Vector3 playerPosition = GetPlayerPosition();
                Vector3 controlB = Vector3.Lerp(sidePoint, playerPosition, 0.55f) + Vector3.up * curveHeight * (1f - vacuum01);
                nextPosition = CubicBezier(burstPoint, outwardControl, controlB, playerPosition, EaseInCubic(vacuum01));
            }

            transform.position = nextPosition;
            transform.Rotate(spinAxis, spinSpeed * deltaTime, Space.World);
            transform.localScale = Vector3.Lerp(baseLocalScale, baseLocalScale * 0.4f, vacuum01);

            yield return null;
        }

        transform.position = GetPlayerPosition();

        if (playerExperience != null && expValue > 0)
            playerExperience.Increment(expValue);

        PlayArrivalPunch();
        yield return ArrivalPunchRoutine();

        Destroy(gameObject);
    }

    Vector3 GetPlayerPosition()
    {
        if (playerGameObjectVariable != null && playerGameObjectVariable.Value != null)
            return playerGameObjectVariable.Value.transform.position;

        return transform.position;
    }

    float EaseOutCubic(float t)
    {
        t = Mathf.Clamp01(t);
        float inverseT = 1f - t;
        return 1f - inverseT * inverseT * inverseT;
    }

    float EaseInCubic(float t)
    {
        t = Mathf.Clamp01(t);
        return t * t * t;
    }

    void PlayArrivalPunch()
    {
        if (arrivalAudioClip != null)
        {
            bool sourceWillBeDestroyedWithChunk = arrivalAudioSource != null && arrivalAudioSource.transform.IsChildOf(transform);

            if (arrivalAudioSource != null && !sourceWillBeDestroyedWithChunk)
                arrivalAudioSource.PlayOneShot(arrivalAudioClip);
            else
                AudioSource.PlayClipAtPoint(arrivalAudioClip, transform.position);
        }

        onChunkArrived?.Raise();
        onArrivedUnityEvent?.Invoke();
    }

    IEnumerator ArrivalPunchRoutine()
    {
        if (trailRenderer != null)
            trailRenderer.emitting = false;

        if (arrivalPunchDuration <= 0f || chunkRenderer == null)
            yield break;

        float elapsed = 0f;
        Vector3 startScale = transform.localScale;
        Vector3 peakScale = baseLocalScale * arrivalPunchScale;

        while (elapsed < arrivalPunchDuration)
        {
            elapsed += Time.deltaTime;
            float punch01 = Mathf.Clamp01(elapsed / arrivalPunchDuration);
            float punch = Mathf.Sin(punch01 * Mathf.PI);

            transform.position = GetPlayerPosition();
            transform.localScale = Vector3.Lerp(startScale, peakScale, punch);
            ApplyChunkEmission(activePreset, Mathf.Lerp(1f, arrivalFlashMultiplier, punch));

            yield return null;
        }
    }

    Vector3 CubicBezier(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t)
    {
        float inverseT = 1f - t;
        return inverseT * inverseT * inverseT * a
               + 3f * inverseT * inverseT * t * b
               + 3f * inverseT * t * t * c
               + t * t * t * d;
    }

    void ApplyPresetVisuals(ClusterPreset preset)
    {
        if (chunkRenderer == null)
            return;

        if (preset != null && preset.Material != null)
            chunkRenderer.sharedMaterial = preset.Material;

        ApplyTrailVisuals(preset);

        if (preset == null)
            return;

        ApplyChunkEmission(preset, 1f);
    }

    void ApplyTrailVisuals(ClusterPreset preset)
    {
        if (trailRenderer != null)
        {
            float tier01 = preset != null ? Mathf.Clamp01((int)preset.Tier / 3f) : 0f;

            if (preset != null && preset.Material != null)
                trailRenderer.material = preset.Material;

            trailRenderer.time = Mathf.Lerp(0.18f, 0.48f, tier01);
            trailRenderer.startWidth = Mathf.Lerp(0.45f, 0.95f, tier01);
            trailRenderer.endWidth = 0f;
            Color startColor = preset != null ? preset.MaxEmissionColor * Mathf.Lerp(0.65f, 1.35f, tier01) : Color.white;
            startColor.a = 1f;
            trailRenderer.startColor = startColor;
            trailRenderer.endColor = preset != null ? new Color(preset.BaseColor.r, preset.BaseColor.g, preset.BaseColor.b, 0f) : Color.clear;
        }
    }

    void ApplyChunkEmission(ClusterPreset preset, float emissionMultiplier)
    {
        if (chunkRenderer == null || preset == null)
            return;

        if (materialProperties == null)
            materialProperties = new MaterialPropertyBlock();

        chunkRenderer.GetPropertyBlock(materialProperties);
        materialProperties.SetColor("_BaseColor", preset.BaseColor);
        materialProperties.SetColor("_Color", preset.BaseColor);
        materialProperties.SetColor("_EmissionColor", preset.MaxEmissionColor * Mathf.Max(0f, emissionMultiplier));
        chunkRenderer.SetPropertyBlock(materialProperties);
    }
}
