using UnityEngine;
using System.Collections.Generic;
using TMPro;
using UnityEngine.UI;

public class EmblemScreenBehavior : MonoBehaviour
{
    [Header("Prefabs & Containers")]
    [SerializeField] private GridSelectableItemBehavior gridItemPrefab;
    [SerializeField] private Transform gridContainer;
    [SerializeField] private SelectedEmblem selectedEmblemContainer;

    [Header("Data")]
    [SerializeField] private List<Emblem> emblems = new List<Emblem>();

    [Header("Selected Emblem Display")]
    [SerializeField] private Image selectedEmblemImage;
    [SerializeField] private Sprite noEmblemSprite;

    [Header("Preview")]
    [SerializeField] private Image emblemPreviewImage;
    [SerializeField] private TMP_Text emblemNameText;
    [SerializeField] private TMP_Text emblemDescriptionText;
    [SerializeField] private TMP_Text emblemsCollectedText;
    [SerializeField] private TMP_Text lockedRequirementText;

    [Header("Buttons / Labels")]
    [SerializeField] private Button equipButton;
    [SerializeField] private GameObject equippedLabel;
    [SerializeField] private GameObject lockedLabel;

    [Header("Events")]
    [SerializeField] private GameEvent emblemSelectionChangedEvent;

    private readonly List<GridSelectableItemBehavior> gridItems = new List<GridSelectableItemBehavior>();
    private int chosenItemIndex = -1;

    private void Start()
    {
        InitializeGridItems();

        equipButton.onClick.AddListener(OnEquipClicked);

        RefreshSelectedEmblemImage();

        int equippedIndex = -1;

        if (selectedEmblemContainer != null && selectedEmblemContainer.selectedEmblem != null)
        {
            equippedIndex = emblems.FindIndex(e => e == selectedEmblemContainer.selectedEmblem);
        }

        if (equippedIndex >= 0)
        {
            UpdateChosenItem(equippedIndex);
            gridItems[equippedIndex].checkmarkImage.gameObject.SetActive(true);
        }
        else
        {
            UpdateChosenItem(-1);
        }
    }

    private void OnDestroy()
    {
        foreach (var gridItem in gridItems)
        {
            gridItem.button.onClick.RemoveAllListeners();
        }

        equipButton.onClick.RemoveAllListeners();

        gridItems.Clear();
        emblems.Clear();
    }

    private void InitializeGridItems()
    {
        for (int i = 0; i < emblems.Count; i++)
        {
            var gridItem = Instantiate(gridItemPrefab, gridContainer);
            var localIndex = i;

            gridItem.button.onClick.AddListener(() => OnGridItemClicked(localIndex));

            gridItem.iconImage.sprite = emblems[i].emblemImage;

            gridItem.button.interactable = true;
            gridItem.selectedImage.gameObject.SetActive(false);
            gridItem.checkmarkImage.gameObject.SetActive(false);

            gridItems.Add(gridItem);
        }

        emblemsCollectedText.text = $"Emblems Collected: {emblems.Count} / {emblems.Count}";
    }

    private void OnGridItemClicked(int index)
    {
        if (index >= 0 && index < emblems.Count)
        {
            UpdateChosenItem(index);
        }
    }

    private void OnEquipClicked()
    {
        TryEquipChosenEmblem();
    }

    private void UpdateChosenItem(int index)
    {
        if (chosenItemIndex >= 0 && chosenItemIndex < gridItems.Count)
        {
            gridItems[chosenItemIndex].selectedImage.gameObject.SetActive(false);
        }

        chosenItemIndex = index;

        if (chosenItemIndex < 0 || chosenItemIndex >= emblems.Count)
        {
            emblemPreviewImage.sprite = null;
            emblemNameText.text = "";
            emblemDescriptionText.text = "";

            SetEquipUi(false, false, false);
            SetLockedRequirementText("");

            return;
        }

        var emblem = emblems[chosenItemIndex];

        emblemPreviewImage.sprite = emblem.emblemImage;
        emblemNameText.text = emblem.emblemName;
        emblemDescriptionText.text = emblem.emblemDescription;

        gridItems[chosenItemIndex].selectedImage.gameObject.SetActive(true);

        bool locked = IsLocked(emblem);
        bool hasEquipped = selectedEmblemContainer != null && selectedEmblemContainer.selectedEmblem != null;
        bool isEquipped = hasEquipped && selectedEmblemContainer.selectedEmblem == emblem;

        if (locked)
        {
            SetEquipUi(false, false, true);
            SetLockedRequirementText(GetLockRequirement(emblem));
            return;
        }

        SetLockedRequirementText("");

        if (isEquipped)
        {
            SetEquipUi(false, true, false);
        }
        else
        {
            SetEquipUi(true, false, false);
        }
    }

    private void TryEquipChosenEmblem()
    {
        if (chosenItemIndex < 0 || chosenItemIndex >= emblems.Count) return;

        var emblem = emblems[chosenItemIndex];

        if (IsLocked(emblem))
        {
            SetEquipUi(false, false, true);
            SetLockedRequirementText(GetLockRequirement(emblem));
            return;
        }

        foreach (var gridItem in gridItems)
        {
            gridItem.checkmarkImage.gameObject.SetActive(false);
        }

        foreach (var e in emblems)
        {
            e.isEquipped = false;
        }

        emblem.isEquipped = true;

        if (selectedEmblemContainer != null)
        {
            selectedEmblemContainer.selectedEmblem = emblem;
        }

        gridItems[chosenItemIndex].checkmarkImage.gameObject.SetActive(true);

        RefreshSelectedEmblemImage();
        UpdateChosenItem(chosenItemIndex);

        emblemSelectionChangedEvent.Raise();
    }

    private bool IsLocked(Emblem emblem)
    {
        if (emblem.unlockAchievement == null) return false;
        return !emblem.unlockAchievement.isAchieved;
    }

    private string GetLockRequirement(Emblem emblem)
    {
        if (emblem.unlockAchievement == null) return "Locked";

        string achievementName = string.IsNullOrWhiteSpace(emblem.unlockAchievement.achievementName)
            ? "Unknown Achievement"
            : emblem.unlockAchievement.achievementName;

        return $"Complete achievement: {achievementName}";
    }

    private void RefreshSelectedEmblemImage()
    {
        if (selectedEmblemImage == null) return;

        Sprite sprite = noEmblemSprite;

        if (selectedEmblemContainer != null && selectedEmblemContainer.selectedEmblem != null)
        {
            var selected = selectedEmblemContainer.selectedEmblem;

            if (selected != null && selected.emblemImage != null)
            {
                sprite = selected.emblemImage;
            }
        }

        selectedEmblemImage.sprite = sprite;
    }

    private void SetEquipUi(bool showEquip, bool showEquipped, bool showLocked)
    {
        if (equipButton != null)
        {
            equipButton.gameObject.SetActive(showEquip);
            equipButton.interactable = showEquip;
        }

        if (equippedLabel != null)
        {
            equippedLabel.SetActive(showEquipped);
        }

        if (lockedLabel != null)
        {
            lockedLabel.SetActive(showLocked);
        }
    }

    private void SetLockedRequirementText(string text)
    {
        if (lockedRequirementText == null) return;

        bool show = !string.IsNullOrEmpty(text);

        lockedRequirementText.gameObject.SetActive(show);
        lockedRequirementText.text = show ? text : "";
    }
}