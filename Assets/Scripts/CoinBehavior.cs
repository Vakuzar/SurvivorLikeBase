using System;
using UnityEngine;
using UnityEngine.Events;

public class CoinBehavior : MonoBehaviour
{
    public int value = 1;      
    [SerializeField] float rotationSpeed = 120f;   
    [SerializeField] IntVariable playerCoins;
    [SerializeField] FloatVariable coinMultiplier;
    [SerializeField] GameobjectVariable playerGameObjectVariable;
    [SerializeField] IntGameStat magnetDistance; 
    [SerializeField] float magnetSpeed = 5f; 
    [SerializeField] float collectionDistance = 1f;
    
    [SerializeField] IntVariable coinPickupAmount;
    [SerializeField] GameEvent onCoinCollected;
    [SerializeField] UnityEvent onCollectedUnityEvent;
    
    private bool _collected;
    private bool _isMagnetActive;
    
    public void Initialize()
    {
        _collected = false; 
        _isMagnetActive = false; 
    }
    
    void Update()
    {
        // Rotate the coin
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
            CollectCoin();
        }
    }
    
    void MoveTowardsPlayer()
    {
        if (!_isMagnetActive || _collected)
            return;
        
        Vector3 directionToPlayer = (playerGameObjectVariable.Value.transform.position - transform.position).normalized;
        transform.position += Time.deltaTime * magnetSpeed * rotationSpeed * directionToPlayer; // Restored original movement calculation
    }

    void CollectCoin()
    {
        if (_collected) return;
        
        _collected = true;
        playerCoins.Value += (int)(value * coinMultiplier.Value);
        gameObject.SetActive(false);
        coinPickupAmount.Value = (int)(value * coinMultiplier.Value);
        onCoinCollected.Raise();
        onCollectedUnityEvent.Invoke();
    }
}