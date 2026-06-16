using UnityEngine;

public class ExplotionDamage : MonoBehaviour
{
    [SerializeField] private BoolVariable explodingDamageActive;
    [SerializeField] private IntPowerUpWithEvent powerUpDamage;
    [SerializeField] private float damageRadius = 5f;
    [SerializeField] private LayerMask damageLayerMask;
    [SerializeField] private int maxHits = 256;
    private Collider[] hitBuffer;

    private void Awake()
    {
        hitBuffer = new Collider[Mathf.Max(1, maxHits)];
    }
    
    
    public void ApplyDamage()
    {
        
        if (!explodingDamageActive.Value) return;
        EnsureHitBuffer();

        int hitCount = Physics.OverlapSphereNonAlloc(transform.position, damageRadius, hitBuffer, damageLayerMask);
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
                health.TakeDamage(powerUpDamage.GetCurrentValue(), hitCollider.transform.position, false, Color.gray);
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
