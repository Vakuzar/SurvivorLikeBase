// CityGenerator.cs (Updated – removed name-based check for rock instances; now uses HexCell component for robustness. Full script, complete and ready to copy-paste)
using UnityEngine;
using System.Collections.Generic;
using System.Linq;

public class CityGenerator : MonoBehaviour
{
    [System.Serializable]
    public class CityZone
    {
        [System.Serializable]
        public class PrefabEntry
        {
            public GameObject prefab;
            // -1 = no exact requirement (used as filler), >=0 = exact count to spawn in this zone
            public int instanceCount = -1;
        }

        public string name;
        public List<int> rings = new List<int>();
        public float minHeight;
        public float maxHeight;
        public List<PrefabEntry> prefabs = new List<PrefabEntry>();
    }

    [SerializeField] private HexGrid hexGrid;
    [SerializeField] private float castleHeight;
    [SerializeField] private List<CityZone> zones = new List<CityZone>();

    [Header("Bridge Parameters")]
    [SerializeField] private float bridgeWidth = 1f;     
    [SerializeField] private float bridgeHeight = 0.5f;  
    [SerializeField] private Material bridgeMaterial;
    [SerializeField] private float maxBridgeSlope = 30f; 
    [SerializeField] private float bridgeClearance = 10f;

    public void GenerateCity()
    {
        if (hexGrid == null) return;

        hexGrid.heightOverrides.Clear();
        hexGrid.elevationOverrides.Clear();

        int rad = hexGrid.radius;

        for (int q = -rad; q <= rad; q++)
        {
            int rMin = Mathf.Max(-rad, -q - rad);
            int rMax = Mathf.Min(rad, -q + rad);

            for (int r = rMin; r <= rMax; r++)
            {
                int s = -q - r;
                HexCoordinates coord = new HexCoordinates(q, s);
                int ring = Mathf.Max(Mathf.Abs(coord.X), Mathf.Max(Mathf.Abs(coord.Y), Mathf.Abs(coord.Z)));

                foreach (var zone in zones)
                {
                    if (zone.rings.Contains(ring))
                    {
                        hexGrid.heightOverrides[coord] = Random.Range(zone.minHeight, zone.maxHeight);
                        hexGrid.elevationOverrides[coord] = 0f;
                        break;
                    }
                }
            }
        }

        HexCoordinates[] castleCoordsArray =
        {
            new HexCoordinates(0, 0),
            new HexCoordinates(1, 0),
            new HexCoordinates(1, -1),
            new HexCoordinates(0, -1),
            new HexCoordinates(-1, 0),
            new HexCoordinates(-1, 1),
            new HexCoordinates(0, 1)
        };

        foreach (var coord in castleCoordsArray)
        {
            hexGrid.heightOverrides[coord] = castleHeight;
            hexGrid.elevationOverrides[coord] = 0f;
        }

        hexGrid.GenerateGrid(true);

        ClearCity();

        List<HexCoordinates> prefabSpawnCoords = new List<HexCoordinates>();
        Dictionary<HexCoordinates, CityZone> spawnZones = new Dictionary<HexCoordinates, CityZone>();
        Dictionary<CityZone, List<HexCoordinates>> zoneSpawnCoords = new Dictionary<CityZone, List<HexCoordinates>>();
        List<HexCoordinates> allConnectionCoords = new List<HexCoordinates>();
        HashSet<int> castleIndices = new HashSet<int>();

        for (int q = -rad; q <= rad; q++)
        {
            int rMin = Mathf.Max(-rad, -q - rad);
            int rMax = Mathf.Min(rad, -q + rad);

            for (int r = rMin; r <= rMax; r++)
            {
                int s = -q - r;
                HexCoordinates coord = new HexCoordinates(q, s);
                int ring = Mathf.Max(Mathf.Abs(coord.X), Mathf.Max(Mathf.Abs(coord.Y), Mathf.Abs(coord.Z)));

                CityZone currentZone = null;

                foreach (var zone in zones)
                {
                    if (zone.rings.Contains(ring) && zone.prefabs.Count > 0)
                    {
                        currentZone = zone;
                        break;
                    }
                }

                if (currentZone != null)
                {
                    float height = hexGrid.cellHeights[coord];
                    bool isTaller = true;
                    HexCoordinates[] neighbors = coord.GetNeighbors();

                    foreach (var neighbor in neighbors)
                    {
                        if (hexGrid.cellHeights.TryGetValue(neighbor, out float nHeight))
                        {
                            if (height <= nHeight)
                            {
                                isTaller = false;
                                break;
                            }
                        }
                    }

                    if (isTaller)
                    {
                        prefabSpawnCoords.Add(coord);
                        spawnZones[coord] = currentZone;

                        if (!zoneSpawnCoords.TryGetValue(currentZone, out List<HexCoordinates> zoneCoords))
                        {
                            zoneCoords = new List<HexCoordinates>();
                            zoneSpawnCoords[currentZone] = zoneCoords;
                        }
                        zoneCoords.Add(coord);

                        int index = allConnectionCoords.Count;
                        allConnectionCoords.Add(coord);

                        if (ring <= 1)
                        {
                            castleIndices.Add(index);
                        }
                    }
                }
            }
        }

        foreach (var coord in castleCoordsArray)
        {
            if (!allConnectionCoords.Contains(coord))
            {
                int index = allConnectionCoords.Count;
                allConnectionCoords.Add(coord);
                castleIndices.Add(index);
            }
        }

        List<Vector3> initialTopPositions = new List<Vector3>();

        foreach (var coord in allConnectionCoords)
        {
            Vector3 topLocal = hexGrid.cellBasePositions[coord] + Vector3.up * hexGrid.cellHeights[coord];
            initialTopPositions.Add(hexGrid.transform.TransformPoint(topLocal));
        }

        List<Edge> edges = GetAdjustedSpanningTree(initialTopPositions, castleIndices);

        // Slope adjustments
        foreach (var edge in edges)
        {
            int i1 = edge.from;
            int i2 = edge.to;

            HexCoordinates c1 = allConnectionCoords[i1];
            HexCoordinates c2 = allConnectionCoords[i2];

            float h1 = hexGrid.cellHeights[c1];
            float h2 = hexGrid.cellHeights[c2];

            float horizontal = Vector3.Distance(new Vector3(hexGrid.cellBasePositions[c1].x, 0f, hexGrid.cellBasePositions[c1].z),
                                               new Vector3(hexGrid.cellBasePositions[c2].x, 0f, hexGrid.cellBasePositions[c2].z));
            float vertical = Mathf.Abs(h1 - h2);
            float angle = Mathf.Atan(vertical / horizontal) * Mathf.Rad2Deg;

            if (angle > maxBridgeSlope)
            {
                float maxVertical = horizontal * Mathf.Tan(maxBridgeSlope * Mathf.Deg2Rad);
                float targetDiff = maxVertical;

                bool isCastle1 = GetRing(c1) <= 1;
                bool isCastle2 = GetRing(c2) <= 1;

                if (h1 > h2)
                {
                    if (isCastle1 && !isCastle2) hexGrid.heightOverrides[c2] = h2 + (vertical - targetDiff);
                    else if (!isCastle1 && isCastle2) hexGrid.heightOverrides[c1] = h1 - (vertical - targetDiff);
                    else if (!isCastle1 && !isCastle2) hexGrid.heightOverrides[c2] = h2 + (vertical - targetDiff);
                }
                else
                {
                    if (isCastle2 && !isCastle1) hexGrid.heightOverrides[c1] = h1 + (vertical - targetDiff);
                    else if (!isCastle2 && isCastle1) hexGrid.heightOverrides[c2] = h2 - (vertical - targetDiff);
                    else if (!isCastle1 && !isCastle2) hexGrid.heightOverrides[c1] = h1 + (vertical - targetDiff);
                }
            }
        }

        hexGrid.GenerateGrid(true);

        // Clearance
        foreach (var edge in edges)
        {
            HexCoordinates c1 = allConnectionCoords[edge.from];
            HexCoordinates c2 = allConnectionCoords[edge.to];

            List<HexCoordinates> intermediates = GetHexesBetween(c1, c2);

            float h1 = hexGrid.cellHeights[c1];
            float h2 = hexGrid.cellHeights[c2];

            float horizontal = Vector3.Distance(hexGrid.cellBasePositions[c1], hexGrid.cellBasePositions[c2]);
            float vertical = Mathf.Abs(h1 - h2);
            float dist = Mathf.Sqrt(horizontal * horizontal + vertical * vertical);

            float cosSlope = dist > 0f ? horizontal / dist : 1f;
            float offset = (bridgeHeight / 2f) * cosSlope;
            float minBottom = Mathf.Min(h1, h2) - offset - bridgeClearance;

            foreach (var inter in intermediates)
            {
                if (hexGrid.cellHeights.TryGetValue(inter, out float ph) && ph > minBottom)
                {
                    hexGrid.heightOverrides[inter] = minBottom;
                }
            }
        }

        hexGrid.GenerateGrid(true);

        // Collect actual top positions – now uses HexCell component (no name check, much more robust)
        Dictionary<HexCoordinates, Vector3> actualTopPositions = new Dictionary<HexCoordinates, Vector3>();
        int missingCount = 0;
        for (int i = 0; i < hexGrid.transform.childCount; i++)
        {
            Transform child = hexGrid.transform.GetChild(i);
            HexCell cell = child.GetComponent<HexCell>();
            if (cell != null)
            {
                HexPrefab hp = child.GetComponentInChildren<HexPrefab>();
                Vector3 topPos;
                if (hp != null && hp.topOfPrefab != null)
                {
                    topPos = hp.topOfPrefab.position;
                }
                else
                {
                    missingCount++;
                    Vector3 localTop = hexGrid.cellBasePositions[cell.coordinates] + Vector3.up * hexGrid.cellHeights[cell.coordinates];
                    topPos = hexGrid.transform.TransformPoint(localTop);
                }
                actualTopPositions[cell.coordinates] = topPos;
            }
        }

        if (missingCount > 0)
        {
            Debug.LogWarning($"CityGenerator: {missingCount} rocks missing HexPrefab or topOfPrefab – using fallback calculated tops");
        }

        // Spawn buildings
        GameObject prefabsContainer = new GameObject("SpawnedPrefabs");
        prefabsContainer.transform.SetParent(hexGrid.transform);

        foreach (var zoneKvp in zoneSpawnCoords)
        {
            CityZone zone = zoneKvp.Key;
            List<HexCoordinates> zoneCoords = new List<HexCoordinates>(zoneKvp.Value);
            HashSet<HexCoordinates> usedCoords = new HashSet<HexCoordinates>();

            foreach (var entry in zone.prefabs)
            {
                if (entry.instanceCount >= 0 && entry.prefab != null)
                {
                    int toPlace = Mathf.Min(entry.instanceCount, zoneCoords.Count - usedCoords.Count);
                    if (toPlace > 0)
                    {
                        List<HexCoordinates> selected = SelectSpreadOutCoords(zoneCoords, usedCoords, toPlace);
                        foreach (var coord in selected)
                        {
                            SpawnBuilding(entry.prefab, coord, actualTopPositions, prefabsContainer.transform);
                            usedCoords.Add(coord);
                        }
                    }
                }
            }

            List<GameObject> fillers = zone.prefabs
                .Where(e => e.instanceCount == -1 && e.prefab != null)
                .Select(e => e.prefab)
                .ToList();

            List<HexCoordinates> remaining = zoneCoords.Where(c => !usedCoords.Contains(c)).ToList();
            foreach (var coord in remaining)
            {
                if (fillers.Count > 0)
                {
                    GameObject fillerPrefab = fillers[Random.Range(0, fillers.Count)];
                    SpawnBuilding(fillerPrefab, coord, actualTopPositions, prefabsContainer.transform);
                }
            }
        }

        // Bridges
        List<Vector3> finalTopPositions = new List<Vector3>();
        foreach (var coord in allConnectionCoords)
        {
            if (actualTopPositions.TryGetValue(coord, out Vector3 top))
            {
                finalTopPositions.Add(top);
            }
            else
            {
                Vector3 localTop = hexGrid.cellBasePositions[coord] + Vector3.up * hexGrid.cellHeights[coord];
                finalTopPositions.Add(hexGrid.transform.TransformPoint(localTop));
            }
        }

        GameObject bridgesContainer = new GameObject("Bridges");
        bridgesContainer.transform.SetParent(hexGrid.transform);

        foreach (var edge in edges)
        {
            Vector3 a = finalTopPositions[edge.from];
            Vector3 b = finalTopPositions[edge.to];
            CreateBridge(a, b, bridgesContainer.transform);
        }
    }

