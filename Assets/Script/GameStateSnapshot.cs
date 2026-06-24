using System.Collections.Generic;
using System.Linq;

public class GameStateSnapshot
{
    // 双方数据
    public PlayerSnapshot player;
    public PlayerSnapshot enemy;
    public int roundNumber;
    public bool isPlayerTurn; // true = 玩家回合（即AI的对手）

    // 克隆整个状态
    public GameStateSnapshot Clone()
    {
        var clone = new GameStateSnapshot();
        clone.player = player.Clone();
        clone.enemy = enemy.Clone();
        clone.roundNumber = roundNumber;
        clone.isPlayerTurn = isPlayerTurn;
        return clone;
    }
}

public class PlayerSnapshot
{
    public string playerName;
    public int currentEnergy;
    public int maxEnergy;
    public List<CardData> deck;
    public List<CardData> hand;
    public List<CreatureOnBoard>[] lanes; // 3路

    public PlayerSnapshot Clone()
    {
        var clone = new PlayerSnapshot();
        clone.playerName = playerName;
        clone.currentEnergy = currentEnergy;
        clone.maxEnergy = maxEnergy;
        clone.deck = new List<CardData>(deck.Select(c => CloneCard(c)));
        clone.hand = new List<CardData>(hand.Select(c => CloneCard(c)));
        clone.lanes = new List<CreatureOnBoard>[3];
        for (int i = 0; i < 3; i++)
            clone.lanes[i] = new List<CreatureOnBoard>(lanes[i].Select(c => CloneCreature(c)));
        return clone;
    }

    private CardData CloneCard(CardData original)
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

    private CreatureOnBoard CloneCreature(CreatureOnBoard original)
    {
        return new CreatureOnBoard
        {
            baseCard = CloneCard(original.baseCard),
            currentPower = original.currentPower,
            currentHealth = original.currentHealth
        };
    }
}