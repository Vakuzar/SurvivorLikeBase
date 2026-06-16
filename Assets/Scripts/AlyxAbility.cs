using System.Collections.Generic;
using UnityEngine;

public class AlyxAbility : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private MissleBehaviour missilePrefab;
    [SerializeField] private Transform throwPoint;

    [Header("Pool")]
    [SerializeField] private int initialPoolSize = 5;

    private readonly List<MissleBehaviour> missilePool = new List<MissleBehaviour>();

    private void Start()
    {
        CreatePool();
    }

    public void UseAbility()
    {
        MissleBehaviour missile = GetMissileFromPool();
        missile.Initialize(throwPoint.forward, throwPoint.position);
    }

    private void CreatePool()
    {
        for (int i = 0; i < initialPoolSize; i++)
        {
            CreateMissile();
        }
    }

    private MissleBehaviour CreateMissile()
    {
        MissleBehaviour missile = Instantiate(missilePrefab);
        missile.gameObject.SetActive(false);
        missilePool.Add(missile);
        return missile;
    }

    private MissleBehaviour GetMissileFromPool()
    {
        for (int i = 0; i < missilePool.Count; i++)
        {
            if (!missilePool[i].gameObject.activeInHierarchy)
            {
                return missilePool[i];
            }
        }

        return CreateMissile();
    }
}