using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FluxAwakeningObelisks : Levelflux
{
    [Header("Flux Awakening Obelisks Settings")]
    [SerializeField] private Vector2 obeliskSpawnAreaMin = new Vector2(100f, 100f);
    [SerializeField] private int obeliskCount = 50;
    [SerializeField] private GameObject obeliskPrefab;
    [SerializeField] private List<GameObject> spawnedObelisks = new List<GameObject>();

    [Header("Spawn Validation")]
    [SerializeField] private float castStartHeight = 1000f;
    [SerializeField] private float sphereCastRadius = 2f;
    [SerializeField] private LayerMask blockingLayers;
    [SerializeField] private int maxSpawnAttempts = 100;

    [Header("First Shift Settings")]
    [SerializeField] private float minTargetHeight = 100f;
    [SerializeField] private float maxTargetHeight = 500f;
    [SerializeField] private float heightChangeDuration = 5f;
    [SerializeField] private AnimationCurve heightChangeCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
    [SerializeField] private float noiseScale = 0.05f;

    [Header("Second Shift - Electric Arcs")]
    [SerializeField] private GameObject arcPrefab;
    [SerializeField] private int maxStaticArcs = 12;
    [SerializeField] private int maxDynamicArcs = 8;
    [SerializeField] private float arcUpdateInterval = 1.8f;

    [Header("Arc Damage")]
    [SerializeField] private bool arcDamageEnabled = true;
    [SerializeField] private int arcDamagePerFixedUpdate = 6;
    [SerializeField] private LayerMask playerLayerMask;
    [SerializeField] private QueryTriggerInteraction playerTriggerInteraction = QueryTriggerInteraction.Collide;

    [Header("Third Shift Settings")]
    [SerializeField] private float bobSpeedMin = 0.8f;
    [SerializeField] private float bobSpeedMax = 2.5f;
    [SerializeField] private float bobAmplitudeMin = 3f;
    [SerializeField] private float bobAmplitudeMax = 12f;
    [SerializeField] private float spinSpeedMin = 25f;
    [SerializeField] private float spinSpeedMax = 95f;
    [SerializeField] private float thirdShiftNoiseScale = 0.12f;

    private List<ArcConnection> activeArcs = new List<ArcConnection>();
    private readonly Collider[] playerHitBuffer = new Collider[32];
    private readonly HashSet<ScriptableHealthComponent> damagedPlayersThisArc = new HashSet<ScriptableHealthComponent>();

    private void Awake()
    {
        AssignDefaultPlayerLayerMask();
    }

    private void OnValidate()
    {
        AssignDefaultPlayerLayerMask();
    }

    private void Start()
    {
        SpawnObelisks();
        base.Start();
    }

    private void AssignDefaultPlayerLayerMask()
    {
        if (playerLayerMask.value != 0)
        {
            return;
        }

        int playerLayer = LayerMask.NameToLayer("Player");
        if (playerLayer >= 0)
        {
            playerLayerMask = 1 << playerLayer;
        }
    }

    private void FixedUpdate()
    {
        if (!arcDamageEnabled || arcDamagePerFixedUpdate <= 0)
        {
            return;
        }

        for (int i = 0; i < activeArcs.Count; i++)
        {
            DamagePlayersTouchingArc(activeArcs[i]);
        }
    }

    private void SpawnObelisks()
    {
        spawnedObelisks.Clear();

        for (int i = 0; i < obeliskCount; i++)
        {
            Vector3 spawnPosition = Vector3.zero;
            bool validPositionFound = false;
            int attempts = 0;

            while (!validPositionFound && attempts < maxSpawnAttempts)
            {
                attempts++;
                float x = Random.Range(-obeliskSpawnAreaMin.x, obeliskSpawnAreaMin.x);
                float z = Random.Range(-obeliskSpawnAreaMin.y, obeliskSpawnAreaMin.y);
                Vector3 origin = new Vector3(x, castStartHeight, z);

                if (Physics.SphereCast(origin, sphereCastRadius, Vector3.down, out RaycastHit hit, castStartHeight, blockingLayers))
                    continue;

                spawnPosition = new Vector3(x, 0f, z);
                validPositionFound = true;
            }

            if (validPositionFound)
            {
                GameObject newObelisk = Instantiate(obeliskPrefab, spawnPosition, Quaternion.identity);
                newObelisk.transform.SetParent(this.transform);
                spawnedObelisks.Add(newObelisk);
            }
        }
    }

    // ==================== FIRST SHIFT ====================
    public override void FirstShift()
    {
        Debug.Log("First Shift: Obelisks rising...");

        foreach (GameObject obelisk in spawnedObelisks)
        {
            if (obelisk == null) continue;

            float noise = Mathf.PerlinNoise(obelisk.transform.position.x * noiseScale, obelisk.transform.position.z * noiseScale);
            float targetHeight = Mathf.Lerp(minTargetHeight, maxTargetHeight, noise);
            StartCoroutine(LerpObeliskHeight(obelisk, targetHeight));
        }
    }

    private IEnumerator LerpObeliskHeight(GameObject obelisk, float targetY)
    {
        if (obelisk == null) yield break;

        Vector3 startPos = obelisk.transform.position;
        float startTime = Time.time;

        while (Time.time - startTime < heightChangeDuration)
        {
            float t = (Time.time - startTime) / heightChangeDuration;
            float curveValue = heightChangeCurve != null ? heightChangeCurve.Evaluate(t) : t;

            obelisk.transform.position = new Vector3(startPos.x, Mathf.Lerp(startPos.y, targetY, curveValue), startPos.z);
            yield return null;
        }

        obelisk.transform.position = new Vector3(startPos.x, targetY, startPos.z);
    }

    // ==================== SECOND SHIFT ====================
    public override void SecondShift()
    {
        Debug.Log("Second Shift: Static Electric Arcs activated!");

        ClearAllArcs();

        for (int i = 0; i < maxStaticArcs; i++)
        {
            if (spawnedObelisks.Count < 2) break;

            GameObject from = spawnedObelisks[Random.Range(0, spawnedObelisks.Count)];
            GameObject to = spawnedObelisks[Random.Range(0, spawnedObelisks.Count)];

            if (from == to) continue;

            CreateArc(from, to);
        }
    }

    // ==================== THIRD SHIFT ====================
    public override void ThirdShift()
    {
        Debug.Log("Third Shift: Dynamic Electric Arcs + Bobbing + Spinning!");

        // Start dynamic arc system (arcs will now follow obelisks)
        StartCoroutine(DynamicArcSystem());

        // Start bobbing + spinning
        List<ObeliskData> obeliskDataList = new List<ObeliskData>();

        foreach (GameObject obelisk in spawnedObelisks)
        {
            if (obelisk == null) continue;

            float noise1 = Mathf.PerlinNoise(obelisk.transform.position.x * thirdShiftNoiseScale, obelisk.transform.position.z * thirdShiftNoiseScale);
            float noise2 = Mathf.PerlinNoise(obelisk.transform.position.z * thirdShiftNoiseScale, obelisk.transform.position.x * thirdShiftNoiseScale * 1.3f);
            float noise3 = Mathf.PerlinNoise(obelisk.transform.position.x * thirdShiftNoiseScale * 0.7f, obelisk.transform.position.z * thirdShiftNoiseScale * 1.1f);

            ObeliskData data = new ObeliskData
            {
                obelisk = obelisk,
                baseY = obelisk.transform.position.y,
                bobSpeed = Mathf.Lerp(bobSpeedMin, bobSpeedMax, noise1),
                bobAmplitude = Mathf.Lerp(bobAmplitudeMin, bobAmplitudeMax, noise2),
                spinSpeed = Mathf.Lerp(spinSpeedMin, spinSpeedMax, noise3),
                phaseOffset = noise1 * Mathf.PI * 2f
            };

            obeliskDataList.Add(data);
        }

        StartCoroutine(ThirdShiftUpdateAll(obeliskDataList));
    }

    private IEnumerator DynamicArcSystem()
    {
        while (true)
        {
            ClearAllArcs();

            for (int i = 0; i < maxDynamicArcs; i++)
            {
                if (spawnedObelisks.Count < 2) break;

                GameObject from = spawnedObelisks[Random.Range(0, spawnedObelisks.Count)];
                GameObject to = spawnedObelisks[Random.Range(0, spawnedObelisks.Count)];

                if (from == to) continue;

                CreateArc(from, to);
            }

            yield return new WaitForSeconds(arcUpdateInterval);
        }
    }

    private void CreateArc(GameObject from, GameObject to)
    {
        if (arcPrefab == null)
        {
            Debug.LogWarning("Arc Prefab is not assigned!");
            return;
        }

        GameObject arcObj = Instantiate(arcPrefab, Vector3.zero, Quaternion.identity);
        arcObj.transform.SetParent(this.transform);

        LineRenderer lr = arcObj.GetComponent<LineRenderer>();
        if (lr != null)
        {
            lr.SetPosition(0, from.transform.position);
            lr.SetPosition(1, to.transform.position);
        }

        // Store connection so we can update it later
        activeArcs.Add(new ArcConnection
        {
            arcObject = arcObj,
            fromObelisk = from,
            toObelisk = to
        });
    }

    private void UpdateAllArcPositions()
    {
        for (int i = activeArcs.Count - 1; i >= 0; i--)
        {
            ArcConnection connection = activeArcs[i];

            if (connection.arcObject == null || 
                connection.fromObelisk == null || 
                connection.toObelisk == null)
            {
                if (connection.arcObject != null) Destroy(connection.arcObject);
                activeArcs.RemoveAt(i);
                continue;
            }

            LineRenderer lr = connection.arcObject.GetComponent<LineRenderer>();
            if (lr != null)
            {
                lr.SetPosition(0, connection.fromObelisk.transform.position);
                lr.SetPosition(1, connection.toObelisk.transform.position);
            }
        }
    }

    private void DamagePlayersTouchingArc(ArcConnection connection)
    {
        if (connection == null || connection.arcObject == null || !connection.arcObject.activeInHierarchy)
        {
            return;
        }

        LineRenderer lr = connection.arcObject.GetComponent<LineRenderer>();
        if (lr == null || !lr.enabled || lr.positionCount < 2)
        {
            return;
        }

        float radius = GetLineRendererDamageRadius(lr);
        if (radius <= 0f)
        {
            return;
        }

        damagedPlayersThisArc.Clear();

        for (int i = 0; i < lr.positionCount - 1; i++)
        {
            Vector3 start = GetLineRendererPosition(lr, i);
            Vector3 end = GetLineRendererPosition(lr, i + 1);

            int hitCount = Physics.OverlapCapsuleNonAlloc(
                start,
                end,
                radius,
                playerHitBuffer,
                playerLayerMask,
                playerTriggerInteraction
            );

            for (int hitIndex = 0; hitIndex < hitCount; hitIndex++)
            {
                Collider hitCollider = playerHitBuffer[hitIndex];
                if (hitCollider == null)
                {
                    continue;
                }

                ScriptableHealthComponent playerHealth = hitCollider.GetComponentInParent<ScriptableHealthComponent>();
                if (playerHealth == null || damagedPlayersThisArc.Contains(playerHealth))
                {
                    continue;
                }

                Vector3 hitDirection = playerHealth.transform.position - ClosestPointOnSegment(start, end, playerHealth.transform.position);
                if (hitDirection.sqrMagnitude <= Mathf.Epsilon)
                {
                    hitDirection = Vector3.up;
                }

                playerHealth.TakeDamage(arcDamagePerFixedUpdate, hitDirection.normalized);
                damagedPlayersThisArc.Add(playerHealth);
            }
        }
    }

    private float GetLineRendererDamageRadius(LineRenderer lr)
    {
        float width = Mathf.Max(lr.startWidth, lr.endWidth);

        if (lr.widthCurve != null && lr.widthCurve.length > 0)
        {
            const int sampleCount = 4;
            for (int i = 0; i <= sampleCount; i++)
            {
                float t = i / (float)sampleCount;
                width = Mathf.Max(width, lr.widthCurve.Evaluate(t) * lr.widthMultiplier);
            }
        }

        return width * 0.5f;
    }

    private Vector3 GetLineRendererPosition(LineRenderer lr, int index)
    {
        Vector3 position = lr.GetPosition(index);
        return lr.useWorldSpace ? position : lr.transform.TransformPoint(position);
    }

    private Vector3 ClosestPointOnSegment(Vector3 start, Vector3 end, Vector3 point)
    {
        Vector3 segment = end - start;
        float segmentLengthSqr = segment.sqrMagnitude;

        if (segmentLengthSqr <= Mathf.Epsilon)
        {
            return start;
        }

        float t = Vector3.Dot(point - start, segment) / segmentLengthSqr;
        return start + segment * Mathf.Clamp01(t);
    }

    private void ClearAllArcs()
    {
        foreach (ArcConnection connection in activeArcs)
        {
            if (connection.arcObject != null)
                Destroy(connection.arcObject);
        }
        activeArcs.Clear();
    }

    private IEnumerator ThirdShiftUpdateAll(List<ObeliskData> obeliskDataList)
    {
        while (true)
        {
            // Update obelisk bobbing + spinning
            foreach (var data in obeliskDataList)
            {
                if (data.obelisk == null) continue;

                float yOffset = Mathf.Sin((Time.time + data.phaseOffset) * data.bobSpeed) * data.bobAmplitude;
                data.obelisk.transform.position = new Vector3(
                    data.obelisk.transform.position.x,
                    data.baseY + yOffset,
                    data.obelisk.transform.position.z
                );

                data.obelisk.transform.Rotate(0f, data.spinSpeed * Time.deltaTime, 0f);
            }

            // Update arc positions so they follow the bobbing obelisks
            UpdateAllArcPositions();

            yield return null;
        }
    }

    [System.Serializable]
    private class ObeliskData
    {
        public GameObject obelisk;
        public float baseY;
        public float bobSpeed;
        public float bobAmplitude;
        public float spinSpeed;
        public float phaseOffset;
    }

    private class ArcConnection
    {
        public GameObject arcObject;
        public GameObject fromObelisk;
        public GameObject toObelisk;
    }
}
