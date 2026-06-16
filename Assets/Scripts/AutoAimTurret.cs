using UnityEngine;
using System.Collections.Generic;

public class AutoAimTurret : MonoBehaviour
{
    [Header("Detection Settings")]
    [SerializeField] private float detectionRadius = 50f;
    [SerializeField] private LayerMask enemyLayer; // Layer for enemies
    [SerializeField] private GameObject currentEnemy;
    [SerializeField] private float detectionInterval = 0.1f;
    [SerializeField] private int maxDetectionHits = 256;

    [Header("Shooting Settings")]
    [SerializeField] private GameObject bulletPrefab;
    [SerializeField] private Transform bulletSpawnPoint;
    [SerializeField] private Transform poolParent;
    [SerializeField] private int poolSize = 20;
    [SerializeField] private float bulletSpeed = 20f;
    [SerializeField] private FloatPowerUpWithEvent fireRate;

    private Queue<GameObject> bulletPool = new Queue<GameObject>();
    private float nextFireTime = 0f;
    private float nextDetectionTime = 0f;
    private Collider[] detectionHits;

    void Awake()
    {
        detectionHits = new Collider[Mathf.Max(1, maxDetectionHits)];
        InitializePool();
    }

    void InitializePool()
    {
        for (int i = 0; i < poolSize; i++)
        {
            GameObject bullet = Instantiate(bulletPrefab, poolParent);
            bullet.SetActive(false);
            bulletPool.Enqueue(bullet);
        }
    }

    GameObject GetPooledBullet()
    {
        GameObject bullet = bulletPool.Dequeue();
        bulletPool.Enqueue(bullet);
        return bullet;
    }

    void Update()
    {
        if (Time.time >= nextDetectionTime || currentEnemy == null || !currentEnemy.activeInHierarchy)
        {
            nextDetectionTime = Time.time + detectionInterval;
            DetectEnemies();
        }

        if (currentEnemy != null && Time.time >= nextFireTime)
        {
            // Fire immediately
            Shoot();
            nextFireTime = Time.time + fireRate.CurrentValue();
        }
    }

    void DetectEnemies()
    {
        if (detectionHits == null || detectionHits.Length != Mathf.Max(1, maxDetectionHits))
        {
            detectionHits = new Collider[Mathf.Max(1, maxDetectionHits)];
        }

        Vector3 origin = transform.position;
        Vector3 forward = transform.forward;
        int enemyCount = Physics.OverlapSphereNonAlloc(origin, detectionRadius, detectionHits, enemyLayer);
        GameObject closestEnemy = null;
        float minDistanceSqr = float.MaxValue;

        for (int i = 0; i < enemyCount; i++)
        {
            Collider enemy = detectionHits[i];
            if (enemy == null)
            {
                continue;
            }

            Vector3 toEnemy = enemy.transform.position - origin;
            if (Vector3.Dot(toEnemy, forward) < 0f) // Only consider enemies behind
            {
                float distanceSqr = toEnemy.sqrMagnitude;
                if (distanceSqr < minDistanceSqr)
                {
                    minDistanceSqr = distanceSqr;
                    closestEnemy = enemy.gameObject;
                }
            }
        }

        currentEnemy = closestEnemy;
    }

    void Shoot()
    {
        GameObject bullet = GetPooledBullet();

        bullet.transform.position = bulletSpawnPoint.position;

        if (currentEnemy != null)
        {
            Vector3 direction = (currentEnemy.transform.position - bulletSpawnPoint.position).normalized;
            bullet.transform.rotation = Quaternion.LookRotation(direction);

            bullet.SetActive(true);

            Rigidbody rb = bullet.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.linearVelocity = direction * bulletSpeed;
            }
        }
    }
}
