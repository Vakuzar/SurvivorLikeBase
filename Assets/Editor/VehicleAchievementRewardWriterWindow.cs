// VehicleAchievementRewardWriterWindow.cs
// Put this file under an "Editor" folder (e.g. Assets/Editor/)

using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

public class VehicleAchievementRewardWriterWindow : EditorWindow
{
    [SerializeField] private List<VehicleContainer> vehicles = new List<VehicleContainer>();

    [Header("Reward Text Format")]
    [SerializeField] private string prefixText = "Reward : unlocks ";
    [SerializeField] private string suffixText = "";

    [Header("Behavior")]
    [SerializeField] private bool overwriteExisting = true;
    [SerializeField] private bool skipIfAlreadyMatches = true;
    [SerializeField] private bool includeAssetSave = true;
    [SerializeField] private bool dedupeOnAdd = true;
    [SerializeField] private bool allowFolderDrop = true;

    private ReorderableList vehicleList;

    [MenuItem("Tools/Achievements/Write Vehicle Unlock Rewards")]
    public static void Open()
    {
        GetWindow<VehicleAchievementRewardWriterWindow>("Vehicle Reward Writer");
    }

    private void OnEnable()
    {
        if (vehicles == null)
        {
            vehicles = new List<VehicleContainer>();
        }

        vehicleList = new ReorderableList(vehicles, typeof(VehicleContainer), true, true, true, true);

        vehicleList.drawHeaderCallback = rect =>
        {
            EditorGUI.LabelField(rect, "Vehicles (drop anywhere in this window)");
        };

        vehicleList.drawElementCallback = (rect, index, isActive, isFocused) =>
        {
            rect.y += 2f;
            rect.height = EditorGUIUtility.singleLineHeight;

            vehicles[index] = (VehicleContainer)EditorGUI.ObjectField(
                rect,
                $"[{index}]",
                vehicles[index],
                typeof(VehicleContainer),
                false
            );
        };

        vehicleList.onAddCallback = list => vehicles.Add(null);

        vehicleList.onRemoveCallback = list =>
        {
            if (list.index >= 0 && list.index < vehicles.Count)
            {
                vehicles.RemoveAt(list.index);
            }
        };
    }

    private void OnGUI()
    {
        HandleDragAndDropWholeWindow();

        EditorGUILayout.Space(8);

        DrawFormatSection();

        EditorGUILayout.Space(8);

        DrawAddControls();

        EditorGUILayout.Space(8);

        DrawBehaviorControls();

        EditorGUILayout.Space(8);

        vehicleList.DoLayoutList();

        EditorGUILayout.Space(10);

        if (GUILayout.Button("Write Reward Descriptions", GUILayout.Height(30)))
        {
            WriteRewards();
        }

        EditorGUILayout.Space(6);

        DrawPreview();
    }

    private void DrawFormatSection()
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.LabelField("Reward Text Format", EditorStyles.boldLabel);

