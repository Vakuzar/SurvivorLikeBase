using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(CityGenerator))]
public class CityGeneratorEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        if (GUILayout.Button("Generate City"))
        {
            ((CityGenerator)target).GenerateCity();
        }

        if (GUILayout.Button("Clear City"))
        {
            ((CityGenerator)target).ClearCity();
        }
    }
}