using UnityEngine;

public class PulseHeatRadiationEffect : MonoBehaviour
{
    [SerializeField] private PulseDamager pulseDamager;
    [SerializeField] private ParticleSystem heatParticles;
    [SerializeField] private ParticleSystemRenderer heatRenderer;
    [SerializeField] private Material heatMaterial;

    [SerializeField] private int particlesPerPulse = 36;
    [SerializeField] private int coreParticlesPerPulse = 8;
    [SerializeField] private float radiusScale = 1f;
    [SerializeField] private float travelTimeScale = 0.1f;
    [SerializeField] private float minTravelTime = 0.06f;
    [SerializeField] private float maxTravelTime = 0.16f;
    [SerializeField] private float lingerTimeScale = 0.14f;
    [SerializeField] private float minLingerTime = 0.1f;
    [SerializeField] private float maxLingerTime = 0.22f;
    [SerializeField, Range(0f, 1f)] private float startingRadiusMin = 0.35f;
    [SerializeField, Range(0f, 1f)] private float startingRadiusMax = 0.95f;
    [SerializeField, Range(0f, 1f)] private float coreRadiusScale = 0.08f;
    [SerializeField] private float coreSizeMultiplier = 1.65f;
    [SerializeField] private float particleSizePerRadius = 0.13f;
    [SerializeField] private float minParticleSize = 6f;
    [SerializeField] private float maxParticleSize = 14f;
    [SerializeField] private float directionRandomness = 0.08f;
    [SerializeField, Range(0f, 1f)] private float forwardBias = 0.38f;
    [SerializeField, Range(0f, 1f)] private float rearwardFade = 0.45f;
    [SerializeField] private Color heatColor = new Color(1f, 0.72f, 0.38f, 0.55f);
    [SerializeField] private Color coreHeatColor = new Color(1f, 0.88f, 0.55f, 0.7f);

    private PulseDamager subscribedPulseDamager;

    private void Awake()
    {
        CacheReferences();
        ConfigureParticleSystem();
    }

    private void OnEnable()
    {
        CacheReferences();
        ConfigureParticleSystem();
        SubscribeToPulseDamager();

        if (Application.isPlaying && heatParticles != null)
        {
            heatParticles.Play(true);
        }
    }

    private void OnDisable()
    {
        UnsubscribeFromPulseDamager();

        if (heatParticles != null)
        {
            heatParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    private void OnValidate()
    {
        CacheReferences();
        ConfigureParticleSystem();
    }

    private void CacheReferences()
    {
        if (pulseDamager == null)
        {
            pulseDamager = GetComponentInParent<PulseDamager>(true);
        }

        if (heatParticles == null)
        {
            heatParticles = GetComponentInChildren<ParticleSystem>(true);
        }

        if (heatRenderer == null && heatParticles != null)
        {
            heatRenderer = heatParticles.GetComponent<ParticleSystemRenderer>();
        }
    }

    private void ConfigureParticleSystem()
    {
        if (heatParticles == null)
        {
            return;
        }

        int maxParticles = Mathf.Max(1, (particlesPerPulse + coreParticlesPerPulse) * 2);

        var main = heatParticles.main;
        main.loop = false;
        main.playOnAwake = false;
        main.startSpeed = 0f;
        main.startLifetime = GetParticleLifetime();
        main.startSize = GetParticleSize();
        main.startColor = heatColor;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.maxParticles = maxParticles;

        var emission = heatParticles.emission;
        emission.enabled = false;

        var shape = heatParticles.shape;
        shape.enabled = false;

        var velocityOverLifetime = heatParticles.velocityOverLifetime;
        velocityOverLifetime.enabled = false;

        var colorOverLifetime = heatParticles.colorOverLifetime;
        colorOverLifetime.enabled = true;
        colorOverLifetime.color = BuildHeatFadeGradient();

        var sizeOverLifetime = heatParticles.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.65f),
            new Keyframe(0.18f, 1.15f),
            new Keyframe(0.7f, 0.8f),
            new Keyframe(1f, 0.05f)));

        var noise = heatParticles.noise;
        noise.enabled = false;

        DisableUnusedParticleModules();

        var lights = heatParticles.lights;
        lights.enabled = false;

        var trails = heatParticles.trails;
        trails.enabled = false;

