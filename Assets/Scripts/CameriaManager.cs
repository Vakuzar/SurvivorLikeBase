using System;
using UnityEngine;

public class CameriaManager : MonoBehaviour
{
    [SerializeField] private GameObject mainCamera;
    [SerializeField] private GameObject gameCamera;
    [SerializeField] private GameObject cinematicCamera;
    [SerializeField] private GameObject characterCamera;

    [SerializeField] private int cameraIndex;

    private void Start()
    {
        // Initialize cameras
        SetCamera(cameraIndex);
    }


    public void SetCamera(int index)
    {
        if (index == 0)
        {
            mainCamera.SetActive(true);
            gameCamera.SetActive(false);
            cinematicCamera.SetActive(false);
            characterCamera.SetActive(false);
            cameraIndex = 0;
        }
        else if (index == 1)
        {
            mainCamera.SetActive(false);
            gameCamera.SetActive(true);
            cinematicCamera.SetActive(false);
            characterCamera.SetActive(false);

            cameraIndex = 1;
        }
        else if (index == 2)
        {
            mainCamera.SetActive(false);
            gameCamera.SetActive(false);
            cinematicCamera.SetActive(true);
            characterCamera.SetActive(false);

            cameraIndex = 2;
        }
        else if (index == 3)
        {
            mainCamera.SetActive(false);
            gameCamera.SetActive(false);
            cinematicCamera.SetActive(false);
            characterCamera.SetActive(true);

            cameraIndex = 3;
        }
        else
        {
            Debug.LogError("Invalid camera index: " + index);
        }
    }
}
