using UnityEngine;

public class BreathController : MonoBehaviour
{
    [SerializeField] private BoolVariable breathActive;
    [SerializeField] private IntGameStat avatarAttackPower;
    [SerializeField] private float damageRadius = 7f;
    
    [Header("Character Ability")]
    [SerializeField] private BoolVariable characterAbilityActive;
    [SerializeField] private IntVariable characterAbilityStocks;
    [SerializeField] private GameEvent onCharacterAbilityUsed;
    
    [Header("Ability Cooldown")]
    [SerializeField] private FloatVariable abilityReloadTime;        // Time between ability uses (in seconds)
    [SerializeField] private bool useReloadTimer = true;          // Toggle this if you want to disable cooldown
    
    private float abilityReloadTimer = 0f;                        // Current countdown

    [Header("References")]
    [SerializeField] private BoolVariable burnDamageActive;
    [SerializeField] private BoolVariable electricDamageActive;
    [SerializeField] private BoolVariable frostbiteDamageActive;
    [SerializeField] private GameobjectVariable breathStartingPoint;
    [SerializeField] private LineRenderer breathLineRenderer;
    [SerializeField] private Transform hitPointMarker;
    
    [Header("Settings")]
    [SerializeField] private int shootDistance = 210;
    [SerializeField] private float mouseRayMaxDistance = 1000f;
    [SerializeField] private LayerMask shootableLayers;
    [SerializeField] private LayerMask damageableLayers;
    [Header("cursor settings")]
    
    [SerializeField] private Texture2D defaultCursor;
    [SerializeField] private Texture2D lockOnCursor;

    

    private Camera aimCamera;
    private Texture2D currentCursor;
    private bool isAbilityMode => characterAbilityActive.Value;

    private void Awake()
    {
        if (breathLineRenderer != null)
        {
            breathLineRenderer.positionCount = 2;
            breathLineRenderer.enabled = false;
        }

        if (hitPointMarker != null)
        {
            hitPointMarker.gameObject.SetActive(false);
        }
        
        aimCamera = Camera.main;
        
        // Set default cursor at start
        SetBreathCursor(false);
    }

    private void CheckEnemyInRange()
    {
        if (breathStartingPoint?.Value == null || aimCamera == null)
        {
            SetBreathCursor(false);
            return;
        }

        Vector3 origin = breathStartingPoint.Value.transform.position;
        Vector3 direction = GetBreathDirection(origin);
        bool enemyInRange = Physics.SphereCast(
            origin,
            damageRadius,
            direction,
            out _,
            shootDistance,
            damageableLayers,
            QueryTriggerInteraction.Ignore);

        SetBreathCursor(enemyInRange);
    }

    private Vector3 GetBreathDirection(Vector3 origin)
    {
        Ray mouseRay = aimCamera.ScreenPointToRay(Input.mousePosition);
        Vector3 mouseTargetPoint;

        if (Physics.Raycast(mouseRay, out RaycastHit mouseHit, mouseRayMaxDistance, shootableLayers, QueryTriggerInteraction.Ignore))
        {
            mouseTargetPoint = mouseHit.point;
        }
        else
        {
            mouseTargetPoint = mouseRay.origin + mouseRay.direction * Mathf.Min(mouseRayMaxDistance, shootDistance);
        }

        Vector3 direction = (mouseTargetPoint - origin).normalized;
        return direction.sqrMagnitude > 0.0001f
            ? direction
            : breathStartingPoint.Value.transform.forward;
    }

    private void SetBreathCursor(bool lockOn)
    {
        Texture2D cursorTexture = lockOn && lockOnCursor != null
            ? lockOnCursor
            : defaultCursor;

        if (cursorTexture == null || cursorTexture == currentCursor)
        {
            return;
        }

        Cursor.SetCursor(cursorTexture, GetCursorHotspot(cursorTexture), CursorMode.Auto);
        currentCursor = cursorTexture;
    }

