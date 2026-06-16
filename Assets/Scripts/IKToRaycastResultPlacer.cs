using System;
using UnityEngine;
using DG.Tweening;

public class IKToRaycastResultPlacer : MonoBehaviour
{
    [Header("Target references")]
    [Space(10)]
    [SerializeField] private Transform topRightIKTarget;
    [SerializeField] private Transform topRightRaycastResults;
    [Space(10)]
    [SerializeField] private Transform topLeftIKTarget;
    [SerializeField] private Transform topLeftRaycastResults;
    [Space(10)]
    [SerializeField] private Transform bottomRightIKTarget;
    [SerializeField] private Transform bottomRightRaycastResults;
    [Space(10)]
    [SerializeField] private Transform bottomLeftIKTarget;
    [SerializeField] private Transform bottomLeftRaycastResults;

    [Header("Common target settings")]
    [Space(10)]
    [SerializeField] private Vector3 offset = new Vector3(0f, 0.1f, 0f);
    [SerializeField] private Ease stepEase = Ease.OutSine;

    [Header("Per-group step settings")]
    [Space(10)]
    [SerializeField] private StepSettings frontSettings = new StepSettings(3f, 3f, 0.3f);
    [SerializeField] private StepSettings backSettings  = new StepSettings(3f, 3f, 0.3f);

    private StepData[] steps;
    private int currentPairIndex = 0;

    // Diagonal stepping pairs: (topRight, bottomLeft) then (topLeft, bottomRight)
    private readonly int[][] diagonalPairs = new int[][]
    {
        new int[] { 0, 3 },
        new int[] { 1, 2 }
    };

    private void Awake()
    {
        steps = new StepData[4];
        steps[0] = new StepData(topRightIKTarget,  topRightRaycastResults);
        steps[1] = new StepData(topLeftIKTarget,   topLeftRaycastResults);
        steps[2] = new StepData(bottomRightIKTarget, bottomRightRaycastResults);
        steps[3] = new StepData(bottomLeftIKTarget,  bottomLeftRaycastResults);

        // Ensure sane values at runtime (defensive)
        frontSettings.EnsureValid();
        backSettings.EnsureValid();
    }

    private void Update()
    {
        if (GetActiveStepCount() != 0)
            return;

        int[] pair = diagonalPairs[currentPairIndex];
        bool anyStepped = false;

        for (int i = 0; i < pair.Length; i++)
        {
            int legIndex = pair[i];
            StepData step = steps[legIndex];

            if (!step.canMove || step.isStepping || step.leg == null || step.visual == null)
                continue;

            StepSettings settings = GetSettingsForLeg(legIndex);
            float distance = Vector3.Distance(step.leg.position, step.visual.position + offset);

            if (distance >= settings.maxDistance)
            {
                StartStep(legIndex, settings);
                anyStepped = true;
            }
        }

        if (anyStepped)
        {
            currentPairIndex = (currentPairIndex + 1) % diagonalPairs.Length;
        }
    }

    private void StartStep(int legIndex, StepSettings settings)
    {
        StepData step = steps[legIndex];
        if (step.leg == null || step.visual == null)
            return;

        Vector3 start = step.leg.position;
        Vector3 end   = step.visual.position + offset;

        Vector3 mid = Vector3.Lerp(start, end, 0.5f);
        mid.y += settings.stepHeight;

        step.isStepping = true;
        steps[legIndex] = step;

        float halfDuration = Mathf.Max(0.0001f, settings.stepDuration * 0.5f);

        Sequence sequence = DOTween.Sequence();
        sequence.Append(step.leg.DOMove(mid,  halfDuration).SetEase(stepEase));
        sequence.Append(step.leg.DOMove(end,  halfDuration).SetEase(stepEase));
        sequence.OnComplete(() =>
        {
            StepData finishedStep = steps[legIndex];
            finishedStep.isStepping = false;
            steps[legIndex] = finishedStep;
        });
    }

    private int GetActiveStepCount()
    {
        int count = 0;
        for (int i = 0; i < steps.Length; i++)
        {
            if (steps[i].isStepping)
                count++;
        }
        return count;
    }

    public void SetLegCanMove(int legIndex, bool canMove)
    {
        if (legIndex < 0 || legIndex >= steps.Length)
            return;

        StepData step = steps[legIndex];
        step.canMove = canMove;
        steps[legIndex] = step;
    }

    private StepSettings GetSettingsForLeg(int legIndex)
    {
        // Indices 0,1 are "top" (front); 2,3 are "bottom" (back)
        return legIndex <= 1 ? frontSettings : backSettings;
    }

    [Serializable]
    private struct StepData
    {
        public Transform leg;
        public Transform visual;
        public bool isStepping;
        public bool canMove;

        public StepData(Transform leg, Transform visual)
        {
            this.leg = leg;
            this.visual = visual;
            isStepping = false;
            canMove = true;
        }
    }

    [Serializable]
    private struct StepSettings
    {
        [Header("Threshold & motion")]
        [SerializeField] public float maxDistance;
        [SerializeField] public float stepHeight;
        [SerializeField] public float stepDuration;

        public StepSettings(float maxDistance, float stepHeight, float stepDuration)
        {
            this.maxDistance = maxDistance;
            this.stepHeight = stepHeight;
            this.stepDuration = stepDuration;
        }

        public void EnsureValid()
        {
            if (maxDistance < 0f) maxDistance = 0f;
            if (stepHeight   < 0f) stepHeight = 0f;
            if (stepDuration <= 0f) stepDuration = 0.0001f;
        }
    }
}
