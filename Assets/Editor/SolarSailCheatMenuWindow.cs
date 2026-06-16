using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

public class SolarSailCheatMenuWindow : EditorWindow
{
    private const string ProfileIndexPrefKey = "SolarSail.CheatMenu.ProfileIndex";
    private const string ProfileCountPrefKey = "SolarSail.CheatMenu.ProfileCount";
    private const string CoinAmountPrefKey = "SolarSail.CheatMenu.CoinAmount";
    private const string CoinSetAmountPrefKey = "SolarSail.CheatMenu.CoinSetAmount";
    private const string SelectedProfileKey = "SelectedProfileIndex";
    private const string DefaultSaveManagerPrefabPath = "Assets/Prefabs/Save Manager.prefab";
    private const string AchievementsFolderPath = "Assets/Scriptable Objects/Achiements";
    private const string EmblemsFolderPath = "Assets/Scriptable Objects/Emblem";
    private const int DefaultProfileCount = 3;

    [SerializeField] private SaveManager saveManagerSource;
    [SerializeField] private List<IntVariable> intVariables = new List<IntVariable>();
    [SerializeField] private List<FloatVariable> floatVariables = new List<FloatVariable>();
    [SerializeField] private List<BoolVariable> boolVariables = new List<BoolVariable>();
    [SerializeField] private List<StringVariable> stringVariables = new List<StringVariable>();
    [SerializeField] private List<PowerUp> powerUps = new List<PowerUp>();
    [SerializeField] private List<UpgradesContainer> upgrades = new List<UpgradesContainer>();
    [SerializeField] private List<VehicleContainer> avatars = new List<VehicleContainer>();
    [SerializeField] private List<Achievement> achievements = new List<Achievement>();
    [SerializeField] private List<Emblem> emblems = new List<Emblem>();
    [SerializeField] private bool makeTargetActiveOnApply = true;
    [SerializeField] private bool showDataLists;
    [SerializeField] private bool showAvatarList;

    private int profileIndex;
    private int profileCount = DefaultProfileCount;
    private int coinAmount = 1000;
    private int coinSetAmount = 10000;
    private Vector2 scroll;
    private string lastMessage = "Ready.";

    private readonly Dictionary<PowerUp, bool> defaultPowerUpDiscovery = new Dictionary<PowerUp, bool>();
    private readonly Dictionary<UpgradesContainer, bool> defaultUpgradeDiscovery = new Dictionary<UpgradesContainer, bool>();
    private readonly Dictionary<VehicleContainer, bool> defaultVehicleDiscovery = new Dictionary<VehicleContainer, bool>();
    private readonly Dictionary<VehicleContainer, bool> defaultVehicleOwnership = new Dictionary<VehicleContainer, bool>();
    private readonly Dictionary<Emblem, bool> defaultEmblemDiscovery = new Dictionary<Emblem, bool>();

    private IntVariable playerCoins;

    [MenuItem("Tools/Solar Sail Cheat Menu")]
    public static void Open()
    {
        GetWindow<SolarSailCheatMenuWindow>("Solar Sail Cheat Menu");
    }

    private void OnEnable()
    {
        profileCount = Mathf.Max(1, EditorPrefs.GetInt(ProfileCountPrefKey, DefaultProfileCount));
        profileIndex = Mathf.Clamp(EditorPrefs.GetInt(ProfileIndexPrefKey, GetActiveProfileIndex()), 0, profileCount - 1);
        coinAmount = Mathf.Max(0, EditorPrefs.GetInt(CoinAmountPrefKey, coinAmount));
        coinSetAmount = Mathf.Max(0, EditorPrefs.GetInt(CoinSetAmountPrefKey, coinSetAmount));

        LoadDefaultSaveManagerSource();
        if (!HasPrimaryLists())
        {
            LoadListsFromSaveManagerSource(false);
        }

        ResolvePlayerCoins();
        CacheDefaults();
    }

    private void OnDisable()
    {
        SaveEditorPrefs();
    }

    private void OnGUI()
    {
        DrawHeader();
        scroll = EditorGUILayout.BeginScrollView(scroll);
        DrawProfileSection();
        DrawCoinsSection();
        DrawUpgradesSection();
        DrawPowerUpsSection();
        DrawAvatarsSection();
        DrawOtherUnlocksSection();
        DrawResetSection();
        DrawDataSection();
        EditorGUILayout.EndScrollView();
    }

    private void DrawHeader()
    {
        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("Solar Sail Cheat Menu", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "Applies cheats to the selected save profile using the same PlayerPrefs key pattern as SaveManager.",
            MessageType.Info);

        if (!string.IsNullOrEmpty(lastMessage))
        {
            EditorGUILayout.HelpBox(lastMessage, MessageType.None);
        }
    }

