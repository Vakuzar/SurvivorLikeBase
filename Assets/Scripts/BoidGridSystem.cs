using UnityEngine;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Burst;
using Unity.Jobs;
using Unity.Mathematics;

public class BoidGridSystem : MonoBehaviour
{
    [Header("Grid Settings")]
    [SerializeField] float cellSize = 10f;
    [SerializeField] float maxDistanceFromCenter = 50f;

    [Header("Spatial Index Update")]
    [SerializeField] int spatialIndexPartitions = 1;

    [Header("Debug Visualization")]
    [SerializeField] bool previewInEditMode = true;
    [SerializeField] bool showGridGizmo = true;
    [SerializeField] bool drawCellBounds = true;
    [SerializeField] bool drawCellCenters = false;
    [SerializeField] float cellCenterSize = 0.1f;
    [SerializeField] int maxCellsToDraw = 4096;
    [SerializeField] Color gridColor = Color.cyan;
    [SerializeField] Color cellBoundsColor = Color.green;
    [SerializeField] Color cellCenterColor = Color.yellow;

    int3 gridSize;
    float3 gridOrigin;
    int totalCells;

    NativeArray<int> cellStartIndices;
    NativeArray<int> cellEndIndices;
    NativeArray<int> boidCellIndices;
    NativeArray<int> sortedIndices;
    NativeArray<int3> neighborOffsets;

    JobHandle gridJobHandle;
    int spatialIndexPartitionCursor;
    bool isInitialized;

    public float CellSize => cellSize;
    public float MaxDistanceFromCenter => maxDistanceFromCenter;
    public int3 GridSize => gridSize;
    public float3 GridOrigin => gridOrigin;
    public int TotalCells => totalCells;

    public NativeArray<int> CellStartIndices => cellStartIndices;
    public NativeArray<int> CellEndIndices => cellEndIndices;
    public NativeArray<int> BoidCellIndices => boidCellIndices;
    public NativeArray<int> SortedIndices => sortedIndices;
    public NativeArray<int3> NeighborOffsets => neighborOffsets;
    public bool IsInitialized => isInitialized;

    void OnValidate()
    {
        if (cellSize <= 0.01f) cellSize = 0.01f;
        if (maxDistanceFromCenter <= 0f) maxDistanceFromCenter = 1f;
        if (spatialIndexPartitions < 1) spatialIndexPartitions = 1;
        if (cellCenterSize <= 0f) cellCenterSize = 0.01f;
        if (maxCellsToDraw < 1) maxCellsToDraw = 1;

        RecalculateLayout();
    }

    void OnDisable()
    {
        Dispose();
    }

    void OnDestroy()
    {
        Dispose();
    }

    public void Initialize(int maxBoids)
    {
        if (maxBoids < 1) maxBoids = 1;

        RecalculateLayout();

        DisposeAllocatedArrays();

        boidCellIndices = new NativeArray<int>(maxBoids, Allocator.Persistent);
        sortedIndices   = new NativeArray<int>(maxBoids, Allocator.Persistent);
        cellStartIndices = new NativeArray<int>(totalCells, Allocator.Persistent);
        cellEndIndices   = new NativeArray<int>(totalCells, Allocator.Persistent);
        neighborOffsets  = new NativeArray<int3>(13, Allocator.Persistent);

        neighborOffsets[0]  = new int3(0, 0, 0);
        neighborOffsets[1]  = new int3(1, 0, 0);
        neighborOffsets[2]  = new int3(-1, 0, 0);
        neighborOffsets[3]  = new int3(0, 1, 0);
        neighborOffsets[4]  = new int3(0, -1, 0);
        neighborOffsets[5]  = new int3(0, 0, 1);
        neighborOffsets[6]  = new int3(0, 0, -1);
        neighborOffsets[7]  = new int3(1, 1, 0);
        neighborOffsets[8]  = new int3(1, -1, 0);
        neighborOffsets[9]  = new int3(-1, 1, 0);
        neighborOffsets[10] = new int3(-1, -1, 0);
        neighborOffsets[11] = new int3(0, 1, 1);
        neighborOffsets[12] = new int3(0, -1, -1);

        isInitialized = true;
    }

    public void SetBoidCellIndex(int boidIndex, float3 boidPosition)
    {
        if (!isInitialized) return;
        if (boidIndex < 0 || boidIndex >= boidCellIndices.Length) return;

        CompleteSpatialIndexJobs();
        boidCellIndices[boidIndex] = GetFlatCellIndex(boidPosition);
    }

