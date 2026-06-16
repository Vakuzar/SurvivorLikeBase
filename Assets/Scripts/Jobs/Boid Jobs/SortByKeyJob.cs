using Unity.Collections;
using Unity.Jobs;
using Unity.Burst;

// Helper for sorting one array based on another (key/index sort)
[BurstCompile]
public struct SortByKeyJob : IJob
{
    public NativeArray<int> keys;
    public NativeArray<int> indices;

    public void Execute()
    {
        int length = keys.Length;
        for (int i = 0; i < length - 1; i++)
        {
            for (int j = i + 1; j < length; j++)
            {
                if (keys[indices[i]] > keys[indices[j]])
                {
                    int temp = indices[i];
                    indices[i] = indices[j];
                    indices[j] = temp;
                }
            }
        }
    }
}

public static class NativeSortExtension
{
    public static void SortByCellIndex(NativeArray<int> cellIndices, NativeArray<int> sortedIndices)
    {
        ScheduleSortByCellIndex(cellIndices, sortedIndices).Complete();
    }

    public static JobHandle ScheduleSortByCellIndex(
        NativeArray<int> cellIndices,
        NativeArray<int> sortedIndices,
        JobHandle dependency = default)
    {
        dependency.Complete();

        return Unity.Collections.NativeSortExtension
            .SortJob(sortedIndices, new CellIndexComparer(cellIndices))
            .Schedule();
    }

    private struct CellIndexComparer : System.Collections.Generic.IComparer<int>
    {
        [ReadOnly] private NativeArray<int> keys;

        public CellIndexComparer(NativeArray<int> keys)
        {
            this.keys = keys;
        }

        public int Compare(int x, int y)
        {
            return keys[x].CompareTo(keys[y]);
        }
    }
}
