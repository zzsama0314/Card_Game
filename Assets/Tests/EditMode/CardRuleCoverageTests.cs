using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Game.Battle;
using Game.Core;

namespace Game.Tests
{
    /// <summary>
    /// Phase 2 acceptance: every card in the library has at least one rule
    /// test. Card ids come from the CardLibrary asset, so adding a card without
    /// a scenario fails this suite automatically.
    /// </summary>
    public class CardRuleCoverageTests
    {
        private static IEnumerable<TestCaseData> AllCardIds()
        {
            return TestCardFactory.CreateAllCards()
                .Select(card => new TestCaseData(card.cardId).SetName($"Card_{card.cardId}"));
        }

        [TestCaseSource(nameof(AllCardIds))]
        public void EveryCardHasAtLeastOneRuleTest(string cardId)
        {
            switch (cardId)
            {
                case "infiltrator":
                {
                    BattleState state = CreateState();
                    AddCreature(state.player, 0, Card("infiltrator"), 1, 2);
                    AddCreature(state.enemy, 0, null, 5, 10);
                    EndRound(state);

                    Assert.AreEqual(1, state.player.lanes[0].Count);
                    Assert.AreEqual(1, state.player.lanes[0][0].currentHealth);
                    Assert.IsTrue(state.player.lanes[0][0].tenacityUsed);
                    break;
                }
                case "firewall_ghost":
                {
                    BattleState state = CreateState();
                    AddCreature(state.player, 0, Card("firewall_ghost"), 0, 3);
                    CreatureOnBoard backline = AddCreature(state.player, 0, null, 1, 3);
                    AddCreature(state.enemy, 0, null, 4, 10);
                    EndRound(state);

                    Assert.AreEqual(1, state.player.lanes[0].Count);
                    Assert.AreSame(backline, state.player.lanes[0][0]);
                    Assert.AreEqual(2, backline.currentHealth);
                    break;
                }
                case "data_worm":
                {
                    BattleState state = CreateState();
                    AddCreature(state.player, 0, Card("data_worm"), 2, 1);
                    state.player.deck.Add(Card("infiltrator"));
                    AddCreature(state.enemy, 0, null, 2, 10);
                    EndRound(state);

                    Assert.AreEqual(0, state.player.lanes[0].Count);
                    Assert.IsTrue(state.player.hand.Any(card => card.cardId == "infiltrator"),
                        "Deathrattle must draw a card.");
                    break;
                }
                case "emp":
                {
                    BattleState state = CreateState();
                    AddCreature(state.enemy, 0, null, 1, 3);
                    PlayCard(state, "emp", 0);

                    Assert.AreEqual(1, state.enemy.lanes[0][0].currentHealth);
                    Assert.AreEqual(9, state.player.currentEnergy);
                    break;
                }
                case "data_raider":
                {
                    BattleState state = CreateState();
                    CreatureOnBoard ally = AddCreature(state.player, 0, null, 2, 5);
                    PlayCard(state, "data_raider", 0);
                    EndRound(state);

                    Assert.AreEqual(3, ally.currentPower);
                    break;
                }
                case "algorithm_apprentice":
                {
                    BattleState state = CreateState();
                    CreatureOnBoard ally = AddCreature(state.player, 0, null, 2, 5);
                    PlayCard(state, "algorithm_apprentice", 0);
                    EndRound(state);

                    Assert.AreEqual(6, ally.currentHealth);
                    break;
                }
                case "vulnerability_scanner":
                {
                    BattleState state = CreateState();
                    AddCreature(state.enemy, 0, null, 0, 2);
                    PlayCard(state, "vulnerability_scanner", 0);
                    EndRound(state);

                    Assert.AreEqual(0, state.enemy.lanes[0].Count);
                    Assert.AreEqual(1, state.player.lanes[0].Count);
                    break;
                }
                case "overload_protocol":
                {
                    BattleState state = CreateState();
                    CardData card = Card("overload_protocol");
                    state.player.hand.Add(card);
                    state.player.currentEnergy = 5;
                    Assert.IsTrue(BattleRules.TryPlayCard(state, card, 0, out string reason), reason);

                    Assert.AreEqual(6, state.player.currentEnergy);
                    break;
                }
                case "code_berserker":
                {
                    BattleState state = CreateState();
                    CreatureOnBoard target = AddCreature(state.enemy, 0, null, 1, 10);
                    PlayCard(state, "code_berserker", 0);
                    EndRound(state);

                    Assert.AreEqual(5, target.currentHealth, "3 power + 2 frenzy damage.");
                    break;
                }
                case "network_sentinel":
                {
                    BattleState state = CreateState();
                    AddCreature(state.player, 0, Card("network_sentinel"), 2, 4);
                    CreatureOnBoard backline = AddCreature(state.player, 0, null, 1, 3);
                    AddCreature(state.enemy, 0, null, 5, 10);
                    EndRound(state);

                    Assert.AreEqual(1, state.player.lanes[0].Count);
                    Assert.AreEqual(2, backline.currentHealth);
                    break;
                }
                case "pulse_scan":
                {
                    BattleState state = CreateState();
                    AddCreature(state.enemy, 0, null, 1, 2);
                    CreatureOnBoard strong = AddCreature(state.enemy, 0, null, 3, 2);
                    PlayCard(state, "pulse_scan", 0);

                    Assert.AreEqual(1, state.enemy.lanes[0].Count);
                    Assert.AreSame(strong, state.enemy.lanes[0][0]);
                    break;
                }
                case "system_reset":
                {
                    BattleState state = CreateState();
                    AddCreature(state.player, 0, Card("infiltrator"), 1, 2);
                    AddCreature(state.enemy, 0, null, 1, 2);
                    PlayCard(state, "system_reset", 0);

                    Assert.AreEqual(0, state.player.lanes[0].Count);
                    Assert.AreEqual(0, state.enemy.lanes[0].Count);
                    Assert.IsTrue(state.player.hand.Any(card => card.cardId == "infiltrator"));
                    Assert.AreEqual(1, state.enemy.hand.Count);
                    break;
                }
                case "siege_titan":
                {
                    BattleState state = CreateState();
                    AddCreature(state.player, 0, Card("siege_titan"), 4, 5);
                    CreatureOnBoard backline = AddCreature(state.player, 0, null, 1, 3);
                    AddCreature(state.enemy, 0, null, 6, 10);
                    EndRound(state);

                    Assert.AreEqual(1, state.player.lanes[0].Count);
                    Assert.AreEqual(2, backline.currentHealth);
                    break;
                }
                case "darknet_mercenary":
                {
                    BattleState state = CreateState();
                    AddCreature(state.enemy, 0, null, 0, 4);
                    PlayCard(state, "darknet_mercenary", 0);
                    EndRound(state);

                    Assert.AreEqual(0, state.enemy.lanes[0].Count);
                    break;
                }
                case "data_storm":
                {
                    BattleState state = CreateState();
                    CreatureOnBoard left = AddCreature(state.enemy, 0, null, 1, 2);
                    CreatureOnBoard right = AddCreature(state.enemy, 2, null, 1, 2);
                    PlayCard(state, "data_storm", 0);

                    Assert.AreEqual(1, left.currentHealth);
                    Assert.AreEqual(1, right.currentHealth);
                    break;
                }
                case "zero_day":
                {
                    BattleState state = CreateState();
                    AddCreature(state.enemy, 0, null, 5, 8);
                    PlayCard(state, "zero_day", 0);

                    Assert.AreEqual(0, state.enemy.lanes[0].Count);
                    Assert.IsTrue(state.player.discardPile.Any(card => card.cardId == "zero_day"));
                    break;
                }
                case "firewall_overseer":
                {
                    BattleState state = CreateState();
                    CreatureOnBoard overseer = AddCreature(state.player, 0, Card("firewall_overseer"), 7, 7);
                    AddCreature(state.enemy, 0, null, 20, 20);
                    EndRound(state);

                    Assert.AreEqual(1, state.player.lanes[0].Count);
                    Assert.AreEqual(1, overseer.currentHealth);
                    Assert.IsTrue(overseer.tenacityUsed);
                    break;
                }
                case "quantum_singularity":
                {
                    BattleState state = CreateState();
                    AddCreature(state.player, 0, Card("quantum_singularity"), 8, 6);
                    AddCreature(state.enemy, 0, null, 1, 10);
                    EndRound(state);

                    Assert.AreEqual(0, state.enemy.lanes[0].Count);
                    Assert.AreEqual(5, state.player.lanes[0][0].currentHealth);
                    break;
                }
                case "matrix_rebuild":
                {
                    BattleState state = CreateState();
                    state.player.deck.Add(Card("infiltrator"));
                    state.player.deck.Add(Card("infiltrator"));
                    state.player.deck.Add(Card("infiltrator"));
                    PlayCard(state, "matrix_rebuild", 0);

                    Assert.AreEqual(2, state.player.hand.Count);
                    Assert.AreEqual(1, state.player.deck.Count);
                    break;
                }
                case "overmind_command":
                {
                    BattleState state = CreateState();
                    AddCreature(state.enemy, 0, null, 1, 3);
                    AddCreature(state.enemy, 1, null, 5, 5);
                    PlayCard(state, "overmind_command", 0);

                    Assert.AreEqual(0, state.enemy.lanes[1].Count);
                    Assert.AreEqual(1, state.enemy.lanes[0].Count);
                    Assert.AreEqual(1, state.enemy.hand.Count);
                    break;
                }
                default:
                    Assert.Fail($"Card '{cardId}' has no rule scenario. Add one to CardRuleCoverageTests.");
                    break;
            }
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
