using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Game.Core;

namespace Game.Tests
{
    public class CardLibraryTests
    {
        private const string LibraryPath = "Assets/Resources/CardLibrary.asset";

        [Test]
        public void LibraryAssetHasNoValidationErrors()
        {
            CardLibrary library = LoadLibrary();

            CollectionAssert.IsEmpty(library.Validate(), "CardLibrary contains invalid entries.");
        }

        [Test]
        public void CardIdsAndDisplayNamesAreUnique()
        {
            CardLibrary library = LoadLibrary();
            List<string> ids = library.Cards.Where(card => card != null).Select(card => card.cardId).ToList();
            List<string> names = library.Cards.Where(card => card != null).Select(card => card.displayName).ToList();

            CollectionAssert.AllItemsAreUnique(ids);
            CollectionAssert.AllItemsAreUnique(names);
            Assert.AreEqual(20, library.Cards.Count);
        }

        [Test]
        public void DefaultDeckResolvesToTwentyFourCards()
        {
            CardLibrary library = LoadLibrary();
            List<CardData> deck = library.CreateDefaultDeck();

            Assert.AreEqual(24, deck.Count);
            Assert.AreEqual(library.DefaultDeck.Sum(entry => entry.copies), deck.Count);

            foreach (CardLibrary.DeckEntry entry in library.DefaultDeck)
            {
                Assert.AreEqual(
                    entry.copies,
                    deck.Count(card => card.cardId == entry.cardId),
                    $"Expected {entry.copies} copies of {entry.cardId}.");
                Assert.IsFalse(string.IsNullOrWhiteSpace(deck.First(card => card.cardId == entry.cardId).cardName));
            }
        }

        [Test]
        public void DefinitionRoundTripsAllCardData()
        {
            CardDefinition definition = LoadLibrary().Cards.First(card => card != null);
            CardData data = definition.ToCardData();

            Assert.AreEqual(definition.cardId, data.cardId);
            Assert.AreEqual(definition.displayName, data.cardName);
            Assert.AreEqual(definition.description, data.description);
            Assert.AreEqual(definition.cardType, data.cardType);
            Assert.AreEqual(definition.cost, data.cost);
            Assert.AreEqual(definition.power, data.power);
            Assert.AreEqual(definition.health, data.health);
            Assert.AreEqual(definition.spellEffect, data.spellEffect);
            Assert.AreEqual(definition.spellTarget, data.spellTarget);
            Assert.AreEqual(definition.effectValue, data.effectValue);
            Assert.AreEqual(definition.supportAttackBonus, data.supportAttackBonus);
            Assert.AreEqual(definition.supportHealthBonus, data.supportHealthBonus);
            Assert.AreEqual(definition.frenzyBonus, data.frenzyBonus);
            Assert.AreEqual(definition.deathrattleDraw, data.deathrattleDraw);
            CollectionAssert.AreEqual(definition.keywords, data.keywords);
        }

        [Test]
        public void DuplicateAndEmptyCardIdsAreReported()
        {
            CardLibrary library = ScriptableObject.CreateInstance<CardLibrary>();
            CardDefinition first = CreateDefinition("duplicate", "First");
            CardDefinition second = CreateDefinition("duplicate", "Second");
            CardDefinition empty = CreateDefinition(string.Empty, "Missing Id");

            try
            {
                library.SetContent(
                    new List<CardDefinition> { first, second, empty },
                    new List<CardLibrary.DeckEntry>
                    {
                        new CardLibrary.DeckEntry { cardId = "duplicate", copies = 3 }
                    });

                List<string> errors = library.Validate();

                Assert.IsTrue(errors.Any(error => error.Contains("Duplicate cardId: duplicate")));
                Assert.IsTrue(errors.Any(error => error.Contains("empty cardId")));
            }
            finally
            {
                Object.DestroyImmediate(library);
                Object.DestroyImmediate(first);
                Object.DestroyImmediate(second);
                Object.DestroyImmediate(empty);
            }
        }

        [Test]
        public void UnknownDefaultDeckCardIsReported()
        {
            CardLibrary library = ScriptableObject.CreateInstance<CardLibrary>();
            CardDefinition known = CreateDefinition("known", "Known");

            try
            {
                library.SetContent(
                    new List<CardDefinition> { known },
                    new List<CardLibrary.DeckEntry>
                    {
                        new CardLibrary.DeckEntry { cardId = "missing", copies = 3 }
                    });

                List<string> errors = library.Validate();

                Assert.IsTrue(errors.Any(error => error.Contains("unknown cardId: missing")));
            }
            finally
            {
                Object.DestroyImmediate(library);
                Object.DestroyImmediate(known);
            }
        }

        [Test]
        public void RuntimeCatalogLoadsTheLibraryAsset()
        {
            CardLibrary library = LoadLibrary();
            CardCatalog.ResetCache();

            List<CardData> allCards = CardCatalog.CreateAllCards();
            List<CardData> defaultDeck = CardCatalog.CreateDefaultDeck();

            Assert.AreEqual(library.Cards.Count, allCards.Count);
            Assert.AreEqual(24, defaultDeck.Count);
            Assert.AreEqual(24, TestCardFactory.CreateTestDeck().Count);
            Assert.IsTrue(allCards.All(card => !string.IsNullOrWhiteSpace(card.cardId)));
        }

        private static CardLibrary LoadLibrary()
        {
            CardLibrary library = AssetDatabase.LoadAssetAtPath<CardLibrary>(LibraryPath);
            Assert.IsNotNull(library, $"Missing card library asset at {LibraryPath}.");
            return library;
        }

        private static CardDefinition CreateDefinition(string id, string displayName)
        {
            CardDefinition definition = ScriptableObject.CreateInstance<CardDefinition>();
            definition.cardId = id;
            definition.displayName = displayName;
            definition.cardType = CardType.Creature;
            return definition;
        }
    }
}
