using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs;
using Unity.Mathematics;

[BurstCompile]
public struct BoidFlockingJob : IJobParallelFor
{
    [ReadOnly] public NativeArray<BoidData> boids;
    [ReadOnly] public NativeArray<bool>     aggroStates;
    [ReadOnly] public NativeArray<float3>   obstacleAvoidanceForces;
    [ReadOnly] public NativeArray<int>      boidCellIndices;
    [ReadOnly] public NativeArray<int>      cellStartIndices;
    [ReadOnly] public NativeArray<int>      cellEndIndices;
    [ReadOnly] public NativeArray<int3>     neighborOffsets;
    [ReadOnly] public NativeArray<int>      sortedIndices;
    [ReadOnly] public NativeArray<int>      boidTypes;
    [ReadOnly] public NativeArray<Unity.Mathematics.Random> boidRandoms;
    [ReadOnly] public NativeArray<float>    boidMaxSpeeds;
    [ReadOnly] public NativeArray<float>    boidChargeRadii;
    [ReadOnly] public NativeArray<float>    boidStunnedUntil;
    [ReadOnly] public NativeArray<float>    boidSlowMultipliers;
    [ReadOnly] public NativeArray<float>    boidSlowedUntil;
    [ReadOnly] public NativeArray<float3>   targetPositions;
    [ReadOnly] public NativeArray<float3>   commanderPositions;

    [NativeDisableParallelForRestriction]
    public NativeArray<BoidData> resultBoids;

    public float perceptionRadius;
    public float avoidanceRadius;
    public float maxSteerForce;
    public float maxTurnRate;
    public float brakingSteerMultiplier;

    public float cohesionWeight;
    public float alignmentWeight;
    public float separationWeight;

    public float  playerAttractRadius;
    public float  playerFollowStrength;
    public float  playerChargeStrength;
    public float3 playerPosition;
    public int    targetCount;

    public float3 flockCenter;
    public float  maxDistanceFromCenter;
    public float  centerPullStrength;

    public float  obstacleAvoidanceStrength;
    public bool   allowAttack;

    public float  deltaTime;
    public float  currentTime;

    public float  cellSize;
    public int3   gridSize;

    public int    maxCloseCount;
    public float  wanderStrength;
    public float  maxHeight;
    public float  heightPullStrength;
    public float  constantCenterPullStrength;
    public float  avoidancePriority;

    public int   commanderEffectRadius;
    public int   commanderCount;
    public float commanderInfluenceWeight;