            prefixText = EditorGUILayout.TextField("Prefix", prefixText);
            suffixText = EditorGUILayout.TextField("Suffix", suffixText);
        }
    }

    private void DrawAddControls()
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.LabelField("Add Vehicles", EditorStyles.boldLabel);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Add Selected", GUILayout.Height(24)))
                {
                    AddFromObjects(Selection.objects);
                }

                if (GUILayout.Button("Remove Nulls", GUILayout.Height(24)))
                {
                    vehicles.RemoveAll(v => v == null);
                }

                if (GUILayout.Button("Clear", GUILayout.Height(24)))
                {
                    vehicles.Clear();
                }
            }

            dedupeOnAdd = EditorGUILayout.ToggleLeft("Prevent duplicates", dedupeOnAdd);
            allowFolderDrop = EditorGUILayout.ToggleLeft("Allow folder drop", allowFolderDrop);
        }
    }

    private void DrawBehaviorControls()
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.LabelField("Behavior", EditorStyles.boldLabel);

            overwriteExisting = EditorGUILayout.ToggleLeft("Overwrite existing text", overwriteExisting);
            skipIfAlreadyMatches = EditorGUILayout.ToggleLeft("Skip if already matches", skipIfAlreadyMatches);
            includeAssetSave = EditorGUILayout.ToggleLeft("Save assets automatically", includeAssetSave);
        }
    }

    private void DrawPreview()
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.LabelField("Preview", EditorStyles.boldLabel);

            string previewName = vehicles.FirstOrDefault(v => v != null)?.itemName ?? "VehicleName";
            string previewText = prefixText + previewName + suffixText;

            EditorGUILayout.SelectableLabel(previewText, EditorStyles.textField, GUILayout.Height(18));
        }
    }

    private void HandleDragAndDropWholeWindow()
    {
        Event evt = Event.current;
        if (evt == null)
        {
            return;
        }

        if (evt.type != EventType.DragUpdated && evt.type != EventType.DragPerform)
        {
            return;
        }

        Object[] dragged = DragAndDrop.objectReferences;
        bool canAccept = CanAcceptDraggedObjects(dragged);

        DragAndDrop.visualMode = canAccept
            ? DragAndDropVisualMode.Copy
            : DragAndDropVisualMode.Rejected;

        if (evt.type == EventType.DragPerform && canAccept)
        {
            DragAndDrop.AcceptDrag();
            AddFromObjects(dragged);
        }

        evt.Use();
    }

    private bool CanAcceptDraggedObjects(Object[] objs)
    {
        if (objs == null || objs.Length == 0)
        {
            return false;
        }

        for (int i = 0; i < objs.Length; i++)
        {
            Object obj = objs[i];
            if (obj == null)
            {
                continue;
            }

            if (obj is VehicleContainer)
            {
                return true;
            }

            if (allowFolderDrop)
            {
                string path = AssetDatabase.GetAssetPath(obj);
                if (!string.IsNullOrEmpty(path) && AssetDatabase.IsValidFolder(path))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private void AddFromObjects(Object[] objs)
    {
        if (objs == null || objs.Length == 0)
        {
            return;
        }

        HashSet<VehicleContainer> existing = dedupeOnAdd
            ? new HashSet<VehicleContainer>(vehicles.Where(v => v != null))
            : null;

        int addedCount = 0;

        for (int i = 0; i < objs.Length; i++)
        {
            Object obj = objs[i];
            if (obj == null)
            {
                continue;
            }

            if (obj is VehicleContainer draggedVehicle)
            {
                if (!dedupeOnAdd || !existing.Contains(draggedVehicle))
                {
                    vehicles.Add(draggedVehicle);
                    existing?.Add(draggedVehicle);
                    addedCount++;
                }

                continue;
            }

            if (allowFolderDrop)
            {
                string path = AssetDatabase.GetAssetPath(obj);
                if (!string.IsNullOrEmpty(path) && AssetDatabase.IsValidFolder(path))
                {
                    string[] guids = AssetDatabase.FindAssets("t:VehicleContainer", new[] { path });
                    for (int g = 0; g < guids.Length; g++)
                    {
                        string assetPath = AssetDatabase.GUIDToAssetPath(guids[g]);
                        VehicleContainer foundVehicle = AssetDatabase.LoadAssetAtPath<VehicleContainer>(assetPath);
                        if (foundVehicle == null)
                        {
                            continue;
                        }

                        if (!dedupeOnAdd || !existing.Contains(foundVehicle))
                        {
                            vehicles.Add(foundVehicle);
                            existing?.Add(foundVehicle);
                            addedCount++;
                        }
                    }
                }
            }
        }

        if (addedCount > 0)
        {
            GUI.FocusControl(null);
            Repaint();
        }
    }

    private void WriteRewards()
    {
        if (vehicles == null || vehicles.Count == 0)
        {
            Debug.LogWarning("Vehicle Reward Writer: No vehicles in the list.");
            return;
        }

        HashSet<Object> dirtyAssets = new HashSet<Object>();
        int processedVehicles = 0;
        int missingVehicle = 0;
        int missingAchievement = 0;
        int wroteCount = 0;
        int alreadyMatched = 0;
        int skipped = 0;

        for (int i = 0; i < vehicles.Count; i++)
        {
            VehicleContainer vehicle = vehicles[i];
            if (vehicle == null)
            {
                missingVehicle++;
                continue;
            }

            processedVehicles++;

            Object achievementObj = vehicle.unlockAchievement;
            if (achievementObj == null)
            {
                missingAchievement++;
                continue;
            }

            string vehicleName = string.IsNullOrWhiteSpace(vehicle.itemName) ? vehicle.name : vehicle.itemName.Trim();
            string targetText = (prefixText ?? string.Empty) + vehicleName + (suffixText ?? string.Empty);

            if (TrySetRewardDescription(achievementObj, targetText, overwriteExisting, skipIfAlreadyMatches, out bool didWrite, out bool matched))
            {
                if (matched)
                {
                    alreadyMatched++;
                }
                else if (didWrite)
                {
                    wroteCount++;
                    dirtyAssets.Add(achievementObj);
                }
                else
                {
                    skipped++;
                }
            }
            else
            {
                skipped++;
            }
        }

        foreach (Object asset in dirtyAssets)
        {
            EditorUtility.SetDirty(asset);
        }

        if (includeAssetSave && dirtyAssets.Count > 0)
        {
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        Debug.Log(
            "Vehicle Reward Writer Summary:\n" +
            $"- Vehicles in list: {vehicles.Count}\n" +
            $"- Vehicles processed (non-null): {processedVehicles}\n" +
            $"- Missing vehicle entries: {missingVehicle}\n" +
            $"- Missing achievement refs: {missingAchievement}\n" +
            $"- Already matched: {alreadyMatched}\n" +
            $"- Wrote updates: {wroteCount}\n" +
            $"- Skipped/failed writes: {skipped}\n" +
            $"- Unique achievement assets modified: {dirtyAssets.Count}"
        );
    }

    private static bool TrySetRewardDescription(
        Object achievementObj,
        string targetText,
        bool overwrite,
        bool skipIfMatches,
        out bool didWrite,
        out bool matchedExactly)
    {
        didWrite = false;
        matchedExactly = false;

        if (achievementObj == null)
        {
            return false;
        }

        SerializedObject serializedAchievement = new SerializedObject(achievementObj);
        SerializedProperty rewardProp = serializedAchievement.FindProperty("rewardDescription");

        if (rewardProp == null || rewardProp.propertyType != SerializedPropertyType.String)
        {
            Debug.LogWarning(
                $"Vehicle Reward Writer: Could not find a string field named 'rewardDescription' on achievement '{achievementObj.name}' ({achievementObj.GetType().Name})."
            );
            return false;
        }

        string current = rewardProp.stringValue ?? string.Empty;

        if (skipIfMatches && current == targetText)
        {
            matchedExactly = true;
            return true;
        }

        string newValue;
        if (overwrite)
        {
            newValue = targetText;
        }
        else
        {
            if (string.IsNullOrWhiteSpace(current))
            {
                newValue = targetText;
            }
            else
            {
                if (current.Contains(targetText))
                {
                    return true;
                }

                newValue = current.TrimEnd() + "\n" + targetText;
            }
        }

        if (newValue == current)
        {
            return true;
        }

        Undo.RecordObject(achievementObj, "Write Achievement Reward Description");
        rewardProp.stringValue = newValue;

        serializedAchievement.ApplyModifiedPropertiesWithoutUndo();
        didWrite = true;
        return true;
    }
}