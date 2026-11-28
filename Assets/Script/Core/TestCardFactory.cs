namespace Game.Core
{
using System.Collections.Generic;

/// <summary>
/// Compatibility facade kept for existing call sites. Card content now lives
/// in CardsAssetLibrary assets and is loaded through CardCatalog.
/// </summary>
public static class TestCardFactory
{
    public static List<CardData> CreateAllCards()
    {
        return CardCatalog.CreateAllCards();
    }

    public static List<CardData> CreateTestDeck()
    {
        return CardCatalog.CreateDefaultDeck();
    }
}
}
