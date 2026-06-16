using System;
using UnityEngine;

public class EndScreenBehaviour : MonoBehaviour
{
    [SerializeField] private BoolVariable wonGame;
    [SerializeField] private GridItemBehavior gridItemBehavior;
    [SerializeField] private Transform gridContainer;
    [SerializeField] private PowerUpList powerUpList;

    
    [SerializeField] private CanvasGroup youDiedCanvasGroup;
    [SerializeField] private CanvasGroup youWonCanvasGroup;
    [SerializeField] private CanvasGroup sessionSummaryCanvasGroup;
    private bool transitionedToSummary = false;

    private void Start()
    {
        //ShowYouDiedScreen();
        youDiedCanvasGroup.alpha = 0;
        youWonCanvasGroup.alpha = 0;
        sessionSummaryCanvasGroup.alpha = 0;

    }
    public void YouDied()
    {
        Debug.Log("you died");
        youDiedCanvasGroup.alpha = 1;
        youDiedCanvasGroup.interactable = true;
        youDiedCanvasGroup.blocksRaycasts = true;

        sessionSummaryCanvasGroup.alpha = 0;
        sessionSummaryCanvasGroup.interactable = false;
        sessionSummaryCanvasGroup.blocksRaycasts = false;
        wonGame.Value = false;
    }

    public void YouWon()
    {
        Debug.Log("you won");
        youWonCanvasGroup.alpha = 1;
        youWonCanvasGroup.interactable = true;
        youWonCanvasGroup.blocksRaycasts = true;

        sessionSummaryCanvasGroup.alpha = 0;
        sessionSummaryCanvasGroup.interactable = false;
        sessionSummaryCanvasGroup.blocksRaycasts = false;
        wonGame.Value = true;

    }
    
    public void ShowSessionSummaryScreen()
    {
        if (transitionedToSummary) return;
        transitionedToSummary = true;
        
    }

    private void Update()
    {
        // if transitionedToSummary is true, fade out youDiedCanvasGroup and fade in sessionSummaryCanvasGroup
        if (transitionedToSummary)
        {
            youDiedCanvasGroup.alpha = Mathf.Max(0, youDiedCanvasGroup.alpha - Time.unscaledTime);
            sessionSummaryCanvasGroup.alpha = Mathf.Min(1, sessionSummaryCanvasGroup.alpha + Time.unscaledTime);

            if (youDiedCanvasGroup.alpha == 0)
            {
                youDiedCanvasGroup.interactable = false;
                youDiedCanvasGroup.blocksRaycasts = false;
            }

            if (sessionSummaryCanvasGroup.alpha == 1)
            {
                sessionSummaryCanvasGroup.interactable = true;
                sessionSummaryCanvasGroup.blocksRaycasts = true;
                transitionedToSummary = false;
                PopulatePowerUpGrid();
            }
        }
    }
    
    private void PopulatePowerUpGrid()
    {
        foreach (var powerUp in powerUpList.powerUps)
        {
            var gridItem = Instantiate(gridItemBehavior, gridContainer);
            gridItem.iconImage.sprite = powerUp.icon;
            
        }
    }
}
