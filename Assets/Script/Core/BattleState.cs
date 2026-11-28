namespace Game.Core
{
using System.Collections.Generic;
using System.Linq;

public class CardDeployment
{
    public CardData card;
    public int lane;

    public CardDeployment Clone()
    {
        return new CardDeployment
        {
            card = card.Clone(),
            lane = lane
        };
    }
}

public class BattleState
{
    public PlayerData player;
    public PlayerData enemy;
    public int roundNumber = 1;
    public bool isPlayerTurn = true;
    public int[] laneOwner = new int[3];
    public List<CardDeployment> playerDeployments = new List<CardDeployment>();
    public List<CardDeployment> enemyDeployments = new List<CardDeployment>();
    public int winner; // 0 = 未结束，1 = 玩家，2 = 敌方，3 = 平局
    public int randomSeed;
    public bool loggingEnabled = true;
    public List<BattleLogEntry> log = new List<BattleLogEntry>();

    public BattleState Clone()
    {
        return new BattleState
        {
            player = player.Clone(),
            enemy = enemy.Clone(),
            roundNumber = roundNumber,
            isPlayerTurn = isPlayerTurn,
            laneOwner = (int[])laneOwner.Clone(),
            playerDeployments = playerDeployments.Select(deployment => deployment.Clone()).ToList(),
            enemyDeployments = enemyDeployments.Select(deployment => deployment.Clone()).ToList(),
            winner = winner,
            randomSeed = randomSeed,
            // Simulations clone thousands of states; they never need the log.
            loggingEnabled = false,
            log = new List<BattleLogEntry>()
        };
    }
}
}
