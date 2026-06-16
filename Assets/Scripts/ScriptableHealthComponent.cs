using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using DG.Tweening;

public class ScriptableHealthComponent : MonoBehaviour
{
    [Header("Health")]
    [SerializeField] private IntVariable currentDamage;
    [SerializeField] private IntGameStat maxHealthStat;
    [SerializeField] private FloatGameStat healthRegenStat;
    [SerializeField] private StringVariable deathCause;
    [SerializeField] private BoolVariable isInvincible;

    [Header("Dodge")]
    [SerializeField] private BoolVariable dodgeInput;
    [SerializeField] private BoolVariable isDodging;
    [SerializeField] private float staminaCostOnDodge = 0.1f;
    [SerializeField] private float dodgeDuration = 0.5f;

    [Header("Shared Stamina Resource")]
    [SerializeField] private FloatGameStat avatarMaxStamina;
    [SerializeField] private FloatVariable deplatedStamina;
    [SerializeField] private BoolVariable staminaDepleted;

    [Header("Death")]
    [SerializeField] private UnityEvent onDeath;

    [Header("Hit Feedback")]
    [SerializeField] private Transform visuals;
    [SerializeField] private float shakeDuration = 1f;
    [SerializeField] private float shakeStrengthMultiplier = 0.1f;
    [SerializeField] private float hitPunchScaleMultiplier = 0.035f;
    [SerializeField] private float hitPunchRotationDegrees = 4f;
    [SerializeField] private int hitFeedbackVibrato = 18;
    [SerializeField] private float hitFeedbackRandomness = 75f;

    private bool isDead;
    private bool dodgeHeldLastFrame;
    private float pendingRegen;
    private Tween shakeTween;

    private void Start()
    {
        InitializeGame();
    }

    public void InitializeGame()
    {
        isDead = false;
        dodgeHeldLastFrame = false;
        pendingRegen = 0f;

        if (currentDamage != null)
        {
            currentDamage.Value = 0;
        }

        if (isInvincible != null)
        {
            isInvincible.Value = false;
        }

        if (isDodging != null)
        {
            isDodging.Value = false;
        }
    }

    private void Update()
    {
        HandleDodgeInput();
        RegenerateHealth();
    }

    private void RegenerateHealth()
    {
        if (isDead || currentDamage == null || healthRegenStat == null || currentDamage.Value >= 0)
        {
            return;
        }

        float regenPerSecond = healthRegenStat.Evaluate();
        if (regenPerSecond <= 0f)
        {
            return;
        }

        pendingRegen += regenPerSecond * Time.deltaTime;
        int wholeHealth = Mathf.FloorToInt(pendingRegen);
        if (wholeHealth <= 0)
        {
            return;
        }

        pendingRegen -= wholeHealth;
        currentDamage.Value = Mathf.Min(0, currentDamage.Value + wholeHealth);
    }

    private void HandleDodgeInput()
    {
        if (dodgeInput == null)
        {
            return;
        }

        bool dodgePressed = dodgeInput.Value;
        bool dodgePressedThisFrame = dodgePressed && !dodgeHeldLastFrame;

        dodgeHeldLastFrame = dodgePressed;

        if (!dodgePressedThisFrame)
        {
            return;
        }

        if (isDead)
        {
            Debug.Log("Cannot dodge because character is dead.");
            return;
        }

        if (!enabled)
        {
            Debug.Log("Cannot dodge because this component is disabled.");
            return;
        }

        if (isDodging != null && isDodging.Value)
        {
            Debug.Log("Cannot dodge because a dodge is already in progress.");
            return;
        }

        if (isInvincible != null && isInvincible.Value)
        {
            Debug.Log("Cannot dodge because invincibility is already active.");
            return;
        }

        float maxStamina = avatarMaxStamina != null ? avatarMaxStamina.Evaluate() : 0f;
        float depletedAmount = deplatedStamina != null ? deplatedStamina.Value : 0f;
        float currentStamina = maxStamina + depletedAmount;
        bool depletedFlag = staminaDepleted != null && staminaDepleted.Value;

        if (depletedFlag)
        {
            Debug.Log(
                $"Cannot dodge because stamina is marked depleted. " +
                $"Max Stamina: {maxStamina}, Deplated Value: {depletedAmount}, Current Stamina: {currentStamina}, Dodge Cost: {staminaCostOnDodge}"
            );
            return;
        }

        if (currentStamina < staminaCostOnDodge)
        {
            Debug.Log(
                $"Not enough stamina to dodge. " +
                $"Max Stamina: {maxStamina}, " +
                $"Deplated Value: {depletedAmount}, " +
                $"Current Stamina: {currentStamina}, " +
                $"Dodge Cost: {staminaCostOnDodge}"
            );

            if (staminaDepleted != null && currentStamina <= 0f)
            {
                staminaDepleted.Value = true;
            }

            return;
        }

        StartCoroutine(Dodge());
    }

    private IEnumerator Dodge()
    {
        if (isDodging != null)
        {
            isDodging.Value = true;
        }

        if (deplatedStamina != null)
        {
            deplatedStamina.Value -= staminaCostOnDodge;
        }

        float maxStamina = avatarMaxStamina != null ? avatarMaxStamina.Evaluate() : 0f;
        float currentStamina = maxStamina + (deplatedStamina != null ? deplatedStamina.Value : 0f);

        if (staminaDepleted != null)
        {
            staminaDepleted.Value = currentStamina <= 0f;
        }

        if (isInvincible != null)
        {
            isInvincible.Value = true;
        }

        Debug.Log(
            $"Dodge started. " +
            $"Max Stamina: {maxStamina}, " +
            $"New Deplated Value: {(deplatedStamina != null ? deplatedStamina.Value : 0f)}, " +
            $"Remaining Stamina: {currentStamina}"
        );

        yield return new WaitForSeconds(dodgeDuration);

        if (isInvincible != null)
        {
            isInvincible.Value = false;
        }

        if (isDodging != null)
        {
            isDodging.Value = false;
        }
    }

    public void TakeDamage(int damage, Vector3 hitDirection)
    {
        if (isDead || !enabled || (isInvincible != null && isInvincible.Value))
        {
            return;
        }

        if (currentDamage != null)
        {
            currentDamage.Value -= damage;
        }

        PlayHitFeedback(damage, hitDirection);

        int maxHealth = maxHealthStat != null ? maxHealthStat.Evaluate() : 0;
        int damageOffset = currentDamage != null ? currentDamage.Value : 0;

        if (maxHealth + damageOffset <= 0)
        {
            Die();
        }
    }

    private void Die()
    {
        if (isDead)
        {
            return;
        }

        isDead = true;

        if (deathCause != null)
        {
            deathCause.Value = "You Died";
        }

        if (isDodging != null)
        {
            isDodging.Value = false;
        }

        onDeath?.Invoke();
    }

    private void PlayHitFeedback(int damage, Vector3 hitDirection)
    {
        if (visuals == null)
        {
            return;
        }

        if (shakeTween != null && shakeTween.IsActive())
        {
            shakeTween.Kill();
        }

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
