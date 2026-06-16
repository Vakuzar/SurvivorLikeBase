using UnityEngine;
using Unity.Collections;
using Unity.Mathematics;
using Unity.Jobs;
using System.Collections.Generic;
using Random = UnityEngine.Random;

public struct BoidData
{
    public float3 position;
    public float3 velocity;
}

public class BoidManager : MonoBehaviour
{
    [SerializeField] private bool spawnLocked = false;

    [Header("Boid Setup")]
    [SerializeField] private BoidSettings settings;
    [SerializeField] private BoidBehavior boidPrefab;
    [SerializeField] private int maxBoids = 2000;
    [SerializeField] private int initialBoids = 100;
    [SerializeField] private Vector3 spawnBounds = new Vector3(10f, 10f, 10f);
    [SerializeField] private Transform boidContainer;

    [Header("Initial Spawn Elevation (world Y) - only for first wave")]
    [SerializeField] private float initialSpawnWorldY = 5f;

    [Header("Spawn Distance Constraints")]
    [SerializeField] private float maxPlayerSpawnDistance = 15f;

    [Header("Boid Types (prefabs for visuals only)")]
    [SerializeField] private List<GameObject> typePrefabs = new List<GameObject>();
    [SerializeField] private int enemyType = 0;

    [Header("Spawn Control")]
    [SerializeField] private float spawnInterval = 1f;
    [SerializeField] private bool scaleEnemyTypeByGameTime = true;
    [SerializeField] private FloatVariable gameTime;
    [SerializeField] private float secondsPerEnemyType = 60f;
    [SerializeField] private GameobjectVariable hiddenEnemySpawner;
    [SerializeField] private FloatVariable stillnessFactor;

    [Header("Hidden Spawn Control")]
    [SerializeField] private int initialHiddenSpawnDelaySeconds = 10;

    [Header("Old Boid Cleanup")]
    [SerializeField] private bool cullOldOffscreenBoids = true;
    [SerializeField] private float oldBoidLifetimeSeconds = 120f;
    [SerializeField] private float oldBoidCullIntervalSeconds = 2f;
    [SerializeField] private int oldBoidCullScanCount = 200;
    [SerializeField] private int oldBoidMaxCullPerPass = 20;
    [SerializeField] private int oldBoidGenerationLag = 2;
    [SerializeField] private float oldBoidMinCullDistanceFromPlayer = 100f;
    [SerializeField] private float oldBoidVisibilityBoundsSize = 8f;
    [SerializeField] private Camera oldBoidCullCamera;

    [Header("Player Tracking")]
    [SerializeField] private GameobjectVariable player;
    [SerializeField] private float playerAttractRadius = 20f;
    [SerializeField] private float playerAttractRadiusWalking = 20f;
    [SerializeField] private float playerFollowStrength = 0.5f;
    [SerializeField] private float playerChargeRadius = 5f;
    [SerializeField] private float playerChargeStrength = 2f;
    [SerializeField] private BoolVariable allowPlayerAttacks;
    [SerializeField] private BoolVariable isFlying;

    [Header("Multi-Target Tracking")]
    [SerializeField] private GameObjectListVariable targets;
    [SerializeField] private GameObjectListVariable flockCommanders;

    [Header("Commander Control")]
    [SerializeField] private int commanderEffectRadius = 20;
    [SerializeField] private float commanderInfluenceWeight = 1.0f;

    [Header("Bounds Control")]
    [SerializeField] private float centerPullStrength = 0.75f;

    [Header("Obstacle Avoidance")]
    [SerializeField] private LayerMask obstacleMask;
    [SerializeField] private float obstacleAvoidanceDistance = 5f;
    [SerializeField] private float obstacleAvoidanceStrength = 2f;
    [SerializeField] private float obstacleAvoidanceRadius = 0.5f;
    [SerializeField] private int raycastInterval = 5;
    [SerializeField] private int obstacleAvoidancePartitions = 5;
    [SerializeField] private float avoidanceDecay = 0.95f;
    [SerializeField] private float avoidanceBiasStrength = 0.3f;
    [SerializeField] private float avoidancePriority = 0.2f;

    [Header("Transform Sync")]
    [SerializeField] private int transformSyncPartitions = 1;

    [Header("Spatial Grid")]
    [SerializeField] private BoidGridSystem gridSystem;

    [Header("Win Nosedive")]
    [SerializeField] private float nosediveFloorWorldY = 0f;
    [SerializeField] private float nosediveSpeed = 240f;

    private NativeArray<BoidData> boidArrayA;
    private NativeArray<BoidData> boidArrayB;
    private NativeArray<BoidData> boidArray;
    private NativeArray<bool> boidAggroStates;
    private NativeArray<float3> avoidanceForces;
    private NativeArray<int> boidTypes;
    private NativeArray<Unity.Mathematics.Random> boidRandoms;
    private NativeArray<float> boidMaxSpeeds;
    private NativeArray<float> boidChargeRadii;
    private NativeArray<float> originalBoidChargeRadii;
    private NativeArray<float> boidStunnedUntil;
    private NativeArray<float> boidSlowMultipliers;
    private NativeArray<float> boidSlowedUntil;
    private NativeArray<float3> targetPositions;
    private NativeArray<float3> commanderPositions;
    private NativeArray<RaycastCommand> obstacleRaycastCommands;
    private NativeArray<RaycastHit> obstacleRaycastHits;
    private NativeArray<int> obstacleRaycastBoidIndices;
    private NativeArray<float3> obstacleRaycastForwards;
    private NativeArray<int> activeBoidIndices;

