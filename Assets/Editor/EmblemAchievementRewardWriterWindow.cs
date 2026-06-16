// EmblemAchievementRewardWriterWindow.cs
// Put this file under an "Editor" folder (e.g. Assets/Editor/)

using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

public class EmblemAchievementRewardWriterWindow : EditorWindow
{
    [SerializeField] private List<Emblem> emblems = new List<Emblem>();

    [Header("Reward Text Format")]
    [SerializeField] private string prefixText = "Reward : unlocks ";
    [SerializeField] private string suffixText = "";

    [Header("Behavior")]
    [SerializeField] private bool overwriteExisting = true;
    [SerializeField] private bool skipIfAlreadyMatches = true;
    [SerializeField] private bool includeAssetSave = true;
    [SerializeField] private bool dedupeOnAdd = true;
    [SerializeField] private bool allowFolderDrop = true;

    private ReorderableList emblemList;

    [MenuItem("Tools/Achievements/Write Emblem Unlock Rewards")]
    public static void Open()
    {
        GetWindow<EmblemAchievementRewardWriterWindow>("Emblem Reward Writer");
    }

    private void OnEnable()
    {
        if (emblems == null)
        {
            emblems = new List<Emblem>();
        }

        emblemList = new ReorderableList(emblems, typeof(Emblem), true, true, true, true);

        emblemList.drawHeaderCallback = rect =>
        {
            EditorGUI.LabelField(rect, "Emblems (drop anywhere in this window)");
        };

        emblemList.drawElementCallback = (rect, index, isActive, isFocused) =>
        {
            rect.y += 2f;
            rect.height = EditorGUIUtility.singleLineHeight;

            emblems[index] = (Emblem)EditorGUI.ObjectField(
                rect,
                $"[{index}]",
                emblems[index],
                typeof(Emblem),
                false
            );
        };

        emblemList.onAddCallback = list => emblems.Add(null);

        emblemList.onRemoveCallback = list =>
        {
            if (list.index >= 0 && list.index < emblems.Count)
            {
                emblems.RemoveAt(list.index);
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

        emblemList.DoLayoutList();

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
            EditorGUILayout.LabelField("Add Emblems", EditorStyles.boldLabel);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Add Selected", GUILayout.Height(24)))
                {
                    AddFromObjects(Selection.objects);
                }

                if (GUILayout.Button("Remove Nulls", GUILayout.Height(24)))
                {
                    emblems.RemoveAll(e => e == null);
                }

                if (GUILayout.Button("Clear", GUILayout.Height(24)))
                {
                    emblems.Clear();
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

            Emblem first = emblems.FirstOrDefault(e => e != null);
            string previewName = GetEmblemDisplayName(first) ?? "EmblemName";
            string previewText = (prefixText ?? string.Empty) + previewName + (suffixText ?? string.Empty);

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

            if (obj is Emblem)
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

        HashSet<Emblem> existing = dedupeOnAdd
            ? new HashSet<Emblem>(emblems.Where(e => e != null))
            : null;

        int addedCount = 0;

        for (int i = 0; i < objs.Length; i++)
        {
            Object obj = objs[i];
            if (obj == null)
            {
                continue;
            }

            if (obj is Emblem draggedEmblem)
            {
                if (!dedupeOnAdd || !existing.Contains(draggedEmblem))
                {
                    emblems.Add(draggedEmblem);
                    existing?.Add(draggedEmblem);
                    addedCount++;
                }

                continue;
            }

            if (allowFolderDrop)
            {
                string path = AssetDatabase.GetAssetPath(obj);
                if (!string.IsNullOrEmpty(path) && AssetDatabase.IsValidFolder(path))
                {
                    string[] guids = AssetDatabase.FindAssets("t:Emblem", new[] { path });
                    for (int g = 0; g < guids.Length; g++)
                    {
                        string assetPath = AssetDatabase.GUIDToAssetPath(guids[g]);
                        Emblem foundEmblem = AssetDatabase.LoadAssetAtPath<Emblem>(assetPath);
                        if (foundEmblem == null)
                        {
                            continue;
                        }

                        if (!dedupeOnAdd || !existing.Contains(foundEmblem))
                        {
                            emblems.Add(foundEmblem);
                            existing?.Add(foundEmblem);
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
        if (emblems == null || emblems.Count == 0)
        {
            Debug.LogWarning("Emblem Reward Writer: No emblems in the list.");
            return;
        }

        HashSet<Object> dirtyAssets = new HashSet<Object>();
        int processedEmblems = 0;
        int missingEmblem = 0;
        int missingAchievement = 0;
        int wroteCount = 0;
        int alreadyMatched = 0;
        int skipped = 0;

        for (int i = 0; i < emblems.Count; i++)
        {
            Emblem emblem = emblems[i];
            if (emblem == null)
            {
                missingEmblem++;
                continue;
            }

            processedEmblems++;

            Object achievementObj = emblem.unlockAchievement;
            if (achievementObj == null)
            {
                missingAchievement++;
                continue;
            }

            string emblemName = GetEmblemDisplayName(emblem);
            if (string.IsNullOrWhiteSpace(emblemName))
            {
                emblemName = emblem.name;
            }

            string targetText = (prefixText ?? string.Empty) + emblemName + (suffixText ?? string.Empty);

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
            "Emblem Reward Writer Summary:\n" +
            $"- Emblems in list: {emblems.Count}\n" +
            $"- Emblems processed (non-null): {processedEmblems}\n" +
            $"- Missing emblem entries: {missingEmblem}\n" +
            $"- Missing achievement refs: {missingAchievement}\n" +
            $"- Already matched: {alreadyMatched}\n" +
            $"- Wrote updates: {wroteCount}\n" +
            $"- Skipped/failed writes: {skipped}\n" +
            $"- Unique achievement assets modified: {dirtyAssets.Count}"
        );
    }

    private static string GetEmblemDisplayName(Emblem emblem)
    {
        if (emblem == null)
        {
            return null;
        }

        if (!string.IsNullOrWhiteSpace(emblem.emblemName))
        {
            return emblem.emblemName.Trim();
        }

        return emblem.name;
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
                $"Emblem Reward Writer: Could not find a string field named 'rewardDescription' on achievement '{achievementObj.name}' ({achievementObj.GetType().Name})."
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