using UnityEngine;
using UnityEngine.InputSystem;
using DG.Tweening;
using System.Collections.Generic;

public class ShootingBehavior : MonoBehaviour
{
    
    [Header("Input Settings")]
    [SerializeField] private BoolVariable FireVariable;
    
    [System.Serializable]
    private class BulletPool
    {
        public GameObject bulletPrefab;
        public Transform poolParent;
        public int poolSize = 20;
        [HideInInspector] public Queue<GameObject> poolQueue = new Queue<GameObject>();
    }
    
    
    [Header("Barrel Settings")]
    [SerializeField] private List<GameObject> barrels;
    [SerializeField] private float barrelDisplacement = 0.2f;
    [SerializeField] private float recoilDuration = 0.05f;
    [SerializeField] private float returnDuration = 0.1f;
    [SerializeField] private Ease recoilEase = Ease.OutQuad;
    [SerializeField] private Ease returnEase = Ease.InOutSine;

    [Header("Shooting Settings")]
    [SerializeField] private List<BulletPool> bulletPools;
    [SerializeField] private List<Transform> bulletSpawnPoints;
    [SerializeField] private float bulletSpeed = 20f;
    [SerializeField] private float fireRate = 0.5f;

    [Header("Command Settings")]
    [SerializeField] private Transform targetPosition;
    [SerializeField] private int activeBulletType;

    private float nextFireTime = 0f;
    private List<Vector3> initialBarrelPositions = new List<Vector3>();
    private List<Tween> barrelTweens = new List<Tween>();

    [SerializeField] private BoolVariable takeOffVariable;
    void Awake()
    {
        InitializeAllPools();
    }

    void Start()
    {
        foreach (var barrel in barrels)
        {
            initialBarrelPositions.Add(barrel.transform.localPosition);
            barrelTweens.Add(null);
        }
    }
    
 
    void Update()
    {
        if (!takeOffVariable.Value)
            return;
        if (FireVariable.Value && Time.time >= nextFireTime)
        {
            Shoot();
            nextFireTime = Time.time + fireRate;
        }
    }



    void InitializeAllPools()
    {
        foreach (var bulletPool in bulletPools)
        {
            for (int i = 0; i < bulletPool.poolSize; i++)
            {
                GameObject bullet = Instantiate(bulletPool.bulletPrefab, bulletPool.poolParent);
                bullet.SetActive(false);
                bulletPool.poolQueue.Enqueue(bullet);
            }
        }
    }

    GameObject GetPooledBullet(BulletPool pool)
    {
        GameObject bullet = pool.poolQueue.Dequeue();
        pool.poolQueue.Enqueue(bullet);
        return bullet;
    }

    public void Shoot()
    {
        BulletPool activePool = bulletPools[activeBulletType];

        for (int i = 0; i < bulletSpawnPoints.Count && i < barrels.Count; i++)
        {
            GameObject bullet = GetPooledBullet(activePool);

            bullet.transform.position = bulletSpawnPoints[i].position;
            bullet.transform.rotation = bulletSpawnPoints[i].rotation;
            bullet.SetActive(true);

            Rigidbody rb = bullet.GetComponent<Rigidbody>();
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.linearVelocity = bulletSpawnPoints[i].forward * bulletSpeed;

            PlayRecoil(i);
        }
    }

    void PlayRecoil(int index)
    {
        if (barrelTweens[index] != null && barrelTweens[index].IsActive())
        {
            barrelTweens[index].Kill();
        }

        Vector3 recoilPos = initialBarrelPositions[index] + new Vector3(0, 0, -barrelDisplacement);

        barrelTweens[index] = barrels[index].transform.DOLocalMove(recoilPos, recoilDuration)
            .SetEase(recoilEase)
            .OnComplete(() =>
            {
                barrels[index].transform.DOLocalMove(initialBarrelPositions[index], returnDuration)
                    .SetEase(returnEase);
            });
    }

    public void SetActiveBulletType(int index)
    {
        if (index >= 0 && index < bulletPools.Count)
        {
            activeBulletType = index;
        }
    }
}
