using System;
using Unity.VisualScripting;
using UnityEngine;

public class HealthDropBehaviour : MonoBehaviour
{
    public int value = 10;      
    [SerializeField] float rotationSpeed = 120f;   
    [SerializeField] IntVariable playerHealth;
    [SerializeField] GameobjectVariable playerGameObjectVariable;
    [SerializeField] IntGameStat magnetDistance; 
    [SerializeField] float magnetSpeed = 5f; 
    [SerializeField] float collectionDistance = 1f;
    
    [SerializeField] IntVariable healthPickupAmount;
    [SerializeField] GameEvent onHealthCollected;
    
    private bool _collected;
    private bool _isMagnetActive;
    
    public void Initialize()
    {
        _collected = false; 
        _isMagnetActive = false; 
    }
    
    void Update()
    {
        // Rotate the health drop
        transform.Rotate(rotationSpeed * Time.deltaTime * Vector3.up, Space.World);
        
        // Check distance to player
        float distanceToPlayer = Vector3.Distance(transform.position, playerGameObjectVariable.Value.transform.position);
        
        // Check for magnet activation
        if (!_collected && distanceToPlayer < magnetDistance.Evaluate())
        {
            _isMagnetActive = true;
        }
        
        // Move towards player if magnet is active
        MoveTowardsPlayer();
        
        // Check for collection
        if (!_collected && distanceToPlayer < collectionDistance)
        {
            CollectHealth();
        }
    }
    
    void MoveTowardsPlayer()
    {
        if (!_isMagnetActive || _collected)
            return;
        
        Vector3 directionToPlayer = (playerGameObjectVariable.Value.transform.position - transform.position).normalized;
        transform.position += Time.deltaTime * magnetSpeed * rotationSpeed * directionToPlayer;
    }

    void CollectHealth()
    {
        if (_collected) return;
        
        _collected = true;
        playerHealth.Value += value;
        gameObject.SetActive(false);
        healthPickupAmount.Value = value;
        onHealthCollected.Raise();
    }

    
    void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.CompareTag("Enemy"))
        {
            gameObject.SetActive(false);
        }
    }
}