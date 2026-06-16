using UnityEngine;
using DG.Tweening;

public class Spike : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform visualRoot;
    [SerializeField] private Renderer[] spikeRenderers;

    [Header("Movement")]
    [SerializeField] private float speed = 21f;

    [Header("Embedding")]
    [SerializeField] private float halfEmbed = 0.5f;
    [SerializeField] private LayerMask embedMask;

    [Header("Grow Animation")]
    [SerializeField] private float growTime = 0.35f;
    [SerializeField] private Ease growEase = Ease.OutBack;

    [Header("Homing")]
    [SerializeField] private bool useHoming = false;
    [SerializeField] private float homingTurnSpeed = 360f; // degrees per second

    [Header("Runtime")]
    [SerializeField] private bool isShot;
    [SerializeField] private bool isEmbedded;
    [SerializeField] private Vector3 initialScale;
    [SerializeField] private bool isHomingActive;

    private SpikeShooter shooter;
    private Tween growTween;

    public bool IsShot => isShot;
    public float HalfEmbed => halfEmbed;

    public void Initialize(SpikeShooter shooterRef)
    {
        shooter = shooterRef;

        if (visualRoot == null)
        {
            visualRoot = transform;
        }

        if (spikeRenderers == null || spikeRenderers.Length == 0)
        {
            spikeRenderers = GetComponentsInChildren<Renderer>(true);
        }

        initialScale = visualRoot.localScale;

        isShot = false;
        isEmbedded = false;
        isHomingActive = false;

        SetVisible(true);
    }

    public void Shoot()
    {
        if (isShot)
        {
            return;
        }

        isShot = true;
        isEmbedded = false;

        transform.SetParent(null, true);

        if (useHoming)
        {
            isHomingActive = true;
        }
    }

    public void ResetState()
    {
        isShot = false;
        isEmbedded = false;
        isHomingActive = false;
    }

    public void OnPlacedOnShooter()
    {
        isShot = false;
        isEmbedded = false;
        isHomingActive = false;

        growTween?.Kill();

        visualRoot.localScale = Vector3.zero;
        SetVisible(true);

        growTween = visualRoot
            .DOScale(initialScale, growTime)
            .SetEase(growEase);
    }

    private void Update()
    {
        if (!isShot || isEmbedded)
        {
            return;
        }

        if (useHoming && isHomingActive && shooter != null)
        {
            Transform targetTransform = shooter.CurrentTargetTransform;
            if (targetTransform != null)
            {
                Transform tr = transform;
                Vector3 toTarget = targetTransform.position - tr.position;

                if (toTarget.sqrMagnitude > 0.01f)
                {
                    Vector3 currentDir = tr.up;
                    Vector3 desiredDir = toTarget.normalized;
                    Vector3 newDir = Vector3.RotateTowards(
                        currentDir,
                        desiredDir,
                        homingTurnSpeed * Mathf.Deg2Rad * Time.deltaTime,
                        0f
                    );

                    if (newDir.sqrMagnitude > 0f)
                    {
                        tr.rotation = Quaternion.FromToRotation(Vector3.up, newDir);
                    }
                }
            }
        }

        transform.Translate(Vector3.up * speed * Time.deltaTime, Space.Self);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!isShot || isEmbedded)
        {
            return;
        }

        if (isHomingActive)
        {
            isHomingActive = false;
        }

        if ((embedMask.value & (1 << collision.gameObject.layer)) == 0)
        {
            return;
        }

        if (shooter != null &&
            (collision.transform == shooter.transform || collision.transform.IsChildOf(shooter.transform)))
        {
            return;
        }

        if (collision.contactCount == 0)
        {
            return;
        }

        ContactPoint contact = collision.GetContact(0);
        Vector3 hitPoint = contact.point;
        Vector3 normal = contact.normal;

        Collider hitCollider = contact.otherCollider != null
            ? contact.otherCollider
            : collision.collider;

        EmbedAt(hitPoint, normal, hitCollider);
    }

    private void EmbedAt(Vector3 hitPoint, Vector3 normal, Collider hitCollider)
    {
        Transform tr = transform;

        Vector3 stickPos = hitPoint - normal * halfEmbed;
        tr.position = stickPos;

        if (hitCollider != null)
        {
            tr.SetParent(hitCollider.transform, true);
        }

        isShot = false;
        isEmbedded = true;
        isHomingActive = false;
    }

    private void SetVisible(bool visible)
    {
        if (spikeRenderers == null)
        {
            return;
        }

        for (int i = 0; i < spikeRenderers.Length; i++)
        {
            if (spikeRenderers[i] != null)
            {
                spikeRenderers[i].enabled = visible;
            }
        }
    }
}
