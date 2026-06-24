using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

public class BattleManager : MonoBehaviour
{
    public PlayerData player;
    public PlayerData enemy;
    public int roundNumber = 1;
    public UIManager uiManager;

    public List<CardDeployment> playerDeployments = new List<CardDeployment>();
    public List<CardDeployment> enemyDeployments = new List<CardDeployment>();

    private bool isGameOver = false;
    private List<CardData> testDeckPlayer;
    private List<CardData> testDeckEnemy;

    // 持久占领状态：0=无人，1=玩家，2=敌方
    private int[] laneOwner = new int[3];

    public class CardDeployment
    {
        public CardData card;
        public int lane;
    }

    void Awake()
    {
        if (CollectionManager.Instance == null)
        {
            GameObject gm = new GameObject("GameManager_Backup");
            gm.AddComponent<CollectionManager>();
        }

        testDeckPlayer = CollectionManager.Instance != null
            ? CollectionManager.Instance.GetCurrentDeck()
            : TestCardFactory.CreateTestDeck();

        testDeckEnemy = TestCardFactory.CreateTestDeck();
    }

    void Start()
    {
        InitializeGame();
        StartNewRound();
    }

    void InitializeGame()
    {
        player = new PlayerData();
        player.playerName = "You";
        player.deck = new List<CardData>(testDeckPlayer);
        ShuffleDeck(player.deck);

        enemy = new PlayerData();
        enemy.playerName = "Opponent";
        enemy.deck = new List<CardData>(testDeckEnemy);
        ShuffleDeck(enemy.deck);

        for (int i = 0; i < 3; i++)
        {
            DrawCard(player);
            DrawCard(enemy);
            laneOwner[i] = 0; // 初始无人占领
        }
    }

    void ShuffleDeck(List<CardData> deck)
    {
        for (int i = deck.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (deck[i], deck[j]) = (deck[j], deck[i]);
        }
    }

    public void DrawCard(PlayerData owner)
    {
        if (owner.deck.Count > 0)
        {
            CardData drawn = owner.deck[0];
            owner.deck.RemoveAt(0);
            owner.hand.Add(drawn);
        }
    }

    void StartNewRound()
    {
        if (isGameOver) return;

        player.maxEnergy = Mathf.Min(roundNumber, 10);
        player.currentEnergy = player.maxEnergy;
        DrawCard(player);

        enemy.maxEnergy = Mathf.Min(roundNumber, 10);
        enemy.currentEnergy = enemy.maxEnergy;
        DrawCard(enemy);

        playerDeployments.Clear();
        enemyDeployments.Clear();

        // 将持久占领状态同步给 UIManager
        if (uiManager != null)
        {
            for (int i = 0; i < 3; i++)
                uiManager.laneOccupiedThisRound[i] = laneOwner[i] != 0;
        }

        uiManager?.RefreshAll(player, enemy, playerDeployments, enemyDeployments);
    }

    public void PlayerDeployCard(CardData card, int laneIndex)
    {
        if (isGameOver) return;
        if (card.cost > player.currentEnergy) return;

        playerDeployments.Add(new CardDeployment { card = card, lane = laneIndex });
        player.hand.Remove(card);
        player.currentEnergy -= card.cost;

        uiManager?.RefreshAll(player, enemy, playerDeployments, enemyDeployments);
    }

    public void PlayerEndTurn()
    {
        if (isGameOver) return;

        EnemyAction();
        if (isGameOver) return;

        RevealAndCombat();
        if (isGameOver) return;

        roundNumber++;
        StartNewRound();
    }

