using UnityEngine;
using UnityEngine.Events;

public class CollisionAttack : MonoBehaviour
{
    [SerializeField] private LayerMask targetLayerMask;
    [SerializeField] private int attackDamage = 1; // Damage to apply on collision
    [SerializeField] private int attackCooldown = 1; // Cooldown time in seconds
    [SerializeField] private UnityEvent onHit; // Event to trigger on hit

    private bool _hasCollided;
    
    // check if collision with specific layer
    private void OnCollisionEnter(Collision collision)
    {
        if (((1 << collision.gameObject.layer) & targetLayerMask) != 0)
        {
            // Try to get the appropriate health component (GetComponent is lightweight and only called on collision enter)
            ScriptableHealthComponent scriptableHealth = collision.gameObject.GetComponent<ScriptableHealthComponent>();
            if (scriptableHealth != null && !_hasCollided)
            {
                _hasCollided = true; // Prevent further collisions
                
                Vector3 normal = collision.contacts[0].normal;
                Vector3 hitDirection = -normal.normalized;
                
                scriptableHealth.TakeDamage(attackDamage, hitDirection);
                Invoke("ResetAttack", attackCooldown); // Reset after a short delay
                
                onHit?.Invoke(); // Trigger the hit event if assigned
                return; // Early exit to avoid second GetComponent
            }
            
            FriendlyHealthComponent friendlyHealth = collision.gameObject.GetComponent<FriendlyHealthComponent>();
            if (friendlyHealth != null && !_hasCollided)
            {
                _hasCollided = true; // Prevent further collisions
                
                Vector3 normal = collision.contacts[0].normal;
                Vector3 hitDirection = -normal.normalized;
                
                friendlyHealth.TakeDamage(attackDamage, hitDirection);
                Invoke("ResetAttack", attackCooldown); // Reset after a short delay
                
                onHit?.Invoke(); // Trigger the hit event if assigned
            }
        }
    }
    
    private void ResetAttack()
    {
        _hasCollided = false; // Reset the collision state
    }
    
    public void SetAttackDamage(int damage)
    {
        attackDamage = damage;
    }
    
    public void MultiplyAttackDamage(float multiplier)
    {
        attackDamage = Mathf.RoundToInt(attackDamage * multiplier);
    }
    
    public void DivideAttackDamage(float divisor)
    {
        attackDamage = Mathf.RoundToInt(attackDamage / divisor);
    }
}