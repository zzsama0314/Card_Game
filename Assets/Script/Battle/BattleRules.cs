namespace Game.Battle
{
using Game.Core;
using System;
using System.Collections.Generic;
using System.Linq;

public struct BattleAction
{
    public int cardIndex;
    public int lane;
    public bool endTurn;
    public string cardId;
    public string cardName;
}

public static class BattleRules
{
    public const int LaneCount = 3;
    public const int MaxHandSize = 10;
    public const int MaxCreaturesPerLane = 5;
    public const int MaxRounds = 30;

    private class SummonedCreature
    {
        public PlayerData owner;
        public PlayerData opponent;
        public int lane;
        public CreatureOnBoard creature;
    }

    public static void StartFirstRound(BattleState state, int startingHandSize)
    {
        state.roundNumber = 1;
        state.isPlayerTurn = true;
        state.winner = 0;
        state.laneOwner = new int[LaneCount];
        state.playerDeployments.Clear();
        state.enemyDeployments.Clear();

        for (int i = 0; i < startingHandSize; i++)
        {
            DrawCard(state, state.player);
            DrawCard(state, state.enemy);
        }

        ResetRoundEnergyAndDraw(state, state.player);
        ResetRoundEnergyAndDraw(state, state.enemy);
        Log(state, "start",
            $"Battle started. Player hand {state.player.hand.Count}, enemy hand {state.enemy.hand.Count}.");
    }

    public static List<BattleAction> GetLegalActions(BattleState state)
    {
        List<BattleAction> actions = new List<BattleAction>();
        if (state.winner != 0) return actions;

        PlayerData actor = state.isPlayerTurn ? state.player : state.enemy;
        PlayerData opponent = state.isPlayerTurn ? state.enemy : state.player;

        for (int i = 0; i < actor.hand.Count; i++)
        {
            CardData card = actor.hand[i];
            if (card.cost > actor.currentEnergy) continue;

            if (card.cardType == CardType.Creature)
            {
                for (int lane = 0; lane < LaneCount; lane++)
                {
                    if (!IsLaneFull(state, actor, lane))
                        actions.Add(new BattleAction { cardIndex = i, lane = lane, cardId = card.cardId, cardName = card.cardName });
                }
                continue;
            }

            if (card.spellTarget == SpellTargetType.None)
            {
                if (IsSpellUseful(actor, opponent, card, 0))
                    actions.Add(new BattleAction { cardIndex = i, lane = 0, cardId = card.cardId, cardName = card.cardName });
                continue;
            }

            for (int lane = 0; lane < LaneCount; lane++)
            {
                if (IsSpellUseful(actor, opponent, card, lane))
                    actions.Add(new BattleAction { cardIndex = i, lane = lane, cardId = card.cardId, cardName = card.cardName });
            }
        }

        actions.Add(new BattleAction { cardIndex = -1, lane = -1, endTurn = true });
        return actions;
    }

    public static BattleAction FindLegalAction(BattleState state, CardData card, int lane)
    {
        if (card == null) return default;

        List<CardData> hand = state.isPlayerTurn ? state.player.hand : state.enemy.hand;
        int handIndex = FindHandIndex(hand, card);
        if (handIndex < 0) return default;

        return GetLegalActions(state).FirstOrDefault(action =>
            !action.endTurn &&
            action.lane == lane &&
            action.cardIndex == handIndex);
    }

    private static int FindHandIndex(List<CardData> hand, CardData card)
    {
        if (card == null) return -1;
        if (!string.IsNullOrEmpty(card.cardId))
            return hand.FindIndex(candidate => candidate != null && candidate.cardId == card.cardId);
        return hand.IndexOf(card);
    }

    private static bool ContainsCard(List<CardData> hand, CardData card)
    {
        if (card == null) return false;
        if (!string.IsNullOrEmpty(card.cardId))
            return hand.Any(candidate => candidate != null && candidate.cardId == card.cardId);
        return hand.Contains(card);
    }

    /// <summary>
    /// Validates a play for whichever side is currently acting. Both the player
    /// and the AI go through this same gate.
    /// </summary>
    public static bool CanPlayCard(BattleState state, CardData card, int lane, out string reason)
    {
        if (state.winner != 0)
        {
            reason = "Battle is already over.";
            return false;
        }

        PlayerData actor = state.isPlayerTurn ? state.player : state.enemy;
        PlayerData opponent = state.isPlayerTurn ? state.enemy : state.player;

        if (card == null || !ContainsCard(actor.hand, card))
        {
            reason = "Card is not in hand.";
            return false;
        }
        if (lane < 0 || lane >= LaneCount)
        {
            reason = "Invalid lane.";
            return false;
        }
        if (card.cost > actor.currentEnergy)
        {
            reason = "Not enough energy.";
            return false;
        }
        if (card.cardType == CardType.Creature && IsLaneFull(state, actor, lane))
        {
            reason = $"Lane {lane + 1} already has {MaxCreaturesPerLane} creatures.";
            return false;
        }
        if (card.cardType == CardType.Spell && !IsSpellUseful(actor, opponent, card, lane))
        {
            reason = "Spell has no valid target.";
            return false;
        }

        reason = string.Empty;
        return true;
    }

    /// <summary>
    /// Single play entry point used by both the player and the AI: validate,
    /// resolve through the legal-action list, then apply.
    /// </summary>
    public static bool TryPlayCard(BattleState state, CardData card, int lane, out string reason)
    {
        if (!CanPlayCard(state, card, lane, out reason))
            return false;

        BattleAction action = FindLegalAction(state, card, lane);
        if (action.cardName == null)
        {
            reason = "No matching legal action.";
            return false;
        }

        ApplyAction(state, action);
        return true;
    }

    public static void ApplyAction(BattleState state, BattleAction action)
    {
        if (state.winner != 0) return;

        if (action.endTurn)
        {
            Log(state, "turn",
                $"{(state.isPlayerTurn ? "Player" : "Enemy")} ends turn {state.roundNumber}.");
            EndTurn(state);
            return;
        }

        PlayerData actor = state.isPlayerTurn ? state.player : state.enemy;
        PlayerData opponent = state.isPlayerTurn ? state.enemy : state.player;
        if (action.cardIndex < 0 || action.cardIndex >= actor.hand.Count) return;
        if (action.lane < 0 || action.lane >= LaneCount) return;

        CardData card = actor.hand[action.cardIndex];
        if (card.cost > actor.currentEnergy) return;
        if (card.cardType == CardType.Spell && !IsSpellUseful(actor, opponent, card, action.lane))
            return;
        if (card.cardType == CardType.Creature && IsLaneFull(state, actor, action.lane))
        {
            Log(state, "rejected",
                $"{(state.isPlayerTurn ? "Player" : "Enemy")} cannot deploy {card.cardName}: lane {action.lane + 1} is full.");
            return;
        }

        int energyBefore = actor.currentEnergy;
        actor.hand.RemoveAt(action.cardIndex);
        actor.currentEnergy -= card.cost;
        Log(state, "play",
            $"{(state.isPlayerTurn ? "Player" : "Enemy")} plays {card.cardName} (#{card.cardId}) on lane {action.lane + 1} " +
            $"for {card.cost} energy ({energyBefore} -> {actor.currentEnergy}).");

        if (card.cardType == CardType.Spell)
        {
            ResolveSpell(state, actor, opponent, card, action.lane);
            actor.discardPile.Add(card);
            InvalidateLaneOwners(state);
        }
        else
        {
            List<CardDeployment> deployments = state.isPlayerTurn
                ? state.playerDeployments
                : state.enemyDeployments;
            deployments.Add(new CardDeployment { card = card, lane = action.lane });
        }
    }

    public static bool IsTerminal(BattleState state)
    {
        return state.winner != 0;
    }

    /// <summary>Maps the raw winner field to a structured outcome.</summary>
    public static BattleOutcome GetOutcome(BattleState state)
    {
        if (state == null || state.winner == 0) return BattleOutcome.None;
        if (state.winner == 1) return BattleOutcome.PlayerVictory;
        if (state.winner == 2) return BattleOutcome.EnemyVictory;
        return BattleOutcome.Draw;
    }

    public static float EvaluateForEnemy(BattleState state)
    {
        if (state.winner == 2) return 1f;
        if (state.winner == 1) return 0f;
        if (state.winner == 3) return 0.5f;

        int enemyLanes = 0;
        int playerLanes = 0;
        for (int lane = 0; lane < LaneCount; lane++)
        {
            if (state.laneOwner[lane] == 2) enemyLanes++;
            else if (state.laneOwner[lane] == 1) playerLanes++;
        }

        float score = 0.5f;
        score += (enemyLanes - playerLanes) * 0.14f;
        score += Clamp((BoardPower(state.enemy, state.enemyDeployments) -
            BoardPower(state.player, state.playerDeployments)) * 0.012f, -0.22f, 0.22f);
        score += Clamp((state.enemy.hand.Count - state.player.hand.Count) * 0.008f, -0.06f, 0.06f);
        score += Clamp((state.enemy.currentEnergy - state.player.currentEnergy) * 0.004f, -0.04f, 0.04f);
        return Clamp(score, 0f, 1f);
    }

    public static int GetLanePower(PlayerData owner, int lane)
    {
        return owner.lanes[lane].Sum(creature => creature.currentPower);
    }

    public static bool DrawCard(BattleState state, PlayerData owner)
    {
        if (owner.deck.Count == 0 && owner.discardPile.Count > 0)
        {
            owner.deck.AddRange(owner.discardPile);
            owner.discardPile.Clear();
            Shuffle(state, owner.deck);
            Log(state, "reshuffle",
                $"{ActorName(state, owner)} reshuffles {owner.deck.Count} cards into the deck.");
        }

        if (owner.deck.Count == 0)
        {
            Log(state, "draw", $"{ActorName(state, owner)} has no cards left to draw.");
            return false;
        }

        CardData drawn = owner.deck[0];
        owner.deck.RemoveAt(0);
        bool added = AddCardToHand(state, owner, drawn);
        if (added)
            Log(state, "draw", $"{ActorName(state, owner)} draws {drawn.cardName} (#{drawn.cardId}).");
        return added;
    }

    /// <summary>
    /// Adds a card to hand. A full hand burns the card into the discard pile,
    /// matching the hand-limit rule for draws, returns and deathrattles.
    /// </summary>
    private static bool AddCardToHand(BattleState state, PlayerData owner, CardData card)
    {
        if (card == null) return false;

        if (owner.hand.Count >= MaxHandSize)
        {
            owner.discardPile.Add(card);
            Log(state, "burn",
                $"{ActorName(state, owner)} burns {card.cardName} (#{card.cardId}) because the hand is full ({MaxHandSize}).");
            return false;
        }

        owner.hand.Add(card);
        return true;
    }

    /// <summary>
    /// A lane is full when its living creatures plus this turn's pending
    /// deployments reach MaxCreaturesPerLane.
    /// </summary>
    public static bool IsLaneFull(BattleState state, PlayerData owner, int lane)
    {
        if (state == null || owner == null || lane < 0 || lane >= LaneCount) return true;

        int creatures = owner.lanes[lane].Count(creature => creature != null && creature.currentHealth > 0);
        List<CardDeployment> pending = ReferenceEquals(owner, state.player)
            ? state.playerDeployments
            : state.enemyDeployments;
        creatures += pending.Count(deployment => deployment != null && deployment.lane == lane);
        return creatures >= MaxCreaturesPerLane;
    }

    private static void EndTurn(BattleState state)
    {
        if (state.isPlayerTurn)
        {
            state.isPlayerTurn = false;
            return;
        }

        ResolveCombatTurn(state);
    }

    private static void ResolveCombatTurn(BattleState state)
    {
        Log(state, "combat", $"Round {state.roundNumber} combat begins.");

        List<SummonedCreature> summoned = new List<SummonedCreature>();
        summoned.AddRange(SummonDeployments(state, state.player, state.enemy, state.playerDeployments));
        summoned.AddRange(SummonDeployments(state, state.enemy, state.player, state.enemyDeployments));
        state.playerDeployments.Clear();
        state.enemyDeployments.Clear();

        ResolveCharge(state, summoned);
        ResolveCombat(state);
        CleanupDeaths(state, state.player);
        CleanupDeaths(state, state.enemy);
        UpdateLaneOwnership(state);
        LogLaneOwners(state);
        CheckWinner(state);
        if (state.winner != 0)
        {
            Log(state, "result", DescribeResult(state));
            return;
        }

        state.isPlayerTurn = true;
        state.roundNumber++;
        ResetRoundEnergyAndDraw(state, state.player);
        ResetRoundEnergyAndDraw(state, state.enemy);
        Log(state, "round",
            $"Round {state.roundNumber} begins. Energy player {state.player.currentEnergy}, enemy {state.enemy.currentEnergy}.");
    }

    private static string DescribeResult(BattleState state)
    {
        if (state.winner == 3)
            return $"Battle ends in a draw at the round limit ({state.roundNumber} rounds).";
        string side = state.winner == 1 ? "Player" : "Enemy";
        return $"{side} wins at round {state.roundNumber}.";
    }

    private static void LogLaneOwners(BattleState state)
    {
        for (int lane = 0; lane < LaneCount; lane++)
        {
            Log(state, "lane",
                $"Lane {lane + 1} owner: {OwnerLabel(state.laneOwner[lane])} " +
                $"(player power {GetLanePower(state.player, lane)}, enemy power {GetLanePower(state.enemy, lane)}).");
        }
    }

    private static string OwnerLabel(int owner)
    {
        return owner == 1 ? "player" : owner == 2 ? "enemy" : "neutral";
    }

    private static void ResetRoundEnergyAndDraw(BattleState state, PlayerData player)
    {
        player.maxEnergy = Math.Min(state.roundNumber, 10);
        player.currentEnergy = player.maxEnergy;
        DrawCard(state, player);
    }

    private static List<SummonedCreature> SummonDeployments(
        BattleState state,
        PlayerData owner,
        PlayerData opponent,
        List<CardDeployment> deployments)
    {
        List<SummonedCreature> summoned = new List<SummonedCreature>();
        foreach (CardDeployment deployment in deployments)
        {
            if (deployment.card == null || deployment.card.cardType != CardType.Creature) continue;
            if (deployment.lane < 0 || deployment.lane >= LaneCount) continue;

            CreatureOnBoard creature = new CreatureOnBoard
            {
                baseCard = deployment.card.Clone(),
                currentPower = deployment.card.power,
                currentHealth = deployment.card.health
            };

            owner.lanes[deployment.lane].Add(creature);
            Log(state, "summon",
                $"{ActorName(state, owner)} summons {creature.baseCard.cardName} on lane {deployment.lane + 1} " +
                $"({creature.currentPower}/{creature.currentHealth}).");
            ResolveSupport(state, owner, deployment.lane, creature);
            summoned.Add(new SummonedCreature
            {
                owner = owner,
                opponent = opponent,
                lane = deployment.lane,
                creature = creature
            });
        }
        return summoned;
    }

    private static void ResolveSupport(
        BattleState state,
        PlayerData owner,
        int lane,
        CreatureOnBoard summoned)
    {
        CardData card = summoned.baseCard;
        if (card.supportAttackBonus <= 0 && card.supportHealthBonus <= 0) return;

        CreatureOnBoard ally = owner.lanes[lane]
            .Where(creature => creature != summoned && creature.currentHealth > 0)
            .OrderByDescending(creature => creature.currentPower)
            .FirstOrDefault();
        if (ally == null) return;

        ally.currentPower += card.supportAttackBonus;
        ally.currentHealth += card.supportHealthBonus;
        Log(state, "support",
            $"{card.cardName} grants {ally.baseCard.cardName} +{card.supportAttackBonus} attack / " +
            $"+{card.supportHealthBonus} health (now {ally.currentPower}/{ally.currentHealth}).");
    }

    private static void ResolveCharge(BattleState state, List<SummonedCreature> summoned)
    {
        foreach (SummonedCreature entry in summoned)
        {
            if (entry.creature.currentHealth <= 0) continue;
            if (!entry.creature.baseCard.HasKeyword("Charge")) continue;
            if (entry.opponent.lanes[entry.lane].Count == 0) continue;

            Log(state, "charge",
                $"{entry.creature.baseCard.cardName} charges lane {entry.lane + 1} for {entry.creature.currentPower} damage.");
            ApplyDamage(state, entry.opponent.lanes[entry.lane], entry.creature.currentPower);
            CleanupDeathsForLane(state, entry.opponent, entry.lane);
        }
    }

    private static void ResolveCombat(BattleState state)
    {
        for (int lane = 0; lane < LaneCount; lane++)
        {
            if (state.player.lanes[lane].Count == 0 || state.enemy.lanes[lane].Count == 0) continue;

            int playerPower = state.player.lanes[lane].Sum(GetCombatPower);
            int enemyPower = state.enemy.lanes[lane].Sum(GetCombatPower);
            Log(state, "combat",
                $"Lane {lane + 1}: player power {playerPower} vs enemy power {enemyPower}.");
            ApplyDamage(state, state.player.lanes[lane], enemyPower);
            ApplyDamage(state, state.enemy.lanes[lane], playerPower);
        }
    }

    private static int GetCombatPower(CreatureOnBoard creature)
    {
        int power = creature.currentPower;
        if (creature.baseCard.HasKeyword("Frenzy"))
            power += creature.baseCard.frenzyBonus;
        return Math.Max(0, power);
    }

    private static void ApplyDamage(BattleState state, List<CreatureOnBoard> creatures, int damage)
    {
        if (damage <= 0 || creatures.Count == 0) return;

        List<CreatureOnBoard> guards = creatures.Where(IsGuard).ToList();
        int remaining = ApplyDamageToGroup(state, guards, damage);
        if (remaining > 0)
            ApplyDamageToGroup(state, creatures.Where(creature => !IsGuard(creature)).ToList(), remaining);
    }

    private static int ApplyDamageToGroup(
        BattleState state,
        List<CreatureOnBoard> creatures,
        int damage)
    {
        List<CreatureOnBoard> targets = creatures.Where(creature => creature.currentHealth > 0).ToList();
        if (damage <= 0 || targets.Count == 0) return damage;

        int groupHealth = targets.Sum(creature => Math.Max(0, creature.currentHealth));
        int appliedDamage = Math.Min(damage, groupHealth);
        int perTarget = appliedDamage / targets.Count;
        int remainder = appliedDamage % targets.Count;
        for (int i = 0; i < targets.Count; i++)
            DamageCreature(state, targets[i], perTarget + (i == 0 ? remainder : 0));
        return damage - appliedDamage;
    }

    private static void DamageCreature(BattleState state, CreatureOnBoard creature, int amount)
    {
        if (amount <= 0) return;

        int before = creature.currentHealth;
        creature.currentHealth -= amount;
        if (creature.currentHealth > 0)
        {
            Log(state, "damage",
                $"{creature.baseCard.cardName} takes {amount} damage ({before} -> {creature.currentHealth}).");
            return;
        }

        bool survives = creature.baseCard.HasKeyword("Tenacious") && !creature.tenacityUsed;
        if (survives)
        {
            creature.currentHealth = 1;
            creature.tenacityUsed = true;
            Log(state, "tenacious",
                $"{creature.baseCard.cardName} takes lethal damage and survives at 1 health (Tenacious).");
            return;
        }

        Log(state, "damage",
            $"{creature.baseCard.cardName} takes {amount} damage ({before} -> {creature.currentHealth}).");
    }

    private static bool IsGuard(CreatureOnBoard creature)
    {
        return creature.currentHealth > 0 && creature.baseCard.HasKeyword("Guard");
    }

    private static void CleanupDeaths(BattleState state, PlayerData owner)
    {
        for (int lane = 0; lane < LaneCount; lane++)
            CleanupDeathsForLane(state, owner, lane);
    }

    private static void CleanupDeathsForLane(BattleState state, PlayerData owner, int lane)
    {
        for (int i = owner.lanes[lane].Count - 1; i >= 0; i--)
        {
            CreatureOnBoard creature = owner.lanes[lane][i];
            if (creature.currentHealth > 0) continue;

            owner.lanes[lane].RemoveAt(i);
            owner.discardPile.Add(creature.baseCard);
            Log(state, "death",
                $"{ActorName(state, owner)}'s {creature.baseCard.cardName} dies on lane {lane + 1}" +
                (creature.baseCard.deathrattleDraw > 0
                    ? $" (deathrattle: draw {creature.baseCard.deathrattleDraw})."
                    : "."));
            for (int draw = 0; draw < creature.baseCard.deathrattleDraw; draw++)
                DrawCard(state, owner);
        }
    }

    private static void UpdateLaneOwnership(BattleState state)
    {
        for (int lane = 0; lane < LaneCount; lane++)
        {
            bool playerHas = state.player.lanes[lane].Count > 0;
            bool enemyHas = state.enemy.lanes[lane].Count > 0;

            if (!playerHas && !enemyHas)
            {
                state.laneOwner[lane] = 0;
                continue;
            }
            if (playerHas && !enemyHas)
            {
                state.laneOwner[lane] = 1;
                continue;
            }
            if (enemyHas && !playerHas)
            {
                state.laneOwner[lane] = 2;
                continue;
            }

            int playerPower = GetLanePower(state.player, lane);
            int enemyPower = GetLanePower(state.enemy, lane);
            state.laneOwner[lane] = playerPower > enemyPower ? 1 :
                enemyPower > playerPower ? 2 : 0;
        }
    }

    private static void CheckWinner(BattleState state)
    {
        int playerLanes = 0;
        int enemyLanes = 0;
        for (int lane = 0; lane < LaneCount; lane++)
        {
            if (state.laneOwner[lane] == 1) playerLanes++;
            else if (state.laneOwner[lane] == 2) enemyLanes++;
        }

        if (playerLanes >= 2)
        {
            state.winner = 1;
            Log(state, "winner", $"Player controls {playerLanes} lanes.");
            return;
        }
        if (enemyLanes >= 2)
        {
            state.winner = 2;
            Log(state, "winner", $"Enemy controls {enemyLanes} lanes.");
            return;
        }

        if (state.roundNumber < MaxRounds) return;

        // Round limit: more controlled lanes wins, then total board power.
        // A perfect tie is a draw instead of an endless game.
        int playerPower = 0;
        int enemyPower = 0;
        for (int lane = 0; lane < LaneCount; lane++)
        {
            playerPower += GetLanePower(state.player, lane);
            enemyPower += GetLanePower(state.enemy, lane);
        }

        if (playerLanes != enemyLanes)
            state.winner = playerLanes > enemyLanes ? 1 : 2;
        else if (playerPower != enemyPower)
            state.winner = playerPower > enemyPower ? 1 : 2;
        else
            state.winner = 3;

        Log(state, "winner",
            $"Round limit {MaxRounds} reached: lanes {playerLanes}-{enemyLanes}, " +
            $"power {playerPower}-{enemyPower} -> " +
            $"{(state.winner == 3 ? "draw" : OwnerLabel(state.winner))}.");
    }

    private static void InvalidateLaneOwners(BattleState state)
    {
        for (int lane = 0; lane < LaneCount; lane++)
        {
            if (state.laneOwner[lane] == 1 && state.player.lanes[lane].Count == 0)
                state.laneOwner[lane] = 0;
            else if (state.laneOwner[lane] == 2 && state.enemy.lanes[lane].Count == 0)
                state.laneOwner[lane] = 0;
        }
    }

    private static void ResolveSpell(
        BattleState state,
        PlayerData actor,
        PlayerData opponent,
        CardData card,
        int lane)
    {
        switch (card.spellEffect)
        {
            case SpellEffectType.DamageEnemyCreature:
            {
                CreatureOnBoard target = SelectTarget(opponent, lane);
                if (target == null)
                {
                    Log(state, "spell", $"{card.cardName} finds no target on lane {lane + 1}.");
                    break;
                }
                Log(state, "spell",
                    $"{card.cardName} hits {target.baseCard.cardName} on lane {lane + 1} for {card.effectValue}.");
                DamageCreature(state, target, card.effectValue);
                CleanupDeathsForLane(state, opponent, lane);
                break;
            }
            case SpellEffectType.GainEnergy:
                actor.currentEnergy += card.effectValue;
                Log(state, "spell",
                    $"{card.cardName} grants {card.effectValue} energy (now {actor.currentEnergy}).");
                break;
            case SpellEffectType.DestroyWeakEnemyLane:
            {
                List<CreatureOnBoard> targets = opponent.lanes[lane]
                    .Where(creature => creature.currentPower <= card.effectValue)
                    .ToList();
                Log(state, "spell",
                    $"{card.cardName} destroys {targets.Count} creature(s) with power <= {card.effectValue} " +
                    $"on lane {lane + 1}.");
                foreach (CreatureOnBoard target in targets)
                    DestroyCreature(state, target);
                CleanupDeathsForLane(state, opponent, lane);
                break;
            }
            case SpellEffectType.ReturnLaneToHands:
            {
                int actorReturned = ReturnLaneToHands(state, actor, lane);
                int opponentReturned = ReturnLaneToHands(state, opponent, lane);
                Log(state, "spell",
                    $"{card.cardName} returns {actorReturned} {ActorName(state, actor)} and " +
                    $"{opponentReturned} {ActorName(state, opponent)} creature(s) from lane {lane + 1}.");
                break;
            }
            case SpellEffectType.DamageAllEnemies:
                Log(state, "spell",
                    $"{card.cardName} deals {card.effectValue} damage to all {ActorName(state, opponent)} creatures.");
                for (int currentLane = 0; currentLane < LaneCount; currentLane++)
                    ApplyDamage(state, opponent.lanes[currentLane], card.effectValue);
                for (int currentLane = 0; currentLane < LaneCount; currentLane++)
                    CleanupDeathsForLane(state, opponent, currentLane);
                break;
            case SpellEffectType.DestroyEnemyCreature:
            {
                CreatureOnBoard target = SelectTarget(opponent, lane);
                if (target == null)
                {
                    Log(state, "spell", $"{card.cardName} finds no target on lane {lane + 1}.");
                    break;
                }
                Log(state, "spell",
                    $"{card.cardName} destroys {target.baseCard.cardName} on lane {lane + 1}.");
                DestroyCreature(state, target);
                CleanupDeathsForLane(state, opponent, lane);
                break;
            }
            case SpellEffectType.DrawCards:
                Log(state, "spell", $"{card.cardName} draws {card.effectValue} card(s).");
                for (int draw = 0; draw < card.effectValue; draw++)
                    DrawCard(state, actor);
                break;
            case SpellEffectType.ReturnStrongestEnemy:
            {
                CreatureOnBoard strongest = null;
                int strongestLane = -1;
                for (int currentLane = 0; currentLane < LaneCount; currentLane++)
                {
                    foreach (CreatureOnBoard creature in opponent.lanes[currentLane])
                    {
                        if (strongest == null || creature.currentPower > strongest.currentPower)
                        {
                            strongest = creature;
                            strongestLane = currentLane;
                        }
                    }
                }

                if (strongest == null)
                {
                    Log(state, "spell", $"{card.cardName} finds no enemy creature.");
                    break;
                }

                opponent.lanes[strongestLane].Remove(strongest);
                bool added = AddCardToHand(state, opponent, strongest.baseCard);
                Log(state, "spell",
                    $"{card.cardName} returns {strongest.baseCard.cardName} to {ActorName(state, opponent)} hand" +
                    (added ? "." : " (burned, hand full)."));
                break;
            }
        }
    }

    private static void DestroyCreature(BattleState state, CreatureOnBoard creature)
    {
        creature.currentHealth = 0;
        creature.tenacityUsed = true;
        Log(state, "destroy", $"{creature.baseCard.cardName} is destroyed.");
    }

    private static CreatureOnBoard SelectTarget(PlayerData opponent, int lane)
    {
        return opponent.lanes[lane]
            .Where(creature => creature.currentHealth > 0)
            .OrderByDescending(creature => creature.currentPower)
            .ThenBy(creature => creature.currentHealth)
            .FirstOrDefault();
    }

    private static int ReturnLaneToHands(BattleState state, PlayerData owner, int lane)
    {
        int returned = 0;
        for (int i = owner.lanes[lane].Count - 1; i >= 0; i--)
        {
            CardData card = owner.lanes[lane][i].baseCard;
            owner.lanes[lane].RemoveAt(i);
            bool added = AddCardToHand(state, owner, card);
            if (added)
                Log(state, "return", $"{card.cardName} returns to {ActorName(state, owner)} hand.");
            returned++;
        }
        return returned;
    }

    private static bool IsSpellUseful(
        PlayerData actor,
        PlayerData opponent,
        CardData card,
        int lane)
    {
        if (lane < 0 || lane >= LaneCount) return false;

        switch (card.spellEffect)
        {
            case SpellEffectType.DamageEnemyCreature:
            case SpellEffectType.DestroyEnemyCreature:
                return opponent.lanes[lane].Count > 0;
            case SpellEffectType.DestroyWeakEnemyLane:
                return opponent.lanes[lane].Any(creature => creature.currentPower <= card.effectValue);
            case SpellEffectType.ReturnLaneToHands:
                return actor.lanes[lane].Count > 0 || opponent.lanes[lane].Count > 0;
            case SpellEffectType.DamageAllEnemies:
            case SpellEffectType.ReturnStrongestEnemy:
                return opponent.lanes.Sum(creatureList => creatureList.Count) > 0;
            case SpellEffectType.DrawCards:
                return actor.deck.Count > 0 || actor.discardPile.Count > 0;
            case SpellEffectType.GainEnergy:
                return true;
            default:
                return false;
        }
    }

    private static float BoardPower(PlayerData owner, List<CardDeployment> deployments)
    {
        float power = owner.lanes.Sum(lane => lane.Sum(creature => creature.currentPower));
        power += deployments.Sum(deployment => deployment.card.power);
        return power;
    }

    private static void Shuffle(BattleState state, List<CardData> cards)
    {
        Random random = new Random(state.randomSeed);
        for (int i = cards.Count - 1; i > 0; i--)
        {
            int j = random.Next(i + 1);
            (cards[i], cards[j]) = (cards[j], cards[i]);
        }
        state.randomSeed = random.Next();
    }

    private static float Clamp(float value, float min, float max)
    {
        return value < min ? min : value > max ? max : value;
    }

    /// <summary>
    /// Writes one structured event when logging is enabled. Cloned states used
    /// by MCTS disable logging, so simulations stay allocation-light.
    /// </summary>
    private static void Log(BattleState state, string type, string message)
    {
        if (state == null || !state.loggingEnabled) return;
        state.log.Add(new BattleLogEntry { round = state.roundNumber, type = type, message = message });
    }

    private static string ActorName(BattleState state, PlayerData owner)
    {
        if (owner == null) return "Nobody";
        return ReferenceEquals(owner, state.player) ? "Player" : "Enemy";
    }
}
}
