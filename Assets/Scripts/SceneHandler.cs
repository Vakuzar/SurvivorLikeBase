using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneHandler : MonoBehaviour
{
    [SerializeField] private MapLevel selectedMapLevel;
    [SerializeField] private float delayBeforeLoading = 0f;
    
    public void LoadScene(string sceneName)
    {
        SceneManager.LoadScene(sceneName);
    }
    public void LoadScene(int sceneIndex)
    {
        SceneManager.LoadScene(sceneIndex);
    }
    
    public void LoadSceneFromVariableWithDelay()
    {
        Invoke("LoadSceneFromVariable", delayBeforeLoading);
    }
    
    public void LoadSceneFromVariable()
    {
        if (selectedMapLevel != null)
        {
            SceneManager.LoadScene(selectedMapLevel.mapName + selectedMapLevel.tier);
        }
    }
    public void ReloadCurrentScene()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
