using System.Collections.Generic;
using UnityEngine;

public class HealthDropManager : MonoBehaviour
{
      /* ───────────────────────── CONFIG ───────────────────────── */
    [Header("health pick up Pool")]
    [SerializeField] HealthDropBehaviour healthPickUpPrefab;
    [SerializeField] int poolSize = 30;

    [Header("Spawn Area")]
    [SerializeField] Transform spawnAreaCenter;               // Empty GameObject = center of the cube
    [SerializeField] Vector3 spawnAreaSize = new Vector3(10f, 5f, 10f);

    [Header("Timing")]
    [SerializeField] float spawnInterval = 5f;                // Seconds between spawn checks
    [SerializeField] int maxPlacementAttempts = 15;           // Placement retries before giving up

    /* ───────────────────────── STATE ───────────────────────── */
    readonly List<HealthDropBehaviour> healthPool = new List<HealthDropBehaviour>();
    float healthRadius;
    float spawnTimer;

    /* ───────────────────────── LIFECYCLE ───────────────────────── */
    void Awake()
    {
        healthRadius = GetPrefabRadius();
        BuildPool();
    }

    void Update()
    {
        spawnTimer += Time.deltaTime;

        if (spawnTimer >= spawnInterval)
        {
            spawnTimer = 0f;
            SpawnCoinFromPool();
        }
    }

    /* ───────────────────────── POOL ───────────────────────── */
    void BuildPool()
    {
        for (int i = 0; i < poolSize; i++)
        {
            HealthDropBehaviour healthDrop = Instantiate(healthPickUpPrefab);
            healthDrop.Initialize(); // Initialize coin properties
            healthDrop.gameObject.SetActive(false);
            healthPool.Add(healthDrop);
        }
    }

    /* ───────────────────────── SPAWN ───────────────────────── */
    void SpawnCoinFromPool()
    {
        foreach (HealthDropBehaviour healthDrop in healthPool)
        {
            if (!healthDrop.gameObject.activeSelf && TryGetSpawnPosition(out Vector3 position))
            {
                healthDrop.transform.position = position;
                healthDrop.transform.rotation = Quaternion.identity;
                healthDrop.gameObject.SetActive(true);
                healthDrop.Initialize(); // Reset coin state
                
                return;
            }
        }
    }

    bool TryGetSpawnPosition(out Vector3 position)
    {
        for (int attempt = 0; attempt < maxPlacementAttempts; attempt++)
        {
            Vector3 candidate = GetRandomPointInsideArea();

            if (!Physics.CheckSphere(candidate, healthRadius,
                    Physics.AllLayers, QueryTriggerInteraction.Ignore))
            {
                position = candidate;
                return true;
            }
        }

        position = Vector3.zero;
        return false;
    }

    Vector3 GetRandomPointInsideArea()
    {
        Vector3 halfSize = spawnAreaSize * 0.5f;

        Vector3 randomOffset = new Vector3(
            Random.Range(-halfSize.x, halfSize.x),
            Random.Range(-halfSize.y, halfSize.y),
            Random.Range(-halfSize.z, halfSize.z));

        Vector3 center = spawnAreaCenter != null ? spawnAreaCenter.position : Vector3.zero;
        return center + randomOffset;
    }

    float GetPrefabRadius()
    {
        Collider col = healthPickUpPrefab.GetComponent<Collider>();

        if (col != null)
            return Mathf.Max(col.bounds.extents.x, col.bounds.extents.y, col.bounds.extents.z);

        Debug.LogWarning($"{nameof(CoinManager)}: Prefab has no Collider, defaulting radius to 0.25 m.");
        return 0.25f;
    }
}
