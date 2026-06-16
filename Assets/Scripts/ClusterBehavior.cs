using DG.Tweening;
using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(Collider))]
public class ClusterBehavior : MonoBehaviour
{
    [Header("Visuals")]
    [SerializeField] Transform visualRoot;
    [SerializeField] Renderer[] renderers;
    [SerializeField] float rotationSpeed = 120f;
    [SerializeField] float bobHeight = 0.25f;
    [SerializeField] float bobFrequency = 2f;

    [Header("Hitstop Shake")]
    [SerializeField] float hitShakeDuration = 0.1f;
    [SerializeField] float hitShakeStrengthMultiplier = 0.042f;
    [SerializeField] float hitShakeMinDistance = 1f;
    [SerializeField] float hitShakeMaxDistance = 350f;
    [SerializeField] float hitShakePunchScaleMultiplier = 0.035f;
    [SerializeField] float hitShakeRotationDegrees = 4f;
    [SerializeField] int hitShakeVibrato = 18;
    [SerializeField] float hitShakeRandomness = 75f;

    [Header("Preset")]
    [SerializeField] ClusterPreset preset;
    [SerializeField] IntVariable playerExperience;
    [SerializeField] GameobjectVariable playerGameObjectVariable;

    [Header("Pop")]
    [SerializeField] EXPChunkBehavior expChunkPrefab;
    [SerializeField] float chunkSpawnJitter = 1.5f;
    [SerializeField] float maxChunkCollectionStagger = 0.12f;

    [Header("Events")]
    [SerializeField] GameEvent onClusterBroken;
    [SerializeField] UnityEvent onBrokenUnityEvent;

    ClusterHealthComponent clusterHealth;
    Collider[] colliders;
    MaterialPropertyBlock materialProperties;
    bool popped;
    Vector3 visualStartLocalPosition;
    Vector3 visualStartLocalScale;
    Vector3 rootStartPosition;
    bool hasVisualStartLocalPosition;
    bool hasVisualStartLocalScale;
    float bobOffset;
    SphereCollider sphereCollider;
    float sphereColliderStartRadius;
    bool hasSphereColliderStartRadius;
    Tween hitShakeTween;
    Vector3 hitShakeOffset;

    void Awake()
    {
        Initialize();
    }

    public void Initialize(ClusterPreset newPreset = null)
    {
        StopAllCoroutines();
        if (hitShakeTween != null && hitShakeTween.IsActive())
            hitShakeTween.Kill();

        hitShakeTween = null;
        hitShakeOffset = Vector3.zero;
        popped = false;

        if (visualRoot == null && transform.childCount > 0)
            visualRoot = transform.GetChild(0);

        if (renderers == null || renderers.Length == 0)
            renderers = GetComponentsInChildren<Renderer>(true);

        if (colliders == null || colliders.Length == 0)
            colliders = GetComponentsInChildren<Collider>(true);

        if (clusterHealth == null)
            clusterHealth = GetComponent<ClusterHealthComponent>();

        if (sphereCollider == null)
            sphereCollider = GetComponent<SphereCollider>();

        rootStartPosition = transform.position;

        if (visualRoot != null && !hasVisualStartLocalPosition)
        {
            visualStartLocalPosition = visualRoot.localPosition;
            hasVisualStartLocalPosition = true;
        }

        if (visualRoot != null && !hasVisualStartLocalScale)
        {
            visualStartLocalScale = visualRoot.localScale;
            hasVisualStartLocalScale = true;
        }

        if (sphereCollider != null && !hasSphereColliderStartRadius)
        {
            sphereColliderStartRadius = sphereCollider.radius;
            hasSphereColliderStartRadius = true;
        }

        if (visualRoot != null)
        {
            visualRoot.localPosition = visualStartLocalPosition;
            visualRoot.localScale = visualStartLocalScale;
        }

        SetVisualsActive(true);
        SetCollidersEnabled(true);

        if (newPreset != null)
            preset = newPreset;

        ApplyPreset(preset);
        clusterHealth?.Initialize(preset);

        bobOffset = Random.Range(0f, Mathf.PI * 2f);
    }

    void Update()
    {
        if (popped)
            return;

        if (visualRoot != null)
        {
            visualRoot.Rotate(rotationSpeed * Time.deltaTime * Vector3.up, Space.World);
            visualRoot.localPosition = visualStartLocalPosition + GetBobOffset() + hitShakeOffset;
            return;
        }

        transform.Rotate(rotationSpeed * Time.deltaTime * Vector3.up, Space.World);
        transform.position = rootStartPosition + GetBobOffset() + hitShakeOffset;
    }

    public void ShakeVisuals(float damage)
    {
        if (hitShakeTween != null && hitShakeTween.IsActive())
            hitShakeTween.Kill();

        hitShakeOffset = Vector3.zero;

        Transform punchTarget = visualRoot != null ? visualRoot : transform;
        float strength = GetHitShakeStrength(damage);
        float duration = Mathf.Max(0.03f, hitShakeDuration);
        float punchScale = Mathf.Clamp(strength * hitShakePunchScaleMultiplier, 0.035f, 0.35f);
        float punchRotation = Mathf.Clamp(strength * hitShakeRotationDegrees, 2f, 22f);
        Vector3 punchRotationVector = new Vector3(
            Random.Range(-punchRotation, punchRotation),
            Random.Range(-punchRotation, punchRotation),
            Random.Range(-punchRotation, punchRotation));

        hitShakeTween = DOTween.Sequence()
            .SetLink(gameObject)
            .Join(DOTween.Shake(
                () => hitShakeOffset,
                offset => hitShakeOffset = offset,
                duration,
                new Vector3(strength, strength, 0f),
                hitShakeVibrato,
                hitShakeRandomness,
                true).SetEase(Ease.OutQuad))
            .Join(punchTarget.DOPunchScale(Vector3.one * punchScale, duration * 0.75f, 8, 0.65f))
            .Join(punchTarget.DOPunchRotation(punchRotationVector, duration * 0.85f, 8, 0.65f))
            .OnKill(() => hitShakeOffset = Vector3.zero)
            .OnComplete(() =>
            {
                hitShakeOffset = Vector3.zero;
                hitShakeTween = null;
            });
    }

