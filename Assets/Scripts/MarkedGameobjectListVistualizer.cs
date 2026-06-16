using System.Collections.Generic;
using UnityEngine;

public class MultiMarkedVisualizer : MonoBehaviour
{
    [System.Serializable]
    public class TrackedSet
    {
        [Header("Identity")]
        [Tooltip("Optional label, just for your own reference in the Inspector.")]
        public string name;

        [Header("Source List")]
        [Tooltip("The GameObjectListVariable that this set should watch. " +
                 "Call .value.Add(go) and .value.Remove(go) to mark/unmark objects.")]
        public GameObjectListVariable markedList;

        [Header("Marker Prefab & Pool")]
        [Tooltip("Prefab to use as a marker for each tracked object. Can be a UI element or a world-space object.")]
        public GameObject markerPrefab;

        [Tooltip("Parent under which markers will be spawned. For UI, set a Screen Space – Overlay Canvas. " +
                 "If left empty, markers are parented to this Visualizer GameObject.")]
        public Transform markerParent;

        [Tooltip("How many marker instances to pre-create and keep in the pool.")]
        public int initialPoolSize = 16;

        [Header("Placement")]
        public bool useWorldSpace = false;
        public Vector3 worldOffset = new Vector3(0, 2f, 0);
        public Vector2 screenOffset = Vector2.zero;

        [Header("Distance Scaling")]
        public float baseScale = 1f;
        public float distanceScaleFactor = 20f;   // 0 disables
        public float minScale = 0.3f;
        public float maxScale = 1.5f;

        [Header("Smoothing")]
        public float smoothTime = 0.08f;
        public float positionDeadzone = 0.5f;
        public float scaleDeadzone = 0.005f;

        [Header("Culling")]
        [Range(0f, 0.5f)]
        public float viewportMargin = 0.03f;

        [Header("Performance")]
        [Tooltip("0 or less keeps all markers active.")]
        public int maxActiveMarkers = 128;

        // ----- Runtime -----
        [HideInInspector] public readonly Queue<GameObject> pool = new();
        [HideInInspector] public readonly Dictionary<GameObject, GameObject> active = new();   // target -> marker
        [HideInInspector] public readonly Dictionary<Transform, Vector3> posVel = new();       // per-marker velocity
        [HideInInspector] public readonly Dictionary<Transform, float> scaleVel = new();       // per-marker velocity
        [HideInInspector] public readonly Dictionary<GameObject, int> counts = new();          // duplicate-safe
        [HideInInspector] public readonly List<GameObject> removeBuffer = new(128);
    }

    [Tooltip("List of tracked sets. Each set has its own list variable, prefab, offsets, scaling, and pool.")]
    [SerializeField] private List<TrackedSet> sets = new List<TrackedSet>();
    [SerializeField] private float listSyncInterval = 0.15f;
    [SerializeField] private float markerUpdateInterval = 0f;
    [SerializeField] private float stackedMarkerSpacing = 28f;

    private Camera _cam;
    private Transform _camT;
    private float _nextListSyncTime;
    private float _nextMarkerUpdateTime;
    private readonly Dictionary<GameObject, int> _activeMarkerCounts = new();
    private readonly Dictionary<GameObject, int> _activeMarkerOrdinals = new();
    private readonly Dictionary<GameObject, Vector2> _markerStackOffsets = new();

    // ---- Lifecycle ----
    private void Awake()
    {
        _cam = Camera.main;
        _camT = _cam != null ? _cam.transform : null;

        // Ensure clean start
        foreach (var s in sets)
        {
            if (s.markedList != null && s.markedList.value != null)
                s.markedList.value.Clear(); // clear list at load

            if (s.markerParent == null) s.markerParent = transform;
            WarmPool(s);
            ClearRuntime(s);
        }
    }

    private void OnDisable()
    {
        foreach (var s in sets)
        {
            foreach (var kv in s.active)
                ReturnToPool(s, kv.Value);
            ClearRuntime(s);
        }
    }

