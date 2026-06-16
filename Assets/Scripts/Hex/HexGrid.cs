// HexGrid.cs (Cleaned – removed collider auto-add since raycasting is gone; no other changes needed)
using UnityEngine;
using System.Collections.Generic;

public class HexGrid : MonoBehaviour
{
    public int radius = 5;
    public float hexSize = 10f; // Outer radius your prefabs are modeled with (all variants must match this for proper alignment)
    public float baseHexHeight = 5f; // Base vertical raise amount
    public float heightNoiseAmplitude = 5f; // Amplitude of vertical raise variation
    public float heightNoiseFrequency = 0.1f; // Frequency of height noise
    public float elevationNoiseAmplitude = 10f; // Extremity of elevation variation
    public float elevationNoiseFrequency = 0.1f; // Frequency of elevation noise
    public float elevationThreshold = 0.7f; // Noise threshold (0-1) above which elevation applies aggressively
    public float elevationAggression = 2f; // Multiplier for elevation when threshold exceeded
    public Material defaultMaterial; // Material for even rings
    public Material alternateMaterial; // Material for odd rings
    public bool showLabels = true; // Toggle to show coordinate labels
    public LayerMask gridLayerMask; // Layer mask to assign to HexGrid and all children after generation
    public bool useRandomSeed = true; // If true, generate random seed each time; else use fixed seed
    public int noiseSeed = 0; // Fixed seed for noise if not random

    // Prefab fields
    public List<GameObject> hexPrefabVariants; // List of rock/hex prefabs for grounded cells (open bottom recommended)
    public List<GameObject> hexFloatingVariants; // Optional: separate list of prefabs for floating/elevated cells. If empty, falls back to hexPrefabVariants.
    public float prefabDesignedHeight = 5f; // Approximate fixed height of prefab models – used only as fallback for labels if no topOfPrefab

    public Dictionary<HexCoordinates, float> heightOverrides = new Dictionary<HexCoordinates, float>();
    public Dictionary<HexCoordinates, float> elevationOverrides = new Dictionary<HexCoordinates, float>();

    public Dictionary<HexCoordinates, float> cellHeights = new Dictionary<HexCoordinates, float>();
    public Dictionary<HexCoordinates, Vector3> cellBasePositions = new Dictionary<HexCoordinates, Vector3>();

    private int currentSeed;
    private bool seedSet = false;

    public void GenerateGrid(bool preserveSeed = false)
    {
        // Clear existing hex cells and labels
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Transform child = transform.GetChild(i);
            if (child.name.StartsWith("Hex ") || child.name == "Label")
            {
                DestroyImmediate(child.gameObject);
            }
        }

        if (!preserveSeed)
        {
            heightOverrides.Clear();
            elevationOverrides.Clear();
        }

        cellHeights.Clear();
        cellBasePositions.Clear();

        // Set seed
        if (!preserveSeed || !seedSet)
        {
            if (useRandomSeed)
            {
                currentSeed = UnityEngine.Random.Range(0, 10000);
            }
            else
            {
                currentSeed = noiseSeed;
            }
            seedSet = true;
        }

        HexMetrics.Initialize(hexSize);

        for (int q = -radius; q <= radius; q++)
        {
            int rMin = Mathf.Max(-radius, -q - radius);
            int rMax = Mathf.Min(radius, -q + radius);
            for (int r = rMin; r <= rMax; r++)
            {
                int s = -q - r;
                HexCoordinates coord = new HexCoordinates(q, s);
                CreateCell(coord);
            }
        }

