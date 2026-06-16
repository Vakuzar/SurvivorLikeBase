using UnityEngine;

public class SecondBossBehaviour : MonoBehaviour
{
    [SerializeField] private float PowerUpTime = 5f;
    [SerializeField] private float PowerUpRadius = 10f;
    [SerializeField] private LayerMask powerUpLayerMask = -1; // Assign the layer(s) for allies/boids in the Inspector
    [SerializeField] private int maxPowerUpHits = 512;

    private Collider[] powerUpHits;

    private void Awake()
    {
        powerUpHits = new Collider[Mathf.Max(1, maxPowerUpHits)];
    }

    private void Start()
    {
        InvokeRepeating(nameof(ApplyPowerUpToNearbyAllies), PowerUpTime, PowerUpTime);
    }
   
    private void ApplyPowerUpToNearbyAllies()
    {
        EnsurePowerUpBuffer();

        int hitCount = Physics.OverlapSphereNonAlloc(transform.position, PowerUpRadius, powerUpHits, powerUpLayerMask);
        for (int i = 0; i < hitCount; i++)
        {
            Collider hitCollider = powerUpHits[i];
            if (hitCollider == null)
            {
                continue;
            }

            BoidBehavior boidBehavior = hitCollider.GetComponent<BoidBehavior>();
            if (boidBehavior != null)
            {
                boidBehavior.ApplyPowerUp();
            }
        }
    }

    private void EnsurePowerUpBuffer()
    {
        int capacity = Mathf.Max(1, maxPowerUpHits);
        if (powerUpHits == null || powerUpHits.Length != capacity)
        {
            powerUpHits = new Collider[capacity];
        }
    }
}
