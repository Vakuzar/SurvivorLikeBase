using UnityEngine;
using DG.Tweening;

public class CanvasGroupBehaviors : MonoBehaviour
{
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private float fadeDuration = 0.5f;

    private Tween currentTween;

    private void Awake()
    {
        if (canvasGroup == null)
            canvasGroup = GetComponent<CanvasGroup>();
    }

    public void FadeIn()
    {
        if (currentTween != null && currentTween.IsActive())
            currentTween.Kill();

        canvasGroup.interactable = true;
        canvasGroup.blocksRaycasts = true;

        currentTween = canvasGroup.DOFade(1f, fadeDuration);
    }

    public void FadeOut()
    {
        if (currentTween != null && currentTween.IsActive())
            currentTween.Kill();

        currentTween = canvasGroup.DOFade(0f, fadeDuration).OnComplete(() =>
        {
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
        });
    }
}