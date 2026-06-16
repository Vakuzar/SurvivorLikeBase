using UnityEngine;

public class FPSToTMP : MonoBehaviour
{
    [SerializeField] private TMPro.TMP_Text fpsText;
    private float timer;
    private int frameCount;
    private float accumulatedDeltaTime;

    void Update()
    {
        // Accumulate time and count frames
        accumulatedDeltaTime += Time.unscaledDeltaTime;
        frameCount++;
        timer += Time.unscaledDeltaTime;

        // Update FPS display every second
        if (timer >= 1.0f)
        {
            float averageFPS = frameCount / accumulatedDeltaTime;
            fpsText.text = string.Format("{0:0.} FPS", averageFPS);

            // Reset for next second
            timer = 0f;
            frameCount = 0;
            accumulatedDeltaTime = 0f;
        }
    }
}