using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;

public class UIManager : MonoBehaviour
{
    [SerializeField] private int defaultScreenIndex = 0;
    
    [Header("Screens (Index = Screen ID)")]
    [SerializeField] private List<CanvasGroup> screens = new List<CanvasGroup>();

    [Header("Settings")]
    [SerializeField, Min(0f)] private float fadeDuration = 0.5f;

    private CanvasGroup currentScreen;
    private Tween currentTween;

    private void Start()
    {
        DisableAllScreens();

        if (defaultScreenIndex == -1)
            return;
        
        SetScreenByIndexInstant(defaultScreenIndex);
    }

    public void SetScreenByIndex(int index)
    {
        ShowScreen(index, false);
    }

    public void SetScreenByIndexInstant(int index)
    {
        ShowScreen(index, true);
    }

    public void ClearAllScreens()
    {
        ClearAllScreensInternal(false);
    }

    public void ClearAllScreensInstant()
    {
        ClearAllScreensInternal(true);
    }

    private void ShowScreen(int index, bool instant)
    {
        if (index < 0 || index >= screens.Count)
        {
            Debug.LogError($"Invalid screen index: {index}");
            return;
        }

        CanvasGroup targetScreen = screens[index];

        if (targetScreen == null)
        {
            Debug.LogError($"CanvasGroup at index {index} is null.");
            return;
        }

        if (targetScreen == currentScreen)
            return;

        currentTween?.Kill();

        if (currentScreen != null)
        {
            if (instant)
                HideScreenInstant(currentScreen);
            else
                FadeOut(currentScreen);
        }

        currentScreen = targetScreen;
        
        //check if it is a screen behavior and call initialization
        if (currentScreen.TryGetComponent<ScreenBehavior>(out var screenBehavior))
        {
            screenBehavior.Initialize();
        }

        if (instant)
            ShowScreenInstant(currentScreen);
        else
            FadeIn(currentScreen);
        
    }

    private void ClearAllScreensInternal(bool instant)
    {
        if (currentScreen == null)
            return;

        currentTween?.Kill();

        if (instant)
            HideScreenInstant(currentScreen);
        else
            FadeOut(currentScreen);

        currentScreen = null;
    }

    private void FadeOut(CanvasGroup screen)
    {
        screen.interactable = false;
        screen.blocksRaycasts = false;

        // Explicitly unscaled + ignore timescale
        currentTween = screen
            .DOFade(0f, fadeDuration)
            .SetUpdate(UpdateType.Normal, true);   // ← unscaled time
    }

    private void FadeIn(CanvasGroup screen)
    {
        screen.alpha = 0f;

        // Explicitly unscaled + ignore timescale
        currentTween = screen
            .DOFade(1f, fadeDuration)
            .SetUpdate(UpdateType.Normal, true)     // ← unscaled time
            .OnStart(() =>
            {
                screen.interactable = true;
                screen.blocksRaycasts = true;
            });
    }

    private static void HideScreenInstant(CanvasGroup screen)
    {
        if (screen == null) return;

        screen.alpha = 0f;
        screen.interactable = false;
        screen.blocksRaycasts = false;
    }

    private static void ShowScreenInstant(CanvasGroup screen)
    {
        if (screen == null) return;

        screen.alpha = 1f;
        screen.interactable = true;
        screen.blocksRaycasts = true;
    }

    private void DisableAllScreens()
    {
        for (int i = 0; i < screens.Count; i++)
        {
            if (screens[i] != null)
            {
                var cg = screens[i];
                cg.alpha = 0f;
                cg.interactable = false;
                cg.blocksRaycasts = false;
            }
        }
    }
}