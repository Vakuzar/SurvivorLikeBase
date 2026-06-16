using UnityEngine;
using TMPro;
using DG.Tweening;

[DisallowMultipleComponent]
public class TMPEffects : MonoBehaviour
{
    [Header("Targets")]
    [SerializeField] private TextMeshProUGUI tmpText;
    [SerializeField] private CanvasGroup canvasGroup;

    [Header("Enable Effects")]
    [SerializeField] private bool pulse;
    [SerializeField] private bool pound;
    [SerializeField] private bool grow;
    [SerializeField] private bool fadeIn;
    [SerializeField] private bool fadeOut;

    [Header("Timings (seconds)")]
    [SerializeField] private float totalDuration = 1.25f;
    [SerializeField] private float fadeInTime = 0.25f;
    [SerializeField] private float growTime = 0.45f;
    [SerializeField] private float poundTime = 0.18f;
    [SerializeField] private float pulseTime = 0.60f;
    [SerializeField] private float fadeOutTime = 0.40f;

    [Header("Scales")]
    [SerializeField, Tooltip("Starting scale for Grow (relative to original). Avoid 0 to prevent layout issues.")]
    private float growStartScale = 0.7f;

    [SerializeField, Tooltip("Peak scale for Pulse (relative to original).")]
    private float pulsePeakScale = 1.08f;

    [SerializeField, Tooltip("Punch intensity for Pound (relative to original).")]
    private float poundDeltaScale = 0.18f;

    [Header("Style")]
    [SerializeField] private Ease growEase = Ease.OutBack;
    [SerializeField] private Ease pulseEase = Ease.InOutSine;
    [SerializeField] private Ease fadeEase = Ease.OutCubic;

    private Transform textTransform;
    private Vector3 baseScale;
    private Color baseVertexColor;
    private Sequence currentSequence;

    private void Awake()
    {
        if (tmpText != null)
        {
            textTransform = tmpText.transform;
            baseScale = textTransform.localScale;
            baseVertexColor = tmpText.color;
        }
    }

    private void OnEnable()
    {
        // Ensure base values are captured even if assigned at runtime.
        if (tmpText != null)
        {
            if (textTransform == null) textTransform = tmpText.transform;
            baseScale = textTransform.localScale;
            baseVertexColor = tmpText.color;
        }
    }

    /// <summary>
    /// Runs the configured effect stack with clean sequencing and sensible easing.
    /// </summary>
    public void RunEffectStack(float duration = -1f)
    {
        if (tmpText == null) return;

        // Resolve total duration if provided per-call
        if (duration > 0f) totalDuration = duration;

        // Kill any previous tweens to avoid stacking artifacts.
        KillAllTweens();

        // Reset to a known baseline
        ResetVisual(visible: !fadeIn, scaleToBase: !grow);

        // Build a new sequence
        currentSequence = DOTween.Sequence();
        currentSequence.SetUpdate(false).SetRecyclable(true);

        float cursor = 0f;

        // 1) Fade In (optional)
        if (fadeIn)
        {
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                currentSequence.Insert(cursor, canvasGroup.DOFade(1f, fadeInTime).SetEase(fadeEase));
            }
            else
            {
                Color c = tmpText.color;
                c.a = 0f;
                tmpText.color = c;
                currentSequence.Insert(cursor, tmpText.DOFade(1f, fadeInTime).SetEase(fadeEase));
            }
            cursor += fadeInTime * 0.8f; // slight overlap with grow for smoothness
        }

        // 2) Grow (optional) — gentle pop instead of zero→one
        if (grow)
        {
            Vector3 start = baseScale * Mathf.Max(0.01f, growStartScale);
            textTransform.localScale = start;
            currentSequence.Insert(cursor, textTransform.DOScale(baseScale, growTime).SetEase(growEase));
            cursor += growTime * 0.9f; // overlap next effect slightly
        }

        // 3) Pound (optional) — quick punch centered on base
        if (pound)
        {
            // Ensure we are at base before punch to avoid compounding with grow/pulse.
            currentSequence.InsertCallback(cursor, () => textTransform.localScale = baseScale);
            Vector3 punch = Vector3.one * poundDeltaScale;
            currentSequence.Insert(cursor, textTransform.DOPunchScale(punch, poundTime, vibrato: 6, elasticity: 0.9f));
            cursor += Mathf.Max(poundTime, 0.1f);
        }

        // 4) Pulse (optional) — mild yoyo around base
        if (pulse)
        {
            float half = Mathf.Max(0.05f, pulseTime * 0.5f);
            Vector3 peak = baseScale * Mathf.Max(0.01f, pulsePeakScale);
            currentSequence.Insert(cursor, textTransform.DOScale(peak, half).SetEase(pulseEase));
            currentSequence.Insert(cursor + half, textTransform.DOScale(baseScale, half).SetEase(pulseEase));
            cursor += pulseTime * 0.9f;
        }

        // 5) Fade Out (optional) — let the motion settle first
        if (fadeOut)
        {
            float preFadeGap = 0.05f;
            cursor += preFadeGap;
            if (canvasGroup != null)
            {
                currentSequence.Insert(cursor, canvasGroup.DOFade(0f, fadeOutTime).SetEase(fadeEase));
            }
            else
            {
                currentSequence.Insert(cursor, tmpText.DOFade(0f, fadeOutTime).SetEase(fadeEase));
            }
            cursor += fadeOutTime;
        }

        // Finalize: ensure we end at a clean baseline unless we intentionally faded out.
        currentSequence.OnComplete(() =>
        {
            bool endedInvisible = fadeOut;
            ResetVisual(visible: !endedInvisible, scaleToBase: true);
        });

        currentSequence.Play();
    }

    public void FadeIn(float duration = 1f)
    {
        if (tmpText == null) return;
        KillAllTweens();

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            canvasGroup.DOFade(1f, duration).SetEase(fadeEase).SetUpdate(false).SetRecyclable(true);
        }
        else
        {
            Color c = tmpText.color;
            c.a = 0f;
            tmpText.color = c;
            tmpText.DOFade(1f, duration).SetEase(fadeEase).SetUpdate(false).SetRecyclable(true);
        }
    }

    public void FadeOut(float duration = 1f)
    {
        if (tmpText == null) return;
        KillAllTweens();

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 1f;
            canvasGroup.DOFade(0f, duration).SetEase(fadeEase).SetUpdate(false).SetRecyclable(true);
        }
        else
        {
            Color c = tmpText.color;
            c.a = 1f;
            tmpText.color = c;
            tmpText.DOFade(0f, duration).SetEase(fadeEase).SetUpdate(false).SetRecyclable(true);
        }
    }

    public void StopAndReset(bool visible = true)
    {
        KillAllTweens();
        ResetVisual(visible, scaleToBase: true);
    }

    private void KillAllTweens()
    {
        if (currentSequence != null && currentSequence.IsActive())
        {
            currentSequence.Kill();
            currentSequence = null;
        }
        if (textTransform != null) DOTween.Kill(textTransform);
        if (canvasGroup != null) DOTween.Kill(canvasGroup);
        if (tmpText != null) DOTween.Kill(tmpText);
    }

    private void ResetVisual(bool visible, bool scaleToBase)
    {
        if (tmpText == null) return;

        if (scaleToBase && textTransform != null)
        {
            textTransform.localScale = baseScale == Vector3.zero ? Vector3.one : baseScale;
        }

        if (canvasGroup != null)
        {
            canvasGroup.alpha = visible ? 1f : 0f;
        }
        else
        {
            Color c = baseVertexColor;
            c.a = visible ? 1f : 0f;
            tmpText.color = c;
        }
    }
}
