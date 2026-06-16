using System;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class MissionPool
{
    public string poolName = "New Pool";
    public float activationTime = 0f;
    public List<MissionChain> chains = new List<MissionChain>();
}

public class MissionManager : MonoBehaviour
{
    [SerializeField] private BoolVariable startGame;
    [SerializeField] private FloatVariable gameTime;
    [SerializeField] private SpriteVariable missionIcon;
    [SerializeField] private StringVariable currentMissionName;
    [SerializeField] private StringVariable currentMissionDescription;
    [SerializeField] private StringVariable currentMissionTimeLimit;
    [SerializeField] private StringVariable currentMissionStage;
    [SerializeField] private List<MissionPool> missionPools;

    [Header("Timers")]
    [SerializeField] private float preStartTimer = 3f; // Timer before first chain starts
    [SerializeField] private float timeBetweenChains = 5f; // Timer between mission chains
    [SerializeField] private float timeAfterMissionEnd = 10f; // Timer after mission success or fail

    [Header("Events")]
    [SerializeField] private GameEvent startedNextChainEvent;
    [SerializeField] private GameEvent completedAllChainsEvent;
  
    [SerializeField] private GameEvent missionSuccessEvent;
    [SerializeField] private GameEvent missionFailedEvent;
    [SerializeField] private GameEvent hideMissionPanelEvent;
    [SerializeField] private GameEvent showMissionPanelEvent;

    private int currentPoolIndex = 0;
    private int currentMissionIndex = 0;
    private int nextPoolIndex = 0;
    private List<MissionChain> availableChains;
    private MissionChain currentMissionChain;
    private bool isWaitingBetweenChains = false;
    private bool isWaitingForStartTimer = false;
    private bool isWaitingAfterMissionEnd = false;
    private bool isWaitingForPoolUnlock = false;
    private float waitingTimer = 0f;
    private float startTimer = 0f;
    private float waitingAfterMissionEndTimer = 0f;
    private bool hasGameStarted = false;

    private string GetChainIdentifier(MissionChain chain)
    {
        if (chain == null || chain.missions == null || chain.missions.Count == 0)
            return "Unknown Chain";
        return chain.missions[0].missionName + " Chain";
    }

    void Start()
    {
        currentMissionIndex = 0;
        availableChains = new List<MissionChain>();
        hasGameStarted = false;
        isWaitingForStartTimer = false;
        isWaitingAfterMissionEnd = false;
        isWaitingForPoolUnlock = false;
        startTimer = preStartTimer;
        // Clear UI initially
        currentMissionName.Value = "";
        currentMissionDescription.Value = "";
        currentMissionTimeLimit.Value = "00:00";
        currentMissionStage.Value = "";
        missionIcon.Value = null;
    }

    private int GetCurrentPoolIndex()
    {
        int maxIndex = -1;
        for (int i = 0; i < missionPools.Count; i++)
        {
            if (gameTime != null && gameTime.Value >= missionPools[i].activationTime)
            {
                maxIndex = i;
            }
        }
        return maxIndex;
    }

