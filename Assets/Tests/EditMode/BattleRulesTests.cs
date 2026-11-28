using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using Game.Battle;
using Game.Core;

namespace Game.Tests
{
    public class BattleRulesTests
    {
        [Test]
        public void PlayerEndTurnDoesNotResolveCombatUntilEnemyEnds()
        {
            BattleState state = CreateState();
            state.player.lanes[0].Add(Creature("Player", power: 3, health: 3));
            state.enemy.lanes[0].Add(Creature("Enemy", power: 1, health: 3));

            BattleRules.ApplyAction(state, new BattleAction { endTurn = true });

            Assert.IsFalse(state.isPlayerTurn);
            Assert.AreEqual(3, state.player.lanes[0][0].currentHealth);
            Assert.AreEqual(3, state.enemy.lanes[0][0].currentHealth);

            BattleRules.ApplyAction(state, new BattleAction { endTurn = true });

            Assert.IsTrue(state.isPlayerTurn);
            Assert.AreEqual(2, state.roundNumber);
            Assert.AreEqual(2, state.player.lanes[0][0].currentHealth);
            Assert.AreEqual(0, state.enemy.lanes[0].Count);
        }

        [Test]
        public void SpellActionUsesSharedRulePath()
        {
            BattleState state = CreateState();
            state.player.currentEnergy = 10;
            CardData pulse = Card("电磁脉冲");
            state.player.hand.Add(pulse);
            state.enemy.lanes[1].Add(Creature("Target", power: 1, health: 3));

            BattleAction action = BattleRules.FindLegalAction(state, pulse, 1);
            Assert.IsNotNull(action.cardName);

            BattleRules.ApplyAction(state, action);

            Assert.AreEqual(1, state.enemy.lanes[1][0].currentHealth);
            Assert.Contains(pulse, state.player.discardPile);
            Assert.IsFalse(state.player.hand.Contains(pulse));
            Assert.AreEqual(9, state.player.currentEnergy);
        }

        [Test]
        public void HiddenInformationObservationDoesNotLeakActualCards()
        {
            BattleState state = CreateState();
            state.player.hand.Add(new CardData { cardName = "SECRET_HAND", cardType = CardType.Creature });
            state.player.deck.Add(new CardData { cardName = "SECRET_DECK", cardType = CardType.Creature });

            BattleState observation = HiddenInformationSampler.CreateEnemyObservation(state, seed: 2047);

            Assert.AreEqual(1, observation.player.hand.Count);
            Assert.AreEqual(1, observation.player.deck.Count);
            Assert.IsFalse(observation.player.hand.Any(card => card.cardName == "SECRET_HAND"));
            Assert.IsFalse(observation.player.deck.Any(card => card.cardName == "SECRET_DECK"));
            Assert.AreEqual("SECRET_HAND", state.player.hand[0].cardName);
        }

        [Test]
        public void MctsProducesLegalPlanOnBackgroundThread()
        {
            BattleState state = CreateMctsState();
            BattleState observation = HiddenInformationSampler.CreateEnemyObservation(state, seed: 7331);

            Task<MCTSAI.SearchResult> task = Task.Run(() =>
                MCTSAI.FindBestTurn(
                    observation,
                    timeBudgetMs: 250,
                    maxIterations: 1200,
                    randomSeed: 7331));
            MCTSAI.SearchResult result = task.GetAwaiter().GetResult();

            Assert.GreaterOrEqual(result.iterations, 64);
            Assert.Greater(result.rootVisits, 0);
            Assert.LessOrEqual(result.plan.Count, 12);

            BattleState replay = observation.Clone();
            foreach (BattleAction planned in result.plan)
            {
                Assert.IsFalse(replay.isPlayerTurn, "MCTS included an action outside the enemy turn.");
                Assert.IsFalse(
                    string.IsNullOrEmpty(planned.cardId),
                    "MCTS plan must carry a stable cardId.");
                Assert.IsTrue(
                    replay.enemy.hand.Any(card => card.cardId == planned.cardId),
                    "MCTS planned a card that is not in the enemy hand.");

                BattleAction legal = BattleRules.GetLegalActions(replay).FirstOrDefault(action =>
                    !action.endTurn &&
                    action.cardId == planned.cardId &&
                    action.lane == planned.lane);

                Assert.IsFalse(string.IsNullOrEmpty(legal.cardName), "MCTS returned an illegal action.");
                BattleRules.ApplyAction(replay, legal);
            }
        }

        [Test]
        public void PlayerWinsAfterControllingTwoLanes()
        {
            BattleState state = CreateState();
            state.player.lanes[0].Add(Creature("PlayerLeft", power: 2, health: 3));
            state.player.lanes[1].Add(Creature("PlayerCenter", power: 2, health: 3));

            EndRound(state);

            Assert.AreEqual(1, state.winner);
            Assert.AreEqual(1, state.laneOwner[0]);
            Assert.AreEqual(1, state.laneOwner[1]);
        }

