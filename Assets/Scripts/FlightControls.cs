using UnityEngine;
using UnityEngine.InputSystem;

public class FlightControls : MonoBehaviour
{
    [SerializeField] private Rigidbody rb;
    [SerializeField] private IntGameStat speedGameStat;
    [SerializeField] private FloatGameStat avatarMaxStamina;
    [SerializeField] private FloatVariable deplatedStamina;
    [SerializeField] private BoolVariable staminaDepleted;
    [SerializeField] private FloatGameStat boostGameStat;
    [SerializeField] private BoolVariable isBoosting;
    
    
    [SerializeField] private float strafeSpeed = 10f;
    [SerializeField] private float sensitivity = 2f;

    [Header("Smoothing")]
    [SerializeField] private IntGameStat accelerationGameStat;
    [SerializeField] private IntGameStat agilityGameStat;
   
    [SerializeField] private float rotationAcceleration = 10f;

    [Header("Input Settings")]
    [SerializeField] private BoolVariable accelerateVariable;
    [SerializeField] private string movementName;

    private InputAction _movementAction;

    [SerializeField] private BoolVariable takeOffVariable;

    private float _pitch;
    private float _yaw;
    private float _currentPitch;
    private float _currentYaw;
    

    private Vector3 _currentVelocity;

    private Vector2 _screenCenter;

    void Awake()
    {
        _movementAction = InputSystem.actions.FindAction(movementName);
        _screenCenter = new Vector2(Screen.width / 2f, Screen.height / 2f);
        
        deplatedStamina.Value = 0;
    }

    public void SetHasTakenOff(bool value)
    {
        _yaw = transform.eulerAngles.y;
        _pitch = transform.eulerAngles.x;
        _currentYaw = _yaw;
        _currentPitch = _pitch;
    }

    private void Update()
    {
        if (!takeOffVariable.Value)
            return;

        HandleMouseInput();
    }

    private void FixedUpdate()
    {
        if (!takeOffVariable.Value)
            return;

        ApplyMovement();
        ApplyRotation();
    }

    private void HandleMouseInput()
    {
        Vector2 cursorPos = Mouse.current.position.ReadValue();
        Vector2 offset = (cursorPos - _screenCenter) / _screenCenter; // normalize to -1 to 1
        offset = Vector2.ClampMagnitude(offset, 1f);

        _yaw += offset.x * sensitivity * Time.deltaTime;
        _pitch -= offset.y * sensitivity * Time.deltaTime;
        _pitch = Mathf.Clamp(_pitch, -89f, 89f);
    }

    private void ApplyRotation()
    {
        _currentYaw = Mathf.LerpAngle(_currentYaw, _yaw, rotationAcceleration * Time.fixedDeltaTime);
        _currentPitch = Mathf.LerpAngle(_currentPitch, _pitch, rotationAcceleration * Time.fixedDeltaTime);
        Quaternion targetRotation = Quaternion.Euler(_currentPitch, _currentYaw, 0f);
        rb.rotation = Quaternion.Slerp(rb.rotation, targetRotation, agilityGameStat.Evaluate() * Time.fixedDeltaTime);
        
    }

    private void ApplyMovement()
    {
        Vector2 input = _movementAction.ReadValue<Vector2>();
        Vector3 desiredVelocity = (input.y * speedGameStat.Evaluate() * transform.forward) + ( input.x * strafeSpeed * transform.right);
        
        float maxStamina = avatarMaxStamina.Evaluate();
        float currentStamina = maxStamina + deplatedStamina.Value;

        if (currentStamina > 0 && !staminaDepleted.Value)
        {
            if (accelerateVariable.Value)
            {
                isBoosting.Value = true;
                deplatedStamina.Value -= Time.fixedDeltaTime * 0.5f; // Decrease deplatedStamina (into negatives) when accelerating
                desiredVelocity *= boostGameStat.Evaluate(); // Increase speed when accelerating 

                // Recalculate current after decrease to check if we need to lock
                currentStamina = maxStamina + deplatedStamina.Value;
                if (currentStamina <= 0)
                {
                    staminaDepleted.Value = true;
                }
            }
            else
            {
                isBoosting.Value = false;
                deplatedStamina.Value += Time.fixedDeltaTime * 0.2f; // Regenerate deplatedStamina towards 0 when not accelerating
                if (deplatedStamina.Value > 0)
                {
                    deplatedStamina.Value = 0; // Ensure deplatedStamina does not exceed 0
                }
            }
            
        }
        else
        {
            isBoosting.Value = false;
            staminaDepleted.Value = true;
            deplatedStamina.Value += Time.fixedDeltaTime * 0.2f; // Regenerate deplatedStamina towards 0

            if (deplatedStamina.Value >= 0)
            {
                staminaDepleted.Value = false; // Reset stamina depletion when deplatedStamina is back to 0
                deplatedStamina.Value = 0; // Ensure deplatedStamina does not exceed 0
            }
        }

        _currentVelocity = Vector3.Lerp(_currentVelocity, desiredVelocity, accelerationGameStat.Evaluate() * Time.fixedDeltaTime);
        rb.linearVelocity = _currentVelocity;
    }
    
  
}