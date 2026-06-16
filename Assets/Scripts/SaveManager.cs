using System;
using UnityEngine;
using System.Collections.Generic;

public class SaveManager : MonoBehaviour
{
    [Header("Profiles")]
    [SerializeField] private int selectedProfileIndex = 0;
    [SerializeField] private int profileCount = 3;
    
    [Header("Primitive Variables")]
    [SerializeField] private List<IntVariable> intVariables = new List<IntVariable>();
    [SerializeField] private List<FloatVariable> floatVariables = new List<FloatVariable>();
    [SerializeField] private List<BoolVariable> boolVariables = new List<BoolVariable>();
    [SerializeField] private List<StringVariable> stringVariables = new List<StringVariable>();

    [Header("Other Settings")]
    [SerializeField] private List<PowerUp> powerUps = new List<PowerUp>();
    [SerializeField] private List<UpgradesContainer> upgradesContainer = new List<UpgradesContainer>();
    [SerializeField] private List<VehicleContainer> vehicleContainers = new List<VehicleContainer>();
    [SerializeField] private List<Achievement> achievements = new List<Achievement>();

    private readonly Dictionary<UpgradesContainer, bool> defaultUpgradeDiscovery = new Dictionary<UpgradesContainer, bool>();
    private readonly Dictionary<PowerUp, bool> defaultPowerUpDiscovery = new Dictionary<PowerUp, bool>();
    private readonly Dictionary<VehicleContainer, bool> defaultVehicleDiscovery = new Dictionary<VehicleContainer, bool>();
    private readonly Dictionary<VehicleContainer, bool> defaultVehicleOwnership = new Dictionary<VehicleContainer, bool>();

    private void Awake()
    {
        CacheDefaultValues();
        // Load before UI Start methods read profile-backed ScriptableObjects.
        LoadGame();
    }

    public int ProfileCount => Mathf.Max(1, profileCount);

    public void SaveGame()
    {
        string profilePrefix = $"Profile{selectedProfileIndex}_";

        // Primitive variables
        foreach (var intVar in intVariables)
        {
            if (intVar == null) continue;
            if (!intVar.SaveToProfile)
            {
                PlayerPrefs.DeleteKey(profilePrefix + intVar.name);
                continue;
            }

            PlayerPrefs.SetInt(profilePrefix + intVar.name, intVar.Value);
        }
        
        foreach (var floatVar in floatVariables)
        {
            if (floatVar == null) continue;

            PlayerPrefs.SetFloat(profilePrefix + floatVar.name, floatVar.Value);
        }
        
        foreach (var boolVar in boolVariables)
        {
            if (boolVar == null) continue;

            PlayerPrefs.SetInt(profilePrefix + boolVar.name, boolVar.Value ? 1 : 0);
        }
        
        foreach (var stringVar in stringVariables)
        {
            if (stringVar == null) continue;

            PlayerPrefs.SetString(profilePrefix + stringVar.name, stringVar.Value ?? string.Empty);
        }
        
        // Power-ups
        foreach (var powerUp in powerUps)
        {
            if (powerUp == null) continue;

            string keyBase = profilePrefix + powerUp.name;
            PlayerPrefs.SetInt(keyBase + "_Level", powerUp.currentLevel);
            PlayerPrefs.SetInt(keyBase + "_Discovered", powerUp.discovered ? 1 : 0);
        }

        // Upgrades
        foreach (var upgrade in upgradesContainer)
        {
            if (upgrade == null) continue;

            string keyBase = profilePrefix + upgrade.name;
            PlayerPrefs.SetInt(keyBase + "_Level", upgrade.currentLevel);
            PlayerPrefs.SetInt(keyBase + "_Discovered", upgrade.discovered ? 1 : 0);
        }
        
        // Vehicles
        foreach (var vehicle in vehicleContainers)
        {
            if (vehicle == null) continue;

            string keyBase = profilePrefix + vehicle.name;
            PlayerPrefs.SetInt(keyBase + "_Discovered", vehicle.discovered ? 1 : 0);
            PlayerPrefs.SetInt(keyBase + "_Owned", vehicle.isOwned ? 1 : 0);
        }

        // Achievements
        foreach (var achievement in achievements)
        {
            if (achievement == null) continue;

            string keyBase = profilePrefix + achievement.name;
            PlayerPrefs.SetInt(keyBase + "_Achieved", achievement.isAchieved ? 1 : 0);
        }
        
        PlayerPrefs.Save();
        Debug.Log("Game Saved");
    }

