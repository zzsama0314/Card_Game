namespace Game.Core
{
using System.Collections.Generic;

public enum CardType
{
    Creature,
    Spell
}

public enum SpellEffectType
{
    None,
    DamageEnemyCreature,
    GainEnergy,
    DestroyWeakEnemyLane,
    ReturnLaneToHands,
    DamageAllEnemies,
    DestroyEnemyCreature,
    DrawCards,
    ReturnStrongestEnemy
}

public enum SpellTargetType
{
    None,
    EnemyCreature,
    Lane
}

[System.Serializable]
public class CardData
{
    public string cardId;
    public string cardName;
    public int cost;
    public int power;
    public int health;
    public CardType cardType;
    public string description;
    public List<string> keywords;

    public SpellEffectType spellEffect;
    public SpellTargetType spellTarget;
    public int effectValue;
    public int supportAttackBonus;
    public int supportHealthBonus;
    public int frenzyBonus;
    public int deathrattleDraw;

    public bool HasKeyword(string keyword)
    {
        if (keywords == null) return false;
        foreach (string current in keywords)
        {
            if (string.Equals(current, keyword, System.StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    public CardData Clone()
    {
        return new CardData
        {
            cardId = cardId,
            cardName = cardName,
            cost = cost,
            power = power,
            health = health,
            cardType = cardType,
            description = description,
            keywords = keywords != null ? new List<string>(keywords) : null,
            spellEffect = spellEffect,
            spellTarget = spellTarget,
            effectValue = effectValue,
            supportAttackBonus = supportAttackBonus,
            supportHealthBonus = supportHealthBonus,
            frenzyBonus = frenzyBonus,
            deathrattleDraw = deathrattleDraw
        };
    }
}
}