    public void ClearCity()
    {
        if (hexGrid == null) return;

        for (int i = hexGrid.transform.childCount - 1; i >= 0; i--)
        {
            Transform child = hexGrid.transform.GetChild(i);
            if (child.name == "SpawnedPrefabs" || child.name == "Bridges")
            {
                DestroyImmediate(child.gameObject);
            }
        }
    }

    private void SpawnBuilding(GameObject prefab, HexCoordinates coord, Dictionary<HexCoordinates, Vector3> actualTopPositions, Transform parent)
    {
        if (prefab == null) return;

        Vector3 pos;
        if (actualTopPositions.TryGetValue(coord, out Vector3 topPos))
        {
            pos = topPos + Vector3.up * 0.1f;
        }
        else
        {
            Vector3 localTop = hexGrid.cellBasePositions[coord] + Vector3.up * hexGrid.cellHeights[coord];
            pos = hexGrid.transform.TransformPoint(localTop) + Vector3.up * 0.1f;
        }

        float yRot = Random.Range(0, 6) * 60f;
        Quaternion rot = Quaternion.Euler(0f, yRot, 0f);
        GameObject instance = Instantiate(prefab, pos, rot, parent);
        instance.isStatic = true;
    }

    private List<HexCoordinates> GetHexesBetween(HexCoordinates a, HexCoordinates b)
    {
        List<HexCoordinates> hexes = new List<HexCoordinates>();
        HashSet<HexCoordinates> uniqueHexes = new HashSet<HexCoordinates>();

        int N = GetHexDistance(a, b);
        for (int step = 1; step < N; step++)
        {
            float t = step / (float)N;

            float rx = a.X + t * (b.X - a.X);
            float ry = a.Y + t * (b.Y - a.Y);
            float rz = a.Z + t * (b.Z - a.Z);

            int iX = Mathf.RoundToInt(rx);
            int iY = Mathf.RoundToInt(ry);
            int iZ = Mathf.RoundToInt(rz);

            if (iX + iY + iZ != 0)
            {
                float dX = Mathf.Abs(rx - iX);
                float dY = Mathf.Abs(ry - iY);
                float dZ = Mathf.Abs(rz - iZ);

                if (dX > dY && dX > dZ)
                {
                    iX = -iY - iZ;
                }
                else if (dZ > dY)
                {
                    iZ = -iX - iY;
                }
            }

            HexCoordinates hex = new HexCoordinates(iX, iZ);
            if (!uniqueHexes.Contains(hex) && !hex.Equals(a) && !hex.Equals(b))
            {
                uniqueHexes.Add(hex);
                hexes.Add(hex);
            }
        }

        return hexes;
    }

