using UnityEngine;
using System.Collections.Generic;

public class CinderTrailsPowerUp : MonoBehaviour
{
    [SerializeField] private TrailRenderer trailRenderer;
    [SerializeField] private float damage = 10f;
    [SerializeField] private float duration = 5f;
    [SerializeField] private float trailDuration = 5f; // Duration in seconds that the trail lingers (controls length)
    [SerializeField] private float damageInterval = 0.5f; // Time between damage applications per target
    [SerializeField] private float capsuleRadius = 0.5f; // Radius of overlap capsules for detection
    [SerializeField] private LayerMask damageLayer; // Layer(s) to damage (e.g., Enemy layer)

    private float timer = 0f;
    private bool isActive = false;
    private Vector3[] trailPositions = new Vector3[1024]; // Buffer for positions (adjust size as needed)
    private Dictionary<Collider, float> damageCooldowns = new Dictionary<Collider, float>(); // Track cooldowns per target

    public void ActivatePowerUp()
    {
        if (isActive) return;
        isActive = true;
        timer = duration;
        trailRenderer.time = trailDuration; // Set trail length duration
        trailRenderer.enabled = true; // Enable trail visually
        trailRenderer.Clear(); // Optional: Reset trail on activation
    }

    private void Update()
    {
        if (!isActive) return;

        timer -= Time.deltaTime;
        if (timer <= 0f)
        {
            DeactivatePowerUp();
            return;
        }

        CheckTrailCollisions();
        UpdateCooldowns();
    }

    private void DeactivatePowerUp()
    {
        isActive = false;
        trailRenderer.enabled = false; // Disable trail visually
        damageCooldowns.Clear();
    }

    private void CheckTrailCollisions()
    {
        int positionCount = trailRenderer.GetPositions(trailPositions);
        if (positionCount < 2) return;

        for (int i = 0; i < positionCount - 1; i++)
        {
            Vector3 start = trailPositions[i];
            Vector3 end = trailPositions[i + 1];

            // Overlap capsule between segment points
            Collider[] hits = Physics.OverlapCapsule(start, end, capsuleRadius, damageLayer);
            foreach (Collider hit in hits)
            {
                if (damageCooldowns.TryGetValue(hit, out float lastDamageTime))
                {
                    if (Time.time - lastDamageTime < damageInterval) continue;
                }

                HealthComponent health = hit.GetComponent<HealthComponent>();
                if (health != null)
                {
                    health.TakeDamage(damage, hit.gameObject.transform.position, false, Color.red); // Apply damage with red hit effect
                    damageCooldowns[hit] = Time.time;
                }
            }
        }
    }

    private void UpdateCooldowns()
    {
        // Clean up expired cooldowns to avoid memory buildup
        List<Collider> expired = new List<Collider>();
        foreach (var kvp in damageCooldowns)
        {
            if (Time.time - kvp.Value > damageInterval) expired.Add(kvp.Key);
        }
        foreach (Collider col in expired) damageCooldowns.Remove(col);
    }
}