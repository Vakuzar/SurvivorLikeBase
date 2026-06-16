using UnityEngine;
using UnityEngine.Events;
using DG.Tweening;

public class HealthComponent : MonoBehaviour
{
    [Header("Health Settings")]
    [SerializeField] private int maxHealth = 100;
    [SerializeField] private int currentHealth;

    [SerializeField] private UnityEvent onDeath;

    [Header("Marked PowerUp Settings")]
    [SerializeField] private bool isMarked;
    [SerializeField] private GameObjectListVariable markedEnemiesList;

    [Header("status PowerUp effects")]
    [SerializeField] private bool isBurning;
    [SerializeField] protected bool acceptBurnDamage = true;
    [SerializeField] private GameObjectListVariable burningEnemiesList;
    [SerializeField] private IntPowerUpWithEvent burningDamagePerSecond;
    [SerializeField] private float burnDuration = 10f;
    [SerializeField] private bool isElectrified;
    [SerializeField] protected bool acceptElectricDamage = true;
    [SerializeField] private GameObjectListVariable electrifiedEnemiesList;
    [SerializeField] private IntPowerUpWithEvent electricStunDurationPowerUp;
    [SerializeField] private float electricStunSecondsPerValue = 1f;
    [SerializeField] private bool isFrostbitten;
    [SerializeField] protected bool acceptFrostbiteDamage = true;
    [SerializeField] private GameObjectListVariable frostbittenEnemiesList;
    [SerializeField] private IntPowerUpWithEvent frostbiteSlowPercentagePowerUp;
    [SerializeField] private float frostbiteDuration = 5f;

    [Header("Redline PowerUp Settings")]
    [SerializeField] private BoolVariable isRedlineActive;
    [SerializeField] private BoolVariable isBoosting;
    [SerializeField] private FloatPowerUpWithEvent redlineMultiplier;

    [Header("Scotching Scales PowerUp Settings")]
    [SerializeField] private BoolVariable isScotchingScalesActive;
    [SerializeField] private IntPowerUpWithEvent scotchingScalesDamage;

    [Header("Culling PowerUp Settings")]
    [SerializeField] private BoolVariable isCullingActive;
    [SerializeField] private IntPowerUpWithEvent cullingThresholdPercentage;

    [Header("Hitstop Settings")]
    [SerializeField] private Transform visuals;
    [SerializeField] private float shakeDuration = 1f;
    [SerializeField] private float shakeStrengthMultiplier = 0.1f;
    [SerializeField] private float minDistance = 1f;
    [SerializeField] private float maxDistance = 10f;
    [SerializeField] private float shockStopStrength = 0.3f;
    [SerializeField] private int shockStopVibratoPerSecond = 22;
    [SerializeField] private float shockStopRandomness = 90f;

    [Header("EXP Settings")]
    [SerializeField] private int experienceAddedOnDeath = 1;
    [SerializeField] private IntVariable playerExperience;

    protected bool isDead;
    private Tween shakeTween;
    private Tween shockStopTween;
    private Vector3 visualStartLocalPosition;
    private Quaternion visualStartLocalRotation;
    private Vector3 visualStartLocalScale = Vector3.one;
    private bool hasVisualStartState;

    protected virtual void Awake()
    {
        CacheVisualStartState();
        SetCurrentHealth(GetMaxHealth());
    }

    // ---------------- MAX HEALTH ----------------
    protected virtual float GetMaxHealth()
    {
        return maxHealth;
    }

    protected virtual void SetMaxHealthInternal(float value)
    {
        maxHealth = Mathf.RoundToInt(value);
    }

    // ---------------- CURRENT HEALTH ----------------
    protected virtual float GetCurrentHealth()
    {
        return currentHealth;
    }

    protected virtual void SetCurrentHealth(float value)
    {
        currentHealth = Mathf.RoundToInt(value);
    }

    protected virtual void ModifyHealth(float delta)
    {
        SetCurrentHealth(GetCurrentHealth() + delta);
    }

    // ---------------- DAMAGE ----------------
    public void TakeDamage(
        float damage,
        Vector3 hitpoint,
        bool applyBurning,
        Color color,
        bool applyElectric = false,
        bool applyFrostbite = false)
    {
        if (isDead) return;

        if (isMarked) damage *= 1.5f;
        if (isRedlineActive.Value && isBoosting.Value)
            damage *= redlineMultiplier.CurrentValue();

        HitNumberManager.ShowHitNumber(hitpoint, Mathf.RoundToInt(damage), color);

        ModifyHealth(-damage);

        HandleShake(damage, hitpoint, color);

        if (applyBurning && acceptBurnDamage)
            SetBurning();

        if (applyElectric && acceptElectricDamage)
            SetElectrified();

        if (applyFrostbite && acceptFrostbiteDamage)
            SetFrostbitten();

        float cullingThreshold =
            GetMaxHealth() * cullingThresholdPercentage.GetCurrentValue() / 100f;

        if (GetCurrentHealth() <= 0f ||
            (isCullingActive.Value && GetCurrentHealth() <= cullingThreshold))
        {
            Die();
        }
    }

