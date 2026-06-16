using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(Levelflux), true)]   // "true" = works on all subclasses too
public class LevelfluxEditor : Editor
{
    public override void OnInspectorGUI()
    {
        // Draw the normal inspector (timer fields)
        DrawDefaultInspector();

        Levelflux levelflux = (Levelflux)target;

        EditorGUILayout.Space(15);
        EditorGUILayout.LabelField("SHIFT TESTING BUTTONS", EditorStyles.boldLabel);

        // Three big buttons side by side
        EditorGUILayout.BeginHorizontal();

        if (GUILayout.Button("1st Shift", GUILayout.Height(35)))
        {
            levelflux.FirstShift();
        }

        if (GUILayout.Button("2nd Shift", GUILayout.Height(35)))
        {
            levelflux.SecondShift();
        }

        if (GUILayout.Button("3rd Shift", GUILayout.Height(35)))
        {
            levelflux.ThirdShift();
        }

        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(8);
        EditorGUILayout.HelpBox(
            "These buttons instantly call the shift methods.\n" +
            "Best used while in Play Mode for testing your level flux behavior.",
            MessageType.Info
        );
    }
}