    // ---- Main update ----
    private void LateUpdate()
    {
        if (_cam == null) { _cam = Camera.main; _camT = _cam != null ? _cam.transform : null; }
        if (_cam == null) return;

        float now = Time.unscaledTime;
        bool syncLists = now >= _nextListSyncTime;
        bool updateMarkers = markerUpdateInterval <= 0f || now >= _nextMarkerUpdateTime;

        if (!syncLists && !updateMarkers)
            return;

        if (syncLists)
            _nextListSyncTime = now + Mathf.Max(0.01f, listSyncInterval);

        if (updateMarkers && markerUpdateInterval > 0f)
            _nextMarkerUpdateTime = now + Mathf.Max(0.01f, markerUpdateInterval);

        foreach (var s in sets)
        {
            if (s.markedList == null) continue;

            if (syncLists)
                SyncMarkerSet(s);
        }

        if (syncLists)
            RebuildStackOffsets();

        foreach (var s in sets)
        {
            if (s.markedList == null) continue;

            if (updateMarkers && s.active.Count > 0)
                UpdateMarkerSet(s);
        }
    }

    private void SyncMarkerSet(TrackedSet s)
    {
        s.counts.Clear();
        var list = s.markedList.value;
        int markerLimit = s.maxActiveMarkers <= 0 ? int.MaxValue : s.maxActiveMarkers;

        for (int i = 0, n = list.Count; i < n; i++)
        {
            var go = list[i];
            if (go == null || !go.activeInHierarchy) continue;

            if (s.counts.TryGetValue(go, out var c))
            {
                s.counts[go] = c + 1;
            }
            else if (s.counts.Count < markerLimit)
            {
                s.counts.Add(go, 1);
            }
            else
            {
                break;
            }
        }

        foreach (var kv in s.counts)
        {
            var go = kv.Key;
            if (!s.active.ContainsKey(go))
            {
                var m = GetFromPool(s);
                s.active.Add(go, m);

                Vector3 snapPos = GetDesiredPosition(s, go.transform, _cam, _camT, Vector2.zero, out bool offscreen);
                float snapScale = offscreen ? s.minScale : GetDesiredScale(s, go.transform, _camT);
                m.transform.position = snapPos;
                m.transform.localScale = Vector3.one * snapScale;
                m.SetActive(!offscreen);
            }
        }

        s.removeBuffer.Clear();
        foreach (var kv in s.active)
        {
            var targetGO = kv.Key;
            if (targetGO == null || !s.counts.ContainsKey(targetGO) || !targetGO.activeInHierarchy)
                s.removeBuffer.Add(targetGO);
        }

        for (int i = 0; i < s.removeBuffer.Count; i++)
        {
            var key = s.removeBuffer[i];
            if (s.active.TryGetValue(key, out var m))
            {
                ReturnToPool(s, m);
                s.active.Remove(key);
            }
        }
    }

    private void UpdateMarkerSet(TrackedSet s)
    {
        foreach (var kv in s.active)
        {
            var target = kv.Key.transform;
            var marker = kv.Value;

            Vector2 stackOffset = _markerStackOffsets.TryGetValue(marker, out var offset)
                ? offset
                : Vector2.zero;

            Vector3 desiredPos = GetDesiredPosition(s, target, _cam, _camT, stackOffset, out bool offscreen);
            if (offscreen)
            {
                if (marker.activeSelf)
                    marker.SetActive(false);

                continue;
            }
            else if (!marker.activeSelf)
            {
                marker.SetActive(true);
            }

            Vector3 cur = marker.transform.position;
            if ((cur - desiredPos).sqrMagnitude > (s.positionDeadzone * s.positionDeadzone))
                SmoothPositionTo(s, marker.transform, desiredPos);
            else
                marker.transform.position = desiredPos;

            if (s.distanceScaleFactor > 0f)
            {
                float desiredScale = GetDesiredScale(s, target, _camT);
                float curS = marker.transform.localScale.x;
                if (Mathf.Abs(curS - desiredScale) > s.scaleDeadzone)
                    SmoothScaleTo(s, marker.transform, desiredScale);
                else
                    marker.transform.localScale = Vector3.one * desiredScale;
            }
        }
    }