        if (heatRenderer != null)
        {
            heatRenderer.enabled = true;

            if (heatMaterial != null)
            {
                heatRenderer.sharedMaterial = heatMaterial;
            }

            heatRenderer.renderMode = ParticleSystemRenderMode.Billboard;
            heatRenderer.maxParticleSize = 0.65f;
            heatRenderer.sortingFudge = 0.05f;
        }
    }

    private void DisableUnusedParticleModules()
    {
        var colorBySpeed = heatParticles.colorBySpeed;
        colorBySpeed.enabled = false;

        var sizeBySpeed = heatParticles.sizeBySpeed;
        sizeBySpeed.enabled = false;

        var rotationOverLifetime = heatParticles.rotationOverLifetime;
        rotationOverLifetime.enabled = false;

        var rotationBySpeed = heatParticles.rotationBySpeed;
        rotationBySpeed.enabled = false;

        var forceOverLifetime = heatParticles.forceOverLifetime;
        forceOverLifetime.enabled = false;

        var limitVelocityOverLifetime = heatParticles.limitVelocityOverLifetime;
        limitVelocityOverLifetime.enabled = false;

        var inheritVelocity = heatParticles.inheritVelocity;
        inheritVelocity.enabled = false;

        var collision = heatParticles.collision;
        collision.enabled = false;

        var trigger = heatParticles.trigger;
        trigger.enabled = false;

        var subEmitters = heatParticles.subEmitters;
        subEmitters.enabled = false;

        var textureSheetAnimation = heatParticles.textureSheetAnimation;
        textureSheetAnimation.enabled = false;

        var customData = heatParticles.customData;
        customData.enabled = false;
    }

    private ParticleSystem.MinMaxGradient BuildHeatFadeGradient()
    {
        Gradient gradient = new Gradient();
        gradient.colorKeys = new[]
        {
            new GradientColorKey(Color.white, 0f),
            new GradientColorKey(Color.white, 1f)
        };
        gradient.alphaKeys = new[]
        {
            new GradientAlphaKey(0f, 0f),
            new GradientAlphaKey(1f, 0.08f),
            new GradientAlphaKey(0.75f, 0.45f),
            new GradientAlphaKey(0.2f, 0.85f),
            new GradientAlphaKey(0f, 1f)
        };

        return new ParticleSystem.MinMaxGradient(gradient);
    }

    private void SubscribeToPulseDamager()
    {
        UnsubscribeFromPulseDamager();

        if (pulseDamager == null)
        {
            return;
        }

        pulseDamager.PulseApplied += EmitPulse;
        subscribedPulseDamager = pulseDamager;
    }

    private void UnsubscribeFromPulseDamager()
    {
        if (subscribedPulseDamager == null)
        {
            return;
        }

        subscribedPulseDamager.PulseApplied -= EmitPulse;
        subscribedPulseDamager = null;
    }

    private void EmitPulse()
    {
        if (heatParticles == null)
        {
            return;
        }

        if (!heatParticles.isPlaying)
        {
            heatParticles.Play(true);
        }

        float travelTime = GetTravelTime();
        float lifetime = GetParticleLifetime();
        float radius = Mathf.Max(0.01f, GetPulseRadius() * radiusScale);
        float particleSize = GetParticleSize();
        float startMin = Mathf.Clamp01(Mathf.Min(startingRadiusMin, startingRadiusMax));
        float startMax = Mathf.Clamp01(Mathf.Max(startingRadiusMin, startingRadiusMax));

        EmitHeatShell(Mathf.Max(1, particlesPerPulse), startMin, startMax, lifetime, travelTime, radius, particleSize, heatColor);
        EmitHeatShell(
            Mathf.Max(0, coreParticlesPerPulse),
            0f,
            Mathf.Clamp01(coreRadiusScale),
            Mathf.Min(lifetime, travelTime + minLingerTime),
            travelTime,
            radius,
            particleSize * coreSizeMultiplier,
            coreHeatColor);
    }

    private void EmitHeatShell(
        int particleCount,
        float startMin,
        float startMax,
        float lifetime,
        float travelTime,
        float radius,
        float particleSize,
        Color color)
    {
        ParticleSystem.EmitParams emitParams = new ParticleSystem.EmitParams
        {
            startLifetime = lifetime,
            startColor = color
        };

        for (int i = 0; i < particleCount; i++)
        {
            Vector3 direction = GetSphereDirection(i, particleCount);
            direction = Vector3.Slerp(direction, Random.onUnitSphere, directionRandomness).normalized;
            direction = ApplyForwardBias(direction);

            float rearwardAmount = Mathf.Clamp01(-direction.z);
            Color particleColor = color;
            particleColor.a *= Mathf.Lerp(1f, rearwardFade, rearwardAmount);

            float startRadius = radius * Random.Range(startMin, startMax);
            float remainingRadius = Mathf.Max(0.01f, radius - startRadius);

            emitParams.position = direction * startRadius;
            emitParams.velocity = direction * (remainingRadius / travelTime);
            emitParams.startSize = particleSize * Random.Range(0.75f, 1.25f);
            emitParams.startColor = particleColor;
            heatParticles.Emit(emitParams, 1);
        }
    }

    private Vector3 ApplyForwardBias(Vector3 direction)
    {
        if (forwardBias <= 0f)
        {
            return direction;
        }

        float rearwardAmount = Mathf.Clamp01(-direction.z);
        float bias = Mathf.Lerp(forwardBias * 0.35f, forwardBias, rearwardAmount);
        return Vector3.Slerp(direction, Vector3.forward, bias).normalized;
    }

    private float GetPulseInterval()
    {
        return pulseDamager != null ? pulseDamager.PulseInterval : 1f;
    }

    private float GetPulseRadius()
    {
        return pulseDamager != null ? pulseDamager.DamageRadius : 5f;
    }

    private float GetTravelTime()
    {
        return Mathf.Clamp(GetPulseInterval() * travelTimeScale, minTravelTime, maxTravelTime);
    }

    private float GetParticleLifetime()
    {
        float lingerTime = Mathf.Clamp(GetPulseInterval() * lingerTimeScale, minLingerTime, maxLingerTime);
        return GetTravelTime() + lingerTime;
    }

    private float GetParticleSize()
    {
        return Mathf.Clamp(GetPulseRadius() * particleSizePerRadius, minParticleSize, maxParticleSize);
    }

    private static Vector3 GetSphereDirection(int index, int count)
    {
        if (count <= 1)
        {
            return Vector3.up;
        }

        float offset = 2f / count;
        float y = (index * offset) - 1f + (offset * 0.5f);
        float radius = Mathf.Sqrt(1f - (y * y));
        float angle = index * Mathf.PI * (3f - Mathf.Sqrt(5f));

        return new Vector3(Mathf.Cos(angle) * radius, y, Mathf.Sin(angle) * radius);
    }
}
