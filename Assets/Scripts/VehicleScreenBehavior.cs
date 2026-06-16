using UnityEngine;
using System.Collections.Generic;
using TMPro;
using UnityEngine.UI;

public class VehicleScreenBehavior : MonoBehaviour
{
    /* -------------------- Inspector -------------------- */
    [Header("Prefabs & Containers")]
    [SerializeField] private GridSelectableItemBehavior gridItemPrefab;
    [SerializeField] private Transform gridContainer;
    [SerializeField] private ItemContainer undiscoveredItemContainer;
    [SerializeField] private SelectedVehicle selectedVehicleContainer;

    [Header("Data")]
    [SerializeField] private List<VehicleContainer> vehicleContainers = new List<VehicleContainer>();

    [Header("UI Elements")]
    [SerializeField] private Image    chosenItemPowerUpImage;
    [SerializeField] private TMP_Text chosenItemElement;
    [SerializeField] private TMP_Text chosenItemName;
    [SerializeField] private TMP_Text chosenItemDescription;
    [SerializeField] private TMP_Text chosenItemProperties;
    [SerializeField] private TMP_Text avatarsCollectedText;
    
    [Header("Purchase")]
    [SerializeField] private IntVariable playerCoins;
    [SerializeField] private TMP_Text    chosenItemCost;
    [SerializeField] private Button      purchaseButton;
    [SerializeField] private Button      selectButton;
    
    [SerializeField] private GameEvent vehicleSelectionChangedEvent;

    /* -------------------- Runtime -------------------- */
    private readonly List<GridSelectableItemBehavior> gridItems = new List<GridSelectableItemBehavior>();
    private int chosenItemIndex = -1;
    private Color chosenItemElementDefaultColor = Color.white;
    private ScrollRect gridScrollRect;
    private bool refreshGridScrollBoundsOnLateUpdate;

    private void Awake()
    {
        if (chosenItemElement != null)
        {
            chosenItemElementDefaultColor = chosenItemElement.color;
        }
    }

    private void Start()
    {
        InitializeGridItems();
        purchaseButton.onClick.AddListener(OnPurchaseClicked);
        selectButton.onClick.AddListener(OnSelectClicked);

        // Try to find the currently selected vehicle
        int currentSelectedIndex = vehicleContainers.FindIndex(v => v == selectedVehicleContainer.selectedVehicle);
        if (currentSelectedIndex >= 0 && vehicleContainers[currentSelectedIndex].discovered && vehicleContainers[currentSelectedIndex].isOwned)
        {
            UpdateChosenItem(currentSelectedIndex);
            // Set checkmark
            gridItems[currentSelectedIndex].checkmarkImage.gameObject.SetActive(true);
        }
        else
        {
            // Find first owned
            int firstOwnedIndex = vehicleContainers.FindIndex(v => v.discovered && v.isOwned);
            if (firstOwnedIndex >= 0)
            {
                UpdateChosenItem(firstOwnedIndex);
                SetSelectedVehicleContainer();
            }
            else
            {
                // Find first discovered
                int firstDiscoveredIndex = vehicleContainers.FindIndex(v => v.discovered);
                if (firstDiscoveredIndex >= 0)
                {
                    UpdateChosenItem(firstDiscoveredIndex);
                }
                else
                {
                    UpdateChosenItem(-1);
                }
            }
        }
    }

    private void OnDestroy()
    {
        foreach (var gridItem in gridItems)
        {
            gridItem.button.onClick.RemoveAllListeners();
        }

        purchaseButton.onClick.RemoveAllListeners();
        selectButton.onClick.RemoveAllListeners();

        gridItems.Clear();
        vehicleContainers.Clear();
    }

    /* ================================================== */
    /* ====================== SETUP ===================== */
    /* ================================================== */

    private void InitializeGridItems()
    {
        for (int i = 0; i < vehicleContainers.Count; i++)
        {
            var gridItem   = Instantiate(gridItemPrefab, gridContainer);
            var localIndex = i;

            gridItem.button.onClick.AddListener(() => OnGridItemClicked(localIndex));
            
            if (!vehicleContainers[i].discovered && vehicleContainers[i].unlockAchievement != null)
            {
                vehicleContainers[i].discovered = vehicleContainers[i].unlockAchievement.isAchieved;
            }
            
            if (vehicleContainers[i].discovered)
            {
                gridItem.iconImage.sprite = vehicleContainers[i].itemImage;
            }
            else
            {
                gridItem.iconImage.sprite = undiscoveredItemContainer.itemImage;
            }

            gridItem.button.interactable = true;

            gridItem.selectedImage.gameObject.SetActive(false);
            gridItem.checkmarkImage.gameObject.SetActive(false);
            gridItems.Add(gridItem);
        }
        
        int discoveredCount = 0;
        foreach (var container in vehicleContainers)
        {
            if (container.discovered) discoveredCount++;
        }
        
        avatarsCollectedText.text = $"Vehicles Collected: {discoveredCount} / {vehicleContainers.Count}";
        RefreshGridScrollBounds();
        refreshGridScrollBoundsOnLateUpdate = true;
    }

