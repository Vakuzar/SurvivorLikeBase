using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class StockUIBehaviour : MonoBehaviour
{
    [SerializeField] private IntVariable stockAmount;
    [SerializeField] private IntVariable maxStockAmount;
    [SerializeField] private FloatVariable stockRefillTime;

    [SerializeField] private List<Image> stockIcons;

    private int lastStockAmount = -1;           // Initialize to invalid value
    private float refillTimer = 0f;

    void Update()
    {
        // Update stock icons when the stock amount changes
        if (stockAmount.Value != lastStockAmount)
        {
            UpdateStockIcons();
            lastStockAmount = stockAmount.Value;
        }

        // Handle stock refill logic and visual for the next stock
        if (stockAmount.Value < maxStockAmount.Value)
        {
            refillTimer += Time.deltaTime;

            float progress = Mathf.Clamp01(refillTimer / stockRefillTime.Value);

            // Update the filling icon (the next one that's currently empty)
            int nextIconIndex = stockAmount.Value;

            if (nextIconIndex < stockIcons.Count)
            {
                Image nextIcon = stockIcons[nextIconIndex];

                // Set fill amount based on refill progress
                nextIcon.fillAmount = progress;

                // Set alpha: 50% while filling, 100% when complete
                Color color = nextIcon.color;
                color.a = (progress >= 1f) ? 1f : 0.5f;
                nextIcon.color = color;

            }

            // Check if refill is complete
            if (refillTimer >= stockRefillTime.Value)
            {
                stockAmount.Value++;
                refillTimer = 0f;
            }
        }
        else
        {
            // Stock is full → reset timer
            refillTimer = 0f;

            // Make sure the last icon is fully visible if we just hit max
            if (lastStockAmount != stockAmount.Value)
            {
                UpdateStockIcons();
                lastStockAmount = stockAmount.Value;
            }
        }
    }

    private void UpdateStockIcons()
    {
        for (int i = 0; i < stockIcons.Count; i++)
        {
            Image icon = stockIcons[i];

            if (i < stockAmount.Value)
            {
                // Filled stock
                icon.fillAmount = 1f;
                Color color = icon.color;
                color.a = 1f;
                icon.color = color;
            }
            else
            {
                // Empty stock (not currently refilling)
                icon.fillAmount = 0f;
                Color color = icon.color;
                color.a = 0f;           // Fully transparent when not in use
                icon.color = color;
            }
        }
    }
}