    private void Update()
    {
        // Wait until startGame becomes true before beginning pre-start timer
        if (!hasGameStarted)
        {
            if (startGame != null && startGame.Value)
            {
                hasGameStarted = true;
                currentPoolIndex = GetCurrentPoolIndex();
                if (missionPools != null && currentPoolIndex >= 0 && currentPoolIndex < missionPools.Count)
                {
                    availableChains = new List<MissionChain>(missionPools[currentPoolIndex].chains);
                    Debug.Log("Selected pool at game start: " + missionPools[currentPoolIndex].poolName + " (Index: " + currentPoolIndex + ") with " + availableChains.Count + " chains available");
                }
                else
                {
                    availableChains = new List<MissionChain>();
                    Debug.Log("No pool available at game start.");
                }
                isWaitingForStartTimer = true;
                startTimer = preStartTimer;
            }
            else
            {
                return;
            }
        }

        // Handle pre-start countdown
        if (isWaitingForStartTimer)
        {
            startTimer -= Time.deltaTime;
            if (startTimer <= 0f)
            {
                isWaitingForStartTimer = false;
                // Start the first mission immediately after pre-start timer
                if (availableChains != null && availableChains.Count > 0)
                {
                    int rand = UnityEngine.Random.Range(0, availableChains.Count);
                    currentMissionChain = availableChains[rand];
                    string chainId = GetChainIdentifier(currentMissionChain);
                    Debug.Log("Selected mission chain '" + chainId + "' from pool " + missionPools[currentPoolIndex].poolName + ", " + availableChains.Count + " chains available in pool");
                    currentMissionIndex = 0;
                    SetCurrentMission(currentMissionIndex);
                    startedNextChainEvent?.Raise();
                }
                else
                {
                    Debug.Log("No mission chain available to select from current pool.");
                    completedAllChainsEvent?.Raise();
                }
            }
            return;
        }

        // Handle waiting between chains
        if (isWaitingBetweenChains)
        {
            waitingTimer -= Time.deltaTime;
            // Check for pool switch during wait
            int newPoolIdx = GetCurrentPoolIndex();
            if (newPoolIdx > currentPoolIndex)
            {
                Debug.Log("Pool switch detected during between-chains wait");
                currentPoolIndex = newPoolIdx;
                availableChains = new List<MissionChain>(missionPools[currentPoolIndex].chains);
                Debug.Log("Pool changed during wait: Now using " + missionPools[currentPoolIndex].poolName + " (Index: " + currentPoolIndex + ") with " + availableChains.Count + " chains available");
                if (availableChains.Count > 0)
                {
                    int rand = UnityEngine.Random.Range(0, availableChains.Count);
                    currentMissionChain = availableChains[rand];
                    string chainId = GetChainIdentifier(currentMissionChain);
                    Debug.Log("Selected mission chain '" + chainId + "' from new pool " + missionPools[currentPoolIndex].poolName + ", " + availableChains.Count + " chains available in pool");
                    currentMissionIndex = 0;
                    waitingTimer = 0f; // Start the new chain immediately upon pool unlock
                    startedNextChainEvent?.Raise();
                }
                else
                {
                    // If new pool has no chains, treat as depleted
                    Debug.Log("No mission chain available in new pool " + missionPools[currentPoolIndex].poolName);
                    completedAllChainsEvent?.Raise();
                    isWaitingBetweenChains = false;
                    return;
                }
            }
            if (waitingTimer <= 0f)
            {
                string chainId = GetChainIdentifier(currentMissionChain);
                Debug.Log("Between-chains wait ended, starting first mission of chain '" + chainId + "'");
                isWaitingBetweenChains = false;
                SetCurrentMission(0);
                startedNextChainEvent?.Raise();
            }
            return;
        }

        // Handle waiting after mission end
        if (isWaitingAfterMissionEnd)
        {
            waitingAfterMissionEndTimer -= Time.deltaTime;
            if (waitingAfterMissionEndTimer <= 0f)
            {
                Debug.Log("After-mission wait ended, advancing to next mission/chain");
                isWaitingAfterMissionEnd = false;
                AdvanceToNextMission();
            }
            return;
        }

        // Handle waiting for pool unlock
        if (isWaitingForPoolUnlock)
        {
            int newPoolIdx = GetCurrentPoolIndex();
            if (newPoolIdx > currentPoolIndex)
            {
                isWaitingForPoolUnlock = false;
                currentPoolIndex = newPoolIdx;
                availableChains = new List<MissionChain>(missionPools[currentPoolIndex].chains);
                Debug.Log("Pool unlocked and changed: Now using " + missionPools[currentPoolIndex].poolName + " (Index: " + currentPoolIndex + ") with " + availableChains.Count + " chains available");
                if (availableChains.Count > 0)
                {
                    int rand = UnityEngine.Random.Range(0, availableChains.Count);
                    currentMissionChain = availableChains[rand];
                    string chainId = GetChainIdentifier(currentMissionChain);
                    Debug.Log("Selected mission chain '" + chainId + "' from unlocked pool " + missionPools[currentPoolIndex].poolName + ", " + availableChains.Count + " chains available in pool");
                    currentMissionIndex = 0;
                    // Start immediately after pool unlock (no between-chains wait)
                    SetCurrentMission(currentMissionIndex);
                    startedNextChainEvent?.Raise();
                }
                else
                {
                    Debug.Log("No mission chain available in unlocked pool " + missionPools[currentPoolIndex].poolName);
                    completedAllChainsEvent?.Raise();
                }
            }
            return;
        }

        if (missionPools == null || currentPoolIndex >= missionPools.Count || currentMissionChain == null)
        {
            return;
        }

        if (currentMissionIndex >= currentMissionChain.missions.Count)
        {
            return;
        }

        var currentMission = currentMissionChain.missions[currentMissionIndex];
        currentMission.timeLeft -= Time.deltaTime;
        // show the time left in minutes and seconds format
        currentMissionTimeLimit.Value = TimeSpan.FromSeconds(currentMission.timeLeft).ToString(@"mm\:ss");

        bool missionEnded = false;
        bool missionSucceeded = false;
        int threshold = Mathf.Abs(currentMission.pointsNeededToComplete);
        if (currentMission.useNegativePoints)
        {
            // Negative points mode: fail on reaching -threshold, succeed on time out
            if (currentMission.points <= -threshold)
            {
                currentMission.timeLeft = 0;
                currentMissionTimeLimit.Value = "00:00";
                currentMission.missionFailEvent?.Raise();
                missionFailedEvent?.Raise();
                missionEnded = true;
                missionSucceeded = false;
            }
            else if (currentMission.timeLeft <= 0)
            {
                currentMission.timeLeft = 0;
                currentMissionTimeLimit.Value = "00:00";
                missionSuccessEvent?.Raise();
                missionEnded = true;
                missionSucceeded = true;
            }
        }
        else
        {
            // Normal mode: succeed on reaching threshold, fail on time out
            if (currentMission.points >= threshold)
            {
                currentMission.timeLeft = 0;
                currentMissionTimeLimit.Value = "00:00";
                missionSuccessEvent?.Raise();
                missionEnded = true;
                missionSucceeded = true;
            }
            else if (currentMission.timeLeft <= 0)
            {
                currentMission.timeLeft = 0;
                currentMissionTimeLimit.Value = "00:00";
                currentMission.missionFailEvent?.Raise();
                missionFailedEvent?.Raise();
                missionEnded = true;
                missionSucceeded = false;
            }
        }

        if (missionEnded)
        {
            currentMission.isActive = false;
            hideMissionPanelEvent?.Raise();
            // If this was the last mission in the chain, remove the chain from the original pool list immediately
            if (currentMissionIndex == currentMissionChain.missions.Count - 1)
            {
                string completedChainId = GetChainIdentifier(currentMissionChain);
                if (missionPools[currentPoolIndex].chains.Contains(currentMissionChain))
                {
                    missionPools[currentPoolIndex].chains.Remove(currentMissionChain);
                    Debug.Log("Completed last mission in chain '" + completedChainId + "' - Removed one reference from original pool list immediately, now " + missionPools[currentPoolIndex].chains.Count + " chains in pool");
                }
                else
                {
                    Debug.Log("Chain '" + completedChainId + "' already removed from pool list.");
                }

                // Reset entire chain state for future re-use (via remaining duplicate refs)
                ResetChainForReuse(currentMissionChain);
            }
            else if (!missionSucceeded)
            {
                // On mid-chain fail, end chain early
                string failedChainId = GetChainIdentifier(currentMissionChain);
                if (missionPools[currentPoolIndex].chains.Contains(currentMissionChain))
                {
                    missionPools[currentPoolIndex].chains.Remove(currentMissionChain);
                    Debug.Log($"Failed mid-chain '{failedChainId}' - Removed one reference from pool, now {missionPools[currentPoolIndex].chains.Count} left");
                }
                ResetChainForReuse(currentMissionChain); // Reset for reuse
                completedAllChainsEvent?.Raise(); // Or a chain-failed event
                isWaitingAfterMissionEnd = false; // Skip advance
                return; // Don't wait/advance
            }
            isWaitingAfterMissionEnd = true;
            waitingAfterMissionEndTimer = timeAfterMissionEnd;
            return;
        }
    }

