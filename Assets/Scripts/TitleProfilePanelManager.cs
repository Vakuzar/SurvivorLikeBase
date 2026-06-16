using UnityEngine;

public class TitleProfilePanelManager : MonoBehaviour
{
    [SerializeField] private GameObject profilesPanel;
    [SerializeField] private KeyCode toggleKey = KeyCode.P;
    [SerializeField] private bool hideOnStart = true;

    private void Start()
    {
        if (hideOnStart)
            HideProfilesPanel();
    }

    private void Update()
    {
        if (Input.GetKeyDown(toggleKey))
            ToggleProfilesPanel();
    }

    public void ToggleProfilesPanel()
    {
        if (profilesPanel == null)
        {
            Debug.LogWarning($"{nameof(TitleProfilePanelManager)} has no profiles panel assigned.", this);
            return;
        }

        profilesPanel.SetActive(!profilesPanel.activeSelf);
    }

    public void ShowProfilesPanel()
    {
        if (profilesPanel != null)
            profilesPanel.SetActive(true);
    }

    public void HideProfilesPanel()
    {
        if (profilesPanel != null)
            profilesPanel.SetActive(false);
    }
}
