using UnityEngine;

public class ClusterHealthComponent : HealthComponent
{
    [Header("Cluster Heat")]
    [SerializeField] ClusterPreset preset;
    [SerializeField] ClusterBehavior clusterBehavior;
    [SerializeField] float coolDelay = 0.75f;
    [SerializeField] float coolHealthPerSecond = 140f;

    float maxClusterHealth = 1000f;
    float currentClusterHealth;
    float lastDamageTime;

    protected override void Awake()
    {
        acceptBurnDamage = false;
        acceptElectricDamage = false;
        acceptFrostbiteDamage = false;
        CacheReferences();
        Initialize(preset);
    }

    void Update()
    {
        if (isDead || currentClusterHealth >= GetMaxHealth())
            return;

        if (Time.time < lastDamageTime + coolDelay)
            return;

        SetCurrentHealth(currentClusterHealth + coolHealthPerSecond * Time.deltaTime);
    }

    public void Initialize(ClusterPreset newPreset)
    {
        CacheReferences();

        if (newPreset != null)
            preset = newPreset;

        maxClusterHealth = preset != null ? preset.MaxHealth : maxClusterHealth;
        currentClusterHealth = maxClusterHealth;
        lastDamageTime = float.NegativeInfinity;
        isDead = false;
        acceptBurnDamage = false;
        acceptElectricDamage = false;
        acceptFrostbiteDamage = false;

        if (clusterBehavior != null)
        {
            clusterBehavior.ApplyPreset(preset);
            clusterBehavior.SetHeat01(0f);
        }
    }

    protected override float GetMaxHealth()
    {
        return maxClusterHealth;
    }

    protected override void SetMaxHealthInternal(float value)
    {
        maxClusterHealth = Mathf.Max(1f, value);
    }

    protected override float GetCurrentHealth()
    {
        return currentClusterHealth;
    }

    protected override void SetCurrentHealth(float value)
    {
        currentClusterHealth = Mathf.Clamp(value, 0f, GetMaxHealth());
        clusterBehavior?.SetHeat01(1f - currentClusterHealth / GetMaxHealth());
    }

    protected override void ModifyHealth(float delta)
    {
        if (delta < 0f)
            lastDamageTime = Time.time;

        SetCurrentHealth(currentClusterHealth + delta);
    }

    protected override void HandleShake(float damage, Vector3 hitpoint, Color color)
    {
        if (clusterBehavior != null)
        {
            clusterBehavior.ShakeVisuals(damage);
            return;
        }

        base.HandleShake(damage, hitpoint, color);
    }

    protected override void Die()
    {
        if (isDead) return;

        base.Die();

        if (clusterBehavior != null)
            clusterBehavior.PopCluster(preset);
        else
            gameObject.SetActive(false);
    }

    void CacheReferences()
    {
        if (clusterBehavior == null)
            clusterBehavior = GetComponent<ClusterBehavior>();
    }
}
