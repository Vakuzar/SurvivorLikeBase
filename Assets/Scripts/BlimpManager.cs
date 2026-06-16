using UnityEngine;
using System.Collections;
using System.Collections.Generic;

[System.Serializable]
public class BlimpRoute
{
    public Transform spawnPoint;
    public Transform landingPoint;
}

public class BlimpManager : MonoBehaviour
{
    
    [SerializeField] private BoolVariable takeOff;
    [SerializeField] private GameObject blimpPrefab;

    [SerializeField] private float blimpMaxSpeed = 5f;
    [SerializeField] private float blimpWaitTime = 5f;
    [SerializeField] private float blimpMaxHeight = 500f;
    [SerializeField] private List<BlimpRoute> routes = new List<BlimpRoute>();
    [SerializeField] private float minTakeoffDelay = 0f;
    [SerializeField] private float maxTakeoffDelay = 5f;
    [SerializeField] private AnimationCurve motionCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    
    private List<GameObject> blimps = new List<GameObject>();
    private List<Vector3> spawnPositions = new List<Vector3>();
    private List<Vector3> landPositions = new List<Vector3>();
    private List<float> takeoffDelays = new List<float>();
    
    private int landingArrivals = 0;
    private int spawnArrivals = 0;
    private bool allAtLanding = false;
    private bool allAtSpawn = false;
    
    private void Start()
    {
        if (routes.Count <= 0) return;
        
        for (int i = 0; i < routes.Count; i++)
        {
            var route = routes[i];
            if (route.spawnPoint == null || route.landingPoint == null) continue;
            
            Vector3 spawnPos = route.spawnPoint.position;
            Vector3 landPos = route.landingPoint.position;
            
            GameObject blimp = Instantiate(blimpPrefab, spawnPos, Quaternion.identity);
            blimps.Add(blimp);
            spawnPositions.Add(spawnPos);
            landPositions.Add(landPos);
        }
        
        takeoffDelays = new List<float>();
        for (int i = 0; i < blimps.Count; i++)
        {
            takeoffDelays.Add(Random.Range(minTakeoffDelay, maxTakeoffDelay));
        }
    }
    
    public void StartBlimpsMovement()
    {
        for (int i = 0; i < blimps.Count; i++)
        {
            StartCoroutine(DelayedStart(i));
        }
    }
    
    private IEnumerator DelayedStart(int index)
    {
        yield return new WaitForSeconds(takeoffDelays[index]);
        StartCoroutine(FlyLoop(index));
    }
    
    private IEnumerator FlyLoop(int index)
    {
        GameObject blimp = blimps[index];
        Vector3 spawnPos = spawnPositions[index];
        Vector3 landPos = landPositions[index];
        
        while (true)
        {
            // Move to landing
            yield return StartCoroutine(MoveToTarget(blimp, landPos));
            landingArrivals++;
            if (landingArrivals >= blimps.Count)
            {
                allAtLanding = true;
                landingArrivals = 0;
            }
            while (!allAtLanding)
            {
                yield return null;
            }
            yield return new WaitForSeconds(blimpWaitTime);
            allAtLanding = false;
            
            // Move to spawn
            yield return StartCoroutine(MoveToTarget(blimp, spawnPos));
            spawnArrivals++;
            if (spawnArrivals >= blimps.Count)
            {
                allAtSpawn = true;
                spawnArrivals = 0;
            }
            while (!allAtSpawn)
            {
                yield return null;
            }
            allAtSpawn = false;
        }
    }
    
    private IEnumerator MoveToTarget(GameObject blimp, Vector3 targetPos)
    {
        Vector3 startPos = blimp.transform.position;
        Vector3 delta = targetPos - startPos;
        Vector3 horizDelta = new Vector3(delta.x, 0f, delta.z);
        float horizDist = horizDelta.magnitude;
        float duration = horizDist / blimpMaxSpeed;
        float elapsed = 0f;
        
        float midY = (startPos.y + targetPos.y) / 2f;
        float amplitude = blimpMaxHeight - midY;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float normalizedTime = elapsed / duration;
            float t = motionCurve.Evaluate(normalizedTime);
            Vector3 pos = startPos + t * horizDelta;
            float straightY = startPos.y + t * (targetPos.y - startPos.y);
            pos.y = straightY + amplitude * Mathf.Sin(t * Mathf.PI);
            blimp.transform.position = pos;
            yield return null;
        }

        blimp.transform.position = targetPos;
    }
}