    private Transform[] boidTransforms;
    private int[] boidTypePerIndex;
    private float[] boidSpawnTimes;
    private int[] boidSpawnGenerations;
    private int[] activeBoidSlots;
    private bool[] boidActive;
    private int activeBoidCount;

    private Queue<int> availableBoids = new Queue<int>();

    private int frameCounter;
    private int transformSyncPartitionCursor;
    private int obstacleAvoidancePartitionCursor;
    private int targetPositionCount;
    private int commanderPositionCount;
    private float spawnTimer;
    private float hiddenSpawnAllowedTime;
    private float nextOldBoidCullTime;
    private int oldBoidCullCursor;
    private int currentSpawnGeneration;
    private int lastEnemyTypeForGeneration = -1;

    private List<Mesh> typeMeshes = new List<Mesh>();
    private List<Material[]> typeMaterials = new List<Material[]>();
    private List<float> typeSpeeds = new List<float>();
    private List<float> typeChargeRadii = new List<float>();

    private bool isFirstSpawnWave = true;
    private bool isNosedivingToFloor;
    private bool hasCachedChargeClamp;
    private float cachedChargeClamp;
    private readonly Plane[] oldBoidFrustumPlanes = new Plane[6];

    private const int MAX_SPAWN_RETRIES = 20;

    private int CurrentEnemyType
    {
        get
        {
            int count = typeMeshes.Count;
            if (count == 0) return 0;
            if (enemyType < 0) return 0;
            if (enemyType >= count) return count - 1;
            return enemyType;
        }
    }

    private void Awake()
    {
        CacheTypeVisuals();
        hiddenSpawnAllowedTime = initialHiddenSpawnDelaySeconds;
    }

    private void Start()
    {
        boidArrayA = new NativeArray<BoidData>(maxBoids, Allocator.Persistent);
        boidArrayB = new NativeArray<BoidData>(maxBoids, Allocator.Persistent);
        boidArray = boidArrayA;

        boidAggroStates = new NativeArray<bool>(maxBoids, Allocator.Persistent);
        avoidanceForces = new NativeArray<float3>(maxBoids, Allocator.Persistent);
        boidTypes = new NativeArray<int>(maxBoids, Allocator.Persistent);
        boidRandoms = new NativeArray<Unity.Mathematics.Random>(maxBoids, Allocator.Persistent);
        boidMaxSpeeds = new NativeArray<float>(maxBoids, Allocator.Persistent);
        boidChargeRadii = new NativeArray<float>(maxBoids, Allocator.Persistent);
        originalBoidChargeRadii = new NativeArray<float>(maxBoids, Allocator.Persistent);
        boidStunnedUntil = new NativeArray<float>(maxBoids, Allocator.Persistent);
        boidSlowMultipliers = new NativeArray<float>(maxBoids, Allocator.Persistent);
        boidSlowedUntil = new NativeArray<float>(maxBoids, Allocator.Persistent);

        targetPositions = new NativeArray<float3>(20, Allocator.Persistent);
        commanderPositions = new NativeArray<float3>(10, Allocator.Persistent);
        ClearTargetCaches();

        obstacleRaycastCommands = new NativeArray<RaycastCommand>(maxBoids, Allocator.Persistent);
        obstacleRaycastHits = new NativeArray<RaycastHit>(maxBoids, Allocator.Persistent);
        obstacleRaycastBoidIndices = new NativeArray<int>(maxBoids, Allocator.Persistent);
        obstacleRaycastForwards = new NativeArray<float3>(maxBoids, Allocator.Persistent);
        activeBoidIndices = new NativeArray<int>(maxBoids, Allocator.Persistent);

        boidTransforms = new Transform[maxBoids];
        boidTypePerIndex = new int[maxBoids];
        boidSpawnTimes = new float[maxBoids];
        boidSpawnGenerations = new int[maxBoids];
        activeBoidSlots = new int[maxBoids];
        boidActive = new bool[maxBoids];
        lastEnemyTypeForGeneration = CurrentEnemyType;

        if (gridSystem != null)
        {
            gridSystem.Initialize(maxBoids);
        }

        UpdateEnemyTypeFromTimeline();
        RefreshSpawnGenerationFromType();

        Vector3 center = transform.position;

        // Spawn ALL boids at start, turn them off, and add to queue
        for (int i = 0; i < maxBoids; i++)
        {
            BoidBehavior boid = Instantiate(boidPrefab, center, Quaternion.identity, boidContainer);
            boidTransforms[i] = boid.transform;

            BoidBehavior boidBehavior = boid.GetComponent<BoidBehavior>();
            if (boidBehavior != null)
            {
                boidBehavior.SetBoidManager(this, i);
            }

            boidArray[i] = new BoidData { position = center, velocity = float3.zero };
            boidRandoms[i] = new Unity.Mathematics.Random((uint)(i + 1) * 0x12345678);

            boid.gameObject.SetActive(false);
            availableBoids.Enqueue(i);
        }

        isFirstSpawnWave = true;

        // Spawn initial wave from the pool
        for (int i = 0; i < initialBoids; i++)
        {
            TrySpawnBoid();
        }

        isFirstSpawnWave = false;
    }

    private void Update()
    {
        if (isNosedivingToFloor)
        {
            UpdateNosediveToFloor();
            return;
        }

        UpdateEnemyTypeFromTimeline();
        RefreshSpawnGenerationFromType();

        spawnTimer += Time.deltaTime;

        if (!spawnLocked && spawnTimer >= spawnInterval)
        {
            if (TrySpawnBoid())
            {
                spawnTimer = 0f;
            }
        }

        SyncBoidTransforms();

        CullOldOffscreenBoidsIfDue();
    }