    private int GetHexDistance(HexCoordinates a, HexCoordinates b)
    {
        int dx = Mathf.Abs(a.X - b.X);
        int dy = Mathf.Abs(a.Y - b.Y);
        int dz = Mathf.Abs(a.Z - b.Z);
        return Mathf.Max(dx, dy, dz);
    }

    private int GetRing(HexCoordinates coord)
    {
        return Mathf.Max(Mathf.Abs(coord.X), Mathf.Max(Mathf.Abs(coord.Y), Mathf.Abs(coord.Z)));
    }

    private List<HexCoordinates> SelectSpreadOutCoords(List<HexCoordinates> allCoords, HashSet<HexCoordinates> usedCoords, int targetCount)
    {
        List<HexCoordinates> result = new List<HexCoordinates>();

        if (targetCount <= 0) return result;

        List<HexCoordinates> candidates = allCoords.FindAll(c => !usedCoords.Contains(c));

        if (candidates.Count == 0) return result;

        if (targetCount >= candidates.Count)
        {
            result.AddRange(candidates);
            foreach (var c in candidates) usedCoords.Add(c);
            return result;
        }

        int firstIndex = Random.Range(0, candidates.Count);
        HexCoordinates first = candidates[firstIndex];
        result.Add(first);
        usedCoords.Add(first);

        while (result.Count < targetCount && candidates.Count > result.Count)
        {
            int bestIndex = -1;
            int bestScore = -1;

            for (int i = 0; i < candidates.Count; i++)
            {
                HexCoordinates candidate = candidates[i];
                if (usedCoords.Contains(candidate)) continue;

                int minDist = int.MaxValue;
                foreach (var placed in result)
                {
                    int d = GetHexDistance(candidate, placed);
                    minDist = Mathf.Min(minDist, d);
                }

                if (minDist > bestScore)
                {
                    bestScore = minDist;
                    bestIndex = i;
                }
            }

            if (bestIndex == -1) break;

            HexCoordinates chosen = candidates[bestIndex];
            result.Add(chosen);
            usedCoords.Add(chosen);
        }

        return result;
    }

