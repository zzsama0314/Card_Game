using System.Collections.Generic;
using System.Linq;

public static class TestCardFactory
{
    // 获取所有卡牌模板（每种一张）
    public static List<CardData> CreateAllCards()
    {
        List<CardData> cards = new List<CardData>
        {
            new CardData { cardName = "渗透者", cost = 1, power = 1, health = 2, cardType = CardType.Creature, keywords = new List<string>{"Tenacious"}, description = "不屈：受到致命伤害时留下1点生命。" },
            new CardData { cardName = "防火墙幽灵", cost = 1, power = 0, health = 3, cardType = CardType.Creature, keywords = new List<string>{"Guard"}, description = "守护：敌方必须优先攻击此生物。" },
            new CardData { cardName = "数据蠕虫", cost = 1, power = 2, health = 1, cardType = CardType.Creature, keywords = new List<string>{"Deadly"}, description = "亡语：死亡时抽一张牌。" },
            new CardData { cardName = "电磁脉冲", cost = 1, cardType = CardType.Spell, description = "对一个敌方生物造成2点伤害。" },
            new CardData { cardName = "数据劫掠者", cost = 2, power = 2, health = 2, cardType = CardType.Creature, keywords = new List<string>{"Support"}, description = "支援：进场时给同路一个友方生物+1攻击。" },
            new CardData { cardName = "算法学徒", cost = 2, power = 1, health = 3, cardType = CardType.Creature, keywords = new List<string>{"Support"}, description = "支援：进场时给同路友方生物+1生命。" },
            new CardData { cardName = "漏洞扫描器", cost = 2, power = 2, health = 1, cardType = CardType.Creature, keywords = new List<string>{"Charge"}, description = "突袭：进场时立即攻击一次。" },
            new CardData { cardName = "过载协议", cost = 2, cardType = CardType.Spell, description = "本回合获得2点额外能量。" },
            new CardData { cardName = "代码狂战士", cost = 3, power = 3, health = 3, cardType = CardType.Creature, keywords = new List<string>{"Frenzy"}, description = "狂暴：攻击时获得+2攻击直到回合结束。" },
            new CardData { cardName = "网络哨兵", cost = 3, power = 2, health = 4, cardType = CardType.Creature, keywords = new List<string>{"Guard"}, description = "守护：敌方必须优先攻击此生物。" },
            new CardData { cardName = "脉冲扫描", cost = 3, cardType = CardType.Spell, description = "消灭一路所有力量≤2的敌方生物。" },
            new CardData { cardName = "系统重置", cost = 3, cardType = CardType.Spell, description = "将一路所有生物移回其拥有者手牌。" },
            new CardData { cardName = "攻城泰坦", cost = 4, power = 4, health = 5, cardType = CardType.Creature, keywords = new List<string>{"Guard"}, description = "守护：敌方必须优先攻击此生物。" },
            new CardData { cardName = "暗网雇佣兵", cost = 4, power = 5, health = 3, cardType = CardType.Creature, keywords = new List<string>{"Charge"}, description = "突袭：进场时立即攻击一次。" },
            new CardData { cardName = "数据风暴", cost = 4, cardType = CardType.Spell, description = "对敌方所有生物造成1点伤害。" },
            new CardData { cardName = "零日漏洞", cost = 5, cardType = CardType.Spell, description = "消灭一个敌方生物。" },
            new CardData { cardName = "防火墙主宰", cost = 6, power = 7, health = 7, cardType = CardType.Creature, keywords = new List<string>{"Guard", "Tenacious"}, description = "守护，不屈：难以击杀的终极防线。" },
            new CardData { cardName = "量子奇点", cost = 6, power = 8, health = 6, cardType = CardType.Creature, keywords = new List<string>{"Frenzy"}, description = "狂暴：攻击时获得+3攻击直到回合结束。" },
            new CardData { cardName = "矩阵重组", cost = 4, cardType = CardType.Spell, description = "抽2张牌。" },
            new CardData { cardName = "主脑指令", cost = 5, cardType = CardType.Spell, description = "将敌方力量最高的生物移回手牌。" }
        };
        return cards;
    }

    // 生成默认测试卡组（24张）
    public static List<CardData> CreateTestDeck()
    {
        var deck = new List<CardData>();
        // 选择8种核心卡牌，每种3张
        string[] names = { "渗透者", "数据劫掠者", "算法学徒", "漏洞扫描器", "代码狂战士", "网络哨兵", "攻城泰坦", "防火墙主宰" };
        var allCards = CreateAllCards();

        foreach (var name in names)
        {
            var card = allCards.First(c => c.cardName == name);
            for (int i = 0; i < 3; i++)
                deck.Add(CloneCard(card));
        }
        return deck;
    }

    // 深拷贝卡牌
    private static CardData CloneCard(CardData original)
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
}