    private void FixedUpdate()
    {
        if (isNosedivingToFloor)
        {
            return;
        }

        UpdateTargetPositions();
        UpdateCommanderPositions();

        RefreshChargeRadiusClampIfNeeded();
        float effectiveAttractRadius = GetEffectiveAttractRadius();

        UpdateObstacleAvoidance();
        RebuildSpatialIndex();
        RunBoidFlockingJob(effectiveAttractRadius);

        frameCounter++;
    }

    // ==================== QUEUE POOL SYSTEM ====================

    public bool TrySpawnBoid()
    {
        if (availableBoids.Count == 0)
            return false;

        int index = availableBoids.Dequeue();
        ActivateBoid(index);
        return true;
    }

    public void ReturnBoidToPool(int index)
    {
        if (index < 0 || index >= maxBoids || !boidActive[index])
        {
            return;
        }

        Transform boidTransform = boidTransforms[index];
        BoidBehavior boidBehavior = boidTransform != null ? boidTransform.GetComponent<BoidBehavior>() : null;
        if (boidBehavior != null)
        {
            boidBehavior.ResetForPool();
        }
        ClearBoidStun(index);
        ClearBoidSlow(index);

        RemoveActiveBoid(index);
        availableBoids.Enqueue(index);

        if (boidTransform != null && boidTransform.gameObject.activeSelf)
        {
            boidTransform.gameObject.SetActive(false);
        }
    }

    public void StunBoid(int index, float duration)
    {
        if (!IsValidActiveBoidIndex(index) || !boidStunnedUntil.IsCreated || duration <= 0f)
        {
            return;
        }

        boidStunnedUntil[index] = Mathf.Max(boidStunnedUntil[index], Time.time + duration);
        SetBoidVelocity(index, float3.zero);
    }

    public void ClearBoidStun(int index)
    {
        if (!IsValidBoidIndex(index) || !boidStunnedUntil.IsCreated)
        {
            return;
        }

        boidStunnedUntil[index] = 0f;
    }

    public void SlowBoid(int index, float slowMultiplier, float duration)
    {
        if (!IsValidActiveBoidIndex(index) || !boidSlowMultipliers.IsCreated || !boidSlowedUntil.IsCreated || duration <= 0f)
        {
            return;
        }

        float clampedMultiplier = Mathf.Clamp(slowMultiplier, 0.01f, 1f);
        float slowUntil = Time.time + duration;

        if (Time.time < boidSlowedUntil[index])
        {
            boidSlowMultipliers[index] = Mathf.Min(boidSlowMultipliers[index], clampedMultiplier);
            boidSlowedUntil[index] = Mathf.Max(boidSlowedUntil[index], slowUntil);
        }
        else
        {
            boidSlowMultipliers[index] = clampedMultiplier;
            boidSlowedUntil[index] = slowUntil;
        }

        ClampBoidVelocity(index, boidMaxSpeeds[index] * boidSlowMultipliers[index]);
    }

    public void ClearBoidSlow(int index)
    {
        if (!IsValidBoidIndex(index) || !boidSlowMultipliers.IsCreated || !boidSlowedUntil.IsCreated)
        {
            return;
        }

        boidSlowMultipliers[index] = 1f;
        boidSlowedUntil[index] = 0f;
    }

    private void CullOldOffscreenBoidsIfDue()
    {
        if (!cullOldOffscreenBoids) return;
        if (activeBoidCount == 0) return;
        if (Time.time < nextOldBoidCullTime) return;

        nextOldBoidCullTime = Time.time + Mathf.Max(0.1f, oldBoidCullIntervalSeconds);

        Camera cameraToUse = oldBoidCullCamera != null ? oldBoidCullCamera : Camera.main;
        if (cameraToUse == null) return;

        GeometryUtility.CalculateFrustumPlanes(cameraToUse, oldBoidFrustumPlanes);

        Vector3 playerPosition = cameraToUse.transform.position;
        bool hasPlayerPosition = player != null && player.Value != null;
        if (hasPlayerPosition)
        {
            playerPosition = player.Value.transform.position;
        }

        int scanLimit = Mathf.Min(activeBoidCount, Mathf.Max(1, oldBoidCullScanCount));
        int maxCullThisPass = Mathf.Max(1, oldBoidMaxCullPerPass);
        int scanned = 0;
        int culled = 0;

        if (oldBoidCullCursor >= activeBoidCount)
        {
            oldBoidCullCursor = 0;
        }

        while (activeBoidCount > 0 && scanned < scanLimit && culled < maxCullThisPass)
        {
            if (oldBoidCullCursor >= activeBoidCount)
            {
                oldBoidCullCursor = 0;
            }

            int slot = oldBoidCullCursor;
            int boidIndex = activeBoidIndices[slot];
            scanned++;

            if (ShouldCullOldOffscreenBoid(boidIndex, playerPosition, hasPlayerPosition))
            {
                ReturnBoidToPool(boidIndex);
                culled++;
                continue;
            }

            oldBoidCullCursor = slot + 1;
        }
    }

