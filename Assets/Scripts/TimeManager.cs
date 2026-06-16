using UnityEngine;

public class TimeManager : MonoBehaviour
{
    
    
    public void PauseGame()
    {
        Time.timeScale = 0f; // Pause the game by setting time scale to 0
    }
    
    public void ResumeGame()
    {
        Time.timeScale = 1f; // Resume the game by setting time scale to 1
    }
}