    public void LoadProfile(int profileIndex)
    {
        selectedProfileIndex = profileIndex;
        PlayerPrefs.SetInt("SelectedProfileIndex", selectedProfileIndex);
        PlayerPrefs.Save();
        LoadGame();
    }
    
    public void LoadGame()
    {
        // load current profile
        selectedProfileIndex = PlayerPrefs.GetInt("SelectedProfileIndex", 0);
        string profilePrefix = $"Profile{selectedProfileIndex}_";

        // Primitive variables
        foreach (var intVar in intVariables)
        {
            if (intVar == null) continue;
            if (!intVar.SaveToProfile)
            {
                intVar.ResetValue();
                continue;
            }

            intVar.Value = PlayerPrefs.GetInt(profilePrefix + intVar.name, intVar.InitialValue);
        }
        
        foreach (var floatVar in floatVariables)
        {
            if (floatVar == null) continue;

            floatVar.Value = PlayerPrefs.GetFloat(profilePrefix + floatVar.name, floatVar.InitialValue);
        }
        
        foreach (var boolVar in boolVariables)
        {
            if (boolVar == null) continue;

            boolVar.Value = PlayerPrefs.GetInt(profilePrefix + boolVar.name, boolVar.InitialValue ? 1 : 0) == 1;
        }
        
        foreach (var stringVar in stringVariables)
        {
            if (stringVar == null) continue;

            stringVar.Value = PlayerPrefs.GetString(profilePrefix + stringVar.name, stringVar.InitialValue);
        }
        
        // Power-ups
        foreach (var powerUp in powerUps)
        {
            if (powerUp == null) continue;

            string keyBase = profilePrefix + powerUp.name;
            powerUp.currentLevel = PlayerPrefs.GetInt(keyBase + "_Level", 0);
            powerUp.discovered = PlayerPrefs.GetInt(keyBase + "_Discovered", GetDefaultPowerUpDiscovery(powerUp) ? 1 : 0) == 1;
            powerUp.maxLevelReached = false;
        }
        
        // Upgrades
        foreach (var upgrade in upgradesContainer)
        {
            if (upgrade == null) continue;

            string keyBase = profilePrefix + upgrade.name;
            upgrade.currentLevel = PlayerPrefs.GetInt(keyBase + "_Level", 0);
            upgrade.discovered = PlayerPrefs.GetInt(keyBase + "_Discovered", GetDefaultUpgradeDiscovery(upgrade) ? 1 : 0) == 1;
        }
        
        // Vehicles
        foreach (var vehicle in vehicleContainers)
        {
            if (vehicle == null) continue;

            string keyBase = profilePrefix + vehicle.name;
            vehicle.discovered = PlayerPrefs.GetInt(keyBase + "_Discovered", GetDefaultVehicleDiscovery(vehicle) ? 1 : 0) == 1;
            vehicle.isOwned = PlayerPrefs.GetInt(keyBase + "_Owned", GetDefaultVehicleOwnership(vehicle) ? 1 : 0) == 1;
        }

        // Achievements
        foreach (var achievement in achievements)
        {
            if (achievement == null) continue;

            string keyBase = profilePrefix + achievement.name;
            achievement.isAchieved = PlayerPrefs.GetInt(keyBase + "_Achieved", 0) == 1;
        }
        
        Debug.Log("Game Loaded");
    }
    
