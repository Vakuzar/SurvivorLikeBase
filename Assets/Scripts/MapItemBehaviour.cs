using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class MapItemBehaviour : MonoBehaviour
{
    [SerializeField] private MapLevel selectedMapLevel;
    [SerializeField] private MapLevel mapLevel;
    [SerializeField] private Image mapIcon;
    [SerializeField] private TextMeshProUGUI mapNameText;
    [SerializeField] private TextMeshProUGUI mapDescriptionText;
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
        if (mapLevel != null)
        {
            if (mapIcon != null)
            {
                mapIcon.sprite = mapLevel.mapIcon;
            }
            if (mapNameText != null)
            {
                mapNameText.text = mapLevel.mapName;
            }
            if (mapDescriptionText != null)
            {
                mapDescriptionText.text = mapLevel.mapDescription;
            }
        }
        
    }
    
    public void SelectMapLevel()
    {
        selectedMapLevel.tier = mapLevel.tier;
        selectedMapLevel.mapName = mapLevel.mapName;
        selectedMapLevel.mapIcon = mapLevel.mapIcon;
        selectedMapLevel.mapDescription = mapLevel.mapDescription;
        selectedMapLevel.highScore = mapLevel.highScore;
        selectedMapLevel.speedRunRecord = mapLevel.speedRunRecord;
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
