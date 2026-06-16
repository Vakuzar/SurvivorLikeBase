using System;
using UnityEngine;
using UnityEngine.Events;

public class StaminaDropsBehaviour : MonoBehaviour
{
    public float value = 5f;                    // (kept for compatibility, but no longer used for partial restore)
    [SerializeField] float rotationSpeed = 120f;

    [Header("Stamina System")]
    [SerializeField] FloatVariable deplatedStamina;
    [SerializeField] FloatVariable staminaMultiplier;   // still available if you want future multipliers

    [Header("Player Reference")]
    [SerializeField] GameobjectVariable playerGameObjectVariable;

    [Header("Magnet & Collection")]
    [SerializeField] IntGameStat magnetDistance;
    [SerializeField] float magnetSpeed = 5f;
    [SerializeField] float collectionDistance = 1f;

    [Header("Events")]
    [SerializeField] GameEvent onStaminaCollected;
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
        transform.Rotate(rotationSpeed * Time.deltaTime * Vector3.up, Space.World);

        if (playerGameObjectVariable == null || playerGameObjectVariable.Value == null)
            return;

        float distanceToPlayer = Vector3.Distance(transform.position, playerGameObjectVariable.Value.transform.position);

        if (!_collected && distanceToPlayer < magnetDistance.Evaluate())
        {
            _isMagnetActive = true;
        }

        MoveTowardsPlayer();

        if (!_collected && distanceToPlayer < collectionDistance)
        {
            CollectStamina();
        }
    }

    void MoveTowardsPlayer()
    {
        if (!_isMagnetActive || _collected || playerGameObjectVariable?.Value == null)
            return;

        Vector3 directionToPlayer = (playerGameObjectVariable.Value.transform.position - transform.position).normalized;
        transform.position += Time.deltaTime * magnetSpeed * rotationSpeed * directionToPlayer;
    }

    void CollectStamina()
    {
        if (_collected) return;

        _collected = true;

        // === FULL RESTORE ===
        if (deplatedStamina != null)
        {
            deplatedStamina.Value = 0f;   // Instantly sets stamina to full
        }

        gameObject.SetActive(false);

        onStaminaCollected?.Raise();
        onCollectedUnityEvent?.Invoke();
    }
}