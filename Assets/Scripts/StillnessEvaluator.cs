using UnityEngine;

public class StillnessEvaluator : MonoBehaviour
{
    [SerializeField] private BoolVariable gameStarted;
    [SerializeField] private GameobjectVariable stillnessTarget;
    [SerializeField] private FloatVariable stillnessFactor;

    [Header("Meter")]
    [SerializeField] private float maxStillnessTime = 20f;
    [SerializeField] private float chargeRate = 1f;
    [SerializeField] private float baseDrainRate = 2f;
    [SerializeField] private float maxExtraDrainRate = 8f;

    [Header("Sensitivity")]
    [SerializeField] private float positionStillThreshold = 0.01f;
    [SerializeField] private float positionHeavyMove = 0.25f;

    private float stillnessMeter;
    private Vector3 lastPosition;
    private bool hasLastPose;

    private void Start()
    {
        CacheLastPose();
        stillnessMeter = 0f;
        stillnessFactor.Value = 0f;
    }

    private void Update()
    {
        if (!gameStarted.Value)
        {
            return;
        }

        if (!hasLastPose)
        {
            CacheLastPose();
            WriteFactor();
            return;
        }

        Transform t = stillnessTarget.Value.transform;

        Vector3 currentPosition = t.position;

        float positionDelta = Vector3.Distance(currentPosition, lastPosition);

        bool isStill = positionDelta <= positionStillThreshold;

        float dt = Time.deltaTime;
        float maxTime = Mathf.Max(0.0001f, maxStillnessTime);

        if (isStill)
        {
            stillnessMeter += chargeRate * dt;
        }
        else
        {
            float pos01 = Mathf.InverseLerp(positionStillThreshold, Mathf.Max(positionStillThreshold + 0.0001f, positionHeavyMove), positionDelta);
            float intensity = Mathf.Clamp01(pos01);

            float drainRate = baseDrainRate + maxExtraDrainRate * intensity;
            stillnessMeter -= drainRate * dt;
        }

        stillnessMeter = Mathf.Clamp(stillnessMeter, 0f, maxTime);
        WriteFactor();

        lastPosition = currentPosition;
    }

    private void CacheLastPose()
    {
        Transform t = stillnessTarget.Value.transform;
        lastPosition = t.position;
        hasLastPose = true;
    }

    private void WriteFactor()
    {
        float maxTime = Mathf.Max(0.0001f, maxStillnessTime);
        float factor = Mathf.Clamp01(stillnessMeter / maxTime);
        stillnessFactor.Value = factor;
    }
}