    private class Edge
    {
        public int from;
        public int to;
        public float dist;
    }

    private List<Edge> GetAdjustedSpanningTree(List<Vector3> points, HashSet<int> castleSpawns)
    {
        int n = points.Count;
        List<Edge> allEdges = new List<Edge>();

        for (int i = 0; i < n; i++)
        {
            for (int j = i + 1; j < n; j++)
            {
                allEdges.Add(new Edge { from = i, to = j, dist = Vector3.Distance(points[i], points[j]) });
            }
        }

        allEdges.Sort((a, b) => a.dist.CompareTo(b.dist));

        int[] parent = new int[n];
        for (int i = 0; i < n; i++) parent[i] = i;

        if (castleSpawns.Count > 0)
        {
            int rep = castleSpawns.First();
            foreach (int c in castleSpawns)
            {
                if (c != rep) Union(parent, rep, c);
            }
        }

        List<Edge> mst = new List<Edge>();
        foreach (var e in allEdges)
        {
            int rootA = Find(parent, e.from);
            int rootB = Find(parent, e.to);
            if (rootA != rootB)
            {
                Union(parent, rootA, rootB);
                mst.Add(e);
            }
        }

        List<Edge> crossingEdges = mst.FindAll(e => castleSpawns.Contains(e.from) != castleSpawns.Contains(e.to));

        if (crossingEdges.Count <= 3) return mst;

        foreach (var e in crossingEdges)
        {
            if (!castleSpawns.Contains(e.from))
            {
                int tmp = e.from;
                e.from = e.to;
                e.to = tmp;
            }
        }

        crossingEdges.Sort((a, b) => a.dist.CompareTo(b.dist));

        List<Edge> keptCrossing = crossingEdges.GetRange(0, 3);
        List<Edge> removedCrossing = crossingEdges.GetRange(3, crossingEdges.Count - 3);
        List<Edge> currentMST = mst.FindAll(e => !removedCrossing.Contains(e));

        List<int>[] adj = new List<int>[n];
        for (int i = 0; i < n; i++) adj[i] = new List<int>();

        foreach (var e in currentMST)
        {
            adj[e.from].Add(e.to);
            adj[e.to].Add(e.from);
        }

        bool[] visited = new bool[n];
        int castleRep = castleSpawns.Count > 0 ? castleSpawns.First() : -1;
        if (castleRep != -1)
        {
            Queue<int> q = new Queue<int>();
            q.Enqueue(castleRep);
            visited[castleRep] = true;
            while (q.Count > 0)
            {
                int u = q.Dequeue();
                foreach (int v in adj[u])
                {
                    if (!visited[v])
                    {
                        visited[v] = true;
                        q.Enqueue(v);
                    }
                }
            }
        }

        List<HashSet<int>> detachedComponents = new List<HashSet<int>>();
        for (int i = 0; i < n; i++)
        {
            if (!visited[i])
            {
                HashSet<int> comp = new HashSet<int>();
                Queue<int> q = new Queue<int>();
                q.Enqueue(i);
                visited[i] = true;
                comp.Add(i);
                while (q.Count > 0)
                {
                    int u = q.Dequeue();
                    foreach (int v in adj[u])
                    {
                        if (!visited[v])
                        {
                            visited[v] = true;
                            comp.Add(v);
                            q.Enqueue(v);
                        }
                    }
                }
                detachedComponents.Add(comp);
            }
        }

        foreach (var comp in detachedComponents)
        {
            float minDist = float.MaxValue;
            int bestU = -1;
            int bestV = -1;
            foreach (int u in comp)
            {
                foreach (int v in Enumerable.Range(0, n).Except(comp))
                {
                    if (!castleSpawns.Contains(v))
                    {
                        float d = Vector3.Distance(points[u], points[v]);
                        if (d < minDist)
                        {
                            minDist = d;
                            bestU = u;
                            bestV = v;
                        }
                    }
                }
            }

            if (bestU != -1)
            {
                currentMST.Add(new Edge { from = bestU, to = bestV, dist = minDist });
            }
        }

        return currentMST;
    }

