namespace Game.Core
{
using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Runtime access point for card content. All systems read cards from the
/// CardLibrary asset instead of hardcoded lists.
/// </summary>
public static class CardCatalog
{
    private static CardLibrary library;

    public static CardLibrary Library
    {
        get
        {
            if (library == null)
            {
                library = Resources.Load<CardLibrary>(CardLibrary.ResourcePath);
                if (library == null)
                {
                    throw new InvalidOperationException(
                        $"CardLibrary asset is missing from Resources/{CardLibrary.ResourcePath}.asset. " +
                        "Run '2047/Rebuild Card Library' in the editor.");
                }
            }
            return library;
        }
    }

    public static List<CardData> CreateAllCards()
    {
        return Library.CreateAllCards();
    }

    public static List<CardData> CreateDefaultDeck()
    {
        return Library.CreateDefaultDeck();
    }

    public static CardData CreateCard(string cardId)
    {
        return Library.CreateCard(cardId);
    }

    /// <summary>Clears the cached asset so editor tools and tests can reload it.</summary>
    public static void ResetCache()
    {
        library = null;
    }
}
}
