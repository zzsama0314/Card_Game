namespace Game.Progress
{
using Game.Core;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Scene-bound adapter for CollectionState. All card content comes from
/// CardLibrary, and reward selection/claiming lives here instead of in NPC UI.
/// </summary>
public class CollectionManager : MonoBehaviour
{
    public static CollectionManager Instance;

    public int maxDeckSize = 24;
    public int maxCopiesPerCard = 3;

    public CollectionState State { get; private set; } = new CollectionState();

    public List<CardData> collection => State.collection;
    public List<CardData> currentDeck => State.currentDeck;
    public bool hasUnclaimedReward => State.hasUnclaimedReward;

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

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    void InitializeCollection()
    {
        State = new CollectionState();
        foreach (CardData card in CardCatalog.CreateAllCards())
        {
            for (int i = 0; i < maxCopiesPerCard; i++)
                State.collection.Add(card.Clone());
        }
        State.currentDeck = CardCatalog.CreateDefaultDeck();
    }

    public static bool IsSameCard(CardData left, CardData right)
    {
        if (left == null || right == null) return false;
        if (!string.IsNullOrEmpty(left.cardId) || !string.IsNullOrEmpty(right.cardId))
            return left.cardId == right.cardId;
        return ReferenceEquals(left, right);
    }

    public bool CanAddToDeck(CardData card)
    {
        if (card == null) return false;
        int countInDeck = currentDeck.Count(candidate => IsSameCard(candidate, card));
        if (countInDeck >= maxCopiesPerCard) return false;
        if (currentDeck.Count >= maxDeckSize) return false;
        return true;
    }

    public bool AddToDeck(CardData cardFromCollection)
    {
        if (!CanAddToDeck(cardFromCollection)) return false;
        currentDeck.Add(cardFromCollection.Clone());
        return true;
    }

    public void RemoveFromDeck(CardData cardInDeck)
    {
        if (cardInDeck == null) return;

        int index = currentDeck.FindIndex(card => ReferenceEquals(card, cardInDeck));
        if (index < 0)
            index = currentDeck.FindIndex(card => IsSameCard(card, cardInDeck));
        if (index >= 0)
            currentDeck.RemoveAt(index);
    }

    public List<CardData> GetCurrentDeck()
    {
        return currentDeck.Select(card => card.Clone()).ToList();
    }

    /// <summary>Records a finished battle (victory grants a reward, defeat clears it).</summary>
    public void ApplyBattleOutcome(BattleOutcome outcome)
    {
        State.ApplyBattleOutcome(outcome);
    }

    public bool HasStoryFlag(string flag)
    {
        return !string.IsNullOrEmpty(flag) && State.storyFlags.Contains(flag);
    }

    public void SetStoryFlag(string flag)
    {
        if (!string.IsNullOrEmpty(flag))
            State.storyFlags.Add(flag);
    }

    public void ClearStoryFlag(string flag)
    {
        if (!string.IsNullOrEmpty(flag))
            State.storyFlags.Remove(flag);
    }

    // 战斗胜利后调用
    public void SetRewardAvailable()
    {
        State.hasUnclaimedReward = true;
        State.pendingRewardId = null;
    }

    public void ClearRewardAvailable()
    {
        State.hasUnclaimedReward = false;
        State.pendingRewardId = null;
    }

    /// <summary>Rolls the reward card shown by the reward NPC without claiming it.</summary>
    public CardData RollRewardPreview()
    {
        if (!State.hasUnclaimedReward) return null;

        CardData reward = CardCatalog.Library.CreateRandomCard();
        State.pendingRewardId = reward?.cardId;
        return reward;
    }

    /// <summary>Adds the previewed reward to the collection and clears the reward flag.</summary>
    public CardData ClaimPendingReward()
    {
        if (!State.hasUnclaimedReward) return null;

        CardDefinition definition = CardCatalog.Library.Find(State.pendingRewardId);
        if (definition == null) return null;

        CardData reward = definition.ToCardData();
        State.collection.Add(reward);
        State.hasUnclaimedReward = false;
        State.pendingRewardId = null;
        return reward;
    }

    // 兼容旧调用：没有预览时先随机一张再领取。
    public CardData ClaimReward()
    {
        if (!State.hasUnclaimedReward) return null;
        if (string.IsNullOrEmpty(State.pendingRewardId))
            RollRewardPreview();
        return ClaimPendingReward();
    }
}
}
