using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

public class SheetImporterWindow : EditorWindow
{
    private const string SheetUrlPrefKey = "SolarSail.SheetImporter.SheetUrl";
    private const string DefaultSheetUrl = "https://docs.google.com/spreadsheets/d/1rGRSWjEo1YcugjdxXsn_e4XImJH2tFGuMyAGeljrM5g";
    private const int MaxNumberedColumns = 24;

    private string sheetUrl;
    private bool dryRun = true;
    private Vector2 scroll;
    private readonly List<string> logLines = new List<string>();

    [MenuItem("Tools/Sheet Importer")]
    public static void Open()
    {
        GetWindow<SheetImporterWindow>("Sheet Importer");
    }

    private void OnEnable()
    {
        sheetUrl = EditorPrefs.GetString(SheetUrlPrefKey, DefaultSheetUrl);
    }

    private void OnGUI()
    {
        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("Sheet Importer", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "Paste the Google Sheet link. The first tab must be Manifest with Tab, Gid, and Import columns. Share or publish the sheet so Unity can read the CSV exports.",
            MessageType.Info);

        EditorGUI.BeginChangeCheck();
        sheetUrl = EditorGUILayout.TextField("Google Sheet Link", sheetUrl);
        if (EditorGUI.EndChangeCheck())
        {
            EditorPrefs.SetString(SheetUrlPrefKey, sheetUrl);
        }

        dryRun = EditorGUILayout.ToggleLeft("Dry run only", dryRun);

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Import Sheet", GUILayout.Height(28)))
        {
            ImportSheet();
        }

        if (GUILayout.Button("Clear Log", GUILayout.Height(28)))
        {
            logLines.Clear();
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("Log", EditorStyles.boldLabel);
        scroll = EditorGUILayout.BeginScrollView(scroll);
        foreach (string line in logLines)
        {
            EditorGUILayout.LabelField(line, EditorStyles.wordWrappedLabel);
        }
        EditorGUILayout.EndScrollView();
    }

    private void ImportSheet()
    {
        logLines.Clear();

        string spreadsheetId = ExtractSpreadsheetId(sheetUrl);
        if (string.IsNullOrEmpty(spreadsheetId))
        {
            Log("Could not find a spreadsheet id in the pasted link.");
            return;
        }

        try
        {
            List<Dictionary<string, string>> manifestRows = DownloadRows(spreadsheetId, string.Empty);
            if (manifestRows.Count == 0)
            {
                Log("Manifest tab was empty. Put Manifest as the first tab in the sheet.");
                return;
            }

            int changedAssets = 0;
            foreach (Dictionary<string, string> row in manifestRows)
            {
                string tabName = Get(row, "Tab");
                string gid = Get(row, "Gid");
                bool shouldImport = ParseBool(Get(row, "Import"), true);

                if (string.IsNullOrEmpty(tabName) || string.IsNullOrEmpty(gid) || !shouldImport)
                {
                    continue;
                }

                List<Dictionary<string, string>> rows = DownloadRows(spreadsheetId, gid);
                int tabChanges = ImportTab(tabName, rows);
                changedAssets += tabChanges;
                Log(tabName + ": " + tabChanges + " asset(s) " + (dryRun ? "would change." : "updated."));
            }

            if (!dryRun)
            {
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }

            Log((dryRun ? "Dry run complete. " : "Import complete. ") + changedAssets + " total asset(s) " + (dryRun ? "would change." : "updated."));
        }
        catch (Exception ex)
        {
            Log("Import failed: " + ex.Message);
        }
    }

    private int ImportTab(string tabName, List<Dictionary<string, string>> rows)
    {
        if (tabName.Equals("Upgrades", StringComparison.OrdinalIgnoreCase))
        {
            return ImportUpgrades(rows);
        }

        if (tabName.Equals("PowerUps", StringComparison.OrdinalIgnoreCase))
        {
            return ImportPowerUps(rows);
        }

        if (tabName.Equals("Emblems", StringComparison.OrdinalIgnoreCase))
        {
            return ImportEmblems(rows);
        }

        if (tabName.Equals("Variables", StringComparison.OrdinalIgnoreCase))
        {
            return ImportVariables(rows);
        }

        Log("Skipped unknown tab: " + tabName);
        return 0;
    }

    private int ImportUpgrades(List<Dictionary<string, string>> rows)
    {
        int changed = 0;
        foreach (Dictionary<string, string> row in rows)
        {
            SerializedObject serializedObject = LoadSerializedObject(row);
            if (serializedObject == null)
            {
                continue;
            }

            SetString(serializedObject, "itemName", Get(row, "ItemName"));
            SetString(serializedObject, "itemDescription", Get(row, "Description"));
            SetString(serializedObject, "itemProperties", Get(row, "Properties"));
            SetBool(serializedObject, "discovered", Get(row, "Discovered"));
            SetInt(serializedObject, "currentLevel", Get(row, "CurrentLevel"));

            SerializedProperty levels = serializedObject.FindProperty("upgradeLevels");
            if (levels != null)
            {
                ApplyUpgradeLevels(levels, row);
            }

            changed += Apply(serializedObject);
        }

        return changed;
    }

    private int ImportPowerUps(List<Dictionary<string, string>> rows)
    {
        int changed = 0;
        foreach (Dictionary<string, string> row in rows)
        {
            SerializedObject serializedObject = LoadSerializedObject(row);
            if (serializedObject == null)
            {
                continue;
            }

            SetString(serializedObject, "powerUpName", Get(row, "PowerUpName"));
            SetString(serializedObject, "description", Get(row, "Description"));
            SetString(serializedObject, "powerUpProperties", Get(row, "Properties"));
            SetBool(serializedObject, "discovered", Get(row, "Discovered"));
            SetInt(serializedObject, "currentLevel", Get(row, "CurrentLevel"));
            SetBool(serializedObject, "maxLevelReached", Get(row, "MaxLevelReached"));
            SetBool(serializedObject, "isAbility", Get(row, "IsAbility"));

            SerializedProperty values = serializedObject.FindProperty("powerUpValuesbyLevel");
            if (values != null)
            {
                ApplyNumberedValues(values, row, "Value");
            }

            changed += Apply(serializedObject);
        }

        return changed;
    }

    private int ImportEmblems(List<Dictionary<string, string>> rows)
    {
        int changed = 0;
        foreach (Dictionary<string, string> row in rows)
        {
            SerializedObject serializedObject = LoadSerializedObject(row);
            if (serializedObject == null)
            {
                continue;
            }

            SetString(serializedObject, "emblemName", Get(row, "EmblemName"));
            SetString(serializedObject, "emblemDescription", Get(row, "Description"));
            SetBool(serializedObject, "isEquipped", Get(row, "IsEquipped"));
            SetBool(serializedObject, "isDiscovered", Get(row, "IsDiscovered"));
            SetInt(serializedObject, "value", Get(row, "Value"));

            changed += Apply(serializedObject);
        }

        return changed;
    }

    private int ImportVariables(List<Dictionary<string, string>> rows)
    {
        int changed = 0;
        foreach (Dictionary<string, string> row in rows)
        {
            SerializedObject serializedObject = LoadSerializedObject(row);
            if (serializedObject == null)
            {
                continue;
            }

            SetSerializedValue(serializedObject, "value", Get(row, "Value"));
            SetSerializedValue(serializedObject, "initialValue", Get(row, "InitialValue"));

            changed += Apply(serializedObject);
        }

        return changed;
    }

    private SerializedObject LoadSerializedObject(Dictionary<string, string> row)
    {
        string assetPath = Get(row, "AssetPath");
        if (string.IsNullOrEmpty(assetPath))
        {
            return null;
        }

        UnityEngine.Object asset = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(assetPath);
        if (asset == null)
        {
            Log("Missing asset: " + assetPath);
            return null;
        }

        return new SerializedObject(asset);
    }

    private int Apply(SerializedObject serializedObject)
    {
        if (!serializedObject.hasModifiedProperties)
        {
            return 0;
        }

        if (!dryRun)
        {
            serializedObject.ApplyModifiedProperties();
            EditorUtility.SetDirty(serializedObject.targetObject);
        }

        Log((dryRun ? "Would update " : "Updated ") + AssetDatabase.GetAssetPath(serializedObject.targetObject));
        return 1;
    }

    private static void ApplyUpgradeLevels(SerializedProperty levels, Dictionary<string, string> row)
    {
        int count = CountNumberedColumns(row, "Level", "Value");
        if (count == 0)
        {
            return;
        }

        levels.arraySize = count;
        for (int i = 0; i < count; i++)
        {
            SerializedProperty level = levels.GetArrayElementAtIndex(i);
            SetFloat(level.FindPropertyRelative("value"), Get(row, "Level" + i + "Value"));
            SetInt(level.FindPropertyRelative("cost"), Get(row, "Level" + i + "Cost"));
        }
    }

    private static void ApplyNumberedValues(SerializedProperty values, Dictionary<string, string> row, string prefix)
    {
        int count = CountNumberedColumns(row, prefix, string.Empty);
        if (count == 0)
        {
            return;
        }

        values.arraySize = count;
        for (int i = 0; i < count; i++)
        {
            SetSerializedValue(values.GetArrayElementAtIndex(i), Get(row, prefix + i));
        }
    }

    private static int CountNumberedColumns(Dictionary<string, string> row, string prefix, string suffix)
    {
        int count = 0;
        for (int i = 0; i < MaxNumberedColumns; i++)
        {
            if (row.ContainsKey(prefix + i + suffix) && !string.IsNullOrWhiteSpace(row[prefix + i + suffix]))
            {
                count = i + 1;
            }
        }

        return count;
    }

    private static void SetString(SerializedObject serializedObject, string propertyName, string value)
    {
        if (value == null)
        {
            return;
        }

        SerializedProperty property = serializedObject.FindProperty(propertyName);
        if (property != null && property.propertyType == SerializedPropertyType.String)
        {
            property.stringValue = value;
        }
    }

    private static void SetBool(SerializedObject serializedObject, string propertyName, string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        SerializedProperty property = serializedObject.FindProperty(propertyName);
        if (property != null && property.propertyType == SerializedPropertyType.Boolean)
        {
            property.boolValue = ParseBool(value, property.boolValue);
        }
    }

    private static void SetInt(SerializedObject serializedObject, string propertyName, string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        SerializedProperty property = serializedObject.FindProperty(propertyName);
        SetInt(property, value);
    }

    private static void SetInt(SerializedProperty property, string value)
    {
        int parsed;
        if (property != null && int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed))
        {
            property.intValue = parsed;
        }
    }

