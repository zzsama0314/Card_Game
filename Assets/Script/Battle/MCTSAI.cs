namespace Game.Battle
{
using Game.Core;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Random = System.Random;

public class MCTSAI
{
    private const double ExplorationWeight = 1.41421356237;
    private const int MaxRolloutSteps = 32;
    private const int MaxPlanActions = 12;
    private const int MinimumIterations = 64;

    public class SearchResult
    {
        public List<BattleAction> plan = new List<BattleAction>();
        public int iterations;
        public int rootVisits;
        public int bestVisits;
        public float winRate;
        public long elapsedMs;

        public string Summary =>
            $"MCTS {iterations} iterations, best visits {bestVisits}, win rate {winRate:P0}, {elapsedMs} ms";
    }

    private class Node
    {
        public BattleState state;
        public BattleAction action;
        public Node parent;
        public List<Node> children = new List<Node>();
        public int visits;
        public float totalScore;
    }

    public static SearchResult FindBestTurn(
        BattleState rootState,
        int timeBudgetMs = 300,
        int maxIterations = 2000,
        int? randomSeed = null)
    {
        Stopwatch stopwatch = Stopwatch.StartNew();
        Random random = new Random(randomSeed ?? (Environment.TickCount ^ rootState.roundNumber));
        Node root = new Node { state = rootState.Clone() };
        Expand(root);

        SearchResult result = new SearchResult();
        if (root.children.Count == 0)
        {
            result.elapsedMs = stopwatch.ElapsedMilliseconds;
            return result;
        }

        while (result.iterations < maxIterations &&
               (result.iterations < MinimumIterations || stopwatch.ElapsedMilliseconds < timeBudgetMs))
        {
            Node node = Select(root, random);
            float score = Rollout(node.state, random);
            Backpropagate(node, score);
            result.iterations++;
        }

        Node bestChild = SelectBestChild(root);
        result.rootVisits = root.visits;
        result.bestVisits = bestChild != null ? bestChild.visits : 0;
        result.winRate = bestChild != null && bestChild.visits > 0
            ? bestChild.totalScore / bestChild.visits
            : 0f;
        result.plan = ExtractPlan(root);
        result.elapsedMs = stopwatch.ElapsedMilliseconds;
        return result;
    }

    private static Node Select(Node node, Random random)
    {
        while (true)
        {
            if (node.state.winner != 0) return node;

            if (node.children.Count == 0)
                Expand(node);

            if (node.children.Count == 0) return node;

            List<Node> unvisited = node.children.Where(child => child.visits == 0).ToList();
            if (unvisited.Count > 0)
                return unvisited[random.Next(unvisited.Count)];

            node = SelectBestUcb(node);
        }
    }

    private static Node SelectBestUcb(Node node)
    {
        Node best = node.children[0];
        double bestValue = double.MinValue;

        foreach (Node child in node.children)
        {
            double exploitation = child.visits > 0
                ? child.totalScore / child.visits
                : 0.5;
            if (node.state.isPlayerTurn)
                exploitation = 1.0 - exploitation;
            double exploration = ExplorationWeight *
                Math.Sqrt(Math.Log(node.visits + 1) / Math.Max(1, child.visits));
            double value = exploitation + exploration;
            if (value > bestValue)
            {
                bestValue = value;
                best = child;
            }
        }

        return best;
    }

    private static Node SelectBestChild(Node node)
    {
        return node.children
            .OrderByDescending(child => child.visits)
            .ThenByDescending(child =>
            {
                double score = child.visits > 0
                    ? child.totalScore / child.visits
                    : 0.5;
                return node.state.isPlayerTurn ? 1.0 - score : score;
            })
            .FirstOrDefault();
    }

    private static void Expand(Node node)
    {
        if (node.state.winner != 0) return;

        foreach (BattleAction action in BattleRules.GetLegalActions(node.state))
        {
            BattleState next = node.state.Clone();
            BattleRules.ApplyAction(next, action);
            node.children.Add(new Node
            {
                state = next,
                action = action,
                parent = node
            });
        }
    }

    private static float Rollout(BattleState state, Random random)
    {
        BattleState simulation = state.Clone();
        int steps = 0;

        while (!BattleRules.IsTerminal(simulation) && steps < MaxRolloutSteps)
        {
            List<BattleAction> actions = BattleRules.GetLegalActions(simulation);
            if (actions.Count == 0) break;

            BattleAction action = ChooseRolloutAction(simulation, actions, random);
            BattleRules.ApplyAction(simulation, action);
            steps++;
        }

        return BattleRules.EvaluateForEnemy(simulation);
    }

    private static BattleAction ChooseRolloutAction(
        BattleState state,
        List<BattleAction> actions,
        Random random)
    {
        List<BattleAction> playable = actions.Where(action => !action.endTurn).ToList();
        if (playable.Count == 0) return actions.First(action => action.endTurn);

        // Keep rollouts varied while still respecting the search objective.
        if (random.NextDouble() < 0.08)
            return actions.First(action => action.endTurn);

        List<BattleAction> topActions = playable
            .Select(action => new
            {
                action,
                score = ScoreOnePly(state, action)
            })
            .OrderByDescending(item => item.score)
            .ThenBy(item => item.action.cardIndex)
            .Take(3)
            .Select(item => item.action)
            .ToList();

        return random.NextDouble() < 0.72
            ? topActions[0]
            : topActions[random.Next(topActions.Count)];
    }

    private static float ScoreOnePly(BattleState state, BattleAction action)
    {
        BattleState next = state.Clone();
        BattleRules.ApplyAction(next, action);
        float score = BattleRules.EvaluateForEnemy(next);

        if (state.isPlayerTurn)
            score = 1f - score;

        return score;
    }

    private static void Backpropagate(Node node, float score)
    {
        while (node != null)
        {
            node.visits++;
            node.totalScore += score;
            node = node.parent;
        }
    }

    private static List<BattleAction> ExtractPlan(Node root)
    {
        List<BattleAction> plan = new List<BattleAction>();
        Node node = root;

        while (node.children.Count > 0 && plan.Count < MaxPlanActions)
        {
            Node best = SelectBestChild(node);
            if (best == null) break;

            bool enemyTurn = !node.state.isPlayerTurn;
            if (enemyTurn && best.action.endTurn) break;

            if (enemyTurn)
            {
                plan.Add(new BattleAction
                {
                    cardId = best.action.cardId,
                    cardName = best.action.cardName,
                    lane = best.action.lane
                });
            }

            node = best;
        }

        return plan;
    }
}
}
