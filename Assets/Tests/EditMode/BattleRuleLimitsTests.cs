using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Game.Battle;
using Game.Core;

namespace Game.Tests
{
    /// <summary>
    /// Phase 2 rule limits: hand size, per-lane board size, and the round cap
    /// that guarantees every battle ends in finite time.
    /// </summary>
    public class BattleRuleLimitsTests
    {
        [Test]
        public void DrawingWithFullHandBurnsTheCard()
        {
            BattleState state = CreateState();
            FillHand(state.player);
            state.player.deck.Add(Card("infiltrator"));

            bool added = BattleRules.DrawCard(state, state.player);

            Assert.IsFalse(added);
            Assert.AreEqual(BattleRules.MaxHandSize, state.player.hand.Count);
            Assert.AreEqual(0, state.player.deck.Count);
            Assert.IsTrue(state.player.discardPile.Any(card => card.cardId == "infiltrator"));
        }

        [Test]
        public void ReturnSpellBurnsOverflowWhenHandIsFull()
        {
            BattleState state = CreateState();
            FillHand(state.player);
            state.player.hand.RemoveAt(0);
            state.player.hand.Add(Card("system_reset"));
            AddCreature(state.player, 0, Card("infiltrator"), power: 1, health: 2);
            AddCreature(state.player, 0, Card("firewall_ghost"), power: 0, health: 3);

            PlayCard(state, "system_reset", 0);

            Assert.AreEqual(BattleRules.MaxHandSize, state.player.hand.Count);
            Assert.AreEqual(0, state.player.lanes[0].Count);
            Assert.GreaterOrEqual(state.player.discardPile.Count, 1,
                "The overflow card is burned into the discard pile.");
        }

        [Test]
        public void SixthCreatureInALaneIsNotALegalAction()
        {
            BattleState state = CreateState();
            CardData creature = Card("infiltrator");
            for (int i = 0; i < BattleRules.MaxCreaturesPerLane; i++)
                state.playerDeployments.Add(new CardDeployment { card = creature.Clone(), lane = 0 });
            state.player.hand.Add(creature);

            Assert.IsTrue(BattleRules.IsLaneFull(state, state.player, 0));
            Assert.IsFalse(BattleRules.CanPlayCard(state, creature, 0, out string reason));
            Assert.IsTrue(reason.Contains("creatures"), reason);
            Assert.IsTrue(BattleRules.CanPlayCard(state, creature, 1, out _));
            Assert.IsFalse(
                BattleRules.GetLegalActions(state).Any(action => !action.endTurn && action.lane == 0));
        }

        [Test]
        public void ApplyActionRejectsCreaturePlayIntoFullLane()
        {
            BattleState state = CreateState();
            CardData creature = Card("infiltrator");
            for (int i = 0; i < BattleRules.MaxCreaturesPerLane; i++)
                state.playerDeployments.Add(new CardDeployment { card = creature.Clone(), lane = 0 });
            state.player.hand.Add(creature);

            BattleRules.ApplyAction(state, new BattleAction
            {
                cardIndex = state.player.hand.Count - 1,
                lane = 0,
                cardId = creature.cardId
            });

            Assert.AreEqual(BattleRules.MaxCreaturesPerLane, state.playerDeployments.Count);
            Assert.AreEqual(1, state.player.hand.Count, "A rejected play must not remove the card.");
            Assert.AreEqual(10, state.player.currentEnergy);
        }

        [Test]
        public void RoundLimitEndsAPositionalDraw()
        {
            BattleState state = CreateState();
            state.roundNumber = BattleRules.MaxRounds;

            EndRound(state);

            Assert.AreEqual(3, state.winner, "Equal lanes and equal board power is a draw.");
            Assert.AreEqual(BattleOutcome.Draw, BattleRules.GetOutcome(state));
        }

        [Test]
        public void RoundLimitAwardsMoreControlledLanes()
        {
            BattleState state = CreateState();
            state.roundNumber = BattleRules.MaxRounds;
            AddCreature(state.player, 0, Card("network_sentinel"), power: 2, health: 4);

            EndRound(state);

            Assert.AreEqual(1, state.winner);
        }

