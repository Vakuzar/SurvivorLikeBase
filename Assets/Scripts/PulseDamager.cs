using UnityEngine;

public class PulseDamager : MonoBehaviour
{
    [SerializeField] private IntPowerUpWithEvent powerUpDamage;

    [SerializeField] private float pulseInterval = 1f;
    [SerializeField] private float damageRadius = 5f;
    [SerializeField] private LayerMask damageLayerMask;
    [SerializeField] private int maxHits = 256;
    private float pulseTimer = 0f;
    private Collider[] hitBuffer;

    public event System.Action PulseApplied;

    public float PulseInterval => Mathf.Max(0.01f, pulseInterval);
    public float DamageRadius => Mathf.Max(0f, damageRadius);

    private void Awake()
    {
        hitBuffer = new Collider[Mathf.Max(1, maxHits)];
    }
    
    private void Update()
    {
        pulseTimer += Time.deltaTime;
        if (pulseTimer >= PulseInterval)
        {
            pulseTimer -= PulseInterval;
            ApplyDamage();
        }
    }
    
    private void ApplyDamage()
    {
        EnsureHitBuffer();

        int hitCount = Physics.OverlapSphereNonAlloc(transform.position, DamageRadius, hitBuffer, damageLayerMask);
        for (int i = 0; i < hitCount; i++)
        {
            Collider hitCollider = hitBuffer[i];
            if (hitCollider == null)
            {
                continue;
            }

            HealthComponent health = hitCollider.GetComponent<HealthComponent>();
            if (health != null)
            {
                health.TakeDamage(powerUpDamage.GetCurrentValue(), hitCollider.transform.position, false, Color.yellow);
            }
        }

        PulseApplied?.Invoke();
    }

    private void EnsureHitBuffer()
    {
        int capacity = Mathf.Max(1, maxHits);
        if (hitBuffer == null || hitBuffer.Length != capacity)
        {
            hitBuffer = new Collider[capacity];
        }
    }
}