    public void ClearProfile(int profileIndex)
    {
        bool clearedActiveProfile = profileIndex == selectedProfileIndex;
        string profilePrefix = $"Profile{profileIndex}_";

        // Primitive variables
        foreach (var intVar in intVariables)
        {
            if (intVar == null) continue;
            if (!intVar.SaveToProfile)
            {
                PlayerPrefs.DeleteKey(profilePrefix + intVar.name);
                intVar.ResetValue();
                continue;
            }

            PlayerPrefs.SetInt(profilePrefix + intVar.name, intVar.InitialValue);
        }
        
        foreach (var floatVar in floatVariables)
        {
            if (floatVar == null) continue;

            PlayerPrefs.SetFloat(profilePrefix + floatVar.name, floatVar.InitialValue);
        }
        
        foreach (var boolVar in boolVariables)
        {
            if (boolVar == null) continue;

            PlayerPrefs.SetInt(profilePrefix + boolVar.name, boolVar.InitialValue ? 1 : 0);
        }
        
        foreach (var stringVar in stringVariables)
        {
            if (stringVar == null) continue;

            PlayerPrefs.SetString(profilePrefix + stringVar.name, stringVar.InitialValue);
        }
        
        // Power-ups
        foreach (var powerUp in powerUps)
        {
            if (powerUp == null) continue;

            string keyBase = profilePrefix + powerUp.name;
            PlayerPrefs.SetInt(keyBase + "_Level", 0);
            PlayerPrefs.SetInt(keyBase + "_Discovered", GetDefaultPowerUpDiscovery(powerUp) ? 1 : 0);
        }
        
        // Upgrades
        foreach (var upgrade in upgradesContainer)
        {
            if (upgrade == null) continue;

            string keyBase = profilePrefix + upgrade.name;
            PlayerPrefs.SetInt(keyBase + "_Level", 0);
            PlayerPrefs.SetInt(keyBase + "_Discovered", GetDefaultUpgradeDiscovery(upgrade) ? 1 : 0);
        }
        
        // Vehicles
        foreach (var vehicle in vehicleContainers)
        {
            if (vehicle == null) continue;

            string keyBase = profilePrefix + vehicle.name;
            PlayerPrefs.SetInt(keyBase + "_Discovered", GetDefaultVehicleDiscovery(vehicle) ? 1 : 0);
            PlayerPrefs.SetInt(keyBase + "_Owned", GetDefaultVehicleOwnership(vehicle) ? 1 : 0);
        }
        
        // Achievements (usually stay false/0 when cleared)
        foreach (var achievement in achievements)
        {
            if (achievement == null) continue;

            string keyBase = profilePrefix + achievement.name;
            PlayerPrefs.SetInt(keyBase + "_Achieved", 0);
        }
        
        PlayerPrefs.Save();
        Debug.Log("Profile Cleared");

        if (clearedActiveProfile)
            LoadGame();
    }
    
    public void ClearCurrentProfile()
    {
        ClearProfile(selectedProfileIndex);
    }

    public void ClearAllProfiles()
    {
        for (int i = 0; i < ProfileCount; i++)
        {
            ClearProfile(i);
        }
    }

    private void CacheDefaultValues()
    {
        defaultPowerUpDiscovery.Clear();
        defaultUpgradeDiscovery.Clear();
        defaultVehicleDiscovery.Clear();
        defaultVehicleOwnership.Clear();

        foreach (var powerUp in powerUps)
        {
            if (powerUp != null && !defaultPowerUpDiscovery.ContainsKey(powerUp))
                defaultPowerUpDiscovery.Add(powerUp, powerUp.discovered);
        }

        foreach (var upgrade in upgradesContainer)
        {
            if (upgrade != null && !defaultUpgradeDiscovery.ContainsKey(upgrade))
                defaultUpgradeDiscovery.Add(upgrade, upgrade.discovered);
        }

        foreach (var vehicle in vehicleContainers)
        {
            if (vehicle == null || defaultVehicleDiscovery.ContainsKey(vehicle))
                continue;

            defaultVehicleDiscovery.Add(vehicle, vehicle.discovered);
            defaultVehicleOwnership.Add(vehicle, vehicle.isOwned);
        }
    }

    private bool GetDefaultUpgradeDiscovery(UpgradesContainer upgrade)
    {
        return upgrade != null
               && defaultUpgradeDiscovery.TryGetValue(upgrade, out bool isDiscovered)
               && isDiscovered;
    }

    private bool GetDefaultPowerUpDiscovery(PowerUp powerUp)
    {
        return powerUp != null
               && defaultPowerUpDiscovery.TryGetValue(powerUp, out bool isDiscovered)
               && isDiscovered;
    }

    private bool GetDefaultVehicleDiscovery(VehicleContainer vehicle)
    {
        return vehicle != null
               && defaultVehicleDiscovery.TryGetValue(vehicle, out bool isDiscovered)
               && isDiscovered;
    }

    private bool GetDefaultVehicleOwnership(VehicleContainer vehicle)
    {
        return vehicle != null
               && defaultVehicleOwnership.TryGetValue(vehicle, out bool isOwned)
               && isOwned;
    }
}
