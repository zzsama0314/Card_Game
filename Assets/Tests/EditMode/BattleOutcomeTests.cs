using NUnit.Framework;
using Game.Battle;
using Game.Core;
using Game.Progress;

namespace Game.Tests
{
    public class BattleOutcomeTests
    {
        [Test]
        public void PlayerVictorySetsWinFlagAndUnlocksReward()
        {
            CollectionState progress = new CollectionState();
            progress.storyFlags.Add(StoryFlags.BattleLost);

            progress.ApplyBattleOutcome(BattleOutcome.PlayerVictory);

            Assert.IsTrue(progress.storyFlags.Contains(StoryFlags.BattleWon));
            Assert.IsFalse(progress.storyFlags.Contains(StoryFlags.BattleLost));
            Assert.IsTrue(progress.hasUnclaimedReward);
            Assert.IsNull(progress.pendingRewardId);
        }

        [Test]
        public void EnemyVictorySetsLossFlagAndClearsReward()
        {
            CollectionState progress = new CollectionState();
            progress.storyFlags.Add(StoryFlags.BattleWon);
            progress.hasUnclaimedReward = true;
            progress.pendingRewardId = "infiltrator";

            progress.ApplyBattleOutcome(BattleOutcome.EnemyVictory);

            Assert.IsTrue(progress.storyFlags.Contains(StoryFlags.BattleLost));
            Assert.IsFalse(progress.storyFlags.Contains(StoryFlags.BattleWon));
            Assert.IsFalse(progress.hasUnclaimedReward);
            Assert.IsNull(progress.pendingRewardId);
        }

        [Test]
        public void UnfinishedBattleLeavesProgressUntouched()
        {
            CollectionState progress = new CollectionState();
            progress.storyFlags.Add(StoryFlags.BattleLost);
            progress.hasUnclaimedReward = true;
            progress.pendingRewardId = "zero_day";

            progress.ApplyBattleOutcome(BattleOutcome.None);

            CollectionAssert.Contains(progress.storyFlags, StoryFlags.BattleLost);
            Assert.IsFalse(progress.storyFlags.Contains(StoryFlags.BattleWon));
            Assert.IsTrue(progress.hasUnclaimedReward);
            Assert.AreEqual("zero_day", progress.pendingRewardId);
        }

        [Test]
        public void DrawClearsBothFlagsAndReward()
        {
            CollectionState progress = new CollectionState();
            progress.storyFlags.Add(StoryFlags.BattleWon);
            progress.storyFlags.Add(StoryFlags.BattleLost);
            progress.hasUnclaimedReward = true;
            progress.pendingRewardId = "emp";

            progress.ApplyBattleOutcome(BattleOutcome.Draw);

            Assert.IsFalse(progress.storyFlags.Contains(StoryFlags.BattleWon));
            Assert.IsFalse(progress.storyFlags.Contains(StoryFlags.BattleLost));
            Assert.IsFalse(progress.hasUnclaimedReward);
            Assert.IsNull(progress.pendingRewardId);
        }

        [Test]
        public void RulesOutcomeIgnoresDisplayText()
        {
            Assert.AreEqual(BattleOutcome.None, BattleRules.GetOutcome(new BattleState { winner = 0 }));
            Assert.AreEqual(BattleOutcome.PlayerVictory, BattleRules.GetOutcome(new BattleState { winner = 1 }));
            Assert.AreEqual(BattleOutcome.EnemyVictory, BattleRules.GetOutcome(new BattleState { winner = 2 }));
            Assert.AreEqual(BattleOutcome.Draw, BattleRules.GetOutcome(new BattleState { winner = 3 }));
            Assert.AreEqual(BattleOutcome.None, BattleRules.GetOutcome(null));
        }
    }
}
