using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class TimeEvents
{
    public int minutes;
    public int seconds;
    public GameEvent timeEvent;
    public Achievement achievementEvent;
}

public class TimerManager : MonoBehaviour
{
    [Header("Timer")]
    [SerializeField] private FloatVariable timeSoFar;
    [SerializeField] private StringVariable timeSoFarString;
    [SerializeField] private BoolVariable isTimerRunning;
    [SerializeField] private List<TimeEvents> timeEvents = new List<TimeEvents>();

    [Header("Win Settings")]
    [SerializeField] private int timeToWinMinutes = 15;
    [SerializeField] private GameEvent onWin;

    [Header("Boss Mission Settings")]
    [SerializeField] private bool bossesEnabled = true;
    [SerializeField] private float startFirstMiniBossAfterSeconds = 300f;
    [SerializeField] private float timeBetweenMiniBossMissions = 300f;

    [Header("Mini Boss Mission Chains (in order)")]
    [SerializeField] private MissionChain miniBossMission1;
    [SerializeField] private MissionChain miniBossMission2;
    [SerializeField] private MissionChain miniBossMission3;
    [SerializeField] private MissionChain miniBossMission4;
    [SerializeField] private MissionChain miniBossMission5;

    [Header("Final Boss Mission Chain")]
    [SerializeField] private MissionChain finalBossMission;

    [Header("Mission UI (optional, matches your MissionManager variables)")]
    [SerializeField] private SpriteVariable missionIcon;
    [SerializeField] private StringVariable currentMissionName;
    [SerializeField] private StringVariable currentMissionDescription;
    [SerializeField] private StringVariable currentMissionTimeLimit;
    [SerializeField] private StringVariable currentMissionStage;

    [Header("Events")]
    [SerializeField] private GameEvent startedNextChainEvent;
    [SerializeField] private GameEvent completedAllChainsEvent;
    [SerializeField] private GameEvent missionSuccessEvent;
    [SerializeField] private GameEvent missionFailedEvent;
    [SerializeField] private GameEvent hideMissionPanelEvent;
    [SerializeField] private GameEvent showMissionPanelEvent;

    [Header("Behavior")]
    [SerializeField] private float restartBossDelayOnFail = 2f;

    private readonly List<MissionChain> bossChainOrder = new List<MissionChain>();

    private int currentBossChainIndex = -1;
    private int activeMissionIndex;

    private float nextBossStartAtSeconds;
    private float restartBossTimer;

    private MissionChain activeChain;

    private bool isBossActive;
    private bool hasTriggeredWin;

    private void Start()
    {
        BuildBossOrder();

        if (timeSoFar != null)
        {
            timeSoFar.SetValue(0f);
        }

        nextBossStartAtSeconds = Mathf.Max(0f, startFirstMiniBossAfterSeconds);
        currentBossChainIndex = -1;
        activeMissionIndex = 0;

        isBossActive = false;
        hasTriggeredWin = false;
        restartBossTimer = 0f;
        activeChain = null;

        ClearMissionUI();
        TimerFormat();
    }

    private void Update()
    {
        if (!bossesEnabled && isBossActive)
        {
            CancelActiveBossChain();
        }

        if (bossesEnabled)
        {
            TickBossMissionLoop();
        }

        if (isTimerRunning != null && isTimerRunning.Value)
        {
            if (timeSoFar != null)
            {
                timeSoFar.Add(Time.deltaTime);
            }

            TimerFormat();
            CheckTimeEvents();
            CheckWinTime();

            if (bossesEnabled)
            {
                TryStartNextBossIfDue();
            }
        }
    }

    private void BuildBossOrder()
    {
        bossChainOrder.Clear();

        if (miniBossMission1 != null) bossChainOrder.Add(miniBossMission1);
        if (miniBossMission2 != null) bossChainOrder.Add(miniBossMission2);
        if (miniBossMission3 != null) bossChainOrder.Add(miniBossMission3);
        if (miniBossMission4 != null) bossChainOrder.Add(miniBossMission4);
        if (miniBossMission5 != null) bossChainOrder.Add(miniBossMission5);
        if (finalBossMission != null) bossChainOrder.Add(finalBossMission);
    }

    private void TryStartNextBossIfDue()
    {
        if (!bossesEnabled) return;
        if (isBossActive) return;
        if (timeSoFar == null) return;
        if (bossChainOrder.Count == 0) return;
        if (timeSoFar.Value < nextBossStartAtSeconds) return;

        int nextIndex = currentBossChainIndex + 1;
        if (nextIndex >= bossChainOrder.Count)
        {
            completedAllChainsEvent?.Raise();
            return;
        }

        StartBossChain(nextIndex);
    }