    private static Vector2 GetCursorHotspot(Texture2D cursorTexture)
    {
        return new Vector2(cursorTexture.width * 0.5f, cursorTexture.height * 0.5f);
    }

    private void Update()
    {
        // Update reload timer every frame
        if (abilityReloadTimer > 0f)
        {
            abilityReloadTimer -= Time.deltaTime;
        }

        // === ABILITY INPUT - Always check in Update for best responsiveness ===
        if (isAbilityMode)
        {
            if (characterAbilityStocks.Value > 0 && 
                Input.GetMouseButtonDown(0) && 
                abilityReloadTimer <= 0f)   // Check cooldown
            {
                onCharacterAbilityUsed.Raise();
                characterAbilityStocks.Value--;
                
                // Start reload timer
                if (useReloadTimer)
                {
                    abilityReloadTimer = abilityReloadTime.Value;
                }
            }
            return; // Don't do any breath logic while in ability mode
        }
    }

    private void FixedUpdate()
    {
        // If we're in ability mode, completely skip breath logic
        if (isAbilityMode)
        {
            DisableBreathVisualization();
            breathActive.Value = false;
            return;
        }
        
        CheckEnemyInRange();

        // Normal breath behavior
        ShootBreath();                    // Always update aim visualization

        if (Input.GetMouseButton(0))
        {
            CalculateDamage();
            breathActive.Value = true;
        }
        else
        {
            breathActive.Value = false;
            if (breathLineRenderer != null) 
                breathLineRenderer.enabled = false;
            
            if (hitPointMarker != null) 
                hitPointMarker.gameObject.SetActive(true);
        }
    }

    private void DisableBreathVisualization()
    {
        if (breathLineRenderer != null)
            breathLineRenderer.enabled = false;
        
        if (hitPointMarker != null)
            hitPointMarker.gameObject.SetActive(false);

        SetBreathCursor(false);
    }

    private void ShootBreath()
    {
        if (breathStartingPoint?.Value == null || aimCamera == null || breathLineRenderer == null)
            return;

        Vector3 origin = breathStartingPoint.Value.transform.position;
        Vector3 direction = GetBreathDirection(origin);

        breathLineRenderer.enabled = true;
        breathLineRenderer.SetPosition(0, origin);

        Vector3 endPoint;
        if (Physics.SphereCast(origin, damageRadius, direction, out RaycastHit hitInfo, shootDistance, shootableLayers, QueryTriggerInteraction.Ignore))
        {
            endPoint = hitInfo.point;
        }
        else
        {
            endPoint = origin + direction * shootDistance;
        }

        breathLineRenderer.SetPosition(1, endPoint);

        if (hitPointMarker != null)
        {
            hitPointMarker.position = endPoint;
            hitPointMarker.gameObject.SetActive(true);
        }
    }

    private void CalculateDamage()
    {
        if (breathStartingPoint?.Value == null) return;

        Vector3 origin = breathStartingPoint.Value.transform.position;
        Vector3 direction = (breathLineRenderer.GetPosition(1) - origin).normalized;

        if (!Physics.SphereCast(origin, damageRadius, direction, 
                out RaycastHit hitInfo, shootDistance, damageableLayers, QueryTriggerInteraction.Ignore))
        {
            return;
        }

        if (hitInfo.transform.TryGetComponent(out HealthComponent healthComponent))
        {
            var hitAmount = avatarAttackPower.Evaluate();
            healthComponent.TakeDamage(
                hitAmount,
                hitInfo.point,
                burnDamageActive != null && burnDamageActive.Value,
                Color.white,
                electricDamageActive != null && electricDamageActive.Value,
                frostbiteDamageActive != null && frostbiteDamageActive.Value);
        }
    }

    // Optional: Public method to check remaining cooldown time (useful for UI)
    public float GetAbilityReloadRemaining() => Mathf.Max(0f, abilityReloadTimer);
    
    // Optional: Reset cooldown (e.g. on respawn or power-up)
    public void ResetAbilityCooldown() => abilityReloadTimer = 0f;
}
