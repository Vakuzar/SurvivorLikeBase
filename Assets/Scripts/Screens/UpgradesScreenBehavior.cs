using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections.Generic;

public class UpgradesScreenBehavior : MonoBehaviour
{
    /* -------------------------------------------------- */
    /* -------------------- Inspector ------------------- */
    /* -------------------------------------------------- */
    [Header("Prefabs & Containers")]
    [SerializeField] private GridUpgradeBehavior gridItemPrefab;
    [SerializeField] private Transform           gridContainer;
    [SerializeField] private ItemContainer       undiscoveredItemContainer;

    [Header("Data")]
    [SerializeField] private List<UpgradesContainer> itemContainers = new();

    [Header("UI Elements")]
    [SerializeField] private Image    selectedItemImage;
    [SerializeField] private TMP_Text selectedItemName;
    [SerializeField] private TMP_Text selectedItemDescription;
    [SerializeField] private TMP_Text selectedItemProperties;

    [Header("Purchase")]
    [SerializeField] private IntVariable playerCoins;
    [SerializeField] private TMP_Text    selectedItemCost;
    [SerializeField] private Button      purchaseButton;
    [SerializeField] private GameEvent   saveGameEvent;
    
    
    /* -------------------------------------------------- */
    /* --------------------- Runtime -------------------- */
    /* -------------------------------------------------- */
    private readonly List<GridUpgradeBehavior> gridItems = new();
    private int selectedItemIndex = -1;          // index in itemContainers list


    /* ================================================== */
    /* ==================== LIFECYCLE =================== */
    /* ================================================== */
    private void Start()
    {
        InitializeGridItems();
        purchaseButton.onClick.AddListener(OnPurchaseClicked);

        if (itemContainers.Count > 0)
        {
            UpdateSelectedItem(0);
        }
    }

    private void OnDestroy()
    {
        foreach (var gridItem in gridItems)
        {
            gridItem.button.onClick.RemoveAllListeners();
        }

        purchaseButton.onClick.RemoveAllListeners();

        gridItems.Clear();
        itemContainers.Clear();
    }

    /* ================================================== */
    /* ====================== SETUP ===================== */
    /* ================================================== */
    private void InitializeGridItems()
    {
        gridItems.Capacity = itemContainers.Count;

        for (int i = 0; i < itemContainers.Count; i++)
        {
            var container   = itemContainers[i];
            var gridItem    = Instantiate(gridItemPrefab, gridContainer, false);
            var localIndex  = i;

            gridItem.button.onClick.AddListener(() => OnGridItemClicked(localIndex));

            bool isDiscovered = container.discovered;

            gridItem.iconImage.sprite    = isDiscovered ? container.itemImage        : undiscoveredItemContainer.itemImage;
            gridItem.upgradeName.text    = isDiscovered ? container.itemName         : undiscoveredItemContainer.itemName;
            gridItem.button.interactable = isDiscovered;

            int totalUpgrades = isDiscovered ? Mathf.Max(0, container.upgradeLevels.Count - 1) : 0;
            gridItem.SetCheckBoxAmount(totalUpgrades);
            gridItem.SetCheckAmount(isDiscovered ? Mathf.Clamp(container.currentLevel, 0, totalUpgrades) : 0);

            gridItem.selectedImage.gameObject.SetActive(false);
            gridItems.Add(gridItem);
        }
    }

    /* ================================================== */
    /* ==================== CALLBACKS =================== */
    /* ================================================== */
    private void OnGridItemClicked(int index)
    {
        if (index >= 0 && index < itemContainers.Count)
        {
            UpdateSelectedItem(index);
        }
    }

    private void OnPurchaseClicked()
    {
        Debug.Log("Purchase button clicked");
        if (selectedItemIndex < 0 || selectedItemIndex >= itemContainers.Count) return;

        var container = itemContainers[selectedItemIndex];
        if (!container.discovered) return;

        int nextLevelIndex = container.currentLevel + 1;

        // Already at or beyond max level
        if (nextLevelIndex >= container.upgradeLevels.Count) return;

        int cost = container.upgradeLevels[nextLevelIndex].cost;
        if (playerCoins.Value < cost) return;

        // ── Perform the purchase ────────────────────────────────
        playerCoins.Value -= cost;

        // Let the container handle level-up, description update & achievement
        Debug.Log("made it to execute upgrade");
        container.ExecuteUpgrade();

        // ── Refresh visuals ─────────────────────────────────────
        var gridItem = gridItems[selectedItemIndex];
        int totalUpgrades = container.upgradeLevels.Count - 1;

        // Update checkmarks to match new currentLevel
        gridItem.SetCheckAmount(Mathf.Clamp(container.currentLevel, 0, totalUpgrades));

        // Refresh the whole selected item panel (name, desc, cost, properties, etc.)
        UpdateSelectedItem(selectedItemIndex);
        
        // Trigger save event
        saveGameEvent.Raise();

    }

    /* ================================================== */
    /* ===================== LOGIC ====================== */
    /* ================================================== */
    private void UpdateSelectedItem(int index)
    {
        /* ---------- Deselect previous grid item ---------- */
        if (selectedItemIndex >= 0 && selectedItemIndex < gridItems.Count)
        {
            gridItems[selectedItemIndex].selectedImage.gameObject.SetActive(false);
        }

        selectedItemIndex = index;
        var container     = itemContainers[selectedItemIndex];
        bool isDiscovered = container.discovered;
        
        container.GetNextUpgradeDescription();  // update description to reflect next upgrade

        /* ---------- Large Preview Panel ---------- */
        selectedItemImage.sprite     = isDiscovered ? container.itemImage            : undiscoveredItemContainer.itemImage;
        selectedItemName.text        = isDiscovered ? container.itemName             : undiscoveredItemContainer.itemName;
        selectedItemDescription.text = isDiscovered ? container.itemDescription      : undiscoveredItemContainer.itemDescription;
        selectedItemProperties.text  = isDiscovered ? container.itemProperties       : undiscoveredItemContainer.itemProperties;

        if (isDiscovered)
        {
            int nextLevelIndex  = container.currentLevel + 1;
            bool hasNextLevel   = nextLevelIndex < container.upgradeLevels.Count;

            selectedItemCost.text = hasNextLevel
                ? container.upgradeLevels[nextLevelIndex].cost.ToString()
                : "MAX";
        }
        else
        {
            selectedItemCost.text = "?????";
        }

        /* ---------- Grid Highlight + Checkmarks ---------- */
        var gridItem      = gridItems[selectedItemIndex];
        int totalUpgrades = container.upgradeLevels.Count - 1;

        gridItem.selectedImage.gameObject.SetActive(true);
        if (isDiscovered)
        {
            gridItem.SetCheckAmount(Mathf.Clamp(container.currentLevel, 0, totalUpgrades));
        }

        UpdatePurchaseButtonInteractable();
    }

    private void UpdatePurchaseButtonInteractable()
    {
        if (selectedItemIndex < 0 || selectedItemIndex >= itemContainers.Count)
        {
            purchaseButton.interactable = false;
            return;
        }

        var container      = itemContainers[selectedItemIndex];
        int nextLevelIndex = container.currentLevel + 1;

        bool canPurchase =
            container.discovered &&
            nextLevelIndex < container.upgradeLevels.Count &&
            playerCoins.Value >= container.upgradeLevels[nextLevelIndex].cost;

        purchaseButton.interactable = canPurchase;
    }
}
