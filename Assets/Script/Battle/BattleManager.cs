namespace Game.Battle
{
using Game.Core;
using Game.Progress;
using Game.UI;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

public enum BattlePhase
{
    Setup,
    PlayerTurn,
    EnemyTurn,
    Resolving,
    GameOver
}

public class BattleManager : MonoBehaviour
{
    private const string LogTag = "[Battle]";
    private const int LaneCount = 3;
    private const int MctsTimeBudgetMs = 360;
    private const int MctsMaxIterations = 2500;
    private const int MaxEnemyActions = 12;

    public UIManager uiManager;

    public event Action<BattlePhase> PhaseChanged;
    public event Action<CardData, bool> CardPlayed;
    public event Action<MCTSAI.SearchResult> MctsCompleted;
    public event Action<int, int, int> LaneCombatResolved;
    public event Action<BattleOutcome, string> GameOverMessage;

    public BattlePhase CurrentPhase { get; private set; } = BattlePhase.Setup;
    public string LastAiSummary { get; private set; } = string.Empty;
    public IReadOnlyList<BattleLogEntry> EffectLog => state != null ? state.log : null;

    public PlayerData player => state?.player;
    public PlayerData enemy => state?.enemy;
    public int roundNumber => state?.roundNumber ?? 1;
    public List<CardDeployment> playerDeployments => state?.playerDeployments;
    public List<CardDeployment> enemyDeployments => state?.enemyDeployments;

    private BattleState state;
    private List<CardData> testDeckPlayer;
    private List<CardData> testDeckEnemy;
    private int flushedEffectEntries;
    private bool isGameOver => CurrentPhase == BattlePhase.GameOver;

    void Awake()
    {
        if (CollectionManager.Instance == null)
        {
            GameObject gameManager = new GameObject("GameManager_Backup");
            gameManager.AddComponent<CollectionManager>();
        }

        testDeckPlayer = CollectionManager.Instance != null
            ? CollectionManager.Instance.GetCurrentDeck()
            : TestCardFactory.CreateTestDeck();
        testDeckEnemy = TestCardFactory.CreateTestDeck();
    }

    void Start()
    {
        InitializeBattle();
        FlushEffectLog();
        SetPhase(BattlePhase.PlayerTurn);
        SyncLaneOccupancy();
        RefreshUI();
        LogBattle($"Battle started. Round 1, player energy {player.currentEnergy}, enemy energy {enemy.currentEnergy}.");
    }

    private void InitializeBattle()
    {
        state = new BattleState
        {
            player = new PlayerData
            {
                playerName = "You",
                deck = testDeckPlayer.Select(card => card.Clone()).ToList()
            },
            enemy = new PlayerData
            {
                playerName = "Opponent",
                deck = testDeckEnemy.Select(card => card.Clone()).ToList()
            },
            roundNumber = 1,
            isPlayerTurn = true,
            randomSeed = Environment.TickCount
        };

        Shuffle(state.player.deck, state.randomSeed);
        Shuffle(state.enemy.deck, state.randomSeed ^ 0x5f3759df);
        BattleRules.StartFirstRound(state, 3);
    }

    public bool PlayerDeployCard(CardData card, int laneIndex)
    {
        if (CurrentPhase != BattlePhase.PlayerTurn)
        {
            LogBattle($"Rejected play: card={(card != null ? card.cardName : "null")}, lane={laneIndex}, " +
                "reason=It is not the player's turn.");
            return false;
        }

        // The player uses the same validated entry point as the AI.
        if (!BattleRules.TryPlayCard(state, card, laneIndex, out string reason))
        {
            LogBattle($"Rejected play: card={(card != null ? card.cardName : "null")}, lane={laneIndex}, reason={reason}.");
            return false;
        }

        CardPlayed?.Invoke(card, true);
        LogBattle($"You played {card.cardName} on lane {laneIndex + 1}. Energy left: {player.currentEnergy}.");
        FlushEffectLog();
        RefreshUI();
        return true;
    }

    public bool CanPlayCard(CardData card, int laneIndex)
    {
        return CurrentPhase == BattlePhase.PlayerTurn &&
            BattleRules.CanPlayCard(state, card, laneIndex, out _);
    }

    public int GetLaneOwner(int lane)
    {
        return state != null && lane >= 0 && lane < LaneCount ? state.laneOwner[lane] : 0;
    }

    public void PlayerEndTurn()
    {
        if (CurrentPhase != BattlePhase.PlayerTurn) return;
        StartCoroutine(ResolveEnemyTurnRoutine());
    }

    private IEnumerator ResolveEnemyTurnRoutine()
    {
        LogBattle($"Player ended turn {state.roundNumber}.");
        BattleRules.ApplyAction(state, new BattleAction { endTurn = true });
        FlushEffectLog();
        SetPhase(BattlePhase.EnemyTurn);
        yield return new WaitForSecondsRealtime(0.65f);

        int observationSeed = Environment.TickCount ^ state.randomSeed ^ state.roundNumber;
        BattleState observation = HiddenInformationSampler.CreateEnemyObservation(state, observationSeed);
        Task<MCTSAI.SearchResult> searchTask = Task.Run(() =>
            MCTSAI.FindBestTurn(observation, MctsTimeBudgetMs, MctsMaxIterations));

        while (!searchTask.IsCompleted)
            yield return null;

        MCTSAI.SearchResult result;
        if (searchTask.IsFaulted)
        {
            Debug.LogException(searchTask.Exception);
            result = new MCTSAI.SearchResult();
            LastAiSummary = "MCTS failed; AI passed this turn.";
        }
        else
        {
            result = searchTask.Result;
            LastAiSummary = result.Summary;
        }

        MctsCompleted?.Invoke(result);
        LogBattle($"{LastAiSummary}. Planned actions: {result.plan.Count}.");
        yield return new WaitForSecondsRealtime(0.35f);

        int plays = 0;
        foreach (BattleAction planned in result.plan)
        {
            if (plays >= MaxEnemyActions || state.winner != 0) break;

            CardData card = !string.IsNullOrEmpty(planned.cardId)
                ? state.enemy.hand.FirstOrDefault(candidate => candidate.cardId == planned.cardId)
                : state.enemy.hand.FirstOrDefault(candidate => candidate.cardName == planned.cardName);
            if (card == null) continue;

            int lane = Mathf.Clamp(planned.lane, 0, LaneCount - 1);
            if (!BattleRules.TryPlayCard(state, card, lane, out string reason))
            {
                LogBattle($"Enemy play rejected: {card.cardName}, lane {lane + 1}, reason={reason}.");
                continue;
            }

            CardPlayed?.Invoke(card, false);
            plays++;
        }

        FlushEffectLog();
        RefreshUI();
        LogBattle($"Enemy action complete. Cards played: {plays}, energy left: {enemy.currentEnergy}.");
        if (uiManager != null)
            yield return uiManager.PlayDeploymentRevealSequence(
                state.playerDeployments,
                state.enemyDeployments);
        else
            yield return new WaitForSecondsRealtime(0.25f);

        SetPhase(BattlePhase.Resolving);
        int[] playerPowers = new int[LaneCount];
        int[] enemyPowers = new int[LaneCount];
        bool[] contested = new bool[LaneCount];
        for (int lane = 0; lane < LaneCount; lane++)
        {
            playerPowers[lane] = BattleRules.GetLanePower(state.player, lane) +
                state.playerDeployments.Where(deployment => deployment.lane == lane)
                    .Sum(deployment => deployment.card.power);
            enemyPowers[lane] = BattleRules.GetLanePower(state.enemy, lane) +
                state.enemyDeployments.Where(deployment => deployment.lane == lane)
                    .Sum(deployment => deployment.card.power);
            contested[lane] = playerPowers[lane] > 0 && enemyPowers[lane] > 0;
        }

        for (int lane = 0; lane < LaneCount; lane++)
        {
            if (contested[lane])
                LaneCombatResolved?.Invoke(lane, playerPowers[lane], enemyPowers[lane]);
        }

        yield return new WaitForSecondsRealtime(0.9f);
        BattleRules.ApplyAction(state, new BattleAction { endTurn = true });
        FlushEffectLog();
        SyncLaneOccupancy();
        RefreshUI();
        LogLaneState("combat resolved");

        BattleOutcome outcome = BattleRules.GetOutcome(state);
        if (outcome != BattleOutcome.None)
        {
            string message = outcome == BattleOutcome.PlayerVictory ? "玩家获胜！" :
                outcome == BattleOutcome.EnemyVictory ? "敌方获胜！" : "回合上限，平局。";
            GameOver(outcome, message);
            yield break;
        }

        yield return new WaitForSecondsRealtime(0.6f);
        SetPhase(BattlePhase.PlayerTurn);
        SyncLaneOccupancy();
        RefreshUI();
        LogBattle($"Round {state.roundNumber} started. Player energy: {player.currentEnergy}, enemy energy: {enemy.currentEnergy}.");
    }

    /// <summary>Ends the battle as a defeat and records it in progress.</summary>
    public void Surrender()
    {
        if (isGameOver) return;
        GameOver(BattleOutcome.EnemyVictory, "你已撤离战场。");
    }

    private void GameOver(BattleOutcome outcome, string message)
    {
        if (isGameOver) return;

        SetPhase(BattlePhase.GameOver);
        FlushEffectLog();
        LogBattle($"Game over: {outcome} ({message})");
        GameOverMessage?.Invoke(outcome, message);
        if (CollectionManager.Instance != null)
            CollectionManager.Instance.ApplyBattleOutcome(outcome);
        if (uiManager != null)
            uiManager.OnGameOver();
    }

    private void SyncLaneOccupancy()
    {
        if (uiManager == null || state == null) return;

        for (int lane = 0; lane < LaneCount; lane++)
            uiManager.laneOccupiedThisRound[lane] = state.laneOwner[lane] != 0;
    }

    private void RefreshUI()
    {
        if (uiManager == null || state == null)
        {
            Debug.LogError($"{LogTag} UIManager or BattleState is not assigned.");
            return;
        }

        uiManager.RefreshAll(state.player, state.enemy, state.playerDeployments, state.enemyDeployments);
    }

    private void LogLaneState(string phase)
    {
        LogBattle($"===== lane state: {phase} =====");
        for (int lane = 0; lane < LaneCount; lane++)
        {
            string playerCreatures = string.Join(", ", state.player.lanes[lane]
                .Select(creature => $"{creature.baseCard.cardName}({creature.currentPower}/{creature.currentHealth})"));
            string enemyCreatures = string.Join(", ", state.enemy.lanes[lane]
                .Select(creature => $"{creature.baseCard.cardName}({creature.currentPower}/{creature.currentHealth})"));
            string occupation = state.laneOwner[lane] == 1 ? "player" :
                state.laneOwner[lane] == 2 ? "enemy" : "none";
            LogBattle($"Lane {lane + 1}: player=[{(playerCreatures.Length == 0 ? "empty" : playerCreatures)}], " +
                $"enemy=[{(enemyCreatures.Length == 0 ? "empty" : enemyCreatures)}], owner={occupation}");
        }
    }

    private void SetPhase(BattlePhase phase)
    {
        if (CurrentPhase == phase) return;
        CurrentPhase = phase;
        PhaseChanged?.Invoke(phase);
    }

    private void LogBattle(string message)
    {
        Debug.Log($"{LogTag} {message}");
    }

    /// <summary>Mirrors new rule-layer log entries into the Unity console once.</summary>
    private void FlushEffectLog()
    {
        if (state == null) return;
        while (flushedEffectEntries < state.log.Count)
        {
            BattleLogEntry entry = state.log[flushedEffectEntries++];
            LogBattle(entry.ToString());
        }
    }

    private static void Shuffle(List<CardData> deck, int seed)
    {
        System.Random random = new System.Random(seed);
        for (int i = deck.Count - 1; i > 0; i--)
        {
            int j = random.Next(i + 1);
            (deck[i], deck[j]) = (deck[j], deck[i]);
        }
    }
}
}
