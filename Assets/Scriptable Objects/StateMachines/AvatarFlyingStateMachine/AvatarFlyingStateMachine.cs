// AvatarFlyingStateMachine.cs
using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class AvatarFlyingStateMachine : MonoBehaviour
{
    [Header("Core")]
    public Rigidbody rb;
    public BoolVariable isEnabled;

    [Header("Input Settings")]
    [SerializeField] private string movementName;
    public InputAction movementAction;

    [Header("Screen Center & Mouse Constraints")]
    public Vector2 _screenCenter;
    [SerializeField, Range(0.1f, 1f)] private float usableScreenFraction = 0.7f; // central 70% width & height
    [SerializeField] private bool confineCursorToCustomArea = true; // enable physical confinement
    [SerializeField, Range(0f, 20f)] private float edgeBufferPixels = 8f; // reduces jitter at edges

    [Header("Variable Turn Sharpness")]
    [SerializeField, Range(0.1f, 3f)] private float minTurnMultiplierAtCenter = 0.5f; // slower near center
    [SerializeField, Range(1f, 5f)] private float maxTurnMultiplierAtEdge = 2.5f;    // sharper at edges
    [SerializeField, Range(0.1f, 4f)] private float sharpnessCurvePower = 1.5f;      // >1 = sharper ramp-up near edges

    private Vector2 minScreenCorner;
    private Vector2 maxScreenCorner;
    private Vector2 allowedCenter;
    private float halfUsableWidth;
    private float halfUsableHeight;

    [Header("Art Handler")]
    public GameObject followingGameArt;

    [Header("Flight Settings")]
    public FloatVariable fallAcceleration;
    public float maxFallMomentumSpeed = 20f;
    public float fallAccelerationBuildRate = 0.35f;
    public float fallAccelerationSpendRate = 0.18f;
    [Range(0f, 1f)] public float fallAccelerationInputThreshold = 0.1f;
    public IntGameStat speedGameStat;
    public FloatGameStat avatarMaxStamina;
    public FloatVariable deplatedStamina;
    public BoolVariable staminaDepleted;
    public FloatGameStat boostGameStat;
    public BoolVariable isBoosting;

    public Vector3 flightRotationOffset = new Vector3(0f, 0f, 0f);
    public float strafeSpeed = 10f;
    public float sensitivity = 2f;

    [Header("Collision Avoidance")]
    public float breakDistance = 10f;
    public float stopDistance = 1.25f;
    public LayerMask groundLayer;

    [Header("Crash Handling")]
    public ScriptableHealthComponent playerHealth;
    public float collisionProbeRadius = 0.6f;
    public float collisionSkinWidth = 0.25f;
    [Range(0f, 1f)] public float slideMomentumRetention = 0.9f;
    [Range(0f, 1f)] public float headOnMomentumRetention = 0.15f;
    public float wallSlideNormalPush = 0.75f;
    public int maxCrashDamage = 15;
    public float minCrashDamageSpeed = 18f;
    public float fullCrashDamageSpeed = 80f;
    [Range(0f, 1f)] public float glancingCrashDamageMultiplier = 0.35f;
    public float crashDamageCooldown = 0.75f;

    [Header("Smoothing")]
    public IntGameStat accelerationGameStat;
    public IntGameStat agilityGameStat;

    public float rotationAcceleration = 10f;
    public BoolVariable accelerateVariable;

    [Header("Animation")]
    public BoolVariable isFlyingVariable;

    [Header("States")]
    public AvatarFlyingBaseState currentState;
    public AvatarFlyingFlyingState flyingState = new AvatarFlyingFlyingState();

    private Transform _originalArtParent;

    [Header("Debug Visualization")]
    public bool showForwardBlockGizmos = true;

    void Awake()
    {
        movementAction = InputSystem.actions.FindAction(movementName);
        UpdateScreenCenterAndBounds();

        if (followingGameArt != null)
        {
            _originalArtParent = followingGameArt.transform.parent;
        }
    }

    void OnEnable()
    {
        if (movementAction != null && !movementAction.enabled)
        {
            movementAction.Enable();
        }

        if (followingGameArt != null)
        {
            followingGameArt.transform.SetParent(transform, worldPositionStays: false);
            followingGameArt.transform.localPosition = Vector3.zero;
            followingGameArt.transform.localRotation = Quaternion.identity;
        }

        Cursor.visible = true;
    }

    void OnDisable()
    {
        if (movementAction != null && movementAction.enabled)
        {
            movementAction.Disable();
        }

        if (followingGameArt != null)
        {
            followingGameArt.transform.SetParent(_originalArtParent, worldPositionStays: true);
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (fallAcceleration != null) fallAcceleration.Value = 0f;
    }

    void Start()
    {
        currentState = flyingState;
        currentState.EnterState(this);

        if (isEnabled != null) isEnabled.Value = true;
        if (isFlyingVariable != null) isFlyingVariable.Value = true;

        // Start cursor at center when flying begins
        if (confineCursorToCustomArea && Application.isFocused)
        {
            Mouse.current.WarpCursorPosition(_screenCenter);
        }
    }

    void Update()
    {
        UpdateScreenCenterAndBounds();

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.Confined; // safety net (whole window)

        // Confine cursor to the usable central area
        if (confineCursorToCustomArea && Application.isFocused)
        {
            Vector2 currentMousePos = Mouse.current.position.ReadValue();

            bool isOutsideBuffer =
                currentMousePos.x < minScreenCorner.x - edgeBufferPixels ||
                currentMousePos.x > maxScreenCorner.x + edgeBufferPixels ||
                currentMousePos.y < minScreenCorner.y - edgeBufferPixels ||
                currentMousePos.y > maxScreenCorner.y + edgeBufferPixels;

            if (isOutsideBuffer)
            {
                Vector2 clamped = new Vector2(
                    Mathf.Clamp(currentMousePos.x, minScreenCorner.x, maxScreenCorner.x),
                    Mathf.Clamp(currentMousePos.y, minScreenCorner.y, maxScreenCorner.y)
                );

                Mouse.current.WarpCursorPosition(clamped);
            }
        }

        currentState.UpdateState(this);
    }

    private void UpdateScreenCenterAndBounds()
    {
        _screenCenter = new Vector2(Screen.width / 2f, Screen.height / 2f);

        halfUsableWidth  = Screen.width  * usableScreenFraction * 0.5f;
        halfUsableHeight = Screen.height * usableScreenFraction * 0.5f;

        minScreenCorner = _screenCenter - new Vector2(halfUsableWidth, halfUsableHeight);
        maxScreenCorner = _screenCenter + new Vector2(halfUsableWidth, halfUsableHeight);

        allowedCenter = _screenCenter;
    }

    void FixedUpdate()
    {
        currentState.FixedUpdateState(this);
    }

    public void ChangeState(AvatarFlyingBaseState newState)
    {
        currentState.ExitState(this);
        currentState = newState;
        currentState.EnterState(this);
    }

    /// <summary>
    /// Returns turn multiplier based on mouse distance from center.
    /// Uses max-norm (Chebyshev) so all edges (top/bottom/left/right) give the same max value,
    /// even on non-square screens.
    /// </summary>
    public float GetTurnMultiplier()
    {
        if (!Application.isFocused) return 1f;

        Vector2 mousePos = Mouse.current.position.ReadValue();

        // Normalized distance (0..1) in each axis
        float horizontalNorm = Mathf.Abs(mousePos.x - allowedCenter.x) / halfUsableWidth;
        float verticalNorm   = Mathf.Abs(mousePos.y - allowedCenter.y) / halfUsableHeight;

        // Max of the two axes — gives 1.0 at any edge/corner of the rectangle
        float intensity = Mathf.Clamp01(Mathf.Max(horizontalNorm, verticalNorm));

        // Apply curve (optional: makes transition sharper near edges)
        float curved = Mathf.Pow(intensity, sharpnessCurvePower);

        return Mathf.Lerp(minTurnMultiplierAtCenter, maxTurnMultiplierAtEdge, curved);
    }

    public bool IsMouseInAllowedArea()
    {
        Vector2 pos = Mouse.current.position.ReadValue();
        return pos.x >= minScreenCorner.x && pos.x <= maxScreenCorner.x &&
               pos.y >= minScreenCorner.y && pos.y <= maxScreenCorner.y;
    }
    
    public void SetStaminaDepleted(bool depleted)
    {
        staminaDepleted.Value = depleted;
    }

    private void OnDrawGizmosSelected()
    {
        if (!showForwardBlockGizmos) return;

        float maxDist = Mathf.Max(0.01f, breakDistance);
        float minDist = Mathf.Clamp(stopDistance, 0.01f, maxDist - 0.01f);
        float probeRadius = Mathf.Max(0.01f, collisionProbeRadius);

        Vector3 origin = transform.position;
        Vector3 dir = (transform.rotation * Quaternion.Euler(flightRotationOffset)) * Vector3.forward;

        Gizmos.color = new Color(1f, 1f, 1f, 0.15f);
        Gizmos.DrawLine(origin, origin + dir * maxDist);
        Gizmos.DrawWireSphere(origin + dir * maxDist, probeRadius);

        Gizmos.color = new Color(1f, 1f, 1f, 0.5f);
        Gizmos.DrawWireSphere(origin + dir * minDist, probeRadius);

        Gizmos.color = new Color(1f, 1f, 1f, 0.3f);
        Gizmos.DrawWireSphere(origin, probeRadius);

        if (Physics.SphereCast(origin, probeRadius, dir, out RaycastHit hit, maxDist, groundLayer, QueryTriggerInteraction.Ignore))
        {
            Gizmos.color = new Color(1f, 1f, 1f, 1f);
            Gizmos.DrawWireSphere(hit.point, probeRadius * 0.5f);
            Gizmos.DrawLine(origin, hit.point);
        }
    }
}
