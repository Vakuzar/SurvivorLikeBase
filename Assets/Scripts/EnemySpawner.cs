using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    [SerializeField] private GameObject enemyPrefab;
    [SerializeField] private int numberOfEnemies = 1;
    [SerializeField] private float spawnRadius = 350f;
    [SerializeField] private float minSpawnRadius = 10f; // Minimum distance from spawner; spawns between min and max
    [SerializeField] private float overlapCheckRadius = 2f; // Adjust based on enemy size; checks for overlaps within this radius
    [SerializeField] private LayerMask obstacleLayers = -1; // Set to layers you want to avoid (e.g., obstacles, walls); default is all layers
    [SerializeField] private int maxSpawnAttempts = 50; // Max tries per enemy to find a valid spot; prevents infinite loops in dense areas
    [SerializeField] private bool showSpawnRadius = false; // Toggle to visualize the spawn radii in Scene view (Editor only)
    
    public void SpawnEnemies()
    {
        for (int i = 0; i < numberOfEnemies; i++)
        {
            Vector3 spawnPosition = GetValidSpawnPosition();
            if (spawnPosition != Vector3.zero) // Vector3.zero as sentinel for failure
            {
                Instantiate(enemyPrefab, spawnPosition, Quaternion.identity);
            }
            else
            {
                // Fallback: Spawn at a random position anyway (or log a warning)
                Debug.LogWarning($"Failed to find valid spawn position for enemy {i + 1} after {maxSpawnAttempts} attempts. Spawning anyway.");
                Vector3 fallbackPosition = GetRandomPositionInRadius(); // Use the same random logic
                Instantiate(enemyPrefab, fallbackPosition, Quaternion.identity);
            }
        }
    }
    
    private Vector3 GetValidSpawnPosition()
    {
        for (int attempt = 0; attempt < maxSpawnAttempts; attempt++)
        {
            Vector3 candidatePosition = GetRandomPositionInRadius();
            
            // Check for overlaps with obstacles
            if (!Physics.CheckSphere(candidatePosition, overlapCheckRadius, obstacleLayers))
            {
                return candidatePosition;
            }
        }
        
        return Vector3.zero; // Failure indicator
    }
    
    private Vector3 GetRandomPositionInRadius()
    {
        float distance = Random.Range(minSpawnRadius, spawnRadius);
        float angle = Random.Range(0f, 2 * Mathf.PI);
        Vector3 randomOffset = new Vector3(Mathf.Cos(angle) * distance, 0, Mathf.Sin(angle) * distance);
        return transform.position + randomOffset;
    }
    
    // Visual debugger: Draws the spawn radii spheres in Scene view (Editor only) when enabled
    private void OnDrawGizmos()
    {
        if (showSpawnRadius && !Application.isPlaying)
        {
            // Outer spawn radius
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, spawnRadius);
            
            // Inner min spawn radius
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(transform.position, minSpawnRadius);
        }
    }
}
