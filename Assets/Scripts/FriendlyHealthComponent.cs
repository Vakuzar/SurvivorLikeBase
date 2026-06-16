using UnityEngine;
using UnityEngine.Events;
using DG.Tweening;
using UnityEngine.UI;

public class FriendlyHealthComponent : MonoBehaviour
{
    [SerializeField] private int maxHealth = 100;
    [SerializeField] private int currentHealth;
    [SerializeField] private Slider optionalHealthBar;
    [SerializeField] private UnityEvent onDeath;
    
    [SerializeField] private Transform visuals;
    [SerializeField] private float shakeDuration = 1f;
    [SerializeField] private float shakeStrengthMultiplier = 0.1f;
    [SerializeField] private float hitPunchScaleMultiplier = 0.035f;
    [SerializeField] private float hitPunchRotationDegrees = 4f;
    [SerializeField] private int hitFeedbackVibrato = 18;
    [SerializeField] private float hitFeedbackRandomness = 75f;
    
    private bool isDead;
    private Tween shakeTween;
    
    public void TakeDamage(int damage, Vector3 hitDirection)
    {
        
        if (isDead || this.enabled == false) return;
        
        currentHealth-= damage;
        
        // Update health bar if assigned
        if (optionalHealthBar != null)
        {
            optionalHealthBar.value = (float)currentHealth / maxHealth;
        }

        PlayHitFeedback(damage, hitDirection);

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    private void Die()
    {
        if (isDead) return; // Prevent multiple calls to Die
        isDead = true;
        onDeath?.Invoke();
        
    }

    private void PlayHitFeedback(int damage, Vector3 hitDirection)
    {
        if (visuals == null)
            return;

        if (shakeTween != null && shakeTween.IsActive())
            shakeTween.Kill();

        Vector3 shakeDir = new Vector3(hitDirection.x, hitDirection.y, 0f);

        if (shakeDir.sqrMagnitude <= 0.001f)
        {
            Vector2 randomDirection = Random.insideUnitCircle;
            shakeDir = new Vector3(randomDirection.x, randomDirection.y, 0f);
        }

        shakeDir.Normalize();

        float strength = damage * shakeStrengthMultiplier;
        float duration = Mathf.Max(0.03f, shakeDuration);
        float punchScale = Mathf.Clamp(strength * hitPunchScaleMultiplier, 0.035f, 0.35f);
        float punchRotation = Mathf.Clamp(strength * hitPunchRotationDegrees, 2f, 22f);
        Vector3 punchRotationVector = new Vector3(
            -shakeDir.y * punchRotation,
            shakeDir.x * punchRotation,
            Random.Range(-punchRotation, punchRotation));

        shakeTween = DOTween.Sequence()
            .SetLink(gameObject)
            .Join(visuals.DOShakePosition(
                duration,
                shakeDir * strength,
                hitFeedbackVibrato,
                hitFeedbackRandomness,
                false,
                true).SetEase(Ease.OutQuad))
            .Join(visuals.DOPunchScale(Vector3.one * punchScale, duration * 0.75f, 8, 0.65f))
            .Join(visuals.DOPunchRotation(punchRotationVector, duration * 0.85f, 8, 0.65f));
    }
}
