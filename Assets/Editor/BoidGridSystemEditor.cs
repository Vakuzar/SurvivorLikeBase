using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(BoidGridSystem))]
public class BoidGridSystemEditor : Editor
{
    SerializedProperty cellSizeProp;
    SerializedProperty maxDistanceFromCenterProp;
    SerializedProperty spatialIndexPartitionsProp;

    SerializedProperty previewInEditModeProp;
    SerializedProperty showGridGizmoProp;
    SerializedProperty drawCellBoundsProp;
    SerializedProperty drawCellCentersProp;
    SerializedProperty cellCenterSizeProp;
    SerializedProperty maxCellsToDrawProp;
    SerializedProperty gridColorProp;
    SerializedProperty cellBoundsColorProp;
    SerializedProperty cellCenterColorProp;

    void OnEnable()
    {
        cellSizeProp              = serializedObject.FindProperty("cellSize");
        maxDistanceFromCenterProp = serializedObject.FindProperty("maxDistanceFromCenter");
        spatialIndexPartitionsProp = serializedObject.FindProperty("spatialIndexPartitions");

        previewInEditModeProp = serializedObject.FindProperty("previewInEditMode");
        showGridGizmoProp     = serializedObject.FindProperty("showGridGizmo");
        drawCellBoundsProp    = serializedObject.FindProperty("drawCellBounds");
        drawCellCentersProp   = serializedObject.FindProperty("drawCellCenters");
        cellCenterSizeProp    = serializedObject.FindProperty("cellCenterSize");
        maxCellsToDrawProp    = serializedObject.FindProperty("maxCellsToDraw");
        gridColorProp         = serializedObject.FindProperty("gridColor");
        cellBoundsColorProp   = serializedObject.FindProperty("cellBoundsColor");
        cellCenterColorProp   = serializedObject.FindProperty("cellCenterColor");
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        EditorGUILayout.LabelField("Grid Settings", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(cellSizeProp, new GUIContent("Cell Size"));
        EditorGUILayout.PropertyField(maxDistanceFromCenterProp, new GUIContent("Max Distance From Center"));

        EditorGUILayout.Space();

        EditorGUILayout.LabelField("Spatial Index Update", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(spatialIndexPartitionsProp, new GUIContent("Partitions"));

        EditorGUILayout.Space();

        EditorGUILayout.LabelField("Debug Visualization", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(previewInEditModeProp, new GUIContent("Preview In Edit Mode"));
        EditorGUILayout.PropertyField(showGridGizmoProp,     new GUIContent("Show Grid Gizmo"));
        EditorGUILayout.PropertyField(drawCellBoundsProp,    new GUIContent("Draw Cell Bounds"));
        EditorGUILayout.PropertyField(drawCellCentersProp,   new GUIContent("Draw Cell Centers"));
        EditorGUILayout.PropertyField(cellCenterSizeProp,    new GUIContent("Cell Center Size"));
        EditorGUILayout.PropertyField(maxCellsToDrawProp,    new GUIContent("Max Cells To Draw"));
        EditorGUILayout.PropertyField(gridColorProp,         new GUIContent("Grid Color"));
        EditorGUILayout.PropertyField(cellBoundsColorProp,   new GUIContent("Cell Bounds Color"));
        EditorGUILayout.PropertyField(cellCenterColorProp,   new GUIContent("Cell Center Color"));

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Quick Toggles", EditorStyles.boldLabel);

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button(previewInEditModeProp.boolValue ? "Disable Edit Preview" : "Enable Edit Preview"))
        {
            previewInEditModeProp.boolValue = !previewInEditModeProp.boolValue;
            SceneView.RepaintAll();
        }

        if (GUILayout.Button(showGridGizmoProp.boolValue ? "Hide Grid Gizmo" : "Show Grid Gizmo"))
        {
            showGridGizmoProp.boolValue = !showGridGizmoProp.boolValue;
            SceneView.RepaintAll();
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button(drawCellBoundsProp.boolValue ? "Hide Cell Bounds" : "Show Cell Bounds"))
        {
            drawCellBoundsProp.boolValue = !drawCellBoundsProp.boolValue;
            SceneView.RepaintAll();
        }

        if (GUILayout.Button(drawCellCentersProp.boolValue ? "Hide Cell Centers" : "Show Cell Centers"))
        {
            drawCellCentersProp.boolValue = !drawCellCentersProp.boolValue;
            SceneView.RepaintAll();
        }
        EditorGUILayout.EndHorizontal();

        serializedObject.ApplyModifiedProperties();
    }
}