    public void Execute(int jobIndex)
    {
        int boidIndex = sortedIndices[jobIndex];
        int myType    = boidTypes[boidIndex];

        BoidData boid = boids[boidIndex];
        float3   pos  = boid.position;
        float3   vel  = boid.velocity;

        if (currentTime < boidStunnedUntil[boidIndex])
        {
            resultBoids[boidIndex] = new BoidData { position = pos, velocity = float3.zero };
            return;
        }

        float thisMaxSpeed = boidMaxSpeeds[boidIndex];
        if (currentTime < boidSlowedUntil[boidIndex])
        {
            thisMaxSpeed *= math.clamp(boidSlowMultipliers[boidIndex], 0.01f, 1f);
        }

        float thisChargeRadius = boidChargeRadii[boidIndex];
        float thisChargeRadiusSq = thisChargeRadius * thisChargeRadius;
        float perceptionSq = perceptionRadius * perceptionRadius;
        float avoidanceSq  = avoidanceRadius * avoidanceRadius;
        float attractRadiusSq = playerAttractRadius * playerAttractRadius;
        float commanderRadius = commanderEffectRadius;
        float commanderRadiusSq = commanderRadius * commanderRadius;

        float3 avoid      = obstacleAvoidanceForces[boidIndex];
        bool   isAvoiding = !math.all(avoid == float3.zero);

        float cohesionW       = cohesionWeight;
        float alignmentW      = alignmentWeight;
        float separationW     = separationWeight;
        float wanderW         = wanderStrength;
        float centerPullW     = centerPullStrength;
        float constCenterPullW = constantCenterPullStrength;
        float playerFollowW   = playerFollowStrength;

        if (isAvoiding)
        {
            cohesionW        *= avoidancePriority;
            alignmentW       *= avoidancePriority;
            separationW      *= avoidancePriority;
            wanderW          *= avoidancePriority;
            centerPullW      *= avoidancePriority;
            constCenterPullW *= avoidancePriority;
            playerFollowW    *= avoidancePriority;
        }

        if (isAvoiding)
        {
            float3 avoidanceAccel = math.clamp(avoid * thisMaxSpeed - vel, -maxSteerForce, maxSteerForce)
                                    * obstacleAvoidanceStrength;
            vel = ApplyMomentum(vel, avoidanceAccel, deltaTime, thisMaxSpeed, maxSteerForce,
                                brakingSteerMultiplier * 4f, maxTurnRate * 4f);

            pos += vel * deltaTime;

            resultBoids[boidIndex] = new BoidData { position = pos, velocity = vel };
            return;
        }

        bool   isInfluenced          = false;
        float3 nearestCommanderPos   = float3.zero;
        float  nearestCommanderDistSq = commanderRadiusSq + 1f;
        bool   hasCommander          = false;

        for (int i = 0; i < commanderCount; i++)
        {
            float3 commanderPosition = commanderPositions[i];
            float3 toCommander = commanderPosition - pos;
            float  distSq      = math.lengthsq(toCommander);

            if (distSq < commanderRadiusSq)
            {
                isInfluenced = true;
                if (distSq < nearestCommanderDistSq)
                {
                    nearestCommanderPos    = commanderPosition;
                    nearestCommanderDistSq = distSq;
                    hasCommander           = true;
                }
            }
        }

        if (isInfluenced)
        {
            cohesionW   *= commanderInfluenceWeight;
            alignmentW  *= commanderInfluenceWeight;
            separationW *= commanderInfluenceWeight;
        }

        float3 nearestTargetPos = playerPosition;
        float  nearestDistSq    = float.MaxValue;

        if (allowAttack)
        {
            nearestDistSq = math.lengthsq(playerPosition - pos);

            for (int i = 0; i < targetCount; i++)
            {
                float3 targetPosition = targetPositions[i];
                float distanceSq = math.lengthsq(targetPosition - pos);
                if (distanceSq < attractRadiusSq && distanceSq < nearestDistSq)
                {
                    nearestTargetPos = targetPosition;
                    nearestDistSq = distanceSq;
                }
            }
        }

        bool aggro    = aggroStates[boidIndex];
        bool tooClose = allowAttack && nearestDistSq < thisChargeRadiusSq;

        float3 center        = float3.zero;
        float3 align         = float3.zero;
        float3 separation    = float3.zero;
        float3 closeAvg      = float3.zero;
        int    neighborCount = 0;
        int    closeCount    = 0;

        int3 cell3D = Get3DCellFromIndex(boidCellIndices[boidIndex], gridSize);

        for (int ni = 0; ni < neighborOffsets.Length; ni++)
        {
            int3 nbrCell = cell3D + neighborOffsets[ni];
            if (math.any(nbrCell < 0) || math.any(nbrCell >= gridSize))
            {
                continue;
            }

            int flat  = nbrCell.x + gridSize.x * (nbrCell.y + gridSize.y * nbrCell.z);
            int start = cellStartIndices[flat];
            int end   = cellEndIndices[flat];

            if (start == -1)
            {
                continue;
            }

            for (int si = start; si <= end; si++)
            {
                int otherIndex = sortedIndices[si];
                if (otherIndex == boidIndex)
                {
                    continue;
                }

                float3 toOther = boids[otherIndex].position - pos;
                float  distSq  = math.lengthsq(toOther);

                if (distSq < perceptionSq)
                {
                    int otherType = boidTypes[otherIndex];

                    if (otherType == myType)
                    {
                        center += boids[otherIndex].position;
                        align  += boids[otherIndex].velocity;
                        neighborCount++;
                    }

                    if (distSq < avoidanceSq)
                    {
                        float dist = math.sqrt(distSq);
                        separation += math.normalizesafe(pos - boids[otherIndex].position) *
                                      (avoidanceRadius - dist) / avoidanceRadius;
                        closeAvg += boids[otherIndex].position;
                        closeCount++;
                    }
                }
            }
        }

        float3 accel = float3.zero;

        if (closeCount > maxCloseCount)
        {
            float3 panicAccel = math.normalizesafe(pos - closeAvg / closeCount) * thisMaxSpeed;
            vel = ApplyMomentum(vel, panicAccel, deltaTime, thisMaxSpeed, maxSteerForce,
                                brakingSteerMultiplier, maxTurnRate);

            pos += vel * deltaTime;
            resultBoids[boidIndex] = new BoidData { position = pos, velocity = vel };
            return;
        }

        if (allowAttack && (aggro || tooClose))
        {
            if (closeCount > 0)
            {
                accel += math.clamp(math.normalizesafe(separation) * thisMaxSpeed - vel,
                                    -maxSteerForce, maxSteerForce) * separationW;
            }

            float3 charge = math.clamp(math.normalizesafe(nearestTargetPos - pos) * thisMaxSpeed - vel,
                                       -maxSteerForce, maxSteerForce);
            accel += charge * playerChargeStrength;
        }
        else
        {
            if (neighborCount > 0)
            {
                float3 avgCenter   = center / neighborCount;
                float3 avgVelocity = align  / neighborCount;

                accel += math.clamp(
                            math.normalizesafe(avgCenter - pos) * thisMaxSpeed - vel,
                            -maxSteerForce, maxSteerForce) * cohesionW;

                accel += math.clamp(
                            math.normalizesafe(avgVelocity) * thisMaxSpeed - vel,
                            -maxSteerForce, maxSteerForce) * alignmentW;

                accel += math.clamp(
                            math.normalizesafe(separation) * thisMaxSpeed - vel,
                            -maxSteerForce, maxSteerForce) * separationW;
            }

            if (allowAttack && nearestDistSq < attractRadiusSq)
            {
                accel += math.clamp(
                            math.normalizesafe(nearestTargetPos - pos) * thisMaxSpeed - vel,
                            -maxSteerForce, maxSteerForce) * playerFollowW;
            }

            if (hasCommander)
            {
                accel += math.clamp(
                            math.normalizesafe(nearestCommanderPos - pos) * thisMaxSpeed - vel,
                            -maxSteerForce, maxSteerForce) * commanderInfluenceWeight;
            }

            float3 wanderDir = boidRandoms[boidIndex].NextFloat3Direction();
            accel += math.clamp(
                        wanderDir * thisMaxSpeed - vel,
                        -maxSteerForce, maxSteerForce) * wanderW;
        }

        // --- Soft boundary falloff around maxDistanceFromCenter ---

        float distSqToCenter = math.lengthsq(pos - flockCenter);
        if (maxDistanceFromCenter > 0.001f && distSqToCenter > 0.001f)
        {
            float distToCenter     = math.sqrt(distSqToCenter);
            float softBoundaryStart = maxDistanceFromCenter * 0.72f;

            if (distToCenter > softBoundaryStart)
            {
                float boundaryRange = math.max(0.001f, maxDistanceFromCenter - softBoundaryStart);
                float edgeT = math.saturate((distToCenter - softBoundaryStart) / boundaryRange);
                edgeT = edgeT * edgeT * (3f - 2f * edgeT);

                float3 toCenterDir = math.normalizesafe(flockCenter - pos);
                float3 centerVel   = toCenterDir * thisMaxSpeed;
                float3 centerSteer = math.clamp(centerVel - vel, -maxSteerForce, maxSteerForce);

                float boundaryPull = centerPullW * math.lerp(0.25f, 2.5f, edgeT);
                if (distToCenter > maxDistanceFromCenter)
                {
                    boundaryPull += centerPullW * 2f;
                }

                accel += centerSteer * boundaryPull;

                float3 outwardDir = -toCenterDir;
                float outwardSpeed = math.max(0f, math.dot(vel, outwardDir));
                accel -= outwardDir * outwardSpeed * boundaryPull * edgeT;
            }
        }

        // Baseline constant pull toward center (keeps flock generally orbiting)
        {
            float3 centerDesired = math.normalizesafe(flockCenter - pos) * thisMaxSpeed;
            float3 centerSteer   = math.clamp(centerDesired - vel, -maxSteerForce, maxSteerForce);
            accel += centerSteer * constCenterPullW;
        }

        if (pos.y > maxHeight)
        {
            accel += math.clamp(new float3(0f, -1f, 0f) * thisMaxSpeed - vel,
                                -maxSteerForce, maxSteerForce) * heightPullStrength;
        }

        vel = ApplyMomentum(vel, accel, deltaTime, thisMaxSpeed, maxSteerForce,
                            brakingSteerMultiplier, maxTurnRate);

        pos += vel * deltaTime;

        resultBoids[boidIndex] = new BoidData { position = pos, velocity = vel };
    }

