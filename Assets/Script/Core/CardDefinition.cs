namespace Game.Core
{
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Data asset for a single card. Runtime battle code works with CardData
/// snapshots, while content authors edit CardDefinition assets in the editor.
/// </summary>
[CreateAssetMenu(menuName = "2047/Card Definition", fileName = "CardDefinition")]
public class CardDefinition : ScriptableObject
{
    [Header("Identity")]
    [Tooltip("Stable identifier used by AI plans, decks and saves. Never rename after release.")]
    public string cardId;
    public string displayName;
    [TextArea(2, 5)]
    public string description;

    [Header("Stats")]
    public CardType cardType;
    public int cost;
    public int power;
    public int health;

    [Header("Keywords")]
    public List<string> keywords = new List<string>();

    [Header("Spell")]
    public SpellEffectType spellEffect;
    public SpellTargetType spellTarget;
    public int effectValue;

    [Header("Keyword Values")]
    public int supportAttackBonus;
    public int supportHealthBonus;
    public int frenzyBonus;
    public int deathrattleDraw;

    public CardData ToCardData()
    {
        return new CardData
        {
            cardId = cardId,
            cardName = displayName,
            cost = cost,
            power = power,
            health = health,
            cardType = cardType,
            description = description,
            keywords = keywords != null ? new List<string>(keywords) : new List<string>(),
            spellEffect = spellEffect,
            spellTarget = spellTarget,
            effectValue = effectValue,
            supportAttackBonus = supportAttackBonus,
            supportHealthBonus = supportHealthBonus,
            frenzyBonus = frenzyBonus,
            deathrattleDraw = deathrattleDraw
        };
    }

    public void CopyFrom(CardData data)
    {
        if (data == null) return;

        cardId = data.cardId;
        displayName = data.cardName;
        description = data.description;
        cardType = data.cardType;
        cost = data.cost;
        power = data.power;
        health = data.health;
        keywords = data.keywords != null ? new List<string>(data.keywords) : new List<string>();
        spellEffect = data.spellEffect;
        spellTarget = data.spellTarget;
        effectValue = data.effectValue;
        supportAttackBonus = data.supportAttackBonus;
        supportHealthBonus = data.supportHealthBonus;
        frenzyBonus = data.frenzyBonus;
        deathrattleDraw = data.deathrattleDraw;
    }

    void OnValidate()
    {
        cardId = cardId != null ? cardId.Trim() : string.Empty;
        displayName = displayName != null ? displayName.Trim() : string.Empty;
        cost = Mathf.Max(0, cost);
        power = Mathf.Max(0, power);
        health = Mathf.Max(0, health);
        effectValue = Mathf.Max(0, effectValue);
        supportAttackBonus = Mathf.Max(0, supportAttackBonus);
        supportHealthBonus = Mathf.Max(0, supportHealthBonus);
        frenzyBonus = Mathf.Max(0, frenzyBonus);
        deathrattleDraw = Mathf.Max(0, deathrattleDraw);
    }
}
}