    private void StartBossChain(int bossIndex)
    {
        if (!bossesEnabled) return;
        if (bossIndex < 0 || bossIndex >= bossChainOrder.Count) return;

        currentBossChainIndex = bossIndex;

        activeChain = bossChainOrder[currentBossChainIndex];
        activeMissionIndex = 0;

        isBossActive = true;
        restartBossTimer = 0f;

        PauseTimer();
        startedNextChainEvent?.Raise();

        ResetChainForReuse(activeChain);
        StartMission(activeMissionIndex);
    }

    private void TickBossMissionLoop()
    {
        if (!bossesEnabled) return;
        if (!isBossActive) return;

        if (activeChain == null || activeChain.missions == null || activeChain.missions.Count == 0)
        {
            EndBossChainAsFailed();
            return;
        }

        if (restartBossTimer > 0f)
        {
            restartBossTimer -= Time.deltaTime;
            if (restartBossTimer <= 0f)
            {
                RestartActiveBossChain();
            }
            return;
        }

        if (activeMissionIndex < 0 || activeMissionIndex >= activeChain.missions.Count)
        {
            EndBossChainAsSuccess();
            return;
        }

        Mission mission = activeChain.missions[activeMissionIndex];
        if (!mission.isActive)
        {
            mission.isActive = true;
        }

        mission.timeLeft -= Time.deltaTime;

        if (currentMissionTimeLimit != null)
        {
            currentMissionTimeLimit.Value = TimeSpan.FromSeconds(Mathf.Max(0f, mission.timeLeft)).ToString(@"mm\:ss");
        }

        bool missionEnded = false;
        bool missionSucceeded = false;

        int threshold = Mathf.Abs(mission.pointsNeededToComplete);

        if (mission.useNegativePoints)
        {
            if (mission.points <= -threshold)
            {
                missionEnded = true;
                missionSucceeded = false;
            }
            else if (mission.timeLeft <= 0f)
            {
                missionEnded = true;
                missionSucceeded = true;
            }
        }
        else
        {
            if (mission.points >= threshold)
            {
                missionEnded = true;
                missionSucceeded = true;
            }
            else if (mission.timeLeft <= 0f)
            {
                missionEnded = true;
                missionSucceeded = false;
            }
        }

        if (!missionEnded) return;

        mission.timeLeft = 0f;

        if (currentMissionTimeLimit != null)
        {
            currentMissionTimeLimit.Value = "00:00";
        }

        mission.isActive = false;
        hideMissionPanelEvent?.Raise();

        if (missionSucceeded)
        {
            missionSuccessEvent?.Raise();

            activeMissionIndex++;
            if (activeMissionIndex >= activeChain.missions.Count)
            {
                EndBossChainAsSuccess();
            }
            else
            {
                StartMission(activeMissionIndex);
            }
        }
        else
        {
            mission.missionFailEvent?.Raise();
            missionFailedEvent?.Raise();

            restartBossTimer = Mathf.Max(0f, restartBossDelayOnFail);
        }
    }

    private void RestartActiveBossChain()
    {
        if (!bossesEnabled)
        {
            CancelActiveBossChain();
            return;
        }

        if (activeChain == null)
        {
            EndBossChainAsFailed();
            return;
        }

        ResetChainForReuse(activeChain);
        activeMissionIndex = 0;
        startedNextChainEvent?.Raise();
        StartMission(activeMissionIndex);
    }

    private void EndBossChainAsSuccess()
    {
        isBossActive = false;
        activeChain = null;
        activeMissionIndex = 0;
        restartBossTimer = 0f;

        ClearMissionUI();
        hideMissionPanelEvent?.Raise();

        ResumeTimer();

        if (timeSoFar != null)
        {
            nextBossStartAtSeconds = timeSoFar.Value + Mathf.Max(0f, timeBetweenMiniBossMissions);
        }
        else
        {
            nextBossStartAtSeconds += Mathf.Max(0f, timeBetweenMiniBossMissions);
        }

        if (currentBossChainIndex >= bossChainOrder.Count - 1)
        {
            completedAllChainsEvent?.Raise();
        }
    }

    private void EndBossChainAsFailed()
    {
        isBossActive = false;
        activeChain = null;
        activeMissionIndex = 0;
        restartBossTimer = 0f;

        ClearMissionUI();
        hideMissionPanelEvent?.Raise();

        ResumeTimer();
        completedAllChainsEvent?.Raise();
    }

    private void CancelActiveBossChain()
    {
        if (activeChain != null)
        {
            ResetChainForReuse(activeChain);
        }

        if (isBossActive && currentBossChainIndex >= 0)
        {
            currentBossChainIndex--;
        }

        isBossActive = false;
        activeChain = null;
        activeMissionIndex = 0;
        restartBossTimer = 0f;

        ClearMissionUI();
        hideMissionPanelEvent?.Raise();
        ResumeTimer();

        if (timeSoFar != null)
        {
            nextBossStartAtSeconds = timeSoFar.Value + Mathf.Max(0f, timeBetweenMiniBossMissions);
        }
        else
        {
            nextBossStartAtSeconds = Mathf.Max(0f, startFirstMiniBossAfterSeconds);
        }
    }

