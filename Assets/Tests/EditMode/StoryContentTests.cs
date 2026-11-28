using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Game.Progress;

namespace Game.Tests
{
    public class StoryContentTests
    {
        [Test]
        public void AllStorySequencesHaveValidLinesAndUniqueIds()
        {
            List<StorySequence> sequences = StoryContent.AllSequences.ToList();

            Assert.GreaterOrEqual(sequences.Count, 6);
            CollectionAssert.AllItemsAreUnique(sequences.Select(sequence => sequence.id).ToList());

            foreach (StorySequence sequence in sequences)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(sequence.id));
                Assert.Greater(sequence.lines.Count, 0);
                foreach (StoryLine line in sequence.lines)
                {
                    Assert.IsFalse(string.IsNullOrWhiteSpace(line.speaker));
                    Assert.IsFalse(string.IsNullOrWhiteSpace(line.text));
                }
            }
        }

        [Test]
        public void GatekeeperIntroOffersBattleAndLeaveChoices()
        {
            StorySequence sequence = StoryContent.Get(StoryContent.GatekeeperIntroId);

            Assert.IsNotNull(sequence);
            Assert.AreEqual(2, sequence.choices.Count);
            Assert.AreEqual("接受校验", sequence.choices[0].text);
            Assert.AreEqual("暂时离开", sequence.choices[1].text);
        }

        [Test]
        public void ChapterOneFlagsAreUnique()
        {
            string[] flags =
            {
                StoryFlags.PrologueSeen,
                StoryFlags.GatekeeperIntroSeen,
                StoryFlags.BattleWon,
                StoryFlags.BattleLost,
                StoryFlags.AftermathSeen,
                StoryFlags.DefeatEchoSeen,
                StoryFlags.RewardIntroSeen,
                StoryFlags.RewardClaimed,
                StoryFlags.RewardEpilogueSeen,
                StoryFlags.ChapterComplete
            };

            CollectionAssert.AllItemsAreUnique(flags);
            CollectionAssert.DoesNotContain(flags, string.Empty);
        }
    }
}
