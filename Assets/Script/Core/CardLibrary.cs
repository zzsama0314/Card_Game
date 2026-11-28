namespace Game.Core
{
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Registry of every card definition available to the game. Placed in
/// Resources/CardLibrary.asset so runtime systems can load it without scene
/// references. Adding or removing a card only requires editing this asset.
/// </summary>
[CreateAssetMenu(menuName = "2047/Card Library", fileName = "CardLibrary")]
public class CardLibrary : ScriptableObject
{
    public const string ResourcePath = "CardLibrary";

    [System.Serializable]
    public class DeckEntry
    {
        public string cardId;
        public int copies = 3;
    }

    [SerializeField] private List<CardDefinition> cards = new List<CardDefinition>();
    [SerializeField] private List<DeckEntry> defaultDeck = new List<DeckEntry>();

    public IReadOnlyList<CardDefinition> Cards => cards;
    public IReadOnlyList<DeckEntry> DefaultDeck => defaultDeck;

    public CardDefinition Find(string cardId)
    {
        if (string.IsNullOrEmpty(cardId)) return null;
        return cards.FirstOrDefault(card => card != null && card.cardId == cardId);
    }

    public CardData CreateCard(string cardId)
    {
        return Find(cardId)?.ToCardData();
    }

    public List<CardData> CreateAllCards()
    {
        return cards
            .Where(card => card != null)
            .Select(card => card.ToCardData())
            .ToList();
    }

    public List<CardData> CreateDefaultDeck()
    {
        List<CardData> deck = new List<CardData>();
        foreach (DeckEntry entry in defaultDeck)
        {
            if (entry == null) continue;

            CardDefinition definition = Find(entry.cardId);
            if (definition == null) continue;

            for (int i = 0; i < entry.copies; i++)
                deck.Add(definition.ToCardData());
        }
        return deck;
    }

    public CardData CreateRandomCard()
    {
        List<CardDefinition> available = cards
            .Where(card => card != null)
            .ToList();
        if (available.Count == 0) return null;

        return available[Random.Range(0, available.Count)].ToCardData();
    }

    /// <summary>
    /// Returns every problem found in the library. An empty list means the
    /// card catalog is safe to use at runtime.
    /// </summary>
    public List<string> Validate()
    {
        List<string> errors = new List<string>();

        if (cards == null || cards.Count == 0)
        {
            errors.Add("CardLibrary has no cards.");
            return errors;
        }

        HashSet<string> seenIds = new HashSet<string>();
        for (int i = 0; i < cards.Count; i++)
        {
            CardDefinition card = cards[i];
            if (card == null)
            {
                errors.Add($"Card entry {i} is null.");
                continue;
            }
            if (string.IsNullOrWhiteSpace(card.cardId))
            {
                errors.Add($"Card entry {i} has an empty cardId.");
                continue;
            }
            if (!seenIds.Add(card.cardId))
                errors.Add($"Duplicate cardId: {card.cardId}.");

            if (string.IsNullOrWhiteSpace(card.displayName))
                errors.Add($"Card {card.cardId} has an empty displayName.");
        }

        if (defaultDeck == null || defaultDeck.Count == 0)
        {
            errors.Add("CardLibrary has no default deck.");
            return errors;
        }

        for (int i = 0; i < defaultDeck.Count; i++)
        {
            DeckEntry entry = defaultDeck[i];
            if (entry == null)
            {
                errors.Add($"Default deck entry {i} is null.");
                continue;
            }
            if (string.IsNullOrWhiteSpace(entry.cardId))
            {
                errors.Add($"Default deck entry {i} has an empty cardId.");
                continue;
            }
            if (Find(entry.cardId) == null)
                errors.Add($"Default deck references unknown cardId: {entry.cardId}.");
            if (entry.copies <= 0)
                errors.Add($"Default deck entry {entry.cardId} has non-positive copies.");
        }

        return errors;
    }

    /// <summary>Used by the editor migration tool; content edits should go through the inspector.</summary>
    public void SetContent(List<CardDefinition> cardDefinitions, List<DeckEntry> deckEntries)
    {
        cards = cardDefinitions ?? new List<CardDefinition>();
        defaultDeck = deckEntries ?? new List<DeckEntry>();
    }
}
}