    private void LateUpdate()
    {
        if (refreshGridScrollBoundsOnLateUpdate)
        {
            refreshGridScrollBoundsOnLateUpdate = false;
            RefreshGridScrollBounds();
        }
    }

    private void OnRectTransformDimensionsChange()
    {
        if (gridItems.Count > 0)
        {
            refreshGridScrollBoundsOnLateUpdate = true;
        }
    }

    private void RefreshGridScrollBounds()
    {
        if (gridContainer == null) { return; }

        var contentRect = gridContainer as RectTransform;
        var gridLayout = gridContainer.GetComponent<GridLayoutGroup>();
        if (contentRect == null || gridLayout == null) { return; }

        Canvas.ForceUpdateCanvases();

        var viewportRect = GetViewportRect(contentRect);
        float contentWidth = contentRect.rect.width;
        if (contentWidth <= 0f && viewportRect != null)
        {
            contentWidth = viewportRect.rect.width;
        }

        if (contentWidth <= 0f) { return; }

        int rows = GetGridRowCount(gridLayout, contentWidth, gridItems.Count);
        float contentHeight = gridLayout.padding.vertical;
        if (rows > 0)
        {
            contentHeight += rows * gridLayout.cellSize.y;
            contentHeight += (rows - 1) * gridLayout.spacing.y;
        }

        float viewportHeight = viewportRect != null ? viewportRect.rect.height : 0f;
        contentHeight = Mathf.Max(contentHeight, viewportHeight);

        contentRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, contentHeight);

        if (gridScrollRect != null)
        {
            gridScrollRect.movementType = ScrollRect.MovementType.Elastic;
            gridScrollRect.StopMovement();

            if (contentHeight <= viewportHeight + 0.01f)
            {
                contentRect.anchoredPosition = new Vector2(contentRect.anchoredPosition.x, 0f);
            }
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(contentRect);
    }

    private RectTransform GetViewportRect(RectTransform contentRect)
    {
        if (gridScrollRect == null)
        {
            gridScrollRect = contentRect.GetComponentInParent<ScrollRect>();
        }

        if (gridScrollRect != null && gridScrollRect.viewport != null)
        {
            return gridScrollRect.viewport;
        }

        return contentRect.parent as RectTransform;
    }

    private static int GetGridRowCount(GridLayoutGroup gridLayout, float contentWidth, int itemCount)
    {
        if (itemCount <= 0) { return 0; }

        if (gridLayout.constraint == GridLayoutGroup.Constraint.FixedRowCount)
        {
            return Mathf.Max(1, gridLayout.constraintCount);
        }

        int columns = gridLayout.constraint == GridLayoutGroup.Constraint.FixedColumnCount
            ? gridLayout.constraintCount
            : GetFlexibleColumnCount(gridLayout, contentWidth);

        columns = Mathf.Max(1, columns);
        return Mathf.CeilToInt(itemCount / (float)columns);
    }

    private static int GetFlexibleColumnCount(GridLayoutGroup gridLayout, float contentWidth)
    {
        float cellWidth = gridLayout.cellSize.x;
        if (cellWidth <= 0f) { return 1; }

        float stride = cellWidth + gridLayout.spacing.x;
        if (stride <= 0f) { return 1; }

        float availableWidth = Mathf.Max(0f, contentWidth - gridLayout.padding.horizontal);
        return Mathf.FloorToInt((availableWidth + gridLayout.spacing.x) / stride);
    }

    /* ================================================== */
    /* ==================== CALLBACKS =================== */
    /* ================================================== */

    private void OnGridItemClicked(int index)
    {
        if (index >= 0 && index < vehicleContainers.Count)
        {
            UpdateChosenItem(index);
        }
    }

    private void OnPurchaseClicked()
    {
        if (chosenItemIndex < 0 || chosenItemIndex >= vehicleContainers.Count) { return; }

        var container = vehicleContainers[chosenItemIndex];
        if (!container.discovered || container.isOwned) { return; }

        int cost = container.itemPrice;
        if (playerCoins.Value < cost) { return; }

        /* ---------- Apply Purchase ---------- */
        playerCoins.Value -= cost;
        container.isOwned = true;

        UpdateChosenItem(chosenItemIndex);
    }