    void EnemyAction()
    {
        int maxPlays = 10;
        while (maxPlays > 0)
        {
            List<CardData> playable = enemy.hand.FindAll(c => c.cost <= enemy.currentEnergy);
            if (playable.Count == 0) break;
            maxPlays--;

            GameStateSnapshot snap = CreateSnapshotForAI();
            MCTSAI.Action best = MCTSAI.FindBestAction(snap, 500);

            CardData chosen = null;
            int targetLane = 0;

            if (best.cardIndex >= 0 && best.cardIndex < enemy.hand.Count)
            {
                CardData mctsCard = enemy.hand[best.cardIndex];
                if (mctsCard.cost <= enemy.currentEnergy)
                {
                    chosen = mctsCard;
                    targetLane = best.lane;
                }
            }

            if (chosen == null)
            {
                chosen = playable[0];
                foreach (var c in playable) if (c.cardType == CardType.Creature) { chosen = c; break; }

                int bestLane = 0, bestScore = int.MinValue;
                for (int i = 0; i < 3; i++)
                {
                    int myPower = 0, oppPower = 0;
                    foreach (var c in enemy.lanes[i]) myPower += c.currentPower;
                    foreach (var c in player.lanes[i]) oppPower += c.currentPower;
                    int futurePower = myPower + chosen.power;
                    int score = futurePower > oppPower ? futurePower - oppPower + 100 : futurePower - oppPower;
                    if (score > bestScore) { bestScore = score; bestLane = i; }
                }
                targetLane = bestLane;
            }

            enemyDeployments.Add(new CardDeployment { card = chosen, lane = targetLane });
            enemy.hand.Remove(chosen);
            enemy.currentEnergy -= chosen.cost;
        }
    }

    GameStateSnapshot CreateSnapshotForAI()
    {
        var snap = new GameStateSnapshot();
        snap.roundNumber = roundNumber;
        snap.isPlayerTurn = false;
        snap.player = SnapshotPlayer(player);
        snap.enemy = SnapshotPlayer(enemy);
        return snap;
    }

    void RevealAndCombat()
    {
        // 揭示所有部署生物
        foreach (var dep in playerDeployments)
        {
            if (dep.card.cardType == CardType.Creature)
            {
                player.lanes[dep.lane].Add(new CreatureOnBoard
                {
                    baseCard = dep.card,
                    currentPower = dep.card.power,
                    currentHealth = dep.card.health
                });
            }
        }
        foreach (var dep in enemyDeployments)
        {
            if (dep.card.cardType == CardType.Creature)
            {
                enemy.lanes[dep.lane].Add(new CreatureOnBoard
                {
                    baseCard = dep.card,
                    currentPower = dep.card.power,
                    currentHealth = dep.card.health
                });
            }
        }

        playerDeployments.Clear();
        enemyDeployments.Clear();

        PrintLaneState("揭示后、攻击前");

        // 处理攻击与占领
        for (int i = 0; i < 3; i++)
        {
            bool playerHas = player.lanes[i].Count > 0;
            bool enemyHas = enemy.lanes[i].Count > 0;

            if (playerHas && enemyHas)
            {
                // 双方都有生物：攻击
                int playerPower = 0, enemyPower = 0;
                foreach (var c in player.lanes[i]) playerPower += c.currentPower;
                foreach (var c in enemy.lanes[i]) enemyPower += c.currentPower;
                ApplyDamage(player.lanes[i], enemyPower);
                ApplyDamage(enemy.lanes[i], playerPower);

                // 移除死亡生物
                player.lanes[i].RemoveAll(c => c.currentHealth <= 0);
                enemy.lanes[i].RemoveAll(c => c.currentHealth <= 0);

                // 攻击后占领状态变化规则：
                // - 如果原占领方的生物存活，则占领不变。
                // - 如果原占领方的生物死亡，无论进攻方是否存活，该路变为无人占领（因为攻击不能占领）。
                int oldOwner = laneOwner[i];
                if (oldOwner == 1) // 玩家占领
                {
                    // 检查玩家生物是否还有存活
                    if (player.lanes[i].Count == 0) laneOwner[i] = 0; // 玩家被全灭，失去占领
                }
                else if (oldOwner == 2) // 敌方占领
                {
                    if (enemy.lanes[i].Count == 0) laneOwner[i] = 0;
                }
                // 如果原来无人占领，攻击后仍然无人占领（不改变）
            }
            else if (playerHas && !enemyHas)
            {
                // 只有玩家有生物：玩家占领
                laneOwner[i] = 1;
            }
            else if (enemyHas && !playerHas)
            {
                // 只有敌方有生物：敌方占领
                laneOwner[i] = 2;
            }
            // 双方都没有：占领状态不变（保持原状）
        }

        // 移除死亡生物（已经在上面的攻击中处理过，但安全起见再统一清理一次）
        for (int i = 0; i < 3; i++)
        {
            player.lanes[i].RemoveAll(c => c.currentHealth <= 0);
            enemy.lanes[i].RemoveAll(c => c.currentHealth <= 0);
        }

        PrintLaneState("攻击后、死亡移除后");

        // 同步占领状态给 UIManager
        if (uiManager != null)
        {
            for (int i = 0; i < 3; i++)
                uiManager.laneOccupiedThisRound[i] = laneOwner[i] != 0;
        }

        // 刷新 UI
        uiManager?.RefreshAll(player, enemy, null, null);

        // 胜负判定
        int playerLanesWon = 0, enemyLanesWon = 0;
        for (int i = 0; i < 3; i++)
        {
            if (laneOwner[i] == 1) playerLanesWon++;
            else if (laneOwner[i] == 2) enemyLanesWon++;
        }

        if (playerLanesWon >= 2) GameOver("玩家获胜！");
        else if (enemyLanesWon >= 2) GameOver("敌方获胜！");
    }

