using UnityEngine;
using DG.Tweening;

public class BoidBehavior : MonoBehaviour
{
    public BoidManager boidManager;
    public int myIndex = -1;

    [SerializeField] HealthComponent healthComponent;
    [SerializeField] CollisionAttack collisionAttack;
    [SerializeField] MeshFilter meshFilter;
    [SerializeField] MeshRenderer meshRenderer;
    [SerializeField] float powerUpMultiplier = 1.4f;
    [SerializeField] float pulseMultiplier = 2.5f;

    private Tween pulseTween;
    private Vector3 currentOriginalScale;
    private Vector3 originalVisualScale = Vector3.one;
    private bool hasOriginalVisualScale;
    private bool powerUpActive;

    public MeshFilter MeshFilter => meshFilter;
    public MeshRenderer MeshRenderer => meshRenderer;

    private void Awake()
    {
        CacheOriginalVisualScale();
    }

    public void SetBoidManager(BoidManager manager, int index)
    {
        this.boidManager = manager;
        this.myIndex = index;
    }

    public void ApplyVisuals(Mesh mesh, Material[] materials)
    {
        meshFilter.sharedMesh = mesh;
        meshRenderer.sharedMaterials = materials;
    }

    public void ApplyHealth(int health)
    {
        healthComponent.SetMaxHealth(health);
        healthComponent.ResetDeathState();
    }

    public void ApplyCollisionAttack(int attack)
    {
        collisionAttack.SetAttackDamage(attack);
    }

    public void ApplyExperienceAdded(int experience)
    {
        healthComponent.SetExperienceAddedOnDeath(experience);
    }

    public void Stun(float duration)
    {
        if (boidManager != null && myIndex >= 0)
        {
            boidManager.StunBoid(myIndex, duration);
        }
    }

    public void Slow(float slowMultiplier, float duration)
    {
        if (boidManager != null && myIndex >= 0)
        {
            boidManager.SlowBoid(myIndex, slowMultiplier, duration);
        }
    }

    public void ApplyPowerUp()
    {
        CacheOriginalVisualScale();
        CancelInvoke(nameof(StopPulseAndRevert));

        if (powerUpActive)
        {
            StopPulseAndRevert();
        }
        else
        {
            KillPulseTween();
        }

        healthComponent.MultiplyHealth(powerUpMultiplier);
        collisionAttack.MultiplyAttackDamage(powerUpMultiplier);
        powerUpActive = true;

        Transform trans = GetVisualTransform();
        currentOriginalScale = hasOriginalVisualScale ? originalVisualScale : trans.localScale;
        Vector3 pulsedScale = currentOriginalScale * pulseMultiplier;
        pulseTween = trans.DOScale(pulsedScale, 0.1f)
                         .SetEase(Ease.OutQuad)
                         .SetLoops(-1, LoopType.Yoyo);

        Invoke(nameof(StopPulseAndRevert), 4.9f);
    }

    private void StopPulseAndRevert()
    {
        KillPulseTween();

        Transform trans = GetVisualTransform();
        if (trans != null)
            trans.localScale = currentOriginalScale;

        if (!powerUpActive)
            return;

        healthComponent.DivideHealth(powerUpMultiplier);
        collisionAttack.DivideAttackDamage(powerUpMultiplier);
        powerUpActive = false;
    }

    public void PrepareForSpawn()
    {
        ResetForPool();
        healthComponent.ResetDeathState();
    }

    public void ResetForPool()
    {
        CacheOriginalVisualScale();
        CancelInvoke(nameof(StopPulseAndRevert));
        KillPulseTween();

        if (powerUpActive)
        {
            healthComponent.DivideHealth(powerUpMultiplier);
            collisionAttack.DivideAttackDamage(powerUpMultiplier);
            powerUpActive = false;
        }

        healthComponent.ResetForPool();
        if (boidManager != null && myIndex >= 0)
        {
            boidManager.ClearBoidStun(myIndex);
            boidManager.ClearBoidSlow(myIndex);
        }

        Transform trans = GetVisualTransform();
        if (trans != null && hasOriginalVisualScale)
            trans.localScale = originalVisualScale;
    }

    public void Die()
    {
        if (boidManager != null && myIndex >= 0)
        {
            boidManager.ReturnBoidToPool(myIndex);
        }

        gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        if (boidManager != null && myIndex >= 0)
        {
            boidManager.ReturnBoidToPool(myIndex);
        }
    }

    private void KillPulseTween()
    {
        if (pulseTween != null && pulseTween.IsActive())
            pulseTween.Kill();

        pulseTween = null;
    }

    private void CacheOriginalVisualScale()
    {
        if (hasOriginalVisualScale)
            return;

        Transform trans = GetVisualTransform();
        if (trans == null)
            return;

        originalVisualScale = trans.localScale;
        currentOriginalScale = originalVisualScale;
        hasOriginalVisualScale = true;
    }

    private Transform GetVisualTransform()
    {
        return meshRenderer != null ? meshRenderer.transform : transform;
    }
}