    private bool ShouldCullOldOffscreenBoid(int index, Vector3 playerPosition, bool hasPlayerPosition)
    {
        if (index < 0 || index >= maxBoids || !boidActive[index]) return false;

        float lifetime = Mathf.Max(0f, oldBoidLifetimeSeconds);
        if (Time.time - boidSpawnTimes[index] < lifetime) return false;

        int generationLag = Mathf.Max(0, oldBoidGenerationLag);
        if (generationLag > 0 && boidSpawnGenerations[index] > currentSpawnGeneration - generationLag)
        {
            return false;
        }

        Transform boidTransform = boidTransforms[index];
        if (boidTransform == null) return false;

        Vector3 boidPosition = boidTransform.position;
        if (hasPlayerPosition)
        {
            float minDistance = Mathf.Max(0f, oldBoidMinCullDistanceFromPlayer);
            if ((boidPosition - playerPosition).sqrMagnitude < minDistance * minDistance)
            {
                return false;
            }
        }

        float boundsSize = Mathf.Max(0.1f, oldBoidVisibilityBoundsSize);
        Bounds visibilityBounds = new Bounds(boidPosition, Vector3.one * boundsSize);
        return !GeometryUtility.TestPlanesAABB(oldBoidFrustumPlanes, visibilityBounds);
    }

    private void ActivateBoid(int index)
    {
        BoidBehavior boid = boidTransforms[index].GetComponent<BoidBehavior>();
        if (boid != null)
        {
            boid.PrepareForSpawn();
        }

        int type = CurrentEnemyType;
        boidTypePerIndex[index] = type;
        boidTypes[index] = type;
        ClearBoidStun(index);
        ClearBoidSlow(index);
        boidSpawnTimes[index] = Time.time;
        boidSpawnGenerations[index] = currentSpawnGeneration;

        float initSpeed = settings.MaxSpeed;
        if (typeSpeeds.Count > 0)
        {
            initSpeed = typeSpeeds[type];
            boidMaxSpeeds[index] = initSpeed;
            float chargeRadius = typeChargeRadii[type];
            originalBoidChargeRadii[index] = chargeRadius;
        }
        else
        {
            boidMaxSpeeds[index] = settings.MaxSpeed;
            float chargeRadius = playerChargeRadius;
            originalBoidChargeRadii[index] = chargeRadius;
        }

        ApplyChargeRadiusForBoid(index, GetEffectiveChargeClamp());

        ApplyTypeToBoid(boid, type);

        Vector3 spawnPos = Vector3.zero;
        float3 velocity = float3.zero;

        Transform hidden = null;
        if (hiddenEnemySpawner != null && hiddenEnemySpawner.Value != null)
        {
            hidden = hiddenEnemySpawner.Value.transform;
        }

        float weight = 0f;
        if (stillnessFactor != null)
        {
            weight = Mathf.Clamp01(stillnessFactor.Value);
        }

        bool useHidden = hidden != null && Random.value < weight && Time.time >= hiddenSpawnAllowedTime;

        if (useHidden)
        {
            spawnPos = hidden.position;

            if (player != null && player.Value != null)
            {
                Vector3 toPlayer = player.Value.transform.position - spawnPos;
                float distSq = toPlayer.sqrMagnitude;
                if (distSq > 0.01f)
                {
                    velocity = math.normalize((float3)toPlayer) * initSpeed;
                }
                else
                {
                    velocity = (float3)Random.insideUnitSphere.normalized * initSpeed;
                }
            }
            else
            {
                velocity = (float3)Random.insideUnitSphere.normalized * initSpeed;
            }
        }
        else
        {
            Vector3 center = transform.position;
            Vector3 playerPos = player != null && player.Value != null ? player.Value.transform.position : center;

            bool validPosition = false;
            int attempts = 0;

            while (!validPosition && attempts < MAX_SPAWN_RETRIES)
            {
                attempts++;

                Vector2 spawnDirXZ;

                if (isFirstSpawnWave)
                {
                    float ringRadius = gridSystem != null ? gridSystem.MaxDistanceFromCenter : 10f;
                    spawnDirXZ = RandomSpawnOffsetXZ(ringRadius, 0.65f, 0.95f);

                    spawnPos = new Vector3(
                        center.x + spawnDirXZ.x,
                        initialSpawnWorldY,
                        center.z + spawnDirXZ.y
                    );
                }
                else
                {
                    float halfHeight = settings.MaxHeight * 0.5f;
                    float dy = halfHeight - center.y;
                    float maxDist = gridSystem != null ? gridSystem.MaxDistanceFromCenter : 1f;
                    float horizRadiusSq = Mathf.Max(0f, maxDist * maxDist - dy * dy);
                    float horizRadius = Mathf.Sqrt(horizRadiusSq);

                    spawnDirXZ = RandomSpawnOffsetXZ(horizRadius, 0.65f, 0.95f);

                    spawnPos = center + new Vector3(spawnDirXZ.x, dy, spawnDirXZ.y);
                }

                float distToPlayerSq = ((Vector3)spawnPos - playerPos).sqrMagnitude;
                if (distToPlayerSq > maxPlayerSpawnDistance * maxPlayerSpawnDistance)
                {
                    validPosition = true;
                }
            }

            if (!validPosition)
            {
                Debug.LogWarning($"Spawn position not found after {MAX_SPAWN_RETRIES} attempts. Using last candidate.");
            }

            Vector3 toCenter = center - spawnPos;
            velocity = math.normalize((float3)toCenter) * initSpeed;
        }

        boidArray[index] = new BoidData
        {
            position = (float3)spawnPos,
            velocity = velocity
        };

        AddActiveBoid(index);
        if (gridSystem != null && gridSystem.IsInitialized)
        {
            gridSystem.SetBoidCellIndex(index, (float3)spawnPos);
        }

        SyncBoidTransform(index);
        boid.gameObject.SetActive(true);
    }

