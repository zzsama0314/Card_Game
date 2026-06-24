using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class MCTSAI
{
    public class Node
    {
        public GameStateSnapshot state;
        public Action action;
        public Node parent;
        public List<Node> children = new List<Node>();
        public int visits;
        public float totalScore;
    }

    public struct Action
    {
        public int cardIndex; // -1 表示不出牌
        public int lane;
    }

    public static Action FindBestAction(GameStateSnapshot rootState, int iterations = 500)
    {
        Node root = new Node { state = rootState.Clone() };

        if (root.children.Count == 0 && !IsTerminal(root.state))
            Expand(root);

        for (int i = 0; i < iterations; i++)
        {
            Node node = Select(root);
            float score = Simulate(node.state);
            Backpropagate(node, score);
        }

        if (root.children.Count == 0)
        {
            Debug.LogWarning("[MCTS] 无合法出牌动作，返回不出牌");
            return new Action { cardIndex = -1, lane = -1 };
        }

        Node bestChild = root.children[0];
        foreach (var child in root.children)
            if (child.visits > bestChild.visits)
                bestChild = child;

        return bestChild.action;
    }

    static Node Select(Node node)
    {
        while (node.children.Count > 0)
            node = UCBSelect(node);

        if (!IsTerminal(node.state) && node.children.Count == 0)
        {
            Expand(node);
            if (node.children.Count > 0)
                return node.children[Random.Range(0, node.children.Count)];
        }
        return node;
    }

    static Node UCBSelect(Node node)
    {
        Node best = null;
        double bestValue = double.MinValue;
        foreach (var child in node.children)
        {
            if (child.visits == 0) return child;
            double exploitation = child.totalScore / child.visits;
            double exploration = Mathf.Sqrt(2 * Mathf.Log(node.visits) / child.visits);
            double ucb = exploitation + exploration;
            if (ucb > bestValue) { bestValue = ucb; best = child; }
        }
        return best;
    }

    static void Expand(Node node)
    {
        List<Action> actions = GetPossibleActions(node.state);
        foreach (var action in actions)
        {
            GameStateSnapshot next = node.state.Clone();
            ApplyAction(next, action);
            node.children.Add(new Node { state = next, action = action, parent = node });
        }
    }

    static float Simulate(GameStateSnapshot state)
    {
        int maxSteps = 50;
        int steps = 0;
        while (!IsTerminal(state) && steps < maxSteps)
        {
            List<Action> actions = GetPossibleActions(state);
            if (actions.Count == 0) break;

            if (state.isPlayerTurn)
            {
                Action playerAction = ChoosePlayerAction(state, actions);
                ApplyAction(state, playerAction);
            }
            else
            {
                ApplyAction(state, actions[Random.Range(0, actions.Count)]);
            }
            steps++;
        }
        return GetReward(state);
    }

    static Action ChoosePlayerAction(GameStateSnapshot state, List<Action> actions)
    {
        List<Action> realActions = actions.Where(a => a.cardIndex >= 0).ToList();
        if (realActions.Count == 0)
            return actions[Random.Range(0, actions.Count)];

        Action best = realActions[0];
        int bestScore = int.MinValue;
        foreach (var action in realActions)
        {
            CardData card = state.player.hand[action.cardIndex];
            int currentPlayerPower = state.player.lanes[action.lane].Sum(c => c.currentPower);
            int currentEnemyPower = state.enemy.lanes[action.lane].Sum(c => c.currentPower);
            int futurePower = currentPlayerPower + card.power;
            int diff = futurePower - currentEnemyPower;
            int score = diff > 0 ? diff + 100 : diff;
            if (state.enemy.lanes[action.lane].Count > 0 && futurePower >= currentEnemyPower)
                score += 50;
            if (score > bestScore) { bestScore = score; best = action; }
        }
        return best;
    }

    static void Backpropagate(Node node, float score)
    {
        while (node != null)
        {
            node.visits++;
            node.totalScore += score;
            node = node.parent;
        }
    }

    static List<Action> GetPossibleActions(GameStateSnapshot state)
    {
        List<Action> actions = new List<Action>();
        PlayerSnapshot currentPlayer = state.isPlayerTurn ? state.player : state.enemy;

        for (int i = 0; i < currentPlayer.hand.Count; i++)
        {
            if (currentPlayer.hand[i].cost <= currentPlayer.currentEnergy)
            {
                for (int lane = 0; lane < 3; lane++)
                    actions.Add(new Action { cardIndex = i, lane = lane });
            }
        }

        if (actions.Count == 0)
            actions.Add(new Action { cardIndex = -1, lane = -1 });

        return actions;
    }

    static void ApplyAction(GameStateSnapshot state, Action action)
    {
        PlayerSnapshot currentPlayer = state.isPlayerTurn ? state.player : state.enemy;

        if (action.cardIndex >= 0 && action.cardIndex < currentPlayer.hand.Count)
        {
            CardData card = currentPlayer.hand[action.cardIndex];
            currentPlayer.hand.RemoveAt(action.cardIndex);
            currentPlayer.currentEnergy -= card.cost;
            if (card.cardType == CardType.Creature)
            {
                currentPlayer.lanes[action.lane].Add(new CreatureOnBoard
                {
                    baseCard = CloneCard(card),
                    currentPower = card.power,
                    currentHealth = card.health
                });
            }
        }

        ResolveCombatSnapshot(state);

        state.isPlayerTurn = !state.isPlayerTurn;
        if (state.isPlayerTurn) state.roundNumber++;

        PlayerSnapshot nextPlayer = state.isPlayerTurn ? state.player : state.enemy;
        nextPlayer.maxEnergy = Mathf.Min(state.roundNumber, 10);
        nextPlayer.currentEnergy = nextPlayer.maxEnergy;
        DrawCardSnapshot(nextPlayer);
    }

    static void ResolveCombatSnapshot(GameStateSnapshot state)
    {
        bool[] playerPresentBefore = new bool[3];
        bool[] enemyPresentBefore = new bool[3];
        for (int i = 0; i < 3; i++)
        {
            playerPresentBefore[i] = state.player.lanes[i].Count > 0;
            enemyPresentBefore[i] = state.enemy.lanes[i].Count > 0;
        }

        for (int i = 0; i < 3; i++)
        {
            if (playerPresentBefore[i] && enemyPresentBefore[i])
            {
                int playerPower = 0, enemyPower = 0;
                foreach (var c in state.player.lanes[i]) playerPower += c.currentPower;
                foreach (var c in state.enemy.lanes[i]) enemyPower += c.currentPower;
                ApplyDamage(state.player.lanes[i], enemyPower);
                ApplyDamage(state.enemy.lanes[i], playerPower);
            }
        }

        for (int i = 0; i < 3; i++)
        {
            state.player.lanes[i].RemoveAll(c => c.currentHealth <= 0);
            state.enemy.lanes[i].RemoveAll(c => c.currentHealth <= 0);
        }
    }

    static void ApplyDamage(List<CreatureOnBoard> creatures, int damage)
    {
        if (creatures.Count == 0) return;
        int per = damage / creatures.Count;
        int rem = damage % creatures.Count;
        foreach (var c in creatures) c.currentHealth -= per;
        if (rem > 0) creatures[0].currentHealth -= rem;
    }

    static void DrawCardSnapshot(PlayerSnapshot player)
    {
        if (player.deck.Count > 0)
        {
            CardData drawn = player.deck[0];
            player.deck.RemoveAt(0);
            player.hand.Add(drawn);
        }
    }

    static bool IsTerminal(GameStateSnapshot state)
    {
        int playerLanes = 0, enemyLanes = 0;
        for (int i = 0; i < 3; i++)
        {
            bool playerHas = state.player.lanes[i].Count > 0;
            bool enemyHas = state.enemy.lanes[i].Count > 0;
            if (playerHas && !enemyHas) playerLanes++;
            else if (enemyHas && !playerHas) enemyLanes++;
        }
        return playerLanes >= 2 || enemyLanes >= 2;
    }

    static float GetReward(GameStateSnapshot state)
    {
        int playerLanes = 0, enemyLanes = 0;
        for (int i = 0; i < 3; i++)
        {
            bool playerHas = state.player.lanes[i].Count > 0;
            bool enemyHas = state.enemy.lanes[i].Count > 0;
            if (playerHas && !enemyHas) playerLanes++;
            else if (enemyHas && !playerHas) enemyLanes++;
        }
        if (enemyLanes >= 2) return 1f;
        if (playerLanes >= 2) return 0f;
        return 0.5f;
    }

    private static CardData CloneCard(CardData original)
    {
        return new CardData
        {
            cardName = original.cardName,
            cost = original.cost,
            power = original.power,
            health = original.health,
            cardType = original.cardType,
            description = original.description,
            keywords = original.keywords != null ? new List<string>(original.keywords) : null
        };
    }
}