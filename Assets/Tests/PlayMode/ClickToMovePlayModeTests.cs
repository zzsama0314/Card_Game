using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Game.Progress;
using Game.World;

namespace Game.Tests
{
    public class ClickToMovePlayModeTests
    {
        [UnityTest]
        public IEnumerator PlayerMovesAlongNavMeshAfterDestinationIsSet()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync("SampleScene", LoadSceneMode.Single);
            yield return load;

            foreach (StoryDirector director in Object.FindObjectsOfType<StoryDirector>(true))
                Object.Destroy(director.gameObject);
            foreach (NpcController npc in Object.FindObjectsOfType<NpcController>(true))
                npc.enabled = false;

            yield return null;
            Time.timeScale = 1f;

            GameObject player = GameObject.Find("Player");
            Assert.IsNotNull(player, "Player is missing from SampleScene.");
            ClickToMove movement = player.GetComponent<ClickToMove>();
            NavMeshAgent agent = player.GetComponent<NavMeshAgent>();
            Assert.IsNotNull(movement, "ClickToMove is missing from Player.");
            Assert.IsNotNull(agent, "NavMeshAgent is missing from Player.");

            Vector3 start = player.transform.position;
            Vector3 requestedDestination = new Vector3(-0.08f, 0.1f, 7.4f);
            Assert.IsTrue(
                NavMesh.SamplePosition(
                    requestedDestination,
                    out _,
                    3f,
                    NavMesh.AllAreas),
                "No NavMesh near the movement test destination.");

            Assert.IsTrue(
                movement.TryMoveToWorldPoint(requestedDestination),
                "ClickToMove rejected a reachable destination.");

            float elapsed = 0f;
            while (elapsed < 5f && Vector3.Distance(start, player.transform.position) < 0.5f)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }

            Assert.Greater(
                Vector3.Distance(start, player.transform.position),
                0.5f,
                "Player did not move toward the accepted NavMesh destination.");
            Assert.IsTrue(agent.hasPath, "Player should have an active NavMesh path.");
        }
    }
}
