using System;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class LevelInfoPanelBehaviour : MonoBehaviour
{
    [SerializeField] private MapLevel defaultMapLevel;
    [SerializeField] private MapLevel selectedMapLevel;
    [SerializeField] private TextMeshProUGUI levelNameText;
    [SerializeField] private TextMeshProUGUI levelTierText;
    [SerializeField] private TextMeshProUGUI highScoreText;
    [SerializeField] private TextMeshProUGUI speedRunRecordText;
    [SerializeField] private Image levelIcon;


    private void Start()
    {
        if (selectedMapLevel == null)
        {
            selectedMapLevel = defaultMapLevel;
        }
        SetInfoPanel();
    }

    private void Update()
    {
        SetInfoPanel();
    }
    
    private void SetInfoPanel()
    {
      
        levelNameText.text = selectedMapLevel.mapName;
        levelTierText.text = "Tier " + selectedMapLevel.tier;
        highScoreText.text = "High Score: " + selectedMapLevel.highScore;
        speedRunRecordText.text = "Speed Run: " + selectedMapLevel.speedRunRecord;
        levelIcon.sprite = selectedMapLevel.mapIcon;
        
    }
}