    private void DrawProfileSection()
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.LabelField("Profile", EditorStyles.boldLabel);

            EditorGUI.BeginChangeCheck();
            profileCount = Mathf.Clamp(EditorGUILayout.IntField("Profile Count", profileCount), 1, 32);
            profileIndex = Mathf.Clamp(EditorGUILayout.IntField("Target Profile", profileIndex), 0, profileCount - 1);
            makeTargetActiveOnApply = EditorGUILayout.ToggleLeft("Make target active when applying cheats", makeTargetActiveOnApply);
            if (EditorGUI.EndChangeCheck())
            {
                SaveEditorPrefs();
            }

            EditorGUILayout.LabelField("Active Profile", GetActiveProfileIndex().ToString());

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Use Active Profile", GUILayout.Height(24)))
                {
                    profileIndex = Mathf.Clamp(GetActiveProfileIndex(), 0, profileCount - 1);
                    SaveEditorPrefs();
                }

                if (GUILayout.Button("Make Target Active", GUILayout.Height(24)))
                {
                    SetActiveProfile(profileIndex);
                }

                if (GUILayout.Button("Load Target Into Assets", GUILayout.Height(24)))
                {
                    ApplyProfileToLoadedAssets(profileIndex);
                }
            }
        }
    }

    private void DrawCoinsSection()
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.LabelField("Coins", EditorStyles.boldLabel);

            if (playerCoins == null)
            {
                EditorGUILayout.HelpBox("Could not find the Player Coins IntVariable asset.", MessageType.Warning);
            }
            else
            {
                EditorGUILayout.LabelField("Current Saved Coins", GetSavedCoins(profileIndex).ToString());
                EditorGUILayout.ObjectField("Player Coins Asset", playerCoins, typeof(IntVariable), false);
            }

            EditorGUI.BeginChangeCheck();
            coinAmount = Mathf.Max(0, EditorGUILayout.IntField("Add Amount", coinAmount));
            coinSetAmount = Mathf.Max(0, EditorGUILayout.IntField("Set Amount", coinSetAmount));
            if (EditorGUI.EndChangeCheck())
            {
                SaveEditorPrefs();
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                DrawCoinButton("+100", 100);
                DrawCoinButton("+1,000", 1000);
                DrawCoinButton("+10,000", 10000);
                DrawCoinButton("+100,000", 100000);
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUI.BeginDisabledGroup(playerCoins == null);
                if (GUILayout.Button("Add Custom Amount", GUILayout.Height(26)))
                {
                    AddCoinsToProfile(profileIndex, coinAmount);
                }

                if (GUILayout.Button("Set Coins", GUILayout.Height(26)))
                {
                    SetCoinsForProfile(profileIndex, coinSetAmount);
                }
                EditorGUI.EndDisabledGroup();
            }
        }
    }

    private void DrawUpgradesSection()
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.LabelField("Upgrades", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Configured Upgrades", upgrades.Count.ToString());

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Discover All Upgrades", GUILayout.Height(26)))
                {
                    SetUpgradesDiscovered(profileIndex, true);
                }

                if (GUILayout.Button("Max All Upgrades", GUILayout.Height(26)))
                {
                    MaxAllUpgrades(profileIndex);
                }
            }
        }
    }

    private void DrawPowerUpsSection()
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.LabelField("Power-Ups", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Configured Power-Ups", powerUps.Count.ToString());

            if (GUILayout.Button("Discover All Power-Ups", GUILayout.Height(26)))
            {
                SetPowerUpsDiscovered(profileIndex, true);
            }
        }
    }

    private void DrawAvatarsSection()
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.LabelField("Avatars", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Configured Avatars", avatars.Count.ToString());

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Discover All Avatars", GUILayout.Height(26)))
                {
                    SetAvatarsDiscovered(profileIndex, true);
                }

                if (GUILayout.Button("Own All Avatars", GUILayout.Height(26)))
                {
                    SetAvatarsOwned(profileIndex, true);
                }
            }

            if (GUILayout.Button("Unlock All Avatars", GUILayout.Height(28)))
            {
                UnlockAllAvatars(profileIndex);
            }

            showAvatarList = EditorGUILayout.Foldout(showAvatarList, "Avatar List", true);
            if (showAvatarList)
            {
                SerializedObject serializedWindow = new SerializedObject(this);
                serializedWindow.Update();
                EditorGUILayout.PropertyField(serializedWindow.FindProperty("avatars"), true);
                serializedWindow.ApplyModifiedProperties();

                if (GUILayout.Button("Apply Avatar List Changes", GUILayout.Height(24)))
                {
                    CacheDefaults();
                    lastMessage = "Avatar list changes applied.";
                }
            }
        }
    }

    private void DrawOtherUnlocksSection()
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.LabelField("Other Unlocks", EditorStyles.boldLabel);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Achieve All Achievements", GUILayout.Height(26)))
                {
                    SetAchievements(profileIndex, true);
                }

                if (GUILayout.Button("Discover All Emblems", GUILayout.Height(26)))
                {
                    SetEmblemsDiscovered(profileIndex, true);
                }
            }

            if (GUILayout.Button("Unlock Everything For Target Profile", GUILayout.Height(30)))
            {
                UnlockEverything(profileIndex);
            }
        }
    }

    private void DrawResetSection()
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.LabelField("Reset", EditorStyles.boldLabel);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Reset Target Profile", GUILayout.Height(28)))
                {
                    if (EditorUtility.DisplayDialog(
                            "Reset Profile",
                            "Reset Profile " + profileIndex + " to default values?",
                            "Reset",
                            "Cancel"))
                    {
                        ResetProfile(profileIndex);
                    }
                }

                if (GUILayout.Button("Reset All Profiles", GUILayout.Height(28)))
                {
                    if (EditorUtility.DisplayDialog(
                            "Reset All Profiles",
                            "Reset all " + profileCount + " profiles to default values?",
                            "Reset All",
                            "Cancel"))
                    {
                        ResetAllProfiles();
                    }
                }
            }
        }
    }

    private void DrawDataSection()
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.LabelField("Data", EditorStyles.boldLabel);
            saveManagerSource = (SaveManager)EditorGUILayout.ObjectField(
                "Save Manager Source",
                saveManagerSource,
                typeof(SaveManager),
                true);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Load Lists From Save Manager", GUILayout.Height(24)))
                {
                    LoadListsFromSaveManagerSource(true);
                }

                if (GUILayout.Button("Use Default Save Manager", GUILayout.Height(24)))
                {
                    LoadDefaultSaveManagerSource();
                    LoadListsFromSaveManagerSource(true);
                }
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Load Achievements Folder", GUILayout.Height(24)))
                {
                    ReplaceList(achievements, LoadAssetsInFolder<Achievement>(AchievementsFolderPath));
                    CacheDefaults();
                    lastMessage = "Loaded achievements from " + AchievementsFolderPath + ".";
                }

                if (GUILayout.Button("Load Emblems Folder", GUILayout.Height(24)))
                {
                    ReplaceList(emblems, LoadAssetsInFolder<Emblem>(EmblemsFolderPath));
                    CacheDefaults();
                    lastMessage = "Loaded emblems from " + EmblemsFolderPath + ".";
                }
            }

            EditorGUILayout.LabelField("Int Variables", intVariables.Count.ToString());
            EditorGUILayout.LabelField("Float Variables", floatVariables.Count.ToString());
            EditorGUILayout.LabelField("Bool Variables", boolVariables.Count.ToString());
            EditorGUILayout.LabelField("String Variables", stringVariables.Count.ToString());
            EditorGUILayout.LabelField("Power-Ups", powerUps.Count.ToString());
            EditorGUILayout.LabelField("Upgrades", upgrades.Count.ToString());
            EditorGUILayout.LabelField("Avatars", avatars.Count.ToString());
            EditorGUILayout.LabelField("Achievements", achievements.Count.ToString());
            EditorGUILayout.LabelField("Emblems", emblems.Count.ToString());

            showDataLists = EditorGUILayout.Foldout(showDataLists, "Edit Explicit Lists", true);
            if (showDataLists)
            {
                SerializedObject serializedWindow = new SerializedObject(this);
                serializedWindow.Update();
                EditorGUILayout.PropertyField(serializedWindow.FindProperty("intVariables"), true);
                EditorGUILayout.PropertyField(serializedWindow.FindProperty("floatVariables"), true);
                EditorGUILayout.PropertyField(serializedWindow.FindProperty("boolVariables"), true);
                EditorGUILayout.PropertyField(serializedWindow.FindProperty("stringVariables"), true);
                EditorGUILayout.PropertyField(serializedWindow.FindProperty("powerUps"), true);
                EditorGUILayout.PropertyField(serializedWindow.FindProperty("upgrades"), true);
                EditorGUILayout.PropertyField(serializedWindow.FindProperty("avatars"), true);
                EditorGUILayout.PropertyField(serializedWindow.FindProperty("achievements"), true);
                EditorGUILayout.PropertyField(serializedWindow.FindProperty("emblems"), true);
                serializedWindow.ApplyModifiedProperties();

                if (GUILayout.Button("Apply Explicit List Changes", GUILayout.Height(24)))
                {
                    ResolvePlayerCoins();
                    CacheDefaults();
                    lastMessage = "Explicit list changes applied.";
                }
            }
        }
    }

    private void DrawCoinButton(string label, int amount)
    {
        EditorGUI.BeginDisabledGroup(playerCoins == null);
        if (GUILayout.Button(label, GUILayout.Height(24)))
        {
            AddCoinsToProfile(profileIndex, amount);
        }
        EditorGUI.EndDisabledGroup();
    }

    private bool HasPrimaryLists()
    {
        return intVariables.Count > 0 || powerUps.Count > 0 || upgrades.Count > 0 || avatars.Count > 0;
    }

    private void LoadDefaultSaveManagerSource()
    {
        if (saveManagerSource != null)
        {
            return;
        }

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(DefaultSaveManagerPrefabPath);
        saveManagerSource = prefab != null ? prefab.GetComponent<SaveManager>() : null;
    }

    private void LoadListsFromSaveManagerSource(bool reportResult)
    {
        if (saveManagerSource == null)
        {
            lastMessage = "No Save Manager source assigned.";
            return;
        }

        SerializedObject saveManagerObject = new SerializedObject(saveManagerSource);

        CopyObjectReferenceList(saveManagerObject.FindProperty("intVariables"), intVariables);
        CopyObjectReferenceList(saveManagerObject.FindProperty("floatVariables"), floatVariables);
        CopyObjectReferenceList(saveManagerObject.FindProperty("boolVariables"), boolVariables);
        CopyObjectReferenceList(saveManagerObject.FindProperty("stringVariables"), stringVariables);
        CopyObjectReferenceList(saveManagerObject.FindProperty("powerUps"), powerUps);
        CopyObjectReferenceList(saveManagerObject.FindProperty("upgradesContainer"), upgrades);
        CopyObjectReferenceList(saveManagerObject.FindProperty("vehicleContainers"), avatars);
        CopyObjectReferenceList(saveManagerObject.FindProperty("achievements"), achievements);

        SerializedProperty profileCountProperty = saveManagerObject.FindProperty("profileCount");
        if (profileCountProperty != null)
        {
            profileCount = Mathf.Max(1, profileCountProperty.intValue);
            profileIndex = Mathf.Clamp(profileIndex, 0, profileCount - 1);
            SaveEditorPrefs();
        }

        ResolvePlayerCoins();
        CacheDefaults();

        if (reportResult)
        {
            lastMessage = "Loaded explicit lists from " + saveManagerSource.name + ".";
        }
    }

    private void ResolvePlayerCoins()
    {
        playerCoins = null;
        foreach (IntVariable variable in intVariables)
        {
            if (variable != null && variable.name.Equals("Player Coins", StringComparison.OrdinalIgnoreCase))
            {
                playerCoins = variable;
                return;
            }
        }
    }

    private void CacheDefaults()
    {
        foreach (PowerUp powerUp in powerUps)
        {
            if (powerUp != null && !defaultPowerUpDiscovery.ContainsKey(powerUp))
            {
                defaultPowerUpDiscovery.Add(powerUp, powerUp.discovered);
            }
        }

        foreach (UpgradesContainer upgrade in upgrades)
        {
            if (upgrade != null && !defaultUpgradeDiscovery.ContainsKey(upgrade))
            {
                defaultUpgradeDiscovery.Add(upgrade, upgrade.discovered);
            }
        }

        foreach (VehicleContainer vehicle in avatars)
        {
            if (vehicle == null || defaultVehicleDiscovery.ContainsKey(vehicle))
            {
                continue;
            }

            defaultVehicleDiscovery.Add(vehicle, vehicle.discovered);
            defaultVehicleOwnership.Add(vehicle, vehicle.isOwned);
        }

        foreach (Emblem emblem in emblems)
        {
            if (emblem != null && !defaultEmblemDiscovery.ContainsKey(emblem))
            {
                defaultEmblemDiscovery.Add(emblem, emblem.isDiscovered);
            }
        }
    }

    private void AddCoinsToProfile(int targetProfile, int amount)
    {
        if (playerCoins == null)
        {
            lastMessage = "Player Coins asset was not found.";
            return;
        }

        int nextValue = Mathf.Max(0, GetSavedCoins(targetProfile) + amount);
        SetCoinsForProfile(targetProfile, nextValue);
    }

    private void SetCoinsForProfile(int targetProfile, int amount)
    {
        if (playerCoins == null)
        {
            lastMessage = "Player Coins asset was not found.";
            return;
        }

        PlayerPrefs.SetInt(GetProfileKey(targetProfile, playerCoins.name), Mathf.Max(0, amount));
        SaveAndMirror(targetProfile, "Coins set to " + Mathf.Max(0, amount) + " for Profile " + targetProfile + ".");
    }

    private int GetSavedCoins(int targetProfile)
    {
        return playerCoins == null
            ? 0
            : PlayerPrefs.GetInt(GetProfileKey(targetProfile, playerCoins.name), playerCoins.InitialValue);
    }

    private void SetPowerUpsDiscovered(int targetProfile, bool discovered)
    {
        foreach (PowerUp powerUp in powerUps)
        {
            if (powerUp == null) continue;
            PlayerPrefs.SetInt(GetProfileKey(targetProfile, powerUp.name) + "_Discovered", discovered ? 1 : 0);
        }

        SaveAndMirror(targetProfile, "Power-ups marked " + (discovered ? "discovered" : "undiscovered") + " for Profile " + targetProfile + ".");
    }

    private void SetUpgradesDiscovered(int targetProfile, bool discovered)
    {
        foreach (UpgradesContainer upgrade in upgrades)
        {
            if (upgrade == null) continue;
            PlayerPrefs.SetInt(GetProfileKey(targetProfile, upgrade.name) + "_Discovered", discovered ? 1 : 0);
        }

        SaveAndMirror(targetProfile, "Upgrades marked " + (discovered ? "discovered" : "undiscovered") + " for Profile " + targetProfile + ".");
    }

    private void MaxAllUpgrades(int targetProfile)
    {
        foreach (UpgradesContainer upgrade in upgrades)
        {
            if (upgrade == null) continue;

            int maxLevel = upgrade.upgradeLevels == null ? 0 : Mathf.Max(0, upgrade.upgradeLevels.Count - 1);
            string keyBase = GetProfileKey(targetProfile, upgrade.name);
            PlayerPrefs.SetInt(keyBase + "_Level", maxLevel);
            PlayerPrefs.SetInt(keyBase + "_Discovered", 1);
        }

        SaveAndMirror(targetProfile, "All upgrades discovered and maxed for Profile " + targetProfile + ".");
    }

    private void UnlockAllAvatars(int targetProfile)
    {
        foreach (VehicleContainer vehicle in avatars)
        {
            if (vehicle == null) continue;

            string keyBase = GetProfileKey(targetProfile, vehicle.name);
            PlayerPrefs.SetInt(keyBase + "_Discovered", 1);
            PlayerPrefs.SetInt(keyBase + "_Owned", 1);
        }

        SaveAndMirror(targetProfile, "All characters discovered and owned for Profile " + targetProfile + ".");
    }

    private void SetAvatarsDiscovered(int targetProfile, bool discovered)
    {
        foreach (VehicleContainer vehicle in avatars)
        {
            if (vehicle == null) continue;
            PlayerPrefs.SetInt(GetProfileKey(targetProfile, vehicle.name) + "_Discovered", discovered ? 1 : 0);
        }

        SaveAndMirror(targetProfile, "Avatars marked " + (discovered ? "discovered" : "undiscovered") + " for Profile " + targetProfile + ".");
    }

    private void SetAvatarsOwned(int targetProfile, bool owned)
    {
        foreach (VehicleContainer vehicle in avatars)
        {
            if (vehicle == null) continue;
            PlayerPrefs.SetInt(GetProfileKey(targetProfile, vehicle.name) + "_Owned", owned ? 1 : 0);
        }

        SaveAndMirror(targetProfile, "Avatars marked " + (owned ? "owned" : "not owned") + " for Profile " + targetProfile + ".");
    }

    private void SetAchievements(int targetProfile, bool achieved)
    {
        foreach (Achievement achievement in achievements)
        {
            if (achievement == null) continue;
            PlayerPrefs.SetInt(GetProfileKey(targetProfile, achievement.name) + "_Achieved", achieved ? 1 : 0);
        }

        SaveAndMirror(targetProfile, "Achievements marked " + (achieved ? "achieved" : "not achieved") + " for Profile " + targetProfile + ".");
    }

    private void SetEmblemsDiscovered(int targetProfile, bool discovered)
    {
        foreach (Emblem emblem in emblems)
        {
            if (emblem == null) continue;
            PlayerPrefs.SetInt(GetProfileKey(targetProfile, emblem.name) + "_Discovered", discovered ? 1 : 0);
        }

        SaveAndMirror(targetProfile, "Emblems marked " + (discovered ? "discovered" : "undiscovered") + " for Profile " + targetProfile + ".");
    }

    private void UnlockEverything(int targetProfile)
    {
        SetPowerUpsDiscoveredWithoutSave(targetProfile, true);
        SetUpgradesDiscoveredWithoutSave(targetProfile, true);
        MaxAllUpgradesWithoutSave(targetProfile);
        UnlockAllAvatarsWithoutSave(targetProfile);
        SetAchievementsWithoutSave(targetProfile, true);
        SetEmblemsDiscoveredWithoutSave(targetProfile, true);
        SaveAndMirror(targetProfile, "Everything unlocked for Profile " + targetProfile + ".");
    }

    private void ResetProfile(int targetProfile)
    {
        ResetPrimitiveVariables(targetProfile);
        ResetPowerUps(targetProfile);
        ResetUpgrades(targetProfile);
        ResetAvatars(targetProfile);
        ResetAchievements(targetProfile);
        ResetEmblems(targetProfile);
        SaveAndMirror(targetProfile, "Profile " + targetProfile + " reset.");
    }

    private void ResetAllProfiles()
    {
        for (int i = 0; i < profileCount; i++)
        {
            ResetPrimitiveVariables(i);
            ResetPowerUps(i);
            ResetUpgrades(i);
            ResetAvatars(i);
            ResetAchievements(i);
            ResetEmblems(i);
        }

        PlayerPrefs.Save();
        ApplyProfileToLoadedAssets(GetActiveProfileIndex());
        lastMessage = "All profiles reset.";
    }

    private void ResetPrimitiveVariables(int targetProfile)
    {
        foreach (IntVariable variable in intVariables)
        {
            if (variable == null) continue;

            string key = GetProfileKey(targetProfile, variable.name);
            if (variable.SaveToProfile)
            {
                PlayerPrefs.SetInt(key, variable.InitialValue);
            }
            else
            {
                PlayerPrefs.DeleteKey(key);
            }
        }

        foreach (FloatVariable variable in floatVariables)
        {
            if (variable == null) continue;
            PlayerPrefs.SetFloat(GetProfileKey(targetProfile, variable.name), variable.InitialValue);
        }

        foreach (BoolVariable variable in boolVariables)
        {
            if (variable == null) continue;
            PlayerPrefs.SetInt(GetProfileKey(targetProfile, variable.name), variable.InitialValue ? 1 : 0);
        }

        foreach (StringVariable variable in stringVariables)
        {
            if (variable == null) continue;
            PlayerPrefs.SetString(GetProfileKey(targetProfile, variable.name), variable.InitialValue);
        }
    }

    private void ResetPowerUps(int targetProfile)
    {
        foreach (PowerUp powerUp in powerUps)
        {
            if (powerUp == null) continue;

            string keyBase = GetProfileKey(targetProfile, powerUp.name);
            PlayerPrefs.SetInt(keyBase + "_Level", 0);
            PlayerPrefs.SetInt(keyBase + "_Discovered", GetDefaultPowerUpDiscovery(powerUp) ? 1 : 0);
        }
    }

    private void ResetUpgrades(int targetProfile)
    {
        foreach (UpgradesContainer upgrade in upgrades)
        {
            if (upgrade == null) continue;

            string keyBase = GetProfileKey(targetProfile, upgrade.name);
            PlayerPrefs.SetInt(keyBase + "_Level", 0);
            PlayerPrefs.SetInt(keyBase + "_Discovered", GetDefaultUpgradeDiscovery(upgrade) ? 1 : 0);
        }
    }

    private void ResetAvatars(int targetProfile)
    {
        foreach (VehicleContainer vehicle in avatars)
        {
            if (vehicle == null) continue;

            string keyBase = GetProfileKey(targetProfile, vehicle.name);
            PlayerPrefs.SetInt(keyBase + "_Discovered", GetDefaultVehicleDiscovery(vehicle) ? 1 : 0);
            PlayerPrefs.SetInt(keyBase + "_Owned", GetDefaultVehicleOwnership(vehicle) ? 1 : 0);
        }
    }

    private void ResetAchievements(int targetProfile)
    {
        foreach (Achievement achievement in achievements)
        {
            if (achievement == null) continue;
            PlayerPrefs.SetInt(GetProfileKey(targetProfile, achievement.name) + "_Achieved", 0);
        }
    }

    private void ResetEmblems(int targetProfile)
    {
        foreach (Emblem emblem in emblems)
        {
            if (emblem == null) continue;

            string keyBase = GetProfileKey(targetProfile, emblem.name);
            PlayerPrefs.SetInt(keyBase + "_Discovered", GetDefaultEmblemDiscovery(emblem) ? 1 : 0);
            PlayerPrefs.SetInt(keyBase + "_Equipped", 0);
        }
    }

    private void SetPowerUpsDiscoveredWithoutSave(int targetProfile, bool discovered)
    {
        foreach (PowerUp powerUp in powerUps)
        {
            if (powerUp == null) continue;
            PlayerPrefs.SetInt(GetProfileKey(targetProfile, powerUp.name) + "_Discovered", discovered ? 1 : 0);
        }
    }

    private void SetUpgradesDiscoveredWithoutSave(int targetProfile, bool discovered)
    {
        foreach (UpgradesContainer upgrade in upgrades)
        {
            if (upgrade == null) continue;
            PlayerPrefs.SetInt(GetProfileKey(targetProfile, upgrade.name) + "_Discovered", discovered ? 1 : 0);
        }
    }

    private void MaxAllUpgradesWithoutSave(int targetProfile)
    {
        foreach (UpgradesContainer upgrade in upgrades)
        {
            if (upgrade == null) continue;

            int maxLevel = upgrade.upgradeLevels == null ? 0 : Mathf.Max(0, upgrade.upgradeLevels.Count - 1);
            string keyBase = GetProfileKey(targetProfile, upgrade.name);
            PlayerPrefs.SetInt(keyBase + "_Level", maxLevel);
            PlayerPrefs.SetInt(keyBase + "_Discovered", 1);
        }
    }

    private void UnlockAllAvatarsWithoutSave(int targetProfile)
    {
        foreach (VehicleContainer vehicle in avatars)
        {
            if (vehicle == null) continue;

            string keyBase = GetProfileKey(targetProfile, vehicle.name);
            PlayerPrefs.SetInt(keyBase + "_Discovered", 1);
            PlayerPrefs.SetInt(keyBase + "_Owned", 1);
        }
    }

    private void SetAchievementsWithoutSave(int targetProfile, bool achieved)
    {
        foreach (Achievement achievement in achievements)
        {
            if (achievement == null) continue;
            PlayerPrefs.SetInt(GetProfileKey(targetProfile, achievement.name) + "_Achieved", achieved ? 1 : 0);
        }
    }

    private void SetEmblemsDiscoveredWithoutSave(int targetProfile, bool discovered)
    {
        foreach (Emblem emblem in emblems)
        {
            if (emblem == null) continue;
            PlayerPrefs.SetInt(GetProfileKey(targetProfile, emblem.name) + "_Discovered", discovered ? 1 : 0);
        }
    }

    private void SaveAndMirror(int targetProfile, string message)
    {
        if (makeTargetActiveOnApply)
        {
            PlayerPrefs.SetInt(SelectedProfileKey, targetProfile);
        }

        PlayerPrefs.Save();

        if (targetProfile == GetActiveProfileIndex())
        {
            ApplyProfileToLoadedAssets(targetProfile);
        }

        lastMessage = message;
    }

    private void SetActiveProfile(int targetProfile)
    {
        PlayerPrefs.SetInt(SelectedProfileKey, targetProfile);
        PlayerPrefs.Save();
        ApplyProfileToLoadedAssets(targetProfile);

        SaveManager manager = FindLoadedSaveManager();
        if (manager != null && EditorApplication.isPlaying)
        {
            manager.LoadProfile(targetProfile);
        }

        lastMessage = "Profile " + targetProfile + " is now active.";
    }

    private void ApplyProfileToLoadedAssets(int targetProfile)
    {
        foreach (IntVariable variable in intVariables)
        {
            if (variable == null) continue;

            if (variable.SaveToProfile)
            {
                variable.Value = PlayerPrefs.GetInt(GetProfileKey(targetProfile, variable.name), variable.InitialValue);
            }
            else
            {
                variable.ResetValue();
            }
        }

        foreach (FloatVariable variable in floatVariables)
        {
            if (variable == null) continue;
            variable.Value = PlayerPrefs.GetFloat(GetProfileKey(targetProfile, variable.name), variable.InitialValue);
        }

        foreach (BoolVariable variable in boolVariables)
        {
            if (variable == null) continue;
            variable.Value = PlayerPrefs.GetInt(GetProfileKey(targetProfile, variable.name), variable.InitialValue ? 1 : 0) == 1;
        }

        foreach (StringVariable variable in stringVariables)
        {
            if (variable == null) continue;
            variable.Value = PlayerPrefs.GetString(GetProfileKey(targetProfile, variable.name), variable.InitialValue);
        }

        foreach (PowerUp powerUp in powerUps)
        {
            if (powerUp == null) continue;

            string keyBase = GetProfileKey(targetProfile, powerUp.name);
            powerUp.currentLevel = PlayerPrefs.GetInt(keyBase + "_Level", 0);
            powerUp.discovered = PlayerPrefs.GetInt(keyBase + "_Discovered", GetDefaultPowerUpDiscovery(powerUp) ? 1 : 0) == 1;
            powerUp.maxLevelReached = false;
        }

        foreach (UpgradesContainer upgrade in upgrades)
        {
            if (upgrade == null) continue;

            string keyBase = GetProfileKey(targetProfile, upgrade.name);
            int maxLevel = upgrade.upgradeLevels == null ? 0 : Mathf.Max(0, upgrade.upgradeLevels.Count - 1);
            upgrade.currentLevel = Mathf.Clamp(PlayerPrefs.GetInt(keyBase + "_Level", 0), 0, maxLevel);
            upgrade.discovered = PlayerPrefs.GetInt(keyBase + "_Discovered", GetDefaultUpgradeDiscovery(upgrade) ? 1 : 0) == 1;
        }

        foreach (VehicleContainer vehicle in avatars)
        {
            if (vehicle == null) continue;

            string keyBase = GetProfileKey(targetProfile, vehicle.name);
            vehicle.discovered = PlayerPrefs.GetInt(keyBase + "_Discovered", GetDefaultVehicleDiscovery(vehicle) ? 1 : 0) == 1;
            vehicle.isOwned = PlayerPrefs.GetInt(keyBase + "_Owned", GetDefaultVehicleOwnership(vehicle) ? 1 : 0) == 1;
        }

        foreach (Achievement achievement in achievements)
        {
            if (achievement == null) continue;
            achievement.isAchieved = PlayerPrefs.GetInt(GetProfileKey(targetProfile, achievement.name) + "_Achieved", 0) == 1;
        }

        foreach (Emblem emblem in emblems)
        {
            if (emblem == null) continue;

            string keyBase = GetProfileKey(targetProfile, emblem.name);
            emblem.isDiscovered = PlayerPrefs.GetInt(keyBase + "_Discovered", GetDefaultEmblemDiscovery(emblem) ? 1 : 0) == 1;
            emblem.isEquipped = PlayerPrefs.GetInt(keyBase + "_Equipped", 0) == 1;
        }

        Repaint();
    }

    private static SaveManager FindLoadedSaveManager()
    {
        SaveManager[] managers = Resources.FindObjectsOfTypeAll<SaveManager>();
        foreach (SaveManager manager in managers)
        {
            if (manager == null || EditorUtility.IsPersistent(manager))
            {
                continue;
            }

            if (manager.gameObject.scene.IsValid())
            {
                return manager;
            }
        }

        return null;
    }

    private string GetProfileKey(int targetProfile, string assetName)
    {
        return "Profile" + targetProfile + "_" + assetName;
    }

    private bool GetDefaultPowerUpDiscovery(PowerUp powerUp)
    {
        bool isDiscovered;
        return powerUp != null && defaultPowerUpDiscovery.TryGetValue(powerUp, out isDiscovered) && isDiscovered;
    }

    private bool GetDefaultUpgradeDiscovery(UpgradesContainer upgrade)
    {
        bool isDiscovered;
        return upgrade != null && defaultUpgradeDiscovery.TryGetValue(upgrade, out isDiscovered) && isDiscovered;
    }

    private bool GetDefaultVehicleDiscovery(VehicleContainer vehicle)
    {
        bool isDiscovered;
        return vehicle != null && defaultVehicleDiscovery.TryGetValue(vehicle, out isDiscovered) && isDiscovered;
    }

    private bool GetDefaultVehicleOwnership(VehicleContainer vehicle)
    {
        bool isOwned;
        return vehicle != null && defaultVehicleOwnership.TryGetValue(vehicle, out isOwned) && isOwned;
    }

    private bool GetDefaultEmblemDiscovery(Emblem emblem)
    {
        bool isDiscovered;
        return emblem != null && defaultEmblemDiscovery.TryGetValue(emblem, out isDiscovered) && isDiscovered;
    }

    private static int GetActiveProfileIndex()
    {
        return PlayerPrefs.GetInt(SelectedProfileKey, 0);
    }

    private void SaveEditorPrefs()
    {
        EditorPrefs.SetInt(ProfileCountPrefKey, profileCount);
        EditorPrefs.SetInt(ProfileIndexPrefKey, profileIndex);
        EditorPrefs.SetInt(CoinAmountPrefKey, coinAmount);
        EditorPrefs.SetInt(CoinSetAmountPrefKey, coinSetAmount);
    }

    private static void ReplaceList<T>(List<T> target, List<T> source) where T : UnityEngine.Object
    {
        target.Clear();
        target.AddRange(source.Where(item => item != null).OrderBy(item => item.name));
    }

    private static void CopyObjectReferenceList<T>(SerializedProperty property, List<T> target) where T : UnityEngine.Object
    {
        target.Clear();
        if (property == null || !property.isArray)
        {
            return;
        }

        for (int i = 0; i < property.arraySize; i++)
        {
            T item = property.GetArrayElementAtIndex(i).objectReferenceValue as T;
            if (item != null && !target.Contains(item))
            {
                target.Add(item);
            }
        }
    }

    private static List<T> LoadAssetsInFolder<T>(string folderPath) where T : UnityEngine.Object
    {
        List<T> assets = new List<T>();
        if (!AssetDatabase.IsValidFolder(folderPath))
        {
            return assets;
        }

        string[] guids = AssetDatabase.FindAssets("t:ScriptableObject", new[] { folderPath });
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null && !assets.Contains(asset))
            {
                assets.Add(asset);
            }
        }

        return assets;
    }
}