        // Set layer for HexGrid and all children
        int layerIndex = (int)Mathf.Log(gridLayerMask.value, 2);
        SetLayerRecursively(gameObject, layerIndex);
    }

    private void SetLayerRecursively(GameObject obj, int layer)
    {
        obj.layer = layer;
        foreach (Transform child in obj.transform)
        {
            SetLayerRecursively(child.gameObject, layer);
        }
    }

    private int GetCellHash(HexCoordinates coord, int offset = 0)
    {
        int h = 23 + offset;
        h = h * 31 + coord.X;
        h = h * 31 + coord.Y;
        h = h * 31 + coord.Z;
        h ^= currentSeed;
        return h;
    }

    private int GetVariantIndex(HexCoordinates coord, int variantCount)
    {
        if (variantCount <= 0) return 0;
        int h = GetCellHash(coord, 0);
        return Mathf.Abs(h) % variantCount;
    }

    private int GetRotationIndex(HexCoordinates coord)
    {
        int h = GetCellHash(coord, 12345);
        return Mathf.Abs(h) % 6;
    }

    private void CreateCell(HexCoordinates coord)
    {
        int offsetZ = coord.Z;
        int offsetX = coord.X + (coord.Z / 2);
        Vector3 position;
        position.x = (offsetX + offsetZ * 0.5f - offsetZ / 2) * (HexMetrics.innerRadius * 2f);
        position.y = 0f;
        position.z = offsetZ * (HexMetrics.outerRadius * 1.5f);

        // Compute elevation
        float elevation;
        if (elevationOverrides.TryGetValue(coord, out float overrideElev))
        {
            elevation = overrideElev;
        }
        else
        {
            float elevationNoise = Mathf.PerlinNoise((position.x + currentSeed) * elevationNoiseFrequency, (position.z + currentSeed) * elevationNoiseFrequency);

            elevation = 0f;
            if (elevationNoise > elevationThreshold)
            {
                float excess = elevationNoise - elevationThreshold;
                elevation = (excess / (1f - elevationThreshold)) * elevationNoiseAmplitude * elevationAggression;
            }
        }
        position.y = elevation;

        Vector3 basePosAtElevation = position;

        // Compute raise variation
        float cellRaiseAmount;
        if (heightOverrides.TryGetValue(coord, out cellRaiseAmount))
        {
        }
        else
        {
            float heightNoise = Mathf.PerlinNoise((position.x + currentSeed) * heightNoiseFrequency, (position.z + currentSeed) * heightNoiseFrequency);
            cellRaiseAmount = baseHexHeight + heightNoise * heightNoiseAmplitude;
        }

        position.y += cellRaiseAmount;

        bool isGrounded = (elevation == 0f);

        List<GameObject> variantList = !isGrounded && hexFloatingVariants != null && hexFloatingVariants.Count > 0
            ? hexFloatingVariants
            : hexPrefabVariants;

        GameObject prefabToUse = null;
        if (variantList != null && variantList.Count > 0)
        {
            int variantIndex = GetVariantIndex(coord, variantList.Count);
            prefabToUse = variantList[variantIndex];
        }

        if (prefabToUse == null)
        {
            Debug.LogWarning("No suitable prefab for cell " + coord + " (missing variants)");
            return;
        }

        GameObject cellGO = Instantiate(prefabToUse, position, Quaternion.identity, transform);
        cellGO.name = "Hex " + coord.ToString();
        cellGO.isStatic = true;
        cellGO.transform.localScale = Vector3.one;

        int rotIndex = GetRotationIndex(coord);
        float yRot = rotIndex * 60f;
        cellGO.transform.rotation = Quaternion.Euler(0f, yRot, 0f);

        HexCell cell = cellGO.GetComponent<HexCell>();
        if (cell == null) cell = cellGO.AddComponent<HexCell>();
        cell.coordinates = coord;
        cell.cellHeight = cellRaiseAmount + prefabDesignedHeight;
        cell.isGrounded = isGrounded;

        cellBasePositions[coord] = basePosAtElevation;
        cellHeights[coord] = cellRaiseAmount + prefabDesignedHeight;

        int ring = Mathf.Max(Mathf.Abs(coord.X), Mathf.Max(Mathf.Abs(coord.Y), Mathf.Abs(coord.Z)));
        Material ringMaterial = (ring % 2 == 0) ? defaultMaterial : alternateMaterial;
        MeshRenderer[] renderers = cellGO.GetComponentsInChildren<MeshRenderer>();
        foreach (var renderer in renderers)
        {
            renderer.sharedMaterial = ringMaterial;
        }

        if (showLabels)
        {
            GameObject labelObj = new GameObject("Label");
            labelObj.transform.SetParent(transform);
            labelObj.transform.position = position + new Vector3(0f, prefabDesignedHeight + (0.01f * hexSize), 0f);
            labelObj.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            TextMesh label = labelObj.AddComponent<TextMesh>();
            label.text = coord.ToString();
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.characterSize = 0.05f * hexSize;
            label.fontSize = 40;
            label.color = Color.black;
        }
    }
}