    private static void SetFloat(SerializedProperty property, string value)
    {
        float parsed;
        if (property != null && float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out parsed))
        {
            property.floatValue = parsed;
        }
    }

    private static void SetSerializedValue(SerializedObject serializedObject, string propertyName, string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        SetSerializedValue(serializedObject.FindProperty(propertyName), value);
    }

    private static void SetSerializedValue(SerializedProperty property, string value)
    {
        if (property == null || string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        switch (property.propertyType)
        {
            case SerializedPropertyType.Integer:
                SetInt(property, value);
                break;
            case SerializedPropertyType.Float:
                SetFloat(property, value);
                break;
            case SerializedPropertyType.Boolean:
                property.boolValue = ParseBool(value, property.boolValue);
                break;
            case SerializedPropertyType.String:
                property.stringValue = value;
                break;
        }
    }

    private static List<Dictionary<string, string>> DownloadRows(string spreadsheetId, string gid)
    {
        string url = "https://docs.google.com/spreadsheets/d/" + spreadsheetId + "/export?format=csv";
        if (!string.IsNullOrEmpty(gid))
        {
            url += "&gid=" + gid;
        }
        using (WebClient client = new WebClient())
        {
            string csv = client.DownloadString(url);
            return ParseCsvTable(csv);
        }
    }

    private static List<Dictionary<string, string>> ParseCsvTable(string csv)
    {
        List<List<string>> rows = ParseCsv(csv);
        List<Dictionary<string, string>> result = new List<Dictionary<string, string>>();
        if (rows.Count == 0)
        {
            return result;
        }

        List<string> headers = rows[0];
        for (int i = 1; i < rows.Count; i++)
        {
            Dictionary<string, string> row = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (int column = 0; column < headers.Count; column++)
            {
                string header = headers[column];
                if (string.IsNullOrWhiteSpace(header))
                {
                    continue;
                }

                row[header.Trim()] = column < rows[i].Count ? rows[i][column] : string.Empty;
            }

            result.Add(row);
        }

        return result;
    }

    private static List<List<string>> ParseCsv(string csv)
    {
        List<List<string>> rows = new List<List<string>>();
        List<string> row = new List<string>();
        StringBuilder field = new StringBuilder();
        bool inQuotes = false;

        for (int i = 0; i < csv.Length; i++)
        {
            char c = csv[i];
            if (inQuotes)
            {
                if (c == '"' && i + 1 < csv.Length && csv[i + 1] == '"')
                {
                    field.Append('"');
                    i++;
                }
                else if (c == '"')
                {
                    inQuotes = false;
                }
                else
                {
                    field.Append(c);
                }
            }
            else
            {
                if (c == '"')
                {
                    inQuotes = true;
                }
                else if (c == ',')
                {
                    row.Add(field.ToString());
                    field.Length = 0;
                }
                else if (c == '\r' || c == '\n')
                {
                    if (c == '\r' && i + 1 < csv.Length && csv[i + 1] == '\n')
                    {
                        i++;
                    }

                    row.Add(field.ToString());
                    field.Length = 0;
                    rows.Add(row);
                    row = new List<string>();
                }
                else
                {
                    field.Append(c);
                }
            }
        }

        row.Add(field.ToString());
        if (row.Count > 1 || !string.IsNullOrEmpty(row[0]))
        {
            rows.Add(row);
        }

        return rows;
    }

    private static string ExtractSpreadsheetId(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return string.Empty;
        }

        Match match = Regex.Match(url, @"/spreadsheets/d/([^/]+)");
        return match.Success ? match.Groups[1].Value : url.Trim();
    }

    private static string Get(Dictionary<string, string> row, string key)
    {
        string value;
        return row.TryGetValue(key, out value) ? value : null;
    }

    private static bool ParseBool(string value, bool fallback)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return fallback;
        }

        value = value.Trim();
        return value.Equals("true", StringComparison.OrdinalIgnoreCase)
               || value.Equals("yes", StringComparison.OrdinalIgnoreCase)
               || value.Equals("y", StringComparison.OrdinalIgnoreCase)
               || value.Equals("1", StringComparison.OrdinalIgnoreCase);
    }

    private void Log(string message)
    {
        logLines.Add(message);
        Repaint();
    }
}