    private void OnSelectClicked()
    {
        SetSelectedVehicleContainer();
    }

    /* ================================================== */
    /* ===================== LOGIC ====================== */
    /* ================================================== */

    private void UpdateChosenItem(int index)
    {
        if (chosenItemIndex >= 0 && chosenItemIndex < gridItems.Count)
        {
            gridItems[chosenItemIndex].selectedImage.gameObject.SetActive(false);
        }

        chosenItemIndex = index;

        if (chosenItemIndex >= 0 && chosenItemIndex < vehicleContainers.Count)
        {
            var chosenContainer = vehicleContainers[chosenItemIndex];
            bool isDiscovered = chosenContainer.discovered;

            chosenItemPowerUpImage.sprite     = isDiscovered 
                ? chosenContainer.startingPowerUp?.icon ?? undiscoveredItemContainer.itemImage 
                : undiscoveredItemContainer.itemImage;

            chosenItemName.text        = isDiscovered 
                ? chosenContainer.itemName 
                : undiscoveredItemContainer.itemName;

            SetChosenItemElement(chosenContainer, isDiscovered);
            
            chosenItemProperties.text  = isDiscovered 
                ? chosenContainer.itemProperties 
                : undiscoveredItemContainer.itemProperties;


            // ──────────────────────── Description field ────────────────────────
            if (isDiscovered)
            {
                chosenItemDescription.text = chosenContainer.itemDescription;
            }
            else
            {
                chosenItemDescription.text = "To Unlock complete achievement : ";
                chosenItemProperties.text = chosenContainer.unlockAchievement.achievementName;
            }

            
            // Cost field - keep simple for locked items
            if (isDiscovered)
            {
                chosenItemCost.text = chosenContainer.isOwned 
                    ? "OWNED" 
                    : chosenContainer.itemPrice.ToString();
            }
            else
            {
                chosenItemCost.text = "?????";
            }

            gridItems[chosenItemIndex].selectedImage.gameObject.SetActive(true);

            // Toggle buttons based on status
            purchaseButton.gameObject.SetActive(false);
            selectButton.gameObject.SetActive(false);

            if (isDiscovered)
            {
                if (chosenContainer.isOwned)
                {
                    selectButton.gameObject.SetActive(true);
                }
                else
                {
                    purchaseButton.gameObject.SetActive(true);
                    purchaseButton.interactable = playerCoins.Value >= chosenContainer.itemPrice;
                }
            }
        }
        else
        {
            chosenItemPowerUpImage.sprite     = null;
            if (chosenItemElement != null)
            {
                chosenItemElement.text = string.Empty;
                chosenItemElement.color = chosenItemElementDefaultColor;
            }

            chosenItemName.text        = string.Empty;
            chosenItemDescription.text = string.Empty;
            chosenItemProperties.text  = string.Empty;
            chosenItemCost.text        = string.Empty;

            purchaseButton.gameObject.SetActive(false);
            selectButton.gameObject.SetActive(false);
        }
    }

    private void SetChosenItemElement(VehicleContainer chosenContainer, bool isDiscovered)
    {
        if (chosenItemElement == null) { return; }

        if (isDiscovered)
        {
            chosenItemElement.text = $"Type: {chosenContainer.itemElement}";
            chosenItemElement.color = GetElementColor(chosenContainer.itemElement);
        }
        else
        {
            chosenItemElement.text = "Type: ?????";
            chosenItemElement.color = chosenItemElementDefaultColor;
        }
    }

    private static Color GetElementColor(ElementType element)
    {
        return element switch
        {
            ElementType.Flame => new Color(1f, 0.35f, 0.15f),
            ElementType.Frost => new Color(0.25f, 0.7f, 1f),
            ElementType.Storm => Color.yellow,
            _ => Color.white
        };
    }
    
    private void SetSelectedVehicleContainer()
    {
        if (chosenItemIndex < 0 || chosenItemIndex >= vehicleContainers.Count) { return; }

        var container = vehicleContainers[chosenItemIndex];
        if (!container.discovered || !container.isOwned) { return; }

        // Clear all checkmarks
        foreach (var gridItem in gridItems)
        {
            gridItem.checkmarkImage.gameObject.SetActive(false);
        }

        selectedVehicleContainer.selectedVehicle = container;
        gridItems[chosenItemIndex].checkmarkImage.gameObject.SetActive(true);
        
        // Trigger the event to notify other systems
        vehicleSelectionChangedEvent.Raise();
    }
}
