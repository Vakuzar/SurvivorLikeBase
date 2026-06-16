using UnityEngine;

public class PredatorVisionPowerUp : MonoBehaviour
{
    [SerializeField] IntPowerUpWithEvent predatorVisionPowerUp;
    [SerializeField] private float pulseInterval = 1f;
    [SerializeField] private float markingRadius = 5f;
    [SerializeField] private LayerMask searchLayerMask;
    [SerializeField] private int maxHits = 256;
    private float pulseTimer = 0f;
    private Collider[] hitBuffer;

    private void Awake()
    {
        hitBuffer = new Collider[Mathf.Max(1, maxHits)];
    }

    private void Update()
    {
        pulseTimer += Time.deltaTime;
        if (pulseTimer >= pulseInterval)
        {
            pulseTimer -= pulseInterval;
            ApplyMarking();
        }
        
    }
    
    private void ApplyMarking()
    {
        EnsureHitBuffer();

        int hitCount = Physics.OverlapSphereNonAlloc(transform.position, markingRadius, hitBuffer, searchLayerMask);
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
                health.SetMarked();
            }
        }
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
