using System.Collections;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class HiddenSlider : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private Slider slider;

    [Header("Settings")]
    [SerializeField, Tooltip("Seconds to fully fade out when the slider value increases.")]
    private float fadeOutDuration = 0.4f;

    [SerializeField, Tooltip("If true, the slider starts hidden (alpha 0).")]
    private bool startHidden = true;

    [SerializeField, Tooltip("Minimum change required to consider the value going up/down.")]
    private float changeThreshold = 0.0001f;

    private float previousValue;
    private Coroutine fadeRoutine;

    private void Awake()
    {
        previousValue = slider.value;
        canvasGroup.alpha = startHidden ? 0.1f : 1f;
    }

    private void OnEnable()
    {
        slider.onValueChanged.AddListener(OnSliderValueChanged);
    }

    private void OnDisable()
    {
        slider.onValueChanged.RemoveListener(OnSliderValueChanged);

        if (fadeRoutine != null)
        {
            StopCoroutine(fadeRoutine);
            fadeRoutine = null;
        }
    }

    private void OnSliderValueChanged(float newValue)
    {
        bool decreasing = newValue < (previousValue - changeThreshold);
        bool increasing = newValue > (previousValue + changeThreshold);

        if (decreasing)
        {
            if (fadeRoutine != null)
            {
                StopCoroutine(fadeRoutine);
                fadeRoutine = null;
            }
            canvasGroup.alpha = 1f;
        }
        else if (increasing)
        {
            if (fadeRoutine != null)
            {
                StopCoroutine(fadeRoutine);
            }
            fadeRoutine = StartCoroutine(FadeOut());
        }

        previousValue = newValue;
    }

    private IEnumerator FadeOut()
    {
        float startAlpha = canvasGroup.alpha;
        if (fadeOutDuration <= 0f)
        {
            canvasGroup.alpha = 0.1f;
            fadeRoutine = null;
            yield break;
        }

        float t = 0f;
        while (t < fadeOutDuration)
        {
            t += Time.unscaledDeltaTime;
            float p = t / fadeOutDuration;
            canvasGroup.alpha = Mathf.Lerp(startAlpha, 0.1f, p);
            yield return null;
        }

        canvasGroup.alpha = 0.1f;
        fadeRoutine = null;
    }
}