    private int Find(int[] parent, int i)
    {
        if (parent[i] != i) parent[i] = Find(parent, parent[i]);
        return parent[i];
    }

    private void Union(int[] parent, int a, int b)
    {
        int ra = Find(parent, a);
        int rb = Find(parent, b);
        if (ra != rb) parent[ra] = rb;
    }

    private void CreateBridge(Vector3 pointA, Vector3 pointB, Transform parent)
    {
        Vector3 horizDir = new Vector3(pointB.x - pointA.x, 0f, pointB.z - pointA.z);

        if (horizDir.sqrMagnitude < 0.0001f) return;

        horizDir.Normalize();

        Vector3[] normals = new Vector3[6];
        for (int k = 0; k < 6; k++)
        {
            float angle = (30f + k * 60f) * Mathf.Deg2Rad;
            normals[k] = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
        }

        float minTA = float.MaxValue;
        for (int k = 0; k < 6; k++)
        {
            float dot = Vector3.Dot(horizDir, normals[k]);
            if (dot > 0.001f)
            {
                float t = HexMetrics.innerRadius / dot;
                if (t < minTA) minTA = t;
            }
        }

        Vector3 edgeA = pointA + horizDir * minTA;

        Vector3 horizDirB = -horizDir;
        float minTB = float.MaxValue;
        for (int k = 0; k < 6; k++)
        {
            float dot = Vector3.Dot(horizDirB, normals[k]);
            if (dot > 0.001f)
            {
                float t = HexMetrics.innerRadius / dot;
                if (t < minTB) minTB = t;
            }
        }

        Vector3 edgeB = pointB + horizDirB * minTB;

        Vector3 dir = edgeB - edgeA;
        float dist = dir.magnitude;
        Vector3 mid = (edgeA + edgeB) / 2f;

        float currentBridgeWidth = hexGrid.hexSize;

        GameObject bridge = GameObject.CreatePrimitive(PrimitiveType.Cube);
        bridge.transform.position = mid;
        bridge.transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
        bridge.transform.localScale = new Vector3(currentBridgeWidth, bridgeHeight, dist);

        if (bridgeMaterial != null)
        {
            bridge.GetComponent<Renderer>().material = bridgeMaterial;
        }

        bridge.transform.SetParent(parent);
    }
}