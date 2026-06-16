using UnityEngine;
using System.Collections.Generic;
using TMPro;
using UnityEngine.UI;

public class AchievementScreenBehavior : ScreenBehavior
{
    /* -------------------- Inspector -------------------- */
    [Header("Prefabs & Containers")]
    [SerializeField] private AchievementListItemBehavior achievementListItemPrefab;
    [SerializeField] private Transform achievementListParent;

    [Header("Data")]
    [SerializeField] private List<Achievement> achievements = new List<Achievement>();

    [Header("UI Elements")]
    [SerializeField] private Image selectedItemImage;
    [SerializeField] private TMP_Text selectedAchievementObtainedText;
    [SerializeField] private TMP_Text selectedAchievementTitle;
    [SerializeField] private TMP_Text selectedAchievementUnlock;
    [SerializeField] private TMP_Text amountOfAchievementsText;

    /* -------------------- Runtime -------------------- */
    private readonly List<AchievementListItemBehavior> listItems = new List<AchievementListItemBehavior>();
    private int selectedAchievementIndex = -1;

    /* ================================================== */
    /* ==================== LIFECYCLE =================== */
    /* ================================================== */

    private void Start()
    {
        Initialize();
    }

    public override void Initialize()
    {
        Debug.Log("AchievementScreenBehavior Initialize called.");
        InitializeListItems();

        if (achievements.Count > 0)
        {
            UpdateSelectedAchievement(0);
        }
    }

    private void OnDestroy()
    {
        foreach (var listItem in listItems)
        {
            if (listItem != null && listItem.button != null)
            {
                listItem.button.onClick.RemoveAllListeners();
            }
        }

        listItems.Clear();
        achievements.Clear();
    }

    /* ================================================== */
    /* ====================== SETUP ===================== */
    /* ================================================== */

    private void InitializeListItems()
    {
        foreach (Transform child in achievementListParent)
        {
            Destroy(child.gameObject);
        }

        for (int i = 0; i < achievements.Count; i++)
        {
            if (achievements[i] == null)
            {
                continue;
            }

            achievements[i].EvaluateAchievementProgress();

            var listItem = Instantiate(achievementListItemPrefab, achievementListParent);
            var localIndex = i;

            listItem.button.onClick.AddListener(() => OnListItemClicked(localIndex));

            listItem.checkImage.enabled = achievements[i].isAchieved;
            listItem.achievementNameText.text = achievements[i].achievementName;
            listItem.unlockImage.sprite = achievements[i].icon;

            listItems.Add(listItem);
        }

        amountOfAchievementsText.text = "unlocked " + GetObtainedAchievementsCount() + " / " + achievements.Count;
    }

    private int GetObtainedAchievementsCount()
    {
        int count = 0;
        foreach (var achievement in achievements)
        {
            if (achievement != null && achievement.isAchieved)
            {
                count++;
            }
        }
        return count;
    }

    /* ================================================== */
    /* ==================== CALLBACKS =================== */
    /* ================================================== */

    private void OnListItemClicked(int index)
    {
        if (index >= 0 && index < achievements.Count)
        {
            UpdateSelectedAchievement(index);
        }
    }

    /* ================================================== */
    /* ===================== LOGIC ====================== */
    /* ================================================== */

    private void UpdateSelectedAchievement(int index)
    {
        selectedAchievementIndex = index;

        if (selectedAchievementIndex >= 0 && selectedAchievementIndex < achievements.Count && achievements[selectedAchievementIndex] != null)
        {
            var selectedAchievement = achievements[selectedAchievementIndex];
            bool isObtained = selectedAchievement.isAchieved;

            selectedItemImage.sprite = selectedAchievement.icon;
            selectedAchievementTitle.text = selectedAchievement.achievementName;

            // Changed: show rewardDescription in the unlock text when an achievement is selected.
            // If rewardDescription is empty/null, fall back to "Unlocked"/"Locked".
            string rewardText = selectedAchievement.rewardDescription;
            if (string.IsNullOrWhiteSpace(rewardText))
            {
                rewardText = isObtained ? "Unlocked" : "Locked";
            }

            selectedAchievementUnlock.text = rewardText;
            selectedAchievementObtainedText.text = isObtained ? "Obtained" : "Locked";
        }
        else
        {
            selectedItemImage.sprite = null;
            selectedAchievementTitle.text = string.Empty;
            selectedAchievementUnlock.text = string.Empty;
            selectedAchievementObtainedText.text = string.Empty;
        }
    }
}