    private static Vector2 RandomSpawnOffsetXZ(float maxRadius, float minRadius01, float maxRadius01)
    {
        maxRadius = Mathf.Max(0f, maxRadius);
        minRadius01 = Mathf.Clamp01(minRadius01);
        maxRadius01 = Mathf.Clamp(maxRadius01, minRadius01, 1f);

        Vector2 direction = Random.insideUnitCircle;
        if (direction.sqrMagnitude < 0.0001f)
        {
            direction = Vector2.right;
        }
        else
        {
            direction.Normalize();
        }

        float minRadiusSq = minRadius01 * minRadius01;
        float maxRadiusSq = maxRadius01 * maxRadius01;
        float radius01 = Mathf.Sqrt(Random.Range(minRadiusSq, maxRadiusSq));

        return direction * (maxRadius * radius01);
    }

    // ==================== SUPPORT METHODS ====================

    private void UpdateTargetPositions()
    {
        int validTargetCount = 0;
        for (int i = 0; i < targets.value.Count && i < targetPositions.Length; i++)
        {
            if (targets.value[i] != null && targets.value[i].activeInHierarchy)
            {
                targetPositions[validTargetCount] = (float3)targets.value[i].transform.position;
                validTargetCount++;
            }
        }

        targetPositionCount = validTargetCount;
    }

    private void UpdateCommanderPositions()
    {
        int validCommanderCount = 0;
        for (int i = 0; i < flockCommanders.value.Count && i < commanderPositions.Length; i++)
        {
            if (flockCommanders.value[i] != null && flockCommanders.value[i].activeInHierarchy)
            {
                commanderPositions[validCommanderCount] = (float3)flockCommanders.value[i].transform.position;
                validCommanderCount++;
            }
        }

        commanderPositionCount = validCommanderCount;
    }

    private void ClearTargetCaches()
    {
        float3 invalidPosition = new float3(float.MaxValue, float.MaxValue, float.MaxValue);

        for (int i = 0; i < targetPositions.Length; i++)
        {
            targetPositions[i] = invalidPosition;
        }

        for (int i = 0; i < commanderPositions.Length; i++)
        {
            commanderPositions[i] = invalidPosition;
        }

        targetPositionCount = 0;
        commanderPositionCount = 0;
    }

    private void SyncBoidTransforms()
    {
        if (activeBoidCount == 0) return;

        int partitionCount = Mathf.Clamp(transformSyncPartitions, 1, activeBoidCount);
        if (transformSyncPartitionCursor >= partitionCount)
        {
            transformSyncPartitionCursor = 0;
        }

        GetPartitionRange(activeBoidCount, partitionCount, transformSyncPartitionCursor, out int startActiveSlot, out int syncCount);
        transformSyncPartitionCursor = (transformSyncPartitionCursor + 1) % partitionCount;

        int endActiveSlot = startActiveSlot + syncCount;
        for (int activeSlot = startActiveSlot; activeSlot < endActiveSlot; activeSlot++)
        {
            SyncBoidTransform(activeBoidIndices[activeSlot]);
        }
    }

    private void SyncBoidTransform(int index)
    {
        Transform boidTransform = boidTransforms[index];
        if (boidTransform == null)
        {
            return;
        }

        boidTransform.position = boidArray[index].position;

        float3 forward = math.normalizesafe(boidArray[index].velocity);
        if (!math.all(forward == float3.zero))
        {
            boidTransform.forward = forward;
        }
    }

    private void RefreshChargeRadiusClampIfNeeded()
    {
        float effectiveChargeClamp = GetEffectiveChargeClamp();
        if (hasCachedChargeClamp && Mathf.Approximately(cachedChargeClamp, effectiveChargeClamp))
        {
            return;
        }

        cachedChargeClamp = effectiveChargeClamp;
        hasCachedChargeClamp = true;

        for (int activeSlot = 0; activeSlot < activeBoidCount; activeSlot++)
        {
            ApplyChargeRadiusForBoid(activeBoidIndices[activeSlot], effectiveChargeClamp);
        }
    }

    private float GetEffectiveChargeClamp()
    {
        return isFlying != null && isFlying.Value ? float.MaxValue : playerAttractRadiusWalking;
    }

    private void ApplyChargeRadiusForBoid(int index, float effectiveChargeClamp)
    {
        boidChargeRadii[index] = math.min(originalBoidChargeRadii[index], effectiveChargeClamp);
    }

    private float GetEffectiveAttractRadius()
    {
        return isFlying != null && isFlying.Value ? playerAttractRadius : playerAttractRadiusWalking;
    }

