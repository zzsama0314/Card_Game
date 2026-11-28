using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Game.Core;
using Game.Progress;

namespace Game.Tests
{
    public class CollectionRewardPlayModeTests
    {
        [UnityTest]
        public IEnumerator CollectionInitializesAndRewardRoundTrips()
        {
            if (SceneManager.GetActiveScene().name != "SampleScene")
            {
                AsyncOperation load = SceneManager.LoadSceneAsync("SampleScene", LoadSceneMode.Single);
                yield return load;
            }

            foreach (StoryDirector director in Object.FindObjectsOfType<StoryDirector>(true))
                Object.Destroy(director.gameObject);
            yield return null;
            Time.timeScale = 1f;

            CollectionManager collection = Object.FindObjectOfType<CollectionManager>();
            Assert.IsNotNull(collection, "CollectionManager is missing from SampleScene.");
            Assert.GreaterOrEqual(collection.collection.Count, 60, "The collection should start with card copies.");
            Assert.AreEqual(24, collection.currentDeck.Count, "The default deck should contain 24 cards.");
            Assert.IsTrue(collection.currentDeck.All(card => !string.IsNullOrEmpty(card.cardId)));

            int before = collection.collection.Count;
            collection.ClearRewardAvailable();
            collection.SetRewardAvailable();

            CardData preview = collection.RollRewardPreview();
            Assert.IsNotNull(preview, "Rolling a reward should return a card.");
            Assert.IsFalse(string.IsNullOrEmpty(preview.cardId));

            CardData claimed = collection.ClaimPendingReward();
            Assert.IsNotNull(claimed);
            Assert.AreEqual(preview.cardId, claimed.cardId, "The claimed card must match the preview.");
            Assert.AreEqual(before + 1, collection.collection.Count);
            Assert.IsFalse(collection.hasUnclaimedReward);
            Assert.IsTrue(collection.collection.Any(card => card.cardId == claimed.cardId));
        }
    }
}
