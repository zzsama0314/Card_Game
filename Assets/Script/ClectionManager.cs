using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class CollectionManager : MonoBehaviour
{
    public static CollectionManager Instance;

    public List<CardData> collection = new List<CardData>();
    public List<CardData> currentDeck = new List<CardData>();

    public int maxDeckSize = 24;
    public int maxCopiesPerCard = 3;
    public bool hasUnclaimedReward = false;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            InitializeCollection();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void InitializeCollection()
    {
        var allCards = TestCardFactory.CreateAllCards();
        foreach (var card in allCards)
        {
            for (int i = 0; i < maxCopiesPerCard; i++)
            {
                collection.Add(CloneCard(card));
            }
        }
        currentDeck = TestCardFactory.CreateTestDeck();
    }

    CardData CloneCard(CardData original)
    {
        return new CardData
        {
            cardName = original.cardName,
            cost = original.cost,
            power = original.power,
            health = original.health,
            cardType = original.cardType,
            description = original.description,
            keywords = original.keywords != null ? new List<string>(original.keywords) : null
        };
    }

    public bool CanAddToDeck(CardData card)
    {
        int countInDeck = currentDeck.Count(c => c.cardName == card.cardName);
        if (countInDeck >= maxCopiesPerCard) return false;
        if (currentDeck.Count >= maxDeckSize) return false;
        return true;
    }

    public bool AddToDeck(CardData cardFromCollection)
    {
        if (!CanAddToDeck(cardFromCollection)) return false;
        currentDeck.Add(CloneCard(cardFromCollection));
        return true;
    }

    public void RemoveFromDeck(CardData cardInDeck)
    {
        currentDeck.Remove(cardInDeck);
    }

    public List<CardData> GetCurrentDeck()
    {
        return currentDeck.Select(c => CloneCard(c)).ToList();
    }

    // 战斗胜利后调用
    public void SetRewardAvailable()
    {
        hasUnclaimedReward = true;
    }

    // 奖励NPC调用，返回获得的卡牌
    public CardData ClaimReward()
    {
        if (!hasUnclaimedReward) return null;
        hasUnclaimedReward = false;

        var allCards = TestCardFactory.CreateAllCards();
        CardData rewardCard = allCards[Random.Range(0, allCards.Count)];
        collection.Add(CloneCard(rewardCard));
        return rewardCard;
    }
}