    public void BuildGrid(NativeArray<BoidData> boids, NativeArray<int> activeBoidIndices, int activeBoidCount)
    {
        if (!isInitialized) return;

        CompleteSpatialIndexJobs();

        JobHandle clearHandle = new ClearCellRangesJob
        {
            cellStartIndices = cellStartIndices,
            cellEndIndices = cellEndIndices
        }.Schedule(totalCells, 64);

        if (activeBoidCount <= 0)
        {
            gridJobHandle = clearHandle;
            CompleteSpatialIndexJobs();
            return;
        }

        JobHandle buildHandle = new UpdateSpatialIndexPartitionJob
        {
            boids = boids,
            activeBoidIndices = activeBoidIndices,
            boidCellIndices = boidCellIndices,
            gridOrigin = gridOrigin,
            gridSize = gridSize,
            cellSize = cellSize,
            startActiveSlot = 0
        }.Schedule(activeBoidCount, 64);

        JobHandle writeSortedIndicesHandle = new WriteSortedIndicesJob
        {
            activeBoidIndices = activeBoidIndices,
            sortedIndices = sortedIndices
        }.Schedule(activeBoidCount, 64);

        JobHandle indexWriteHandle = JobHandle.CombineDependencies(buildHandle, writeSortedIndicesHandle);
        gridJobHandle = JobHandle.CombineDependencies(clearHandle, indexWriteHandle);
        CompleteSpatialIndexJobs();
    }

    public void RebuildSpatialIndex(NativeArray<BoidData> boids, NativeArray<int> activeBoidIndices, int activeBoidCount)
    {
        if (!isInitialized) return;

        CompleteSpatialIndexJobs();

        JobHandle clearHandle = new ClearCellRangesJob
        {
            cellStartIndices = cellStartIndices,
            cellEndIndices = cellEndIndices
        }.Schedule(totalCells, 64);

        if (activeBoidCount <= 0)
        {
            gridJobHandle = clearHandle;
            CompleteSpatialIndexJobs();
            return;
        }

        int partitionCount = Mathf.Clamp(spatialIndexPartitions, 1, activeBoidCount);
        if (spatialIndexPartitionCursor >= partitionCount)
        {
            spatialIndexPartitionCursor = 0;
        }

        GetPartitionRange(activeBoidCount, partitionCount, spatialIndexPartitionCursor, out int startActiveSlot, out int partitionLength);
        spatialIndexPartitionCursor = (spatialIndexPartitionCursor + 1) % partitionCount;

        JobHandle updatePartitionHandle = new UpdateSpatialIndexPartitionJob
        {
            boids = boids,
            activeBoidIndices = activeBoidIndices,
            boidCellIndices = boidCellIndices,
            gridOrigin = gridOrigin,
            gridSize = gridSize,
            cellSize = cellSize,
            startActiveSlot = startActiveSlot
        }.Schedule(partitionLength, 64);

        JobHandle writeSortedIndicesHandle = new WriteSortedIndicesJob
        {
            activeBoidIndices = activeBoidIndices,
            sortedIndices = sortedIndices,
        }.Schedule(activeBoidCount, 64);

        JobHandle indexReadyHandle = JobHandle.CombineDependencies(updatePartitionHandle, writeSortedIndicesHandle);

        JobHandle sortHandle = NativeSortExtension.ScheduleSortByCellIndex(
            boidCellIndices,
            sortedIndices.GetSubArray(0, activeBoidCount),
            indexReadyHandle);

        JobHandle rangeDependency = JobHandle.CombineDependencies(clearHandle, sortHandle);
        gridJobHandle = new BuildCellRangesJob
        {
            sortedIndices = sortedIndices,
            boidCellIndices = boidCellIndices,
            cellStartIndices = cellStartIndices,
            cellEndIndices = cellEndIndices,
            activeBoidCount = activeBoidCount
        }.Schedule(activeBoidCount, 64, rangeDependency);

        CompleteSpatialIndexJobs();
    }

    public void BuildAndSortGrid(NativeArray<BoidData> boids, NativeArray<int> activeBoidIndices, int activeBoidCount)
    {
        RebuildSpatialIndex(boids, activeBoidIndices, activeBoidCount);
    }

