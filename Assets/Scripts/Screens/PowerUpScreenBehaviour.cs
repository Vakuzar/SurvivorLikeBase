using System;
using UnityEngine;
using DG.Tweening;
using System.Collections;

public class PowerUpScreenBehaviour : MonoBehaviour
{
    /* ────────────────────────────  Inspector  ──────────────────────────── */
    [Header("References")]
    [SerializeField] private RectTransform[] upgradePanels;

    [Header("Animation Settings")]
    [SerializeField, Min(0f)] private float panelSlideDuration = 0.5f;
    [SerializeField, Min(0f)] private float panelSlideDelay    = 0.1f;
    [SerializeField] private Ease slideInEase                  = Ease.OutBack;
    [SerializeField] private Ease slideOutEase                 = Ease.InBack;

    /* ────────────────────────────  Runtime  ────────────────────────────── */
    private Vector2[] originalPositions;
    private Sequence showSequence;
    private Sequence hideSequence;
    private bool isInitialized;

    /* ────────────────────────────  Life-cycle  ─────────────────────────── */
    private void Awake()
    {
        originalPositions = new Vector2[upgradePanels.Length];
    }

    private IEnumerator Start()
    {
        yield return null; // wait one frame for layout to settle

        for (int i = 0; i < upgradePanels.Length; i++)
        {
            if (upgradePanels[i] != null)
                originalPositions[i] = upgradePanels[i].anchoredPosition;
        }

        isInitialized = true;
        HideImmediate(); // make sure it's hidden on start
    }

    private void OnDestroy()
    {
        showSequence?.Kill(true);
        hideSequence?.Kill(true);
    }

    /* ────────────────────────────  Public API  ─────────────────────────── */
    public void Show()
    {
        if (!isInitialized) return;

        // Clean up any old animations
        KillAllPanelTweens();

        showSequence?.Kill(true);
        hideSequence?.Kill(true);

        var canvasRect = (RectTransform)upgradePanels[0].parent;
        float width = canvasRect.rect.width;
        float height = canvasRect.rect.height;

        // Prepare starting positions
        for (int i = 0; i < upgradePanels.Length; i++)
        {
            var panel = upgradePanels[i];
            if (panel == null) continue;

            Vector2 offscreen = i switch
            {
                0 => originalPositions[i] + Vector2.left * width,
                1 => originalPositions[i] + Vector2.down * height,
                _ => originalPositions[i] + Vector2.right * width
            };

            panel.anchoredPosition = offscreen;
            panel.localScale = Vector3.one * 0.8f;
        }

        showSequence = DOTween.Sequence().SetUpdate(true);

        for (int i = 0; i < upgradePanels.Length; i++)
        {
            var panel = upgradePanels[i];
            if (panel == null) continue;

            float delay = i * panelSlideDelay;

            showSequence.Insert(delay,
                panel.DOAnchorPos(originalPositions[i], panelSlideDuration)
                     .SetEase(slideInEase)
                     .SetUpdate(true));

            showSequence.Insert(delay,
                panel.DOScale(1f, panelSlideDuration)
                     .SetEase(slideInEase)
                     .SetUpdate(true));
        }
    }

    public void Hide()
    {
        if (!isInitialized) return;

        KillAllPanelTweens();

        showSequence?.Kill(true);
        hideSequence?.Kill(true);

        var canvasRect = (RectTransform)upgradePanels[0].parent;
        float width = canvasRect.rect.width;
        float height = canvasRect.rect.height;

        hideSequence = DOTween.Sequence().SetUpdate(true);

        for (int i = upgradePanels.Length - 1; i >= 0; i--)
        {
            var panel = upgradePanels[i];
            if (panel == null) continue;

            Vector2 offscreen = i switch
            {
                0 => originalPositions[i] + Vector2.left * width,
                1 => originalPositions[i] + Vector2.down * height,
                _ => originalPositions[i] + Vector2.right * width
            };

            float delay = (upgradePanels.Length - 1 - i) * panelSlideDelay;

            hideSequence.Insert(delay,
                panel.DOAnchorPos(offscreen, panelSlideDuration)
                     .SetEase(slideOutEase)
                     .SetUpdate(true));

            hideSequence.Insert(delay,
                panel.DOScale(0.8f, panelSlideDuration)
                     .SetEase(slideOutEase)
                     .SetUpdate(true));
        }
    }

    public void HideImmediate()
    {
        KillAllPanelTweens();

        showSequence?.Kill(true);
        hideSequence?.Kill(true);

        for (int i = 0; i < upgradePanels.Length; i++)
        {
            var panel = upgradePanels[i];
            if (panel == null) continue;

            panel.anchoredPosition = originalPositions[i] + Vector2.down * 2000f; // far offscreen
            panel.localScale = Vector3.one * 0.8f;
        }
    }

    private void KillAllPanelTweens()
    {
        foreach (var panel in upgradePanels)
        {
            if (panel != null)
                DOTween.Kill(panel, true);
        }
    }
}