using System.Collections.Generic;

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
}

[System.Serializable]
public class CreatureOnBoard
{
    public CardData baseCard;
    public int currentPower;
    public int currentHealth;
}