    private void AdvanceToNextMission()
    {
        // Clear current mission UI
        currentMissionName.Value = "";
        currentMissionDescription.Value = "";
        currentMissionTimeLimit.Value = "00:00";
        currentMissionStage.Value = "";
        missionIcon.Value = null;
        hideMissionPanelEvent?.Raise(); // 🟢 Ensure panel is hidden during chain transition
        currentMissionIndex++;
        if (currentMissionIndex < currentMissionChain.missions.Count)
        {
            // Next mission in current chain
            SetCurrentMission(currentMissionIndex);
        }
        else
        {
            // Current chain complete
            int newPoolIdx = GetCurrentPoolIndex();
            if (newPoolIdx > currentPoolIndex)
            {
                // Switch to new pool immediately, even if current pool has remaining chains
                currentPoolIndex = newPoolIdx;
                availableChains = new List<MissionChain>(missionPools[currentPoolIndex].chains);
                Debug.Log("Pool changed after chain complete: Now using " + missionPools[currentPoolIndex].poolName + " (Index: " + currentPoolIndex + ") with " + availableChains.Count + " chains available");
                if (availableChains.Count > 0)
                {
                    int rand = UnityEngine.Random.Range(0, availableChains.Count);
                    currentMissionChain = availableChains[rand];
                    string chainId = GetChainIdentifier(currentMissionChain);
                    Debug.Log("Selected mission chain '" + chainId + "' from new pool " + missionPools[currentPoolIndex].poolName + ", " + availableChains.Count + " chains available in pool");
                    currentMissionIndex = 0;
                    isWaitingBetweenChains = true;
                    waitingTimer = timeBetweenChains;
                    // 🟢 Do NOT raise startedNextChainEvent here—raise only after wait ends in Update
                }
                else
                {
                    Debug.Log("No mission chain available in new pool " + missionPools[currentPoolIndex].poolName);
                    completedAllChainsEvent?.Raise();
                }
            }
            else
            {
                // Refresh available chains from current pool before selecting next
                availableChains = new List<MissionChain>(missionPools[currentPoolIndex].chains);
                Debug.Log("Refreshed available chains from current pool: " + missionPools[currentPoolIndex].poolName + " with " + availableChains.Count + " chains available");
                if (availableChains != null && availableChains.Count > 0)
                {
                    // Pick next random chain from available in current pool
                    int rand = UnityEngine.Random.Range(0, availableChains.Count);
                    currentMissionChain = availableChains[rand];
                    string chainId = GetChainIdentifier(currentMissionChain);
                    Debug.Log("Selected mission chain '" + chainId + "' from current pool " + missionPools[currentPoolIndex].poolName + ", " + availableChains.Count + " chains available in pool");
                    currentMissionIndex = 0;
                    isWaitingBetweenChains = true;
                    waitingTimer = timeBetweenChains;
                    // 🟢 Do NOT raise startedNextChainEvent here—raise only after wait ends in Update
                }
                else
                {
                    // Pool depleted, check for new pool (but since we checked above, this means no new yet)
                    Debug.Log("Current pool depleted, no new pool available yet.");
                    nextPoolIndex = currentPoolIndex + 1;
                    if (nextPoolIndex < missionPools.Count)
                    {
                        isWaitingForPoolUnlock = true;
                    }
                    else
                    {
                        completedAllChainsEvent?.Raise();
                    }
                }
            }
        }
    }