    protected virtual void HandleShake(float damage, Vector3 hitpoint, Color color)
    {
        if (visuals == null) return;
        if (IsShockStopActive()) return;

        CacheVisualStartState();

        if (shakeTween != null && shakeTween.IsActive())
            shakeTween.Kill();

        RestoreVisualStartState();

        Camera cam = Camera.main;
        float dist = cam != null
            ? Vector3.Distance(cam.transform.position, visuals.position)
            : 1f;

        dist = Mathf.Max(dist, 0.1f);

        float distanceRange = Mathf.Max(0.01f, maxDistance - minDistance);
        float lerp = Mathf.Clamp01((dist - minDistance) / distanceRange);
        float strength = damage * shakeStrengthMultiplier * (1f + lerp);

        Tween hitShakeTween = visuals.DOShakePosition(
                Mathf.Max(0.03f, shakeDuration),
                new Vector3(strength, strength, 0f))
            .SetLink(gameObject);

        hitShakeTween.OnComplete(() =>
        {
            RestoreVisualStartState();
            if (shakeTween == hitShakeTween)
                shakeTween = null;
        });
        hitShakeTween.OnKill(() =>
        {
            RestoreVisualStartState();
            if (shakeTween == hitShakeTween)
                shakeTween = null;
        });

        shakeTween = hitShakeTween;
    }

    protected virtual void Die()
    {
        if (isDead) return;
        isDead = true;

        CancelInvoke();
        ClearMarked();
        ClearBurning();
        ClearElectrified();
        ClearFrostbitten();
        StopHitFeedback(true);
        AddExperienceToPlayer();
        onDeath?.Invoke();
    }

    // ---------------- PUBLIC API (unchanged) ----------------
    public void AddExperienceToPlayer()
    {
        if (playerExperience != null)
            playerExperience.Value += experienceAddedOnDeath;
    }

    public void SetExperienceAddedOnDeath(int exp)
    {
        experienceAddedOnDeath = exp;
    }

    public void SetMaxHealth(int health)
    {
        SetMaxHealthInternal(health);
        SetCurrentHealth(GetMaxHealth());
    }

    public void MultiplyHealth(float multiplier)
    {
        SetMaxHealthInternal(GetMaxHealth() * multiplier);
        SetCurrentHealth(GetMaxHealth());
    }

    public void DivideHealth(float divisor)
    {
        SetMaxHealthInternal(GetMaxHealth() / divisor);
        SetCurrentHealth(GetMaxHealth());
    }

    // ---------------- NEW: Reset for pooling ----------------
    public void ResetDeathState()
    {
        isDead = false;
    }

    public void ResetForPool()
    {
        CancelInvoke();
        ClearMarked();
        ClearBurning();
        ClearElectrified();
        ClearFrostbitten();
        StopHitFeedback(true);
    }

    public void ResetHitFeedback()
    {
        StopHitFeedback(true);
    }

    // ---------------- STATUS ----------------
    public void SetMarked()
    {
        isMarked = true;

        if (!markedEnemiesList.value.Contains(gameObject))
            markedEnemiesList.value.Add(gameObject);

        Invoke(nameof(ClearMarked), 10f);
    }

    public void ClearMarked()
    {
        isMarked = false;
        if (markedEnemiesList != null)
            markedEnemiesList.value.Remove(gameObject);
    }

    public void HitPlayer()
    {
        if (isScotchingScalesActive.Value)
            TakeDamage(scotchingScalesDamage.GetCurrentValue(), transform.position, false, Color.magenta);
    }

    public void SetBurning()
    {
        if (!acceptBurnDamage) return;
        if (isBurning) return;
        isBurning = true;

        if (!burningEnemiesList.value.Contains(gameObject))
            burningEnemiesList.value.Add(gameObject);

        InvokeRepeating(nameof(ApplyBurnDamage), 1f, 1f);
        Invoke(nameof(StopBurning), burnDuration);
    }

    private void ApplyBurnDamage()
    {
        if (!acceptBurnDamage)
        {
            StopBurning();
            return;
        }

        TakeDamage(
            burningDamagePerSecond.GetCurrentValue(),
            visuals != null ? visuals.position : transform.position,
            false,
            Color.red
        );
    }

    private void StopBurning()
    {
        CancelInvoke(nameof(ApplyBurnDamage));
        ClearBurning();
    }

    private void ClearBurning()
    {
        isBurning = false;
        if (burningEnemiesList != null)
            burningEnemiesList.value.Remove(gameObject);
    }

    public void SetElectrified()
    {
        if (!acceptElectricDamage) return;
        if (isElectrified) return;

        float stunDuration = GetElectricStunDuration();
        if (stunDuration <= 0f) return;
        if (!TryApplyElectricStun(stunDuration)) return;

        isElectrified = true;

        if (electrifiedEnemiesList != null && !electrifiedEnemiesList.value.Contains(gameObject))
            electrifiedEnemiesList.value.Add(gameObject);

        ShockStop(stunDuration);
        Invoke(nameof(StopElectrified), stunDuration);
    }

