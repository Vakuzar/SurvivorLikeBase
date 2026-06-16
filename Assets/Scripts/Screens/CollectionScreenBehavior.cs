using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CollectionScreenBehavior : MonoBehaviour
{
    /* -------------------- Inspector -------------------- */
    [Header("Prefabs & Containers")]
    [SerializeField] private GridItemBehavior gridItemPrefab;
    [SerializeField] private Transform gridContainer;
    [SerializeField] private ItemContainer undiscoveredItemContainer;

    [Header("Data")]
    [SerializeField] private List<PowerUp> itemContainers = new List<PowerUp>();

    [Header("UI Elements")]
    [SerializeField] private Image    selectedItemImage;
    [SerializeField] private TMP_Text selectedItemName;
    [SerializeField] private TMP_Text selectedItemDescription;
    [SerializeField] private TMP_Text selectedItemProperties;
    [SerializeField] private TMP_Text itemsCollectedText;

    /* -------------------- Runtime -------------------- */
    private readonly List<GridItemBehavior> gridItems = new List<GridItemBehavior>();
    private int selectedItemIndex = -1;
    

    private void Start()
    {
        InitializeGridItems();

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

        gridItems.Clear();
        itemContainers.Clear();
    }

    /* ================================================== */
    /* ====================== SETUP ===================== */
    /* ================================================== */

    private void InitializeGridItems()
    {
        for (int i = 0; i < itemContainers.Count; i++)
        {
            var gridItem   = Instantiate(gridItemPrefab, gridContainer);
            var localIndex = i;

            gridItem.button.onClick.AddListener(() => OnGridItemClicked(localIndex));
            
            if (itemContainers[i].discovered)
            {
                gridItem.iconImage.sprite = itemContainers[i].icon;
            }
            else
            {
                gridItem.iconImage.sprite = undiscoveredItemContainer.itemImage;
            }

            gridItem.selectedImage.gameObject.SetActive(false);
            gridItems.Add(gridItem);
        }
        
        int discoveredCount = 0;
        foreach (var container in itemContainers)
        {
            if (container.discovered) discoveredCount++;
        }
        itemsCollectedText.text = $"Items Collected: {discoveredCount} / {itemContainers.Count}";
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

    /* ================================================== */
    /* ===================== LOGIC ====================== */
    /* ================================================== */

    private void UpdateSelectedItem(int index)
    {
        if (selectedItemIndex >= 0 && selectedItemIndex < gridItems.Count)
        {
            gridItems[selectedItemIndex].selectedImage.gameObject.SetActive(false);
        }

        selectedItemIndex = index;

        if (selectedItemIndex >= 0 && selectedItemIndex < itemContainers.Count)
        {
            var selectedContainer = itemContainers[selectedItemIndex];
            bool isDiscovered = selectedContainer.discovered;

            selectedItemImage.sprite     = isDiscovered ? selectedContainer.icon     : undiscoveredItemContainer.itemImage;
            selectedItemName.text        = isDiscovered ? selectedContainer.powerUpName      : undiscoveredItemContainer.itemName;
            selectedItemDescription.text = isDiscovered ? selectedContainer.description.Replace("*", "the listed value") : undiscoveredItemContainer.itemDescription;
            selectedItemProperties.text  = isDiscovered ? selectedContainer.powerUpProperties  : undiscoveredItemContainer.itemProperties;

            gridItems[selectedItemIndex].selectedImage.gameObject.SetActive(true);
        }
        else
        {
            selectedItemImage.sprite     = null;
            selectedItemName.text        = string.Empty;
            selectedItemDescription.text = string.Empty;
            selectedItemProperties.text  = string.Empty;
        }
    }
}
