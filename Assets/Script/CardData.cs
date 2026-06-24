using System.Collections.Generic;

public enum CardType
{
    Creature,
    Spell
}

[System.Serializable]
public class CardData
{
    public string cardName;
    public int cost;
    public int power;
    public int health;
    public CardType cardType;
    public string description;
    public List<string> keywords;
}