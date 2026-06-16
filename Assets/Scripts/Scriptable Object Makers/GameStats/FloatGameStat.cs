using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "FloatGameStat", menuName = "Scriptable Objects/GameStats/FloatGameStat")]
public class FloatGameStat : ScriptableObject
{
    [SerializeField] private FloatVariable playerStat;
    [SerializeField] private UpgradesContainer upgradeStat;
    [SerializeField] private FloatPowerUp powerUpStat;
    [SerializeField] private SelectedEmblem selectedEmblem;
    [SerializeField] private List<Emblem> relevantEmblems = new List<Emblem>();
    
    public float Evaluate()
    {
        float totalValue = playerStat.Value;

        if (upgradeStat != null)
        {
            totalValue += upgradeStat.CurrentValue();
        }

        if (powerUpStat != null)
        {
            totalValue += powerUpStat.CurrentValue();
        }

        return totalValue * GetEmblemMultiplier();
    }

    private float GetEmblemMultiplier()
    {
        Emblem emblem = selectedEmblem != null ? selectedEmblem.selectedEmblem : null;
        if (emblem == null || !emblem.IsUnlocked || relevantEmblems == null || !relevantEmblems.Contains(emblem))
        {
            return 1f;
        }

        return 1f + emblem.value / 100f;
    }
}
