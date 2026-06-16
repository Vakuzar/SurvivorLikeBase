using System;
using UnityEngine;
using UnityEngine.Animations.Rigging;

public class DragonAnimationController : MonoBehaviour
{
    [SerializeField] Animator animator;
    [SerializeField] RigBuilder rigBuilder;
    
    [SerializeField] BoolVariable isStarted;
    [SerializeField] BoolVariable isFlyingVariable;
    [SerializeField] BoolVariable isBoostingVariable;


    private void Start()
    {
        //set isFlying to false at start
        isFlyingVariable.Value = false;
    }

    // Update is called once per frame
    void Update()
    {
        animator.SetBool("isFlying", isFlyingVariable.Value);

        // === SMOOTHED SPEED TRANSITION (fixes choppiness) ===
        float targetSpeed = isBoostingVariable.Value ? 3f : 1f;
        float currentSpeed = animator.GetFloat("FlightSpeed");
    
        // Lerp toward target speed (adjust the 10f to make it faster/slower)
        float smoothedSpeed = Mathf.Lerp(currentSpeed, targetSpeed, Time.deltaTime * 10f);
        animator.SetFloat("FlightSpeed", smoothedSpeed);
        // =====================================================

        if (rigBuilder == null) return;

        rigBuilder.layers[0].active = !isFlyingVariable.Value;
        rigBuilder.layers[1].active = isStarted.Value;
    }
}