        [Test]
        public void RoundLimitBreaksOneOneLaneTieByBoardPower()
        {
            BattleState state = CreateState();
            state.roundNumber = BattleRules.MaxRounds;
            AddCreature(state.player, 0, Card("infiltrator"), power: 2, health: 5);
            AddCreature(state.enemy, 1, Card("infiltrator"), power: 3, health: 5);

            EndRound(state);

            Assert.AreEqual(1, state.laneOwner[0]);
            Assert.AreEqual(2, state.laneOwner[1]);
            Assert.AreEqual(2, state.winner, "Higher total board power wins the timeout.");
        }

        [Test]
        public void EmptyBattleAlwaysTerminatesWithinRoundLimit()
        {
            BattleState state = CreateState();
            int guard = 0;
            while (state.winner == 0 && guard < BattleRules.MaxRounds + 5)
            {
                EndRound(state);
                guard++;
            }

            Assert.AreNotEqual(0, state.winner);
            Assert.LessOrEqual(guard, BattleRules.MaxRounds);
        }

        [Test]
        public void RuleLogCapturesPlaySummonAndCombat()
        {
            BattleState state = CreateState();
            PlayCard(state, "infiltrator", 0);

            EndRound(state);

            Assert.IsTrue(state.log.Any(entry => entry.type == "play"));
            Assert.IsTrue(state.log.Any(entry => entry.type == "summon"));
            Assert.IsTrue(state.log.Any(entry => entry.type == "combat"));
            Assert.IsTrue(state.log.Any(entry => entry.type == "lane"));
            Assert.IsTrue(state.log.Any(entry => entry.type == "round"));
        }

        [Test]
        public void ClonedSimulationStateDoesNotRecordLogs()
        {
            BattleState state = CreateState();
            BattleState simulation = state.Clone();

            Assert.IsFalse(simulation.loggingEnabled);

            BattleRules.ApplyAction(simulation, new BattleAction { endTurn = true });

            Assert.AreEqual(0, simulation.log.Count);
            Assert.AreEqual(0, state.log.Count);
        }

        private static void FillHand(PlayerData player)
        {
            CardData filler = Card("infiltrator");
            while (player.hand.Count < BattleRules.MaxHandSize)
                player.hand.Add(filler.Clone());
        }

        private static void PlayCard(BattleState state, string cardId, int lane)
        {
            CardData card = Card(cardId);
            state.player.hand.Add(card);
            state.player.currentEnergy = 10;
            Assert.IsTrue(BattleRules.TryPlayCard(state, card, lane, out string reason), reason);
        }

        private static void EndRound(BattleState state)
        {
            BattleRules.ApplyAction(state, new BattleAction { endTurn = true });
            if (state.winner == 0)
                BattleRules.ApplyAction(state, new BattleAction { endTurn = true });
        }

        private static BattleState CreateState()
        {
            return new BattleState
            {
                player = NewPlayer("Player"),
                enemy = NewPlayer("Enemy"),
                isPlayerTurn = true,
                roundNumber = 1,
                randomSeed = 2047
            };
        }

        private static PlayerData NewPlayer(string name)
        {
            return new PlayerData
            {
                playerName = name,
                currentEnergy = 10,
                maxEnergy = 10,
                deck = new List<CardData>(),
                hand = new List<CardData>(),
                discardPile = new List<CardData>()
            };
        }

        private static CardData Card(string cardId)
        {
            return TestCardFactory.CreateAllCards().First(card => card.cardId == cardId);
        }

        private static CreatureOnBoard AddCreature(
            PlayerData owner,
            int lane,
            CardData baseCard,
            int power,
            int health)
        {
            CreatureOnBoard creature = new CreatureOnBoard
            {
                baseCard = baseCard ?? new CardData
                {
                    cardName = "Dummy",
                    cardType = CardType.Creature
                },
                currentPower = power,
                currentHealth = health
            };
            owner.lanes[lane].Add(creature);
            return creature;
        }
    }
}
