// HexMetrics.cs
using UnityEngine;

public static class HexMetrics
{
    public static float outerRadius;
    public static float innerRadius;

    public static Vector3[] corners;

    public static void Initialize(float size)
    {
        outerRadius = size;
        innerRadius = outerRadius * 0.866025404f;

        corners = new Vector3[] {
            new Vector3(0f, 0f, outerRadius),
            new Vector3(innerRadius, 0f, 0.5f * outerRadius),
            new Vector3(innerRadius, 0f, -0.5f * outerRadius),
            new Vector3(0f, 0f, -outerRadius),
            new Vector3(-innerRadius, 0f, -0.5f * outerRadius),
            new Vector3(-innerRadius, 0f, 0.5f * outerRadius),
            new Vector3(0f, 0f, outerRadius) // Duplicate first for wrapping
        };
    }
}