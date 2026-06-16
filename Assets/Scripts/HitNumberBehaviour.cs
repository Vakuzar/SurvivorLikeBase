using UnityEngine;
using TMPro;
using DG.Tweening;

public class HitNumberBehaviour : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI text;
    [SerializeField] private float lifetime = 1f;
    [SerializeField] private float moveYAmount = 50f;
    [SerializeField] private float shakeDurationMultiplier = 0.4f;
    [SerializeField] private float shakeStrength = 30f;
    [SerializeField] private int shakeVibrato = 20;
    [SerializeField] private float shakeRandomness = 90f;
    [SerializeField] private Vector3 punchScaleAmount = new Vector3(0.5f, 0.5f, 0f);
    [SerializeField] private float punchDuration = 0.3f;
    [SerializeField] private int punchVibrato = 10;
    [SerializeField] private float punchElasticity = 1f;
    [SerializeField] private float fadeStartMultiplier = 0.4f;
    [SerializeField] private float fadeDurationMultiplier = 0.6f;
    [SerializeField] private float randomXMin = -20f;
    [SerializeField] private float randomXMax = 20f;
    [SerializeField] private float randomYMin = -20f;
    [SerializeField] private float randomYMax = 20f;

    public void SetDamage(int damage)
    {
        text.text = damage.ToString();
        text.alpha = 1f;
        transform.localScale = Vector3.one;
        transform.position += new Vector3(Random.Range(randomXMin, randomXMax), Random.Range(randomYMin, randomYMax), 0);

        var seq = DOTween.Sequence();
        seq.Insert(0, transform.DOMoveY(transform.position.y + moveYAmount, lifetime).SetEase(Ease.Linear));
        seq.Insert(0, transform.DOShakePosition(lifetime * shakeDurationMultiplier, shakeStrength, shakeVibrato, shakeRandomness));
        seq.Insert(0, transform.DOPunchScale(punchScaleAmount, punchDuration, punchVibrato, punchElasticity));
        seq.Insert(lifetime * fadeStartMultiplier, text.DOFade(0f, lifetime * fadeDurationMultiplier));
        seq.OnComplete(() => HitNumberManager.Instance.ReturnToPool(this));
    }

    public void SetColor(Color color)
    {
        text.color = color;
    }
}