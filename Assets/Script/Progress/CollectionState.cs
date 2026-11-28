namespace Game.Progress
{
using Game.Core;
using System.Collections.Generic;

/// <summary>
/// Plain data container for player progress. Keeping this separate from the
/// scene-bound CollectionManager makes saving and testing independent of Unity
/// object lifetime.
/// </summary>
public class CollectionState
{
    public List<CardData> collection = new List<CardData>();
    public List<CardData> currentDeck = new List<CardData>();
    public bool hasUnclaimedReward;
    public string pendingRewardId;
    public HashSet<string> storyFlags = new HashSet<string>();

    /// <summary>
    /// Applies a finished battle to the persistent progress. Keeping this on the
    /// plain data object makes the win/loss rules testable without a scene.
    /// </summary>
    public void ApplyBattleOutcome(BattleOutcome outcome)
    {
        if (outcome == BattleOutcome.PlayerVictory)
        {
            storyFlags.Add(StoryFlags.BattleWon);
            storyFlags.Remove(StoryFlags.BattleLost);
            hasUnclaimedReward = true;
            pendingRewardId = null;
        }
        else if (outcome == BattleOutcome.EnemyVictory)
        {
            storyFlags.Add(StoryFlags.BattleLost);
            storyFlags.Remove(StoryFlags.BattleWon);
            hasUnclaimedReward = false;
            pendingRewardId = null;
        }
        else if (outcome == BattleOutcome.Draw)
        {
            // A draw counts as neither a win nor a loss: no flag, no reward,
            // and the player can challenge the NPC again.
            storyFlags.Remove(StoryFlags.BattleWon);
            storyFlags.Remove(StoryFlags.BattleLost);
            hasUnclaimedReward = false;
            pendingRewardId = null;
        }
    }
}
}
