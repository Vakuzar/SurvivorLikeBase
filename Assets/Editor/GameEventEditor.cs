using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(GameEvent))]
public class GameEventEditor : Editor
{
    public override void OnInspectorGUI()
    {
        // Draw the default inspector for the GameEvent (shows any serialized fields)
        DrawDefaultInspector();

        // Add a button to raise the event
        GameEvent gameEvent = (GameEvent)target;
        if (GUILayout.Button("Raise Event"))
        {
            gameEvent.Raise();
        }
    }
}