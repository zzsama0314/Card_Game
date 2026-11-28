using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Game.Battle;
using Game.Core;

namespace Game.Tests
{
    /// <summary>
    /// Locks the current rule behavior that was not covered by BattleRulesTests
    /// before Phase 0. These tests describe what the prototype does today, not
    /// necessarily what the final game should do.
    /// </summary>
    public class BattleRulesBaselineTests
    {
        [Test]
        public void LaneDamageSplitsEvenlyAndRemainderGoesToFirstTarget()
        {
            BattleState state = CreateState();
            state.player.lanes[0].Add(Creature("A", power: 0, health: 5));
            state.player.lanes[0].Add(Creature("B", power: 0, health: 5));
            state.player.lanes[0].Add(Creature("C", power: 0, health: 5));
            state.enemy.lanes[0].Add(Creature("Attacker", power: 5, health: 20));

            EndRound(state);

            Assert.AreEqual(2, state.player.lanes[0][0].currentHealth, "First target takes the remainder.");
            Assert.AreEqual(4, state.player.lanes[0][1].currentHealth);
            Assert.AreEqual(4, state.player.lanes[0][2].currentHealth);
        }

        [Test]
        public void SupportBuffsStrongestExistingAlly()
        {
            BattleState state = CreateState();
            CreatureOnBoard weak = Creature("Weak", power: 1, health: 3);
            CreatureOnBoard strong = Creature("Strong", power: 4, health: 3);
            state.player.lanes[0].Add(weak);
            state.player.lanes[0].Add(strong);

            CardData support = new CardData
            {
                cardName = "Support",
                cardType = CardType.Creature,
                cost = 0,
                power = 1,
                health = 1,
                keywords = new List<string> { "Support" },
                supportAttackBonus = 1
            };
            state.player.hand.Add(support);

            BattleRules.ApplyAction(state, new BattleAction
            {
                cardIndex = state.player.hand.Count - 1,
                lane = 0
            });
            EndRound(state);

            Assert.AreEqual(5, strong.currentPower, "The strongest ally receives the support bonus.");
            Assert.AreEqual(1, weak.currentPower);
        }

        [Test]
        public void ChargeKillsTargetBeforeRegularCombat()
        {
            BattleState state = CreateState();
            state.enemy.lanes[0].Add(Creature("Target", power: 0, health: 2));

            CardData charger = new CardData
            {
                cardName = "Charger",
                cardType = CardType.Creature,
                cost = 0,
                power = 2,
                health = 1,
                keywords = new List<string> { "Charge" }
            };
            state.player.hand.Add(charger);

            BattleRules.ApplyAction(state, new BattleAction
            {
                cardIndex = state.player.hand.Count - 1,
                lane = 0
            });
            EndRound(state);

            Assert.AreEqual(0, state.enemy.lanes[0].Count, "Charge damage removes the defender before combat.");
            Assert.AreEqual(1, state.player.lanes[0].Count);
        }

        [Test]
        public void ReturnLaneSpellReturnsBothSidesToHands()
        {
            BattleState state = CreateState();
            state.player.currentEnergy = 10;
            CardData reset = Card("系统重置");
            state.player.hand.Add(reset);
            state.player.lanes[1].Add(Creature("Ally", power: 1, health: 2));
            state.enemy.lanes[1].Add(Creature("Enemy", power: 1, health: 2));

            BattleAction action = BattleRules.FindLegalAction(state, reset, 1);
            Assert.IsNotNull(action.cardName);
            BattleRules.ApplyAction(state, action);

            Assert.AreEqual(0, state.player.lanes[1].Count);
            Assert.AreEqual(0, state.enemy.lanes[1].Count);
            Assert.IsTrue(state.player.hand.Any(card => card.cardName == "Ally"));
            Assert.IsTrue(state.enemy.hand.Any(card => card.cardName == "Enemy"));
        }

        [Test]
        public void GainEnergySpellIncreasesCurrentEnergy()
        {
            BattleState state = CreateState();
            state.player.currentEnergy = 3;
            CardData overload = Card("过载协议");
            state.player.hand.Add(overload);

            BattleAction action = BattleRules.FindLegalAction(state, overload, 0);
            Assert.IsNotNull(action.cardName);
            BattleRules.ApplyAction(state, action);

            Assert.AreEqual(4, state.player.currentEnergy, "Cost 1 then gain 2 leaves a net +1.");
            Assert.IsFalse(state.player.hand.Contains(overload));
        }

        [Test]
        public void FrenzyBonusAppliesDuringCombatButNotToLaneControl()
        {
            BattleState state = CreateState();
            CardData frenzy = new CardData
            {
                cardName = "Frenzy",
                cardType = CardType.Creature,
                cost = 0,
                power = 1,
                health = 5,
                keywords = new List<string> { "Frenzy" },
                frenzyBonus = 2
            };
            state.player.hand.Add(frenzy);
            state.enemy.lanes[0].Add(Creature("Wall", power: 3, health: 5));

            BattleRules.ApplyAction(state, new BattleAction
            {
                cardIndex = state.player.hand.Count - 1,
                lane = 0
            });
            EndRound(state);

            Assert.AreEqual(2, state.player.lanes[0][0].currentHealth, "Frenzy power 1 + 2 deals 3 damage.");
            Assert.AreEqual(2, state.enemy.lanes[0][0].currentHealth);
            Assert.AreEqual(
                2,
                state.laneOwner[0],
                "Lane control uses current power without the temporary Frenzy bonus.");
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