    private void UpdateObstacleAvoidance()
    {
        int raycastCount = 0;

        if (activeBoidCount == 0)
        {
            return;
        }

        int partitionCount = Mathf.Clamp(obstacleAvoidancePartitions, 1, activeBoidCount);
        if (obstacleAvoidancePartitionCursor >= partitionCount)
        {
            obstacleAvoidancePartitionCursor = 0;
        }

        GetPartitionRange(activeBoidCount, partitionCount, obstacleAvoidancePartitionCursor, out int startActiveSlot, out int partitionLength);
        obstacleAvoidancePartitionCursor = (obstacleAvoidancePartitionCursor + 1) % partitionCount;

        int endActiveSlot = startActiveSlot + partitionLength;
        bool useRaycastInterval = partitionCount == 1;

        for (int activeSlot = startActiveSlot; activeSlot < endActiveSlot; activeSlot++)
        {
            int i = activeBoidIndices[activeSlot];

            if (useRaycastInterval && frameCounter % raycastInterval != (i % raycastInterval))
            {
                avoidanceForces[i] *= avoidanceDecay;
                continue;
            }

            Vector3 origin = (Vector3)boidArray[i].position;
            Vector3 forward = (Vector3)boidArray[i].velocity;

            if (forward.sqrMagnitude < 1e-6f)
            {
                Transform boidTransform = boidTransforms[i];
                if (boidTransform != null && boidTransform.forward.sqrMagnitude > 1e-6f)
                {
                    forward = boidTransform.forward;
                }
                else
                {
                    forward = transform.forward.sqrMagnitude > 1e-6f ? transform.forward : Vector3.forward;
                }
            }

            forward.Normalize();

            obstacleRaycastCommands[raycastCount] = new RaycastCommand(origin, forward, obstacleAvoidanceDistance, obstacleMask);
            obstacleRaycastBoidIndices[raycastCount] = i;
            obstacleRaycastForwards[raycastCount] = (float3)forward;
            raycastCount++;
        }

        if (raycastCount > 0)
        {
            JobHandle raycastHandle = RaycastCommand.ScheduleBatch(obstacleRaycastCommands, obstacleRaycastHits, raycastCount, 1, default(JobHandle));
            raycastHandle.Complete();

            for (int k = 0; k < raycastCount; k++)
            {
                int boidIndex = obstacleRaycastBoidIndices[k];
                RaycastHit hit = obstacleRaycastHits[k];

                if (hit.collider != null)
                {
                    Vector3 forward = (Vector3)math.normalizesafe(obstacleRaycastForwards[k], new float3(0f, 0f, 1f));
                    Vector3 reflect = Vector3.Reflect(forward, hit.normal);

                    if (hit.distance < obstacleAvoidanceDistance * 0.5f)
                    {
                        Vector3 right = Vector3.Cross(hit.normal, Vector3.up).normalized;
                        reflect += right * (Random.value > 0.5f ? avoidanceBiasStrength : -avoidanceBiasStrength);
                        reflect.Normalize();
                    }

                    avoidanceForces[boidIndex] = (float3)reflect;
                }
                else
                {
                    avoidanceForces[boidIndex] = float3.zero;
                }
            }
        }
    }

    private static void GetPartitionRange(int itemCount, int partitionCount, int partitionIndex, out int start, out int length)
    {
        int baseLength = itemCount / partitionCount;
        int remainder = itemCount % partitionCount;

        length = baseLength + (partitionIndex < remainder ? 1 : 0);
        start = partitionIndex * baseLength + math.min(partitionIndex, remainder);
    }

    private void RebuildSpatialIndex()
    {
        if (gridSystem == null || !gridSystem.IsInitialized) return;

        gridSystem.RebuildSpatialIndex(boidArray, activeBoidIndices, activeBoidCount);
    }

    private void RunBoidFlockingJob(float effectiveAttractRadius)
    {
        if (gridSystem == null || !gridSystem.IsInitialized) return;
        if (activeBoidCount == 0) return;

        NativeArray<BoidData> dst = (boidArray == boidArrayA) ? boidArrayB : boidArrayA;

        BoidFlockingJob job = new BoidFlockingJob
        {
            boids = boidArray,
            aggroStates = boidAggroStates,
            resultBoids = dst,
            obstacleAvoidanceForces = avoidanceForces,
            targetPositions = targetPositions,
            targetCount = targetPositionCount,
            playerPosition = player != null && player.Value != null ? (float3)player.Value.transform.position : float3.zero,
            perceptionRadius = settings.PerceptionRadius,
            avoidanceRadius = settings.AvoidanceRadius,
            maxSteerForce = settings.MaxSteerForce,
            maxTurnRate = settings.MaxTurnRate,
            brakingSteerMultiplier = settings.BrakingSteerMultiplier,
            cohesionWeight = settings.CohesionWeight,
            alignmentWeight = settings.AlignmentWeight,
            separationWeight = settings.SeparationWeight,
            playerAttractRadius = effectiveAttractRadius,
            playerFollowStrength = playerFollowStrength,
            playerChargeStrength = playerChargeStrength,
            flockCenter = (float3)transform.position,
            maxDistanceFromCenter = gridSystem.MaxDistanceFromCenter,
            centerPullStrength = centerPullStrength,
            obstacleAvoidanceStrength = obstacleAvoidanceStrength,
            allowAttack = allowPlayerAttacks != null && allowPlayerAttacks.Value,
            deltaTime = Time.fixedDeltaTime,
            gridSize = gridSystem.GridSize,
            cellSize = gridSystem.CellSize,
            boidCellIndices = gridSystem.BoidCellIndices,
            cellStartIndices = gridSystem.CellStartIndices,
            cellEndIndices = gridSystem.CellEndIndices,
            neighborOffsets = gridSystem.NeighborOffsets,
            sortedIndices = gridSystem.SortedIndices,
            boidTypes = boidTypes,
            maxCloseCount = settings.MaxCloseCount,
            boidRandoms = boidRandoms,
            wanderStrength = settings.WanderStrength,
            boidMaxSpeeds = boidMaxSpeeds,
            boidChargeRadii = boidChargeRadii,
            boidStunnedUntil = boidStunnedUntil,
            boidSlowMultipliers = boidSlowMultipliers,
            boidSlowedUntil = boidSlowedUntil,
            currentTime = Time.time,
            maxHeight = settings.MaxHeight,
            heightPullStrength = settings.HeightPullStrength,
            constantCenterPullStrength = settings.ConstantCenterPullStrength,
            avoidancePriority = avoidancePriority,
            commanderPositions = commanderPositions,
            commanderCount = commanderPositionCount,
            commanderEffectRadius = commanderEffectRadius,
            commanderInfluenceWeight = commanderInfluenceWeight
        };

        JobHandle handle = job.Schedule(activeBoidCount, 32);
        handle.Complete();

        (boidArray, dst) = (dst, boidArray);
    }