    private void StartMission(int missionIndex)
    {
        if (activeChain == null || activeChain.missions == null)
        {
            EndBossChainAsFailed();
            return;
        }

        if (missionIndex < 0 || missionIndex >= activeChain.missions.Count)
        {
            EndBossChainAsFailed();
            return;
        }

        Mission mission = activeChain.missions[missionIndex];
        mission.points = 0;
        mission.isActive = true;
        mission.timeLeft = mission.timeLimit;

        if (currentMissionName != null)
        {
            currentMissionName.Value = mission.missionName;
        }

        if (currentMissionDescription != null)
        {
            currentMissionDescription.Value = mission.missionDescription;
        }

        if (currentMissionTimeLimit != null)
        {
            currentMissionTimeLimit.Value = TimeSpan.FromSeconds(Mathf.Max(0f, mission.timeLeft)).ToString(@"mm\:ss");
        }

        if (currentMissionStage != null)
        {
            currentMissionStage.Value = (missionIndex + 1) + " / " + activeChain.missions.Count;
        }

        if (missionIcon != null)
        {
            missionIcon.Value = mission.icon;
        }

        mission.missionActivateEvent?.Raise();
        showMissionPanelEvent?.Raise();
    }

    private void ResetChainForReuse(MissionChain chain)
    {
        if (chain == null || chain.missions == null) return;

        for (int i = 0; i < chain.missions.Count; i++)
        {
            Mission mission = chain.missions[i];
            mission.points = 0;
            mission.isActive = false;
            mission.timeLeft = mission.timeLimit;
        }
    }

    private void PauseTimer()
    {
        if (isTimerRunning != null)
        {
            isTimerRunning.Value = false;
        }
    }

    private void ResumeTimer()
    {
        if (isTimerRunning != null)
        {
            isTimerRunning.Value = true;
        }
    }

    public void SetBossesEnabled(bool isEnabled)
    {
        bossesEnabled = isEnabled;

        if (!bossesEnabled)
        {
            CancelActiveBossChain();
            return;
        }

        if (timeSoFar != null)
        {
            nextBossStartAtSeconds = timeSoFar.Value + Mathf.Max(0f, timeBetweenMiniBossMissions);
        }
        else
        {
            nextBossStartAtSeconds = Mathf.Max(0f, startFirstMiniBossAfterSeconds);
        }
    }

    public void TimerFormat()
    {
        if (timeSoFar == null || timeSoFarString == null) return;

        int minutes = Mathf.FloorToInt(timeSoFar.Value / 60f);
        int seconds = Mathf.FloorToInt(timeSoFar.Value % 60f);
        timeSoFarString.SetValue($"{minutes:D2}:{seconds:D2}");
    }

    public void CheckTimeEvents()
    {
        if (timeEvents == null || timeEvents.Count == 0 || timeSoFar == null)
        {
            return;
        }

        for (int i = timeEvents.Count - 1; i >= 0; i--)
        {
            TimeEvents timeEventEntry = timeEvents[i];

            if (timeEventEntry == null || timeEventEntry.timeEvent == null)
            {
                timeEvents.RemoveAt(i);
                continue;
            }

            float triggerAt = (timeEventEntry.minutes * 60f) + timeEventEntry.seconds;

            if (timeSoFar.Value >= triggerAt)
            {
                Debug.Log($"TimerManager: Triggering time event at {timeEventEntry.minutes:D2}:{timeEventEntry.seconds:D2}");
                timeEventEntry.timeEvent.Raise();

                if (timeEventEntry.achievementEvent != null)
                {
                    Debug.Log($"TimerManager: Flagging achievement milestone for time event at {timeEventEntry.minutes:D2}:{timeEventEntry.seconds:D2}");
                    timeEventEntry.achievementEvent.FlagAchievementMilestone();
                }

                timeEvents.RemoveAt(i);
            }
        }
    }

    private void CheckWinTime()
    {
        if (hasTriggeredWin || timeSoFar == null)
        {
            return;
        }

        float winAtSeconds = Mathf.Max(0, timeToWinMinutes) * 60f;
        if (timeSoFar.Value < winAtSeconds)
        {
            return;
        }

        hasTriggeredWin = true;
        Debug.Log($"TimerManager: Triggering win at {timeToWinMinutes} minute(s)");
        onWin?.Raise();
    }

    private void ClearMissionUI()
    {
        if (currentMissionName != null) currentMissionName.Value = "";
        if (currentMissionDescription != null) currentMissionDescription.Value = "";
        if (currentMissionTimeLimit != null) currentMissionTimeLimit.Value = "00:00";
        if (currentMissionStage != null) currentMissionStage.Value = "";
        if (missionIcon != null) missionIcon.Value = null;
    }
}
