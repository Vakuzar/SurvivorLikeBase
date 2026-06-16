using UnityEngine;
using DG.Tweening;

[DisallowMultipleComponent]
public class SlideInAnchoredPanel : MonoBehaviour
{
    public enum SlideDirection
    {
        Left,
        Right,
        Top,
        Bottom
    }

    [Header("Slide")]
    [SerializeField] private SlideDirection slideDirection = SlideDirection.Left;
    [SerializeField] private float duration = 0.5f;
    [SerializeField, Range(0f, 5f)] private float overshoot = 1.6f;
    [SerializeField] private bool playOnStart = false;
    [SerializeField] private bool startHidden = true;
    [SerializeField, Min(0f)] private float offscreenPadding = 16f;

    [Header("Pop")]
    [SerializeField] private bool popOnSlideIn = true;
    [SerializeField] private float popDuration = 0.18f;
    [SerializeField, Range(0f, 1f)] private float popStrength = 0.15f;
    [SerializeField, Min(1)] private int popVibrato = 1;
    [SerializeField, Range(0f, 1f)] private float popElasticity = 0.9f;

    [Header("Timing")]
    [SerializeField] private bool unscaledTime = false;

    private RectTransform rectTransform;
    private Vector2 targetPosition;
    private Vector2 startPosition;
    private Sequence seq;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        targetPosition = rectTransform.anchoredPosition;
    }

    private void Start()
    {
        ComputeHiddenPosition();

        if (startHidden)
        {
            rectTransform.anchoredPosition = startPosition;
        }

        if (playOnStart)
        {
            SlideIn();
        }
    }

    private void OnDisable()
    {
        KillSeq();
        if (rectTransform != null)
        {
            rectTransform.localScale = Vector3.one;
        }
    }

    public void SlideIn()
    {
        KillSeq();
        ComputeHiddenPosition();

        seq = DOTween.Sequence();

        // Move in with a nice back ease (overshoot tunable)
        var move = rectTransform
            .DOAnchorPos(targetPosition, duration)
            .SetEase(Ease.OutBack, overshoot)
            .SetUpdate(unscaledTime);

        seq.Append(move);

        // Optional pop at the end of the slide-in
        if (popOnSlideIn)
        {
            rectTransform.localScale = Vector3.one; // ensure a clean baseline
            var punch = rectTransform
                .DOPunchScale(Vector3.one * popStrength, popDuration, popVibrato, popElasticity)
                .SetUpdate(unscaledTime);
            seq.Append(punch);
        }
    }

    public void SlideOut()
    {
        KillSeq();
        ComputeHiddenPosition();

        seq = DOTween.Sequence();

        var move = rectTransform
            .DOAnchorPos(startPosition, duration)
            .SetEase(Ease.InBack, overshoot)
            .SetUpdate(unscaledTime);

        seq.Append(move);
    }

    public void ShowImmediate()
    {
        KillSeq();
        ComputeHiddenPosition();
        rectTransform.anchoredPosition = targetPosition;
        rectTransform.localScale = Vector3.one;
    }

    public void HideImmediate()
    {
        KillSeq();
        ComputeHiddenPosition();
        rectTransform.anchoredPosition = startPosition;
        rectTransform.localScale = Vector3.one;
    }

    private void ComputeHiddenPosition()
    {
        RectTransform parentRect = rectTransform.parent as RectTransform;
        float width = rectTransform.rect.width;
        float height = rectTransform.rect.height;

        float visibleInset = 0f;

        if (parentRect != null)
        {
            Rect parentBounds = parentRect.rect;
            Vector2 parentSize = parentBounds.size;
            Vector2 anchorReferenceNormalized =
                rectTransform.anchorMin + Vector2.Scale(rectTransform.anchorMax - rectTransform.anchorMin, rectTransform.pivot);
            Vector2 anchorReference = parentBounds.min + Vector2.Scale(anchorReferenceNormalized, parentSize);
            Vector2 targetMin = anchorReference + targetPosition - Vector2.Scale(rectTransform.pivot, rectTransform.rect.size);
            Vector2 targetMax = targetMin + rectTransform.rect.size;

            switch (slideDirection)
            {
                case SlideDirection.Left:
                    visibleInset = Mathf.Max(0f, targetMax.x - parentBounds.xMin);
                    break;
                case SlideDirection.Right:
                    visibleInset = Mathf.Max(0f, parentBounds.xMax - targetMin.x);
                    break;
                case SlideDirection.Top:
                    visibleInset = Mathf.Max(0f, parentBounds.yMax - targetMin.y);
                    break;
                case SlideDirection.Bottom:
                    visibleInset = Mathf.Max(0f, targetMax.y - parentBounds.yMin);
                    break;
            }
        }

        switch (slideDirection)
        {
            case SlideDirection.Left:
                startPosition = targetPosition + new Vector2(-(visibleInset + offscreenPadding), 0f);
                break;
            case SlideDirection.Right:
                startPosition = targetPosition + new Vector2(visibleInset + offscreenPadding, 0f);
                break;
            case SlideDirection.Top:
                startPosition = targetPosition + new Vector2(0f, visibleInset + offscreenPadding);
                break;
            case SlideDirection.Bottom:
                startPosition = targetPosition + new Vector2(0f, -(visibleInset + offscreenPadding));
                break;
        }

        if (visibleInset > 0f)
        {
            return;
        }

        switch (slideDirection)
        {
            case SlideDirection.Left:
                startPosition = targetPosition + new Vector2(-width - offscreenPadding, 0f);
                return;
            case SlideDirection.Right:
                startPosition = targetPosition + new Vector2(width + offscreenPadding, 0f);
                return;
            case SlideDirection.Top:
                startPosition = targetPosition + new Vector2(0f, height + offscreenPadding);
                return;
            case SlideDirection.Bottom:
                startPosition = targetPosition + new Vector2(0f, -height - offscreenPadding);
                return;
        }
    }

    private void KillSeq()
    {
        if (seq != null && seq.IsActive())
        {
            seq.Kill();
            seq = null;
        }
    }
}
