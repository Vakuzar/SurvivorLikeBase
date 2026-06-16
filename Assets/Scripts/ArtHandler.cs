using UnityEngine;
using DG.Tweening; // Import DOTween namespace

public class ArtHandler : MonoBehaviour
{
    [SerializeField] private GameObject followingGameArt;
    [SerializeField] private float moveDuration = 0.3f; // Duration for position animation
    [SerializeField] private float rotationDuration = 0.3f; // Duration for rotation animation
    [SerializeField] private Vector3 offset = Vector3.zero;
    [SerializeField] private Ease moveEase = Ease.OutQuad; // Easing for position
    [SerializeField] private Ease rotationEase = Ease.OutQuad; // Easing for rotation

    private Tween positionTween;
    private Tween rotationTween;

    private void Update()
    {
        if (followingGameArt != null)
        {
            // Target position with offset
            Vector3 targetPosition = transform.position + offset;

            // Kill existing position tween if it exists to avoid conflicts
            if (positionTween != null && positionTween.IsActive())
                positionTween.Kill();

            // Create a new DOTween animation for position
            positionTween = followingGameArt.transform.DOMove(targetPosition, moveDuration)
                .SetEase(moveEase)
                .SetUpdate(UpdateType.Normal, true); // Ignore time scale if needed

            // Target rotation
            Quaternion targetRotation = transform.rotation;

            // Kill existing rotation tween if it exists
            if (rotationTween != null && rotationTween.IsActive())
                rotationTween.Kill();

            // Create a new DOTween animation for rotation
            rotationTween = followingGameArt.transform.DORotateQuaternion(targetRotation, rotationDuration)
                .SetEase(rotationEase)
                .SetUpdate(UpdateType.Normal, true); // Ignore time scale if needed
        }
    }

    private void OnDisable()
    {
        // Clean up tweens when the object is disabled to prevent memory leaks
        positionTween?.Kill();
        rotationTween?.Kill();
    }
}