    private void AddActiveBoid(int index)
    {
        if (boidActive[index])
        {
            return;
        }

        boidActive[index] = true;
        activeBoidSlots[index] = activeBoidCount;
        activeBoidIndices[activeBoidCount] = index;
        activeBoidCount++;
    }

    private void RemoveActiveBoid(int index)
    {
        int slot = activeBoidSlots[index];
        int lastSlot = activeBoidCount - 1;
        int lastIndex = activeBoidIndices[lastSlot];

        activeBoidIndices[slot] = lastIndex;
        activeBoidSlots[lastIndex] = slot;
        activeBoidIndices[lastSlot] = 0;
        activeBoidSlots[index] = 0;
        boidActive[index] = false;
        activeBoidCount = lastSlot;
    }

    private void OnDestroy()
    {
        if (boidArrayA.IsCreated) boidArrayA.Dispose();
        if (boidArrayB.IsCreated) boidArrayB.Dispose();
        if (boidAggroStates.IsCreated) boidAggroStates.Dispose();
        if (avoidanceForces.IsCreated) avoidanceForces.Dispose();
        if (boidTypes.IsCreated) boidTypes.Dispose();
        if (boidRandoms.IsCreated) boidRandoms.Dispose();
        if (boidMaxSpeeds.IsCreated) boidMaxSpeeds.Dispose();
        if (boidChargeRadii.IsCreated) boidChargeRadii.Dispose();
        if (originalBoidChargeRadii.IsCreated) originalBoidChargeRadii.Dispose();
        if (boidStunnedUntil.IsCreated) boidStunnedUntil.Dispose();
        if (boidSlowMultipliers.IsCreated) boidSlowMultipliers.Dispose();
        if (boidSlowedUntil.IsCreated) boidSlowedUntil.Dispose();
        if (targetPositions.IsCreated) targetPositions.Dispose();
        if (commanderPositions.IsCreated) commanderPositions.Dispose();
        if (obstacleRaycastCommands.IsCreated) obstacleRaycastCommands.Dispose();
        if (obstacleRaycastHits.IsCreated) obstacleRaycastHits.Dispose();
        if (obstacleRaycastBoidIndices.IsCreated) obstacleRaycastBoidIndices.Dispose();
        if (obstacleRaycastForwards.IsCreated) obstacleRaycastForwards.Dispose();
        if (activeBoidIndices.IsCreated) activeBoidIndices.Dispose();
    }

    private void OnValidate()
    {
        if (initialBoids < 0) initialBoids = 0;
        if (maxBoids < 1) maxBoids = 1;
        if (initialBoids > maxBoids) initialBoids = maxBoids;

        int count = typePrefabs != null ? typePrefabs.Count : 0;
        if (enemyType < 0) enemyType = 0;
        if (count > 0 && enemyType >= count) enemyType = count - 1;

        raycastInterval = Mathf.Max(1, raycastInterval);
        obstacleAvoidancePartitions = Mathf.Max(1, obstacleAvoidancePartitions);
        transformSyncPartitions = Mathf.Max(1, transformSyncPartitions);

        oldBoidLifetimeSeconds = Mathf.Max(0f, oldBoidLifetimeSeconds);
        oldBoidCullIntervalSeconds = Mathf.Max(0.1f, oldBoidCullIntervalSeconds);
        oldBoidCullScanCount = Mathf.Max(1, oldBoidCullScanCount);
        oldBoidMaxCullPerPass = Mathf.Max(1, oldBoidMaxCullPerPass);
        oldBoidGenerationLag = Mathf.Max(0, oldBoidGenerationLag);
        oldBoidMinCullDistanceFromPlayer = Mathf.Max(0f, oldBoidMinCullDistanceFromPlayer);
        oldBoidVisibilityBoundsSize = Mathf.Max(0.1f, oldBoidVisibilityBoundsSize);

        CacheTypeVisuals();
    }

    private void CacheTypeVisuals()
    {
        typeMeshes.Clear();
        typeMaterials.Clear();
        typeSpeeds.Clear();
        typeChargeRadii.Clear();

        int count = typePrefabs != null ? typePrefabs.Count : 0;

        for (int i = 0; i < count; i++)
        {
            GameObject prefab = typePrefabs[i];
            Mesh mesh = null;
            Material[] mats = System.Array.Empty<Material>();
            float speed = settings.MaxSpeed;
            float chargeRadius = playerChargeRadius;

            if (prefab != null)
            {
                EnemySettings enemySettings = prefab.GetComponent<EnemySettings>();
                if (enemySettings != null)
                {
                    if (enemySettings.enemyMeshFilter != null) mesh = enemySettings.enemyMeshFilter.sharedMesh;
                    if (enemySettings.enemyMeshRenderer != null) mats = enemySettings.enemyMeshRenderer.sharedMaterials;
                    speed = enemySettings.speed;
                    chargeRadius = enemySettings.attackRange;
                }
            }

            typeMeshes.Add(mesh);
            typeMaterials.Add(mats);
            typeSpeeds.Add(speed);
            typeChargeRadii.Add(chargeRadius);
        }
    }

