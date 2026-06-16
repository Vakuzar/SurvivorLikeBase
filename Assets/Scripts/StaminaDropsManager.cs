using System.Collections.Generic;
using UnityEngine;

public class StaminaDropsManager : MonoBehaviour
{
    /* ───────────────────────── CONFIG ───────────────────────── */
    [Header("Stamina Drop Pool")]
    [SerializeField] StaminaDropsBehaviour staminaDropPrefab;
    [SerializeField] int poolSize = 30;

    [Header("Spawn Area")]
    [SerializeField] Transform spawnAreaCenter;               // Empty GameObject = center of the cube
    [SerializeField] Vector3 spawnAreaSize = new Vector3(10f, 5f, 10f);

    [Header("Timing")]
    [SerializeField] float spawnInterval = 5f;                // Seconds between spawn checks
    [SerializeField] int maxPlacementAttempts = 15;           // Placement retries before giving up

    /* ───────────────────────── STATE ───────────────────────── */
    readonly List<StaminaDropsBehaviour> staminaDropPool = new List<StaminaDropsBehaviour>();
    float staminaDropRadius;
    float spawnTimer;

    /* ───────────────────────── LIFECYCLE ───────────────────────── */
    void Awake()
    {
        staminaDropRadius = GetPrefabRadius();
        BuildPool();
    }

    void Update()
    {
        spawnTimer += Time.deltaTime;

        if (spawnTimer >= spawnInterval)
        {
            spawnTimer = 0f;
            SpawnStaminaDropFromPool();
        }
    }

    /* ───────────────────────── POOL ───────────────────────── */
    void BuildPool()
    {
        for (int i = 0; i < poolSize; i++)
        {
            StaminaDropsBehaviour drop = Instantiate(staminaDropPrefab);
            drop.Initialize(); // Initialize drop properties
            drop.gameObject.SetActive(false);
            staminaDropPool.Add(drop);
        }
    }

    /* ───────────────────────── SPAWN ───────────────────────── */
    void SpawnStaminaDropFromPool()
    {
        foreach (StaminaDropsBehaviour drop in staminaDropPool)
        {
            if (!drop.gameObject.activeSelf && TryGetSpawnPosition(out Vector3 position))
            {
                drop.transform.position = position;
                drop.transform.rotation = Quaternion.identity;
                drop.gameObject.SetActive(true);
                drop.Initialize(); // Reset drop state
                
                return;
            }
        }
    }

    bool TryGetSpawnPosition(out Vector3 position)
    {
        for (int attempt = 0; attempt < maxPlacementAttempts; attempt++)
        {
            Vector3 candidate = GetRandomPointInsideArea();

            if (!Physics.CheckSphere(candidate, staminaDropRadius,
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
        Collider col = staminaDropPrefab.GetComponent<Collider>();

        if (col != null)
            return Mathf.Max(col.bounds.extents.x, col.bounds.extents.y, col.bounds.extents.z);

        Debug.LogWarning($"{nameof(StaminaDropsManager)}: Prefab has no Collider, defaulting radius to 0.25 m.");
        return 0.25f;
    }
}