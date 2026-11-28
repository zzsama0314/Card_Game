namespace Game.Core
{
using System.Collections.Generic;
using System.Linq;

[System.Serializable]
public class PlayerData
{
    public string playerName;
    public int currentEnergy;
    public int maxEnergy;
    public List<CardData> deck;
    public List<CardData> hand;
    public List<CardData> discardPile;
    public List<CreatureOnBoard>[] lanes = new List<CreatureOnBoard>[3];

    public PlayerData()
    {
        deck = new List<CardData>();
        hand = new List<CardData>();
        discardPile = new List<CardData>();
        for (int i = 0; i < 3; i++)
            lanes[i] = new List<CreatureOnBoard>();
    }

    public PlayerData Clone()
    {
        PlayerData clone = new PlayerData
        {
            playerName = playerName,
            currentEnergy = currentEnergy,
            maxEnergy = maxEnergy,
            deck = deck.Select(card => card.Clone()).ToList(),
            hand = hand.Select(card => card.Clone()).ToList(),
            discardPile = discardPile.Select(card => card.Clone()).ToList()
        };

        for (int lane = 0; lane < 3; lane++)
            clone.lanes[lane] = lanes[lane].Select(creature => creature.Clone()).ToList();

        return clone;
    }
}

[System.Serializable]
public class CreatureOnBoard
{
    public CardData baseCard;
    public int currentPower;
    public int currentHealth;
    public bool tenacityUsed;

    public CreatureOnBoard Clone()
    {
        return new CreatureOnBoard
        {
            baseCard = baseCard.Clone(),
            currentPower = currentPower,
            currentHealth = currentHealth,
            tenacityUsed = tenacityUsed
        };
    }
}
}