    public void ApplyPreset(ClusterPreset newPreset)
    {
        if (newPreset != null)
            preset = newPreset;

        if (preset == null)
            return;

        if (renderers == null || renderers.Length == 0)
            renderers = GetComponentsInChildren<Renderer>(true);

        foreach (Renderer clusterRenderer in renderers)
        {
            if (clusterRenderer == null) continue;

            if (preset.Material != null)
                clusterRenderer.sharedMaterial = preset.Material;
        }

        ApplyPresetScale();
        SetHeat01(0f);
    }

    public void SetHeat01(float heat01)
    {
        if (preset == null)
            return;

        if (renderers == null || renderers.Length == 0)
            renderers = GetComponentsInChildren<Renderer>(true);

        if (materialProperties == null)
            materialProperties = new MaterialPropertyBlock();

        float heat = Mathf.Clamp01(heat01);
        Color heatedColor = Color.Lerp(preset.BaseColor, preset.MaxEmissionColor, heat * 0.35f);
        Color emissionColor = preset.MaxEmissionColor * heat;

        foreach (Renderer clusterRenderer in renderers)
        {
            if (clusterRenderer == null) continue;

            clusterRenderer.GetPropertyBlock(materialProperties);
            materialProperties.SetColor("_BaseColor", heatedColor);
            materialProperties.SetColor("_Color", heatedColor);
            materialProperties.SetColor("_EmissionColor", emissionColor);
            clusterRenderer.SetPropertyBlock(materialProperties);
        }
    }

    public void BreakCluster()
    {
        PopCluster(preset);
    }

    public void PopCluster(ClusterPreset poppedPreset)
    {
        if (popped) return;

        popped = true;

        if (poppedPreset != null)
            preset = poppedPreset;

        SetVisualsActive(false);
        SpawnExpChunks();
        SetCollidersEnabled(false);

        onClusterBroken?.Raise();
        onBrokenUnityEvent?.Invoke();

        gameObject.SetActive(false);
    }

    void SetVisualsActive(bool active)
    {
        if (visualRoot != null)
        {
            visualRoot.gameObject.SetActive(active);
            return;
        }

        if (renderers == null)
            return;

        foreach (Renderer clusterRenderer in renderers)
        {
            if (clusterRenderer != null)
                clusterRenderer.enabled = active;
        }
    }

    void SetCollidersEnabled(bool enabled)
    {
        if (colliders == null)
            return;

        foreach (Collider clusterCollider in colliders)
        {
            if (clusterCollider != null)
                clusterCollider.enabled = enabled;
        }
    }

    void SpawnExpChunks()
    {
        if (expChunkPrefab == null || preset == null)
            return;

        int chunkCount = Mathf.Max(1, preset.ExpChunkCount);
        int totalExperience = Mathf.RoundToInt(preset.ExperienceReward);
        int baseExperience = totalExperience / chunkCount;
        int remainder = totalExperience % chunkCount;

        for (int i = 0; i < chunkCount; i++)
        {
            EXPChunkBehavior chunk = Instantiate(expChunkPrefab);
            int chunkExperience = baseExperience + (i < remainder ? 1 : 0);
            Vector3 spawnOffset = Random.insideUnitSphere * chunkSpawnJitter;
            float arrivalStagger = chunkCount > 1 ? Mathf.Lerp(0f, maxChunkCollectionStagger, i / (float)(chunkCount - 1)) : 0f;
            chunk.Launch(transform.position + spawnOffset, chunkExperience, preset, playerGameObjectVariable, playerExperience, arrivalStagger);
        }
    }

    float GetHitShakeStrength(float damage)
    {
        Transform shakeTarget = visualRoot != null ? visualRoot : transform;
        Camera cam = Camera.main;
        float distance = cam != null ? Vector3.Distance(cam.transform.position, shakeTarget.position) : hitShakeMinDistance;
        float distanceRange = Mathf.Max(0.01f, hitShakeMaxDistance - hitShakeMinDistance);
        float distance01 = Mathf.Clamp01((distance - hitShakeMinDistance) / distanceRange);

        return damage * hitShakeStrengthMultiplier * (1f + distance01);
    }

    Vector3 GetBobOffset()
    {
        return Vector3.up * Mathf.Sin((Time.time * bobFrequency) + bobOffset) * bobHeight;
    }

    void ApplyPresetScale()
    {
        if (preset == null)
            return;

        if (visualRoot == null && transform.childCount > 0)
            visualRoot = transform.GetChild(0);

        if (visualRoot != null && !hasVisualStartLocalScale)
        {
            visualStartLocalScale = visualRoot.localScale;
            hasVisualStartLocalScale = true;
        }

        if (sphereCollider == null)
            sphereCollider = GetComponent<SphereCollider>();

        if (sphereCollider != null && !hasSphereColliderStartRadius)
        {
            sphereColliderStartRadius = sphereCollider.radius;
            hasSphereColliderStartRadius = true;
        }

        if (visualRoot != null)
            visualRoot.localScale = visualStartLocalScale * preset.VisualScale;

        if (sphereCollider != null && hasSphereColliderStartRadius)
            sphereCollider.radius = sphereColliderStartRadius * preset.VisualScale;
    }
}