    static int3 Get3DCellFromIndex(int idx, int3 size)
    {
        int z = idx / (size.x * size.y);
        int y = (idx - z * size.x * size.y) / size.x;
        int x = idx % size.x;
        return new int3(x, y, z);
    }

    static float3 ApplyMomentum(
        float3 currentVelocity,
        float3 acceleration,
        float deltaTime,
        float maxSpeed,
        float maxSteerForce,
        float brakingSteerMultiplier,
        float maxTurnRate)
    {
        float3 nextVelocity = currentVelocity + acceleration * deltaTime;

        float currentSpeed = math.length(currentVelocity);
        float nextSpeed = math.length(nextVelocity);

        if (nextSpeed > maxSpeed && nextSpeed > 0.0001f)
        {
            nextVelocity = nextVelocity / nextSpeed * maxSpeed;
            nextSpeed = maxSpeed;
        }

        if (currentSpeed > 0.0001f && nextSpeed > 0.0001f)
        {
            float maxBrakePerSecond = math.max(0f, maxSteerForce * brakingSteerMultiplier);
            if (maxBrakePerSecond > 0f && nextSpeed < currentSpeed)
            {
                float minSpeed = math.max(0f, currentSpeed - maxBrakePerSecond * deltaTime);
                if (nextSpeed < minSpeed)
                {
                    float3 fallbackDirection = currentVelocity / currentSpeed;
                    nextVelocity = math.normalizesafe(nextVelocity, fallbackDirection) * minSpeed;
                    nextSpeed = minSpeed;
                }
            }

            float maxTurnRadians = math.radians(maxTurnRate) * deltaTime;
            if (maxTurnRadians > 0f)
            {
                float3 currentDirection = currentVelocity / currentSpeed;
                float3 nextDirection = nextVelocity / nextSpeed;
                float angle = math.acos(math.clamp(math.dot(currentDirection, nextDirection), -1f, 1f));

                if (angle > maxTurnRadians)
                {
                    float turnT = maxTurnRadians / angle;
                    float3 limitedDirection = math.normalizesafe(
                        math.lerp(currentDirection, nextDirection, turnT),
                        currentDirection
                    );

                    nextVelocity = limitedDirection * nextSpeed;
                }
            }
        }

        nextSpeed = math.length(nextVelocity);
        if (nextSpeed > maxSpeed && nextSpeed > 0.0001f)
        {
            nextVelocity = nextVelocity / nextSpeed * maxSpeed;
        }

        return nextVelocity;
    }
}