    private float GetElectricStunDuration()
    {
        int stunValue = electricStunDurationPowerUp != null
            ? electricStunDurationPowerUp.GetCurrentValue()
            : 0;

        return stunValue * electricStunSecondsPerValue;
    }

    private bool TryApplyElectricStun(float stunDuration)
    {
        BoidBehavior boidBehavior = GetComponent<BoidBehavior>();
        if (boidBehavior != null)
        {
            boidBehavior.Stun(stunDuration);
            return true;
        }

        FlyingBossStateMachine flyingBoss = GetComponent<FlyingBossStateMachine>();
        if (flyingBoss != null)
        {
            flyingBoss.Stun(stunDuration);
            return true;
        }

        return false;
    }

    private void StopElectrified()
    {
        StopShockStop(true);
        ClearElectrified();
    }

    private void ClearElectrified()
    {
        isElectrified = false;
        if (electrifiedEnemiesList != null)
            electrifiedEnemiesList.value.Remove(gameObject);
    }

    public void SetFrostbitten()
    {
        if (!acceptFrostbiteDamage) return;
        if (isFrostbitten) return;

        float duration = Mathf.Max(0f, frostbiteDuration);
        if (duration <= 0f) return;

        float slowMultiplier = GetFrostbiteSlowMultiplier();
        if (slowMultiplier >= 1f) return;
        if (!TryApplyFrostbiteSlow(slowMultiplier, duration)) return;

        isFrostbitten = true;

        if (frostbittenEnemiesList != null && !frostbittenEnemiesList.value.Contains(gameObject))
            frostbittenEnemiesList.value.Add(gameObject);

        Invoke(nameof(StopFrostbite), duration);
    }

    private float GetFrostbiteSlowMultiplier()
    {
        int slowPercent = frostbiteSlowPercentagePowerUp != null
            ? frostbiteSlowPercentagePowerUp.GetCurrentValue()
            : 0;

        return Mathf.Clamp01(1f - slowPercent / 100f);
    }

    private bool TryApplyFrostbiteSlow(float slowMultiplier, float duration)
    {
        BoidBehavior boidBehavior = GetComponent<BoidBehavior>();
        if (boidBehavior != null)
        {
            boidBehavior.Slow(slowMultiplier, duration);
            return true;
        }

        FlyingBossStateMachine flyingBoss = GetComponent<FlyingBossStateMachine>();
        if (flyingBoss != null)
        {
            flyingBoss.Slow(slowMultiplier, duration);
            return true;
        }

        return false;
    }

    private void StopFrostbite()
    {
        ClearFrostbitten();
    }

    private void ClearFrostbitten()
    {
        isFrostbitten = false;
        if (frostbittenEnemiesList != null)
            frostbittenEnemiesList.value.Remove(gameObject);
    }

    private void CacheVisualStartState()
    {
        if (visuals == null || hasVisualStartState)
            return;

        visualStartLocalPosition = visuals.localPosition;
        visualStartLocalRotation = visuals.localRotation;
        visualStartLocalScale = visuals.localScale;
        hasVisualStartState = true;
    }

    private void StopHitFeedback(bool restoreVisuals)
    {
        if (shakeTween != null && shakeTween.IsActive())
            shakeTween.Kill();

        shakeTween = null;
        StopShockStop(false);

        if (!restoreVisuals || visuals == null)
            return;

        RestoreVisualStartState();
    }

    private void ShockStop(float duration)
    {
        if (visuals == null || duration <= 0f)
            return;

        CacheVisualStartState();

        if (shakeTween != null && shakeTween.IsActive())
            shakeTween.Kill(false);

        shakeTween = null;
        StopShockStop(false);
        RestoreVisualStartState();

        int vibrato = Mathf.Max(6, Mathf.RoundToInt(duration * Mathf.Max(1, shockStopVibratoPerSecond)));
        float tweenDuration = Mathf.Max(0.05f, duration + 0.05f);

        shockStopTween = visuals.DOShakePosition(
                tweenDuration,
                new Vector3(shockStopStrength, shockStopStrength, 0f),
                vibrato,
                shockStopRandomness,
                false,
                false)
            .SetEase(Ease.Linear)
            .SetLink(gameObject);
    }

    private bool IsShockStopActive()
    {
        return shockStopTween != null && shockStopTween.IsActive();
    }

    private void StopShockStop(bool restoreVisuals)
    {
        if (shockStopTween != null && shockStopTween.IsActive())
            shockStopTween.Kill(false);

        shockStopTween = null;

        if (restoreVisuals && visuals != null)
            RestoreVisualStartState();
    }

    private void RestoreVisualStartState()
    {
        if (visuals == null)
            return;

        CacheVisualStartState();
        visuals.localPosition = visualStartLocalPosition;
        visuals.localRotation = visualStartLocalRotation;
        visuals.localScale = visualStartLocalScale;
    }
}