    private void ApplyTypeToBoid(BoidBehavior boid, int typeIndex)
    {
        if (boid == null) return;
        if (typeMeshes.Count == 0) return;

        typeIndex = Mathf.Clamp(typeIndex, 0, typeMeshes.Count - 1);

        boid.ApplyVisuals(typeMeshes[typeIndex], typeMaterials[typeIndex]);

        GameObject typePrefab = typePrefabs[typeIndex];
        if (typePrefab != null)
        {
            EnemySettings enemySettings = typePrefab.GetComponent<EnemySettings>();
            if (enemySettings != null)
            {
                boid.ApplyHealth(enemySettings.health);
                boid.ApplyCollisionAttack(enemySettings.damage);
                boid.ApplyExperienceAdded(enemySettings.experiencePoints);
            }
        }
    }

    public void SetEnemySpawnType(int typeIndex)
    {
        enemyType = typeIndex;
        RefreshSpawnGenerationFromType();
    }

    public void UnlockSpawn()
    {
        spawnLocked = false;
    }

    public void StartNosediveToFloor()
    {
        if (isNosedivingToFloor)
        {
            return;
        }

        spawnLocked = true;
        cullOldOffscreenBoids = false;
        isNosedivingToFloor = true;

        ApplyNosediveVelocityToActiveBoids();
    }

    private void UpdateNosediveToFloor()
    {
        if (!boidArray.IsCreated || !activeBoidIndices.IsCreated || boidTransforms == null)
        {
            return;
        }

        float floorY = nosediveFloorWorldY;
        float speed = Mathf.Max(0f, nosediveSpeed);
        float moveDistance = speed * Time.unscaledDeltaTime;
        float3 diveVelocity = new float3(0f, -speed, 0f);

        for (int activeSlot = 0; activeSlot < activeBoidCount; activeSlot++)
        {
            int index = activeBoidIndices[activeSlot];
            if (!IsValidActiveBoidIndex(index))
            {
                continue;
            }

            BoidData boid = boidArray[index];
            if (boid.position.y > floorY)
            {
                boid.position.y = Mathf.Max(floorY, boid.position.y - moveDistance);
                boid.velocity = diveVelocity;
            }
            else
            {
                boid.velocity = float3.zero;
            }

            boidArray[index] = boid;
            SyncBoidTransform(index);
        }
    }

    private void ApplyNosediveVelocityToActiveBoids()
    {
        if (!boidArray.IsCreated || !activeBoidIndices.IsCreated || boidTransforms == null)
        {
            return;
        }

        float speed = Mathf.Max(0f, nosediveSpeed);
        float3 diveVelocity = new float3(0f, -speed, 0f);

        for (int activeSlot = 0; activeSlot < activeBoidCount; activeSlot++)
        {
            int index = activeBoidIndices[activeSlot];
            if (!IsValidActiveBoidIndex(index))
            {
                continue;
            }

            BoidData boid = boidArray[index];
            boid.velocity = diveVelocity;
            boidArray[index] = boid;
            SyncBoidTransform(index);
        }
    }

    private void SetBoidVelocity(int index, float3 velocity)
    {
        SetBoidVelocity(boidArrayA, index, velocity);
        SetBoidVelocity(boidArrayB, index, velocity);
        SetBoidVelocity(boidArray, index, velocity);
    }

    private void ClampBoidVelocity(int index, float maxSpeed)
    {
        ClampBoidVelocity(boidArrayA, index, maxSpeed);
        ClampBoidVelocity(boidArrayB, index, maxSpeed);
        ClampBoidVelocity(boidArray, index, maxSpeed);
    }

    private static void SetBoidVelocity(NativeArray<BoidData> boids, int index, float3 velocity)
    {
        if (!boids.IsCreated || index < 0 || index >= boids.Length)
        {
            return;
        }

        BoidData boid = boids[index];
        boid.velocity = velocity;
        boids[index] = boid;
    }

    private static void ClampBoidVelocity(NativeArray<BoidData> boids, int index, float maxSpeed)
    {
        if (!boids.IsCreated || index < 0 || index >= boids.Length)
        {
            return;
        }

        float clampedSpeed = math.max(0f, maxSpeed);
        BoidData boid = boids[index];
        float speed = math.length(boid.velocity);

        if (speed > clampedSpeed && speed > 0.0001f)
        {
            boid.velocity = boid.velocity / speed * clampedSpeed;
            boids[index] = boid;
        }
    }

    private bool IsValidBoidIndex(int index)
    {
        return index >= 0 && index < maxBoids;
    }

    private bool IsValidActiveBoidIndex(int index)
    {
        return index >= 0 && index < maxBoids && boidActive != null && boidActive[index];
    }

    private void UpdateEnemyTypeFromTimeline()
    {
        if (!scaleEnemyTypeByGameTime) return;
        if (typePrefabs == null || typePrefabs.Count == 0) return;

        float typeDuration = Mathf.Max(0.0001f, secondsPerEnemyType);
        float elapsedTime = gameTime != null ? gameTime.Value : Time.timeSinceLevelLoad;
        int timelineGeneration = Mathf.Max(0, Mathf.FloorToInt(elapsedTime / typeDuration));

        currentSpawnGeneration = timelineGeneration;
        if (spawnLocked) return;

        enemyType = Mathf.Clamp(timelineGeneration, 0, typePrefabs.Count - 1);
        lastEnemyTypeForGeneration = CurrentEnemyType;
    }

    private void RefreshSpawnGenerationFromType()
    {
        if (scaleEnemyTypeByGameTime) return;

        int currentType = CurrentEnemyType;
        if (lastEnemyTypeForGeneration < 0)
        {
            lastEnemyTypeForGeneration = currentType;
            return;
        }

        if (currentType == lastEnemyTypeForGeneration) return;

        currentSpawnGeneration++;
        lastEnemyTypeForGeneration = currentType;
    }
}
