using UnityEngine;

public class BossHealthComponent : HealthComponent
{
    [Header("Boss Health Variables")]
    [SerializeField] private FloatVariable maxHealthSO;
    [SerializeField] private FloatVariable currentHealthSO;

    protected override void Awake()
    {
        base.Awake();

        maxHealthSO.Value = base.GetMaxHealth();
        currentHealthSO.Value = base.GetCurrentHealth();
    }
    
    protected override void SetMaxHealthInternal(float value)
    {
        base.SetMaxHealthInternal(value);
        maxHealthSO.Value = value;
    }
    
    protected override void SetCurrentHealth(float value)
    {
        base.SetCurrentHealth(value);
        currentHealthSO.Value = value;
    }

    protected override void ModifyHealth(float delta)
    {
        base.ModifyHealth(delta);
        currentHealthSO.Value = base.GetCurrentHealth();
    }
}