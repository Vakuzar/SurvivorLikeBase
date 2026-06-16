using System.Collections.Generic;
using UnityEngine;

public class ClusterManager : MonoBehaviour
{
    [Header("Cluster Pool")]
    [SerializeField] ClusterBehavior clusterPrefab;
    [SerializeField] ClusterPreset[] clusterPresets;
    [SerializeField] bool randomizePresetOnSpawn = true;
    [SerializeField] int poolSize = 30;
    [SerializeField] int maxActiveClusters = 7;

    [Header("Spawn Area")]
    [SerializeField] Transform spawnAreaCenter;
    [SerializeField] Vector3 spawnAreaSize = new Vector3(10f, 5f, 10f);
    [SerializeField] float minimumClusterSpacing = 65f;
    [SerializeField, Range(0f, 1f)] float centerAvoidanceBias = 0.85f;
    [SerializeField, Range(0f, 1f)] float centerAvoidanceRadiusPercent = 0.45f;
    [SerializeField] int centerBiasAttempts = 8;

    [Header("Timing")]
    [SerializeField] float spawnInterval = 5f;
    [SerializeField] float replacementSpawnCooldown = 12f;
    [SerializeField] int maxPlacementAttempts = 60;

    readonly List<ClusterBehavior> clusterPool = new List<ClusterBehavior>();
    float clusterRadius;
    float spawnTimer;
    float replacementCooldownTimer;
    int previousActiveClusterCount;

    void Awake()
    {
        clusterRadius = GetPrefabRadius();
        BuildPool();
        previousActiveClusterCount = GetActiveClusterCount();
    }

    void Update()
    {
        spawnTimer += Time.deltaTime;
        replacementCooldownTimer = Mathf.Max(0f, replacementCooldownTimer - Time.deltaTime);

        int activeClusterCount = GetActiveClusterCount();

        if (activeClusterCount < previousActiveClusterCount)
            replacementCooldownTimer = Mathf.Max(replacementCooldownTimer, replacementSpawnCooldown);

        if (spawnTimer >= spawnInterval)
        {
            spawnTimer = 0f;

            if (replacementCooldownTimer <= 0f && activeClusterCount < maxActiveClusters && SpawnClusterFromPool())
                activeClusterCount++;
        }

        previousActiveClusterCount = activeClusterCount;
    }

    void BuildPool()
    {
        for (int i = 0; i < poolSize; i++)
        {
            ClusterBehavior cluster = Instantiate(clusterPrefab);
            cluster.Initialize(GetPresetForSpawn());
            cluster.gameObject.SetActive(false);
            clusterPool.Add(cluster);
        }
    }

    bool SpawnClusterFromPool()
    {
        foreach (ClusterBehavior cluster in clusterPool)
        {
            if (!cluster.gameObject.activeSelf && TryGetSpawnPosition(out Vector3 position))
            {
                cluster.transform.position = position;
                cluster.transform.rotation = Quaternion.identity;
                cluster.gameObject.SetActive(true);
                cluster.Initialize(GetPresetForSpawn());

                return true;
            }
        }

        return false;
    }

    ClusterPreset GetPresetForSpawn()
    {
        if (clusterPresets == null || clusterPresets.Length == 0)
            return null;

        if (!randomizePresetOnSpawn)
            return clusterPresets[0];

        float totalWeight = 0f;

        foreach (ClusterPreset clusterPreset in clusterPresets)
        {
            if (clusterPreset != null)
                totalWeight += clusterPreset.SpawnWeight;
        }

        if (totalWeight <= 0f)
            return clusterPresets[Random.Range(0, clusterPresets.Length)];

        float roll = Random.Range(0f, totalWeight);

        foreach (ClusterPreset clusterPreset in clusterPresets)
        {
            if (clusterPreset == null) continue;

            roll -= clusterPreset.SpawnWeight;

            if (roll <= 0f)
                return clusterPreset;
        }

        return clusterPresets[clusterPresets.Length - 1];
    }

    bool TryGetSpawnPosition(out Vector3 position)
    {
        for (int attempt = 0; attempt < maxPlacementAttempts; attempt++)
        {
            Vector3 candidate = GetRandomPointInsideArea();

            if (IsFarEnoughFromActiveClusters(candidate) &&
                !Physics.CheckSphere(candidate, clusterRadius,
                    Physics.AllLayers, QueryTriggerInteraction.Ignore))
            {
                position = candidate;
                return true;
            }
        }

        position = Vector3.zero;
        return false;
    }

    bool IsFarEnoughFromActiveClusters(Vector3 candidate)
    {
        foreach (ClusterBehavior cluster in clusterPool)
        {
            if (cluster == null || !cluster.gameObject.activeSelf)
                continue;

            Vector2 candidatePosition = new Vector2(candidate.x, candidate.z);
            Vector2 clusterPosition = new Vector2(cluster.transform.position.x, cluster.transform.position.z);

            if (Vector2.Distance(candidatePosition, clusterPosition) < minimumClusterSpacing)
                return false;
        }

        return true;
    }

    int GetActiveClusterCount()
    {
        int count = 0;

        foreach (ClusterBehavior cluster in clusterPool)
        {
            if (cluster != null && cluster.gameObject.activeSelf)
                count++;
        }

        return count;
    }

    Vector3 GetRandomPointInsideArea()
    {
        Vector3 halfSize = spawnAreaSize * 0.5f;
        Vector3 center = spawnAreaCenter != null ? spawnAreaCenter.position : Vector3.zero;
        bool preferOuterSpawn = Random.value < centerAvoidanceBias;
        int attempts = preferOuterSpawn ? Mathf.Max(1, centerBiasAttempts) : 1;
        Vector3 candidate = center;

        for (int attempt = 0; attempt < attempts; attempt++)
        {
            Vector3 randomOffset = new Vector3(
                Random.Range(-halfSize.x, halfSize.x),
                Random.Range(-halfSize.y, halfSize.y),
                Random.Range(-halfSize.z, halfSize.z));

            candidate = center + randomOffset;

            if (!preferOuterSpawn || !IsInsideCenterAvoidance(candidate, center, halfSize))
                return candidate;
        }

        return candidate;
    }

    bool IsInsideCenterAvoidance(Vector3 candidate, Vector3 center, Vector3 halfSize)
    {
        if (centerAvoidanceRadiusPercent <= 0f)
            return false;

        float normalizedX = halfSize.x > 0f ? (candidate.x - center.x) / halfSize.x : 0f;
        float normalizedZ = halfSize.z > 0f ? (candidate.z - center.z) / halfSize.z : 0f;
        float normalizedDistanceFromCenter = Mathf.Sqrt((normalizedX * normalizedX) + (normalizedZ * normalizedZ));

        return normalizedDistanceFromCenter < centerAvoidanceRadiusPercent;
    }

    float GetPrefabRadius()
    {
        Collider col = clusterPrefab.GetComponent<Collider>();

        if (col != null)
            return Mathf.Max(col.bounds.extents.x, col.bounds.extents.y, col.bounds.extents.z);

        Debug.LogWarning($"{nameof(ClusterManager)}: Prefab has no Collider, defaulting radius to 0.25 m.");
        return 0.25f;
    }
}