    public void RebuildFullSpatialIndex(NativeArray<BoidData> boids, NativeArray<int> activeBoidIndices, int activeBoidCount)
    {
        if (!isInitialized) return;

        CompleteSpatialIndexJobs();

        JobHandle clearHandle = new ClearCellRangesJob
        {
            cellStartIndices = cellStartIndices,
            cellEndIndices = cellEndIndices
        }.Schedule(totalCells, 64);

        if (activeBoidCount <= 0)
        {
            gridJobHandle = clearHandle;
            CompleteSpatialIndexJobs();
            return;
        }

        JobHandle updateHandle = new UpdateSpatialIndexPartitionJob
        {
            boids = boids,
            activeBoidIndices = activeBoidIndices,
            boidCellIndices = boidCellIndices,
            gridOrigin = gridOrigin,
            gridSize = gridSize,
            cellSize = cellSize,
            startActiveSlot = 0
        }.Schedule(activeBoidCount, 64);

        JobHandle writeSortedIndicesHandle = new WriteSortedIndicesJob
        {
            activeBoidIndices = activeBoidIndices,
            sortedIndices = sortedIndices
        }.Schedule(activeBoidCount, 64);

        JobHandle indexReadyHandle = JobHandle.CombineDependencies(updateHandle, writeSortedIndicesHandle);

        JobHandle sortHandle = NativeSortExtension.ScheduleSortByCellIndex(
            boidCellIndices,
            sortedIndices.GetSubArray(0, activeBoidCount),
            indexReadyHandle);

        JobHandle rangeDependency = JobHandle.CombineDependencies(clearHandle, sortHandle);
        gridJobHandle = new BuildCellRangesJob
        {
            sortedIndices = sortedIndices,
            boidCellIndices = boidCellIndices,
            cellStartIndices = cellStartIndices,
            cellEndIndices = cellEndIndices,
            activeBoidCount = activeBoidCount
        }.Schedule(activeBoidCount, 64, rangeDependency);

        CompleteSpatialIndexJobs();
    }

    public void SortGrid(int activeBoidCount)
    {
        if (!isInitialized) return;
        if (activeBoidCount <= 0) return;

        CompleteSpatialIndexJobs();

        gridJobHandle = NativeSortExtension.ScheduleSortByCellIndex(
            boidCellIndices,
            sortedIndices.GetSubArray(0, activeBoidCount));

        gridJobHandle = new BuildCellRangesJob
        {
            sortedIndices = sortedIndices,
            boidCellIndices = boidCellIndices,
            cellStartIndices = cellStartIndices,
            cellEndIndices = cellEndIndices,
            activeBoidCount = activeBoidCount
        }.Schedule(activeBoidCount, 64, gridJobHandle);

        CompleteSpatialIndexJobs();
    }

    void RecalculateLayout()
    {
        Vector3 center = transform.position;

        float diameter = maxDistanceFromCenter * 2f;

        int cellsPerAxis = Mathf.Max(1, Mathf.CeilToInt(diameter / cellSize));

        gridSize = new int3(cellsPerAxis, cellsPerAxis, cellsPerAxis);

        float3 totalSize = new float3(
            gridSize.x * cellSize,
            gridSize.y * cellSize,
            gridSize.z * cellSize);

        gridOrigin = (float3)center - totalSize * 0.5f;
        totalCells = math.max(1, gridSize.x * gridSize.y * gridSize.z);
    }

    void Dispose()
    {
        CompleteSpatialIndexJobs();
        DisposeAllocatedArrays();
        isInitialized = false;
    }

    void CompleteSpatialIndexJobs()
    {
        gridJobHandle.Complete();
        gridJobHandle = default;
    }

    int GetFlatCellIndex(float3 boidPosition)
    {
        float3 pos = boidPosition - gridOrigin;
        int3 cell = (int3)math.floor(pos / cellSize);
        cell = math.clamp(cell, new int3(0), gridSize - 1);

        return cell.x + gridSize.x * (cell.y + gridSize.y * cell.z);
    }

    static void GetPartitionRange(int itemCount, int partitionCount, int partitionIndex, out int start, out int length)
    {
        int baseLength = itemCount / partitionCount;
        int remainder = itemCount % partitionCount;

        length = baseLength + (partitionIndex < remainder ? 1 : 0);
        start = partitionIndex * baseLength + math.min(partitionIndex, remainder);
    }

