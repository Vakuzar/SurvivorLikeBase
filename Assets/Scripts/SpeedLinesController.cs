using UnityEngine;

public class SpeedLinesController : MonoBehaviour
{
    private enum ActivationMode
    {
        FloatVariable,
        BoolVariable
    }

    [SerializeField] private ActivationMode activationMode;
    [SerializeField] private FloatVariable intensityVariable;
    [SerializeField] private BoolVariable activationVariable;
    [SerializeField] private float activeIntensity = 1f;
    [SerializeField] private ParticleSystem speedLineParticles;
    [SerializeField] private ParticleSystemRenderer speedLineRenderer;
    [SerializeField] private Material speedLineMaterial;

    [SerializeField] private float activationThreshold = 0.2f;
    [SerializeField] private float minEmissionRate = 3f;
    [SerializeField] private float maxEmissionRate = 42f;
    [SerializeField] private float minLifetime = 0.28f;
    [SerializeField] private float maxLifetime = 0.65f;
    [SerializeField] private float minLineSpeed = 35f;
    [SerializeField] private float maxLineSpeed = 115f;
    [SerializeField] private float minLineSize = 0.04f;
    [SerializeField] private float maxLineSize = 0.12f;
    [SerializeField] private float minLengthScale = 5f;
    [SerializeField] private float maxLengthScale = 14f;
    [SerializeField] private float stretchVelocityScale = 0.08f;
    [SerializeField] private Vector3 spawnBox = new Vector3(18f, 10f, 6f);
    [SerializeField] private bool clearWhenIdle = true;

    private void Awake()
    {
        CacheReferences();
        ConfigureBaseSettings();
    }

    private void OnEnable()
    {
        CacheReferences();
        ConfigureBaseSettings();
        UpdateSpeedLines();
    }

    private void Update()
    {
        UpdateSpeedLines();
    }

    private void OnDisable()
    {
        if (speedLineParticles != null)
        {
            speedLineParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    private void OnValidate()
    {
        CacheReferences();
        ConfigureBaseSettings();
        UpdateSpeedLines();
    }

    private void CacheReferences()
    {
        if (speedLineParticles == null)
        {
            speedLineParticles = GetComponentInChildren<ParticleSystem>(true);
        }

        if (speedLineRenderer == null && speedLineParticles != null)
        {
            speedLineRenderer = speedLineParticles.GetComponent<ParticleSystemRenderer>();
        }
    }

    private void ConfigureBaseSettings()
    {
        if (speedLineParticles == null)
        {
            return;
        }

        var main = speedLineParticles.main;
        main.loop = true;
        main.playOnAwake = false;
        main.startSpeed = 0f;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.maxParticles = Mathf.Max(32, Mathf.RoundToInt(maxEmissionRate * maxLifetime * 2f));

        var shape = speedLineParticles.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = spawnBox;

        var velocity = speedLineParticles.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.Local;
        velocity.x = new ParticleSystem.MinMaxCurve(0f);
        velocity.y = new ParticleSystem.MinMaxCurve(0f);

        DisableUnusedModules();

        if (speedLineRenderer != null)
        {
            if (speedLineMaterial != null)
            {
                speedLineRenderer.sharedMaterial = speedLineMaterial;
            }

            speedLineRenderer.renderMode = ParticleSystemRenderMode.Stretch;
            speedLineRenderer.velocityScale = stretchVelocityScale;
            speedLineRenderer.maxParticleSize = 0.5f;
        }
    }

    private void DisableUnusedModules()
    {
        var colorOverLifetime = speedLineParticles.colorOverLifetime;
        colorOverLifetime.enabled = false;

        var colorBySpeed = speedLineParticles.colorBySpeed;
        colorBySpeed.enabled = false;

        var sizeOverLifetime = speedLineParticles.sizeOverLifetime;
        sizeOverLifetime.enabled = false;

        var sizeBySpeed = speedLineParticles.sizeBySpeed;
        sizeBySpeed.enabled = false;

        var rotationOverLifetime = speedLineParticles.rotationOverLifetime;
        rotationOverLifetime.enabled = false;

        var rotationBySpeed = speedLineParticles.rotationBySpeed;
        rotationBySpeed.enabled = false;

        var forceOverLifetime = speedLineParticles.forceOverLifetime;
        forceOverLifetime.enabled = false;

        var limitVelocityOverLifetime = speedLineParticles.limitVelocityOverLifetime;
        limitVelocityOverLifetime.enabled = false;

        var inheritVelocity = speedLineParticles.inheritVelocity;
        inheritVelocity.enabled = false;

        var noise = speedLineParticles.noise;
        noise.enabled = false;

        var collision = speedLineParticles.collision;
        collision.enabled = false;

        var trigger = speedLineParticles.trigger;
        trigger.enabled = false;

        var subEmitters = speedLineParticles.subEmitters;
        subEmitters.enabled = false;

        var textureSheetAnimation = speedLineParticles.textureSheetAnimation;
        textureSheetAnimation.enabled = false;

        var lights = speedLineParticles.lights;
        lights.enabled = false;

        var trails = speedLineParticles.trails;
        trails.enabled = false;

        var customData = speedLineParticles.customData;
        customData.enabled = false;
    }

    private void UpdateSpeedLines()
    {
        if (speedLineParticles == null)
        {
            return;
        }

        float value = GetActivationValue();
        float intensity = Mathf.InverseLerp(activationThreshold, 1f, value);
        bool active = value >= activationThreshold;

        var emission = speedLineParticles.emission;
        var main = speedLineParticles.main;
        var velocity = speedLineParticles.velocityOverLifetime;

        emission.enabled = active;

        if (speedLineRenderer != null)
        {
            speedLineRenderer.enabled = active;
            speedLineRenderer.lengthScale = Mathf.Lerp(minLengthScale, maxLengthScale, intensity);
        }

        if (!active)
        {
            if (Application.isPlaying && speedLineParticles.isPlaying)
            {
                speedLineParticles.Stop(true, clearWhenIdle
                    ? ParticleSystemStopBehavior.StopEmittingAndClear
                    : ParticleSystemStopBehavior.StopEmitting);
            }

            return;
        }

        emission.rateOverTime = Mathf.Lerp(minEmissionRate, maxEmissionRate, intensity);
        main.startLifetime = Mathf.Lerp(maxLifetime, minLifetime, intensity);
        main.startSize = Mathf.Lerp(minLineSize, maxLineSize, intensity);
        main.startColor = new Color(1f, 1f, 1f, Mathf.Lerp(0.25f, 0.85f, intensity));
        velocity.z = new ParticleSystem.MinMaxCurve(-Mathf.Lerp(minLineSpeed, maxLineSpeed, intensity));

        if (Application.isPlaying && !speedLineParticles.isPlaying)
        {
            speedLineParticles.Play(true);
        }
    }

    private float GetActivationValue()
    {
        if (activationMode == ActivationMode.BoolVariable)
        {
            return activationVariable != null && activationVariable.Value ? Mathf.Clamp01(activeIntensity) : 0f;
        }

        return intensityVariable != null ? Mathf.Clamp01(intensityVariable.Value) : 0f;
    }
}