    private void RebuildStackOffsets()
    {
        _activeMarkerCounts.Clear();
        _activeMarkerOrdinals.Clear();
        _markerStackOffsets.Clear();

        foreach (var s in sets)
        {
            foreach (var kv in s.active)
            {
                GameObject target = kv.Key;
                if (target == null || !target.activeInHierarchy)
                    continue;

                _activeMarkerCounts.TryGetValue(target, out int count);
                _activeMarkerCounts[target] = count + 1;
            }
        }

        foreach (var s in sets)
        {
            foreach (var kv in s.active)
            {
                GameObject target = kv.Key;
                GameObject marker = kv.Value;

                if (target == null || marker == null || !_activeMarkerCounts.TryGetValue(target, out int total))
                    continue;

                _activeMarkerOrdinals.TryGetValue(target, out int ordinal);
                _activeMarkerOrdinals[target] = ordinal + 1;

                float centeredOrdinal = ordinal - (total - 1) * 0.5f;
                _markerStackOffsets[marker] = new Vector2(centeredOrdinal * stackedMarkerSpacing, 0f);
            }
        }
    }

    // ---- Helpers ----
    private static bool InViewport(Vector3 vp, float margin)
    {
        return vp.z > 0f &&
               vp.x >= -margin && vp.x <= 1f + margin &&
               vp.y >= -margin && vp.y <= 1f + margin;
    }

    private static Vector3 ScreenFromViewport(Camera cam, Vector3 vp, Vector2 screenOffset)
    {
        return new Vector3(vp.x * cam.pixelWidth, vp.y * cam.pixelHeight, 0f) + (Vector3)screenOffset;
    }

    private Vector3 GetDesiredPosition(TrackedSet s, Transform target, Camera cam, Transform camT, Vector2 stackOffset, out bool offscreen)
    {
        if (s.useWorldSpace)
        {
            offscreen = false;
            return target.position + s.worldOffset;
        }
        else
        {
            Vector3 vp = cam.WorldToViewportPoint(target.position);
            if (!InViewport(vp, s.viewportMargin))
            {
                offscreen = true;
                return new Vector3(-10000f, -10000f, 0f);
            }
            offscreen = false;
            return ScreenFromViewport(cam, vp, s.screenOffset + stackOffset);
        }
    }

    private float GetDesiredScale(TrackedSet s, Transform target, Transform camT)
    {
        if (camT == null || s.distanceScaleFactor <= 0f) return s.baseScale;
        float dist = Mathf.Sqrt((camT.position - target.position).sqrMagnitude);
        float scale = s.baseScale * (s.distanceScaleFactor / Mathf.Max(dist, 0.01f));
        return Mathf.Clamp(scale, s.minScale, s.maxScale);
    }

    private void SmoothPositionTo(TrackedSet s, Transform t, Vector3 targetPos)
    {
        if (!s.posVel.TryGetValue(t, out var vel)) vel = Vector3.zero;
        Vector3 newPos = Vector3.SmoothDamp(t.position, targetPos, ref vel, Mathf.Max(0.0001f, s.smoothTime));
        t.position = newPos;
        s.posVel[t] = vel;
    }

    private void SmoothScaleTo(TrackedSet s, Transform t, float targetScalar)
    {
        if (!s.scaleVel.TryGetValue(t, out var v)) v = 0f;
        float current = t.localScale.x;
        float newS = Mathf.SmoothDamp(current, targetScalar, ref v, Mathf.Max(0.0001f, s.smoothTime));
        t.localScale = Vector3.one * newS;
        s.scaleVel[t] = v;
    }

    // ---- Pooling ----
    private void WarmPool(TrackedSet s)
    {
        if (s.markerPrefab == null || s.initialPoolSize <= 0) return;
        for (int i = 0; i < s.initialPoolSize; i++)
        {
            var m = Instantiate(s.markerPrefab, s.markerParent);
            m.SetActive(false);
            s.pool.Enqueue(m);
        }
    }

    private GameObject GetFromPool(TrackedSet s)
    {
        var m = s.pool.Count > 0 ? s.pool.Dequeue() : Instantiate(s.markerPrefab, s.markerParent);
        if (m.transform.parent != s.markerParent) m.transform.SetParent(s.markerParent, false);
        return m;
    }

    private void ReturnToPool(TrackedSet s, GameObject m)
    {
        if (m == null) return;
        s.posVel.Remove(m.transform);
        s.scaleVel.Remove(m.transform);
        m.SetActive(false);
        m.transform.SetParent(s.markerParent, false);
        s.pool.Enqueue(m);
    }

    private void ClearRuntime(TrackedSet s)
    {
        s.active.Clear();
        s.posVel.Clear();
        s.scaleVel.Clear();
        s.counts.Clear();
        s.removeBuffer.Clear();
    }
}