    private void SetCurrentMission(int missionIndex)
    {
        if (currentMissionChain == null || missionIndex < 0 || missionIndex >= currentMissionChain.missions.Count)
        {
            string chainId = currentMissionChain != null ? GetChainIdentifier(currentMissionChain) : "null";
            Debug.LogWarning("SetCurrentMission called with invalid parameters: chain='" + chainId + "', index=" + missionIndex + ", missions count=" + (currentMissionChain?.missions?.Count ?? 0));
            return;
        }
        if (currentMissionChain.missions.Count == 0)
        {
            Debug.LogError("Current mission chain '" + GetChainIdentifier(currentMissionChain) + "' has no missions!");
            return;
        }
        var mission = currentMissionChain.missions[missionIndex];
        if (string.IsNullOrEmpty(mission.missionName))
        {
            Debug.LogWarning("Mission at index " + missionIndex + " has empty name in chain '" + GetChainIdentifier(currentMissionChain) + "'");
        }
        if (string.IsNullOrEmpty(mission.missionDescription))
        {
            Debug.LogWarning("Mission at index " + missionIndex + " has empty description in chain '" + GetChainIdentifier(currentMissionChain) + "'");
        }
        mission.points = 0; // Reset points for the new mission
        mission.isActive = true;
        currentMissionName.Value = mission.missionName;
        currentMissionDescription.Value = mission.missionDescription;
        mission.timeLeft = mission.timeLimit;
        currentMissionTimeLimit.Value = TimeSpan.FromSeconds(mission.timeLeft).ToString(@"mm\:ss");
        currentMissionStage.Value = (missionIndex + 1) + " / " + currentMissionChain.missions.Count;
        // 🟢 Set sprite icon if available
        if (missionIcon != null)
        {
            missionIcon.Value = mission.icon;
        }
        mission.missionActivateEvent?.Raise();
        showMissionPanelEvent?.Raise();
        Debug.Log("Mission Started: " + mission.missionName + " (Chain: " + GetChainIdentifier(currentMissionChain) + ")");
    }

    private void ResetChainForReuse(MissionChain chain)
    {
        if (chain == null || chain.missions == null)
        {
            Debug.LogWarning("Cannot reset null/empty chain for reuse.");
            return;
        }

        string chainId = GetChainIdentifier(chain);
        foreach (var mission in chain.missions)
        {
            mission.points = 0;
            mission.isActive = false;
            mission.timeLeft = mission.timeLimit; // Restore original timer, in case it was modified
            // Optional: Reset any other runtime fields (e.g., if you have sub-progress, counters, etc.)
            // mission.someOtherField = defaultValue;
        }

        Debug.Log($"[RESET] Fully reset chain '{chainId}' for re-use. All missions points=0, timeLeft=original. Object ID: {chain.GetHashCode()}");
    }
}