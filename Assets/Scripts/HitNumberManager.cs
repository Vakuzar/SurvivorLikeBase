using UnityEngine;
using System.Collections.Generic;
using DG.Tweening;

public class HitNumberManager : MonoBehaviour
{
    [SerializeField] private HitNumberBehaviour hitNumberPrefab;
    [SerializeField] private int poolSize = 20;

    private Queue<HitNumberBehaviour> pool = new Queue<HitNumberBehaviour>();

    public static HitNumberManager Instance { get; private set; }

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }

        InitializePool();
    }

    private void InitializePool()
    {
        for (int i = 0; i < poolSize; i++)
        {
            HitNumberBehaviour hit = Instantiate(hitNumberPrefab, transform);
            hit.gameObject.SetActive(false);
            pool.Enqueue(hit);
        }
    }

    public static void ShowHitNumber(Vector3 worldPosition, int damage, Color color)
    {
        HitNumberBehaviour hit = Instance.GetFromPool();
        Vector3 screenPos = Camera.main.WorldToScreenPoint(worldPosition);
        hit.transform.position = screenPos;
        hit.SetDamage(damage);
        hit.SetColor(color);
        hit.gameObject.SetActive(true);
    }

    private HitNumberBehaviour GetFromPool()
    {
        if (pool.Count > 0)
        {
            return pool.Dequeue();
        }
        else
        {
            HitNumberBehaviour hit = Instantiate(hitNumberPrefab, transform);
            hit.gameObject.SetActive(false);
            return hit;
        }
    }

    public void ReturnToPool(HitNumberBehaviour hit)
    {
        hit.gameObject.SetActive(false);
        pool.Enqueue(hit);
    }
}