        [Test]
        public void EnemyWinsAfterControllingTwoLanes()
        {
            BattleState state = CreateState();
            state.enemy.lanes[1].Add(Creature("EnemyCenter", power: 2, health: 3));
            state.enemy.lanes[2].Add(Creature("EnemyRight", power: 2, health: 3));

            EndRound(state);

            Assert.AreEqual(2, state.winner);
            Assert.AreEqual(2, state.laneOwner[1]);
            Assert.AreEqual(2, state.laneOwner[2]);
        }

        [Test]
        public void GuardDamageOverflowReachesNonGuardCreatures()
        {
            BattleState state = CreateState();
            state.player.lanes[0].Add(Creature("Guard", power: 1, health: 2, "Guard"));
            state.player.lanes[0].Add(Creature("Backline", power: 1, health: 3));
            state.enemy.lanes[0].Add(Creature("Enemy", power: 4, health: 10));

            EndRound(state);

            Assert.AreEqual(1, state.player.lanes[0].Count);
            Assert.AreEqual("Backline", state.player.lanes[0][0].baseCard.cardName);
            Assert.AreEqual(1, state.player.lanes[0][0].currentHealth);
        }

        [Test]
        public void ContestedLaneGoesToHigherRemainingPower()
        {
            BattleState state = CreateState();
            state.player.lanes[0].Add(Creature("Berserker", power: 3, health: 3));
            state.enemy.lanes[0].Add(Creature("Tenacious", power: 1, health: 1, "Tenacious"));

            EndRound(state);

            Assert.AreEqual(1, state.player.lanes[0].Count);
            Assert.AreEqual(1, state.enemy.lanes[0].Count);
            Assert.AreEqual(3, state.player.lanes[0][0].currentPower);
            Assert.AreEqual(1, state.enemy.lanes[0][0].currentPower);
            Assert.AreEqual(1, state.laneOwner[0]);
        }

        [Test]
        public void EqualPowerContestedLaneRemainsNeutral()
        {
            BattleState state = CreateState();
            state.player.lanes[0].Add(Creature("Player", power: 2, health: 5));
            state.enemy.lanes[0].Add(Creature("Enemy", power: 2, health: 5));

            EndRound(state);

            Assert.AreEqual(0, state.laneOwner[0]);
            Assert.AreEqual(0, state.winner);
        }

        [Test]
        public void DeathrattleDrawsAndMovesCardToDiscard()
        {
            BattleState state = CreateState();
            state.player.deck.Add(Card("渗透者"));
            state.player.deck.Add(Card("网络哨兵"));

            CardData deathrattle = Card("数据蠕虫");
            CreatureOnBoard dead = new CreatureOnBoard
            {
                baseCard = deathrattle,
                currentPower = 0,
                currentHealth = 1
            };
            state.player.lanes[0].Add(dead);
            state.enemy.lanes[0].Add(Creature("Enemy", power: 2, health: 10));

            BattleRules.ApplyAction(state, new BattleAction { endTurn = true });
            BattleRules.ApplyAction(state, new BattleAction { endTurn = true });

            Assert.AreEqual(0, state.player.lanes[0].Count);
            Assert.IsTrue(state.player.discardPile.Any(card => card.cardName == "数据蠕虫"));
            Assert.AreEqual(2, state.player.hand.Count);
        }

        private static void EndRound(BattleState state)
        {
            BattleRules.ApplyAction(state, new BattleAction { endTurn = true });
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

        private static BattleState CreateMctsState()
        {
            BattleState state = CreateState();
            state.isPlayerTurn = false;
            state.roundNumber = 3;
            state.player.currentEnergy = 3;
            state.enemy.currentEnergy = 10;
            state.player.lanes[1].Add(Creature("Sentinel", power: 2, health: 4));
            state.enemy.hand.Add(Card("数据劫掠者"));
            state.enemy.hand.Add(Card("渗透者"));
            state.enemy.deck.Add(Card("网络哨兵"));
            state.player.hand.Add(Card("网络哨兵"));
            state.player.deck.Add(Card("渗透者"));
            return state;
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

        private static CardData Card(string name)
        {
            return TestCardFactory.CreateAllCards().First(card => card.cardName == name);
        }

        private static CreatureOnBoard Creature(
            string name,
            int power,
            int health,
            params string[] keywords)
        {
            return new CreatureOnBoard
            {
                baseCard = new CardData
                {
                    cardName = name,
                    cardType = CardType.Creature,
                    keywords = keywords.Length > 0 ? keywords.ToList() : null
                },
                currentPower = power,
                currentHealth = health
            };
        }
    }
}
