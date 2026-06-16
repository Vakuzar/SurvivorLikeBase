using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "IntGameStat", menuName = "Scriptable Objects/GameStats/IntGameStat")]
public class IntGameStat : ScriptableObject
{
    [SerializeField] private IntVariable playerStat;
    [SerializeField] private UpgradesContainer upgradeStat;
    [SerializeField] private IntPowerUp powerUpStat;
    [SerializeField] private SelectedEmblem selectedEmblem;
    [SerializeField] private List<Emblem> relevantEmblems = new List<Emblem>();

    public int Evaluate()
    {
        int totalValue = playerStat.Value;

        if (upgradeStat != null)
        {
            totalValue += Mathf.RoundToInt(upgradeStat.CurrentValue());
        }

        if (powerUpStat != null)
        {
            totalValue += powerUpStat.CurrentValue();
        }

        return Mathf.RoundToInt(totalValue * GetEmblemMultiplier());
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