    void DisposeAllocatedArrays()
    {
        if (boidCellIndices.IsCreated) boidCellIndices.Dispose();
        if (sortedIndices.IsCreated)   sortedIndices.Dispose();
        if (cellStartIndices.IsCreated) cellStartIndices.Dispose();
        if (cellEndIndices.IsCreated)   cellEndIndices.Dispose();
        if (neighborOffsets.IsCreated)  neighborOffsets.Dispose();
    }

    void OnDrawGizmos()
    {
        if (!showGridGizmo) return;
        if (!Application.isPlaying && !previewInEditMode) return;

        RecalculateLayout();

        Vector3 totalSize = new Vector3(
            gridSize.x * cellSize,
            gridSize.y * cellSize,
            gridSize.z * cellSize);

        Vector3 center = (Vector3)gridOrigin + totalSize * 0.5f;

        Gizmos.color = gridColor;
        Gizmos.DrawWireCube(center, totalSize);

        int cellsDrawn = 0;
        int cellsLimit = Mathf.Max(1, maxCellsToDraw);

        for (int z = 0; z < gridSize.z; z++)
        {
            for (int y = 0; y < gridSize.y; y++)
            {
                for (int x = 0; x < gridSize.x; x++)
                {
                    if (cellsDrawn >= cellsLimit)
                    {
                        return;
                    }

                    Vector3 cellCenter = (Vector3)gridOrigin + new Vector3(
                        (x + 0.5f) * cellSize,
                        (y + 0.5f) * cellSize,
                        (z + 0.5f) * cellSize);

                    if (drawCellBounds)
                    {
                        Gizmos.color = cellBoundsColor;
                        Gizmos.DrawWireCube(cellCenter, Vector3.one * cellSize);
                    }

                    if (drawCellCenters)
                    {
                        Gizmos.color = cellCenterColor;
                        Gizmos.DrawCube(cellCenter, Vector3.one * cellCenterSize);
                    }

                    cellsDrawn++;
                }
            }
        }
    }

    [BurstCompile]
    struct ClearCellRangesJob : IJobParallelFor
    {
        public NativeArray<int> cellStartIndices;
        public NativeArray<int> cellEndIndices;

        public void Execute(int index)
        {
            cellStartIndices[index] = -1;
            cellEndIndices[index] = -1;
        }
    }

    [BurstCompile]
    struct UpdateSpatialIndexPartitionJob : IJobParallelFor
    {
        [ReadOnly] public NativeArray<BoidData> boids;
        [ReadOnly] public NativeArray<int> activeBoidIndices;

        [NativeDisableParallelForRestriction]
        public NativeArray<int> boidCellIndices;

        public float3 gridOrigin;
        public int3 gridSize;
        public float cellSize;
        public int startActiveSlot;

        public void Execute(int index)
        {
            int activeSlot = startActiveSlot + index;
            int boidIndex = activeBoidIndices[activeSlot];
            float3 pos = boids[boidIndex].position - gridOrigin;
            int3 cell = (int3)math.floor(pos / cellSize);
            cell = math.clamp(cell, new int3(0), gridSize - 1);

            int flat = cell.x + gridSize.x * (cell.y + gridSize.y * cell.z);

            boidCellIndices[boidIndex] = flat;
        }
    }

    [BurstCompile]
    struct WriteSortedIndicesJob : IJobParallelFor
    {
        [ReadOnly] public NativeArray<int> activeBoidIndices;

        public NativeArray<int> sortedIndices;

        public void Execute(int index)
        {
            int boidIndex = activeBoidIndices[index];
            sortedIndices[index] = boidIndex;
        }
    }

    [BurstCompile]
    struct BuildCellRangesJob : IJobParallelFor
    {
        [ReadOnly] public NativeArray<int> sortedIndices;
        [ReadOnly] public NativeArray<int> boidCellIndices;

        [NativeDisableParallelForRestriction]
        public NativeArray<int> cellStartIndices;

        [NativeDisableParallelForRestriction]
        public NativeArray<int> cellEndIndices;

        public int activeBoidCount;

        public void Execute(int index)
        {
            int sortedIdx = sortedIndices[index];
            int cellIdx = boidCellIndices[sortedIdx];

            bool isFirstInCell = index == 0 || boidCellIndices[sortedIndices[index - 1]] != cellIdx;
            bool isLastInCell = index == activeBoidCount - 1 || boidCellIndices[sortedIndices[index + 1]] != cellIdx;

            if (isFirstInCell)
            {
                cellStartIndices[cellIdx] = index;
            }

            if (isLastInCell)
            {
                cellEndIndices[cellIdx] = index;
            }
        }
    }
}
