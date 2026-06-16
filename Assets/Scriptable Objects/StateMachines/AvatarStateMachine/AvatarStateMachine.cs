using System;
using System.Drawing;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;

public class AvatarStateMachine : MonoBehaviour
{
    [Header("Core")]
    public Rigidbody rb;
    public float walkSpeed = 5f;
    public BoolVariable isEnabled;

    [Header("Input Settings")]
    [SerializeField] private string movementName;
    [SerializeField] private string lookName;
    [SerializeField] private string sprintName;
    [SerializeField] private string takeoffName;
    public InputAction movementAction;
    public InputAction lookAction;
    public InputAction sprintAction;
    public InputAction takeoffAction;

    
    [Header("Art Handler")]
    public GameObject followingGameArt;
    public float moveDuration = 0.3f; // Duration for position animation
    public float rotationDuration = 0.3f; // Duration for rotation animation
    public Vector3 artOffset = Vector3.zero;
    public Ease moveEase = Ease.OutQuad; // Easing for position
    public Ease rotationEase = Ease.OutQuad; // Easing for rotation
    public Transform originalArtParent;


    [Header("Movement Settings")]
    public float rotationSpeedX = 5f;
    public float rotationSpeedY = 5f;
    public float sprintMultiplier = 1.5f;
    public float rotationDamping = 5f;
    
    [Header("Screen Center")]
    public Vector2 _screenCenter;

    [Header("Targets (raycast sources)")]
    public GameObject topRightTarget;
    public GameObject topLeftTarget;
    public GameObject bottomRightTarget;
    public GameObject bottomLeftTarget;

    [Header("Raycast results (Transforms only)")]
    public Transform topRightRaycastResults;
    public Transform topLeftRaycastResults;
    public Transform bottomRightRaycastResults;
    public Transform bottomLeftRaycastResults;

    [Header("Target settings")]
    public float targetHeight = 2f;
    public float targetSize = 1f;
    public LayerMask groundLayer;

    [Header("IK Targets")]
    public Transform topRightIKTarget;
    public Transform topLeftIKTarget;
    public Transform bottomRightIKTarget;
    public Transform bottomLeftIKTarget;

    [Header("Common target settings (IK)")]
    public Vector3 offset = new Vector3(0f, 0.1f, 0f);
    public Ease stepEase = Ease.OutSine;

    [Header("Per-group step settings")]
    public StepSettings frontSettings = new StepSettings(3f, 3f, 0.3f);
    public StepSettings backSettings = new StepSettings(3f, 3f, 0.3f);

    [Header("Body Height (uses IK targets)")]
    public float heightOffset = 2f;
    public float heightDamping = 5f;
    
    
    [Header("Takeoff Settings")]
    public float takeoffHeight = 10f;
    public float takeoffDuration = 2f;
    public Ease takeoffEase = Ease.OutBack;
    
    [Header("Flight Settings")]
    
    public IntGameStat speedGameStat;
    public FloatGameStat avatarMaxStamina;
    public FloatVariable deplatedStamina;
    public BoolVariable staminaDepleted;
    public FloatGameStat boostGameStat;
    public BoolVariable isBoosting;
    
    public Vector3 flightRotationOffset = new Vector3(0f, 0f, 0f);
    public float strafeSpeed = 10f;
    public float sensitivity = 2f;
    
    [Header("Crash Landing Settings")]
    public float breakDistance = 10f;
    public float crashLandDistance = 5;
    public RaycastHit crashLandingHitPoint;
    public float crashLandingSpeed = 2f;

    [Header("Smoothing")]
    public IntGameStat accelerationGameStat;
    public IntGameStat agilityGameStat;
   
    public float rotationAcceleration = 10f;
    public BoolVariable accelerateVariable;
    
    [Header("Animation")]
    public BoolVariable isFlyingVariable;


    [Header("States")]
    public AvatarBaseState currentState;
    public AvatarWalkingState walkingState = new AvatarWalkingState();
    public AvatarTakeOffState takeOffState = new AvatarTakeOffState();
    public AvatarFlyingState flyingState = new AvatarFlyingState();
    public AvatarLandingState landingState = new AvatarLandingState();
    public AvatarCrashLandingState crashLandingState = new AvatarCrashLandingState();

    void Awake()
    {
        movementAction = InputSystem.actions.FindAction(movementName);
        lookAction = InputSystem.actions.FindAction(lookName);
        sprintAction = InputSystem.actions.FindAction(sprintName);
        takeoffAction = InputSystem.actions.FindAction(takeoffName);
        _screenCenter = new Vector2(Screen.width / 2f, Screen.height / 2f);

        originalArtParent = followingGameArt.transform.parent;
        
        frontSettings.EnsureValid();
        backSettings.EnsureValid();
    }

    void Start()
    {
        currentState = walkingState;
        currentState.EnterState(this);
        isEnabled.Value = true;
    }

    void FixedUpdate()
    {
        currentState.FixedUpdateState(this);
    }

    void Update()
    {
        currentState.UpdateState(this);
    }

    public void ChangeState(AvatarBaseState newState)
    {
        currentState.ExitState(this);
        currentState = newState;
        currentState.EnterState(this);
    }

    [Serializable]
    public struct StepSettings
    {
        public float maxDistance;
        public float stepHeight;
        public float stepDuration;

        public StepSettings(float maxDistance, float stepHeight, float stepDuration)
        {
            this.maxDistance = maxDistance;
            this.stepHeight = stepHeight;
            this.stepDuration = stepDuration;
        }

        public void EnsureValid()
        {
            if (maxDistance < 0f) maxDistance = 0f;
            if (stepHeight < 0f) stepHeight = 0f;
            if (stepDuration <= 0f) stepDuration = 0.0001f;
        }
    }
}