    void ApplyDamage(List<CreatureOnBoard> creatures, int damage)
    {
        if (creatures.Count == 0) return;
        int per = damage / creatures.Count;
        int rem = damage % creatures.Count;
        foreach (var c in creatures) c.currentHealth -= per;
        if (rem > 0) creatures[0].currentHealth -= rem;
    }

    void PrintLaneState(string phase)
    {
        Debug.Log($"===== 场上状态 [{phase}] =====");
        for (int i = 0; i < 3; i++)
        {
            string playerCreatures = "";
            foreach (var c in player.lanes[i])
                playerCreatures += $"{c.baseCard.cardName}({c.currentPower}/{c.currentHealth}) ";
            string enemyCreatures = "";
            foreach (var c in enemy.lanes[i])
                enemyCreatures += $"{c.baseCard.cardName}({c.currentPower}/{c.currentHealth}) ";

            string occupy = "";
            if (laneOwner[i] == 1) occupy = "玩家占领";
            else if (laneOwner[i] == 2) occupy = "敌方占领";
            else occupy = "无人";

            Debug.Log($"  [{i+1}] 玩家: [{(string.IsNullOrEmpty(playerCreatures) ? "无" : playerCreatures)}] | 敌方: [{(string.IsNullOrEmpty(enemyCreatures) ? "无" : enemyCreatures)}] | {occupy}");
        }
    }

    void GameOver(string message)
    {
        if (isGameOver) return;
        isGameOver = true;
        Debug.Log(message);
        if (message.Contains("玩家获胜") && CollectionManager.Instance != null)
            CollectionManager.Instance.SetRewardAvailable();
        if (uiManager != null) uiManager.OnGameOver();
    }

    // ---------- 快照 ----------
    PlayerSnapshot SnapshotPlayer(PlayerData data)
    {
        var ps = new PlayerSnapshot();
        ps.playerName = data.playerName;
        ps.currentEnergy = data.currentEnergy;
        ps.maxEnergy = data.maxEnergy;
        ps.deck = data.deck.Select(c => CloneCardData(c)).ToList();
        ps.hand = data.hand.Select(c => CloneCardData(c)).ToList();
        ps.lanes = new List<CreatureOnBoard>[3];
        for (int i = 0; i < 3; i++)
            ps.lanes[i] = data.lanes[i].Select(c => CloneCreature(c)).ToList();
        return ps;
    }

    CardData CloneCardData(CardData original) => new CardData
    {
        cardName = original.cardName,
        cost = original.cost,
        power = original.power,
        health = original.health,
        cardType = original.cardType,
        description = original.description,
        keywords = original.keywords != null ? new List<string>(original.keywords) : null
    };

    CreatureOnBoard CloneCreature(CreatureOnBoard original) => new CreatureOnBoard
    {
        baseCard = CloneCardData(original.baseCard),
        currentPower = original.currentPower,
        currentHealth = original.currentHealth
    };
}