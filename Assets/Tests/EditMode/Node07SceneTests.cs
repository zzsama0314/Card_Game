using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Game.Tests
{
    public class Node07SceneTests
    {
        private const string ScenePath = "Assets/Scenes/SampleScene.unity";

        [Test]
        public void Node07SceneHasWalkableCollisionAndConnectedNavigation()
        {
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool openedForTest = !scene.IsValid() || !scene.isLoaded;
            if (openedForTest)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

            try
            {
                GameObject[] roots = scene.GetRootGameObjects();
                Assert.IsFalse(roots.Any(root => root.name == "Plane"),
                    "The old flat Plane should not remain in Node07.");
                Assert.IsTrue(roots.Any(root => root.name == "Node07_Reconstruction"),
                    "The rebuilt Node07 environment is missing.");
                GameObject reconstruction = roots.First(root => root.name == "Node07_Reconstruction");
                Assert.IsNotNull(FindDescendant(new[] { reconstruction }, "ExpandedWorld"),
                    "The expanded outer map is missing.");

                GameObject player = FindDescendant(roots, "Player");
                GameObject npc = FindDescendant(roots, "NPC1");
                GameObject rewardNpc = FindDescendant(roots, "RewardNPC");
                AssertCharacterCollision(player, "Player");
                AssertCharacterCollision(npc, "NPC1");
                AssertCharacterCollision(rewardNpc, "RewardNPC");
                Assert.LessOrEqual(
                    Vector3.Distance(npc.transform.position, new Vector3(22.5f, 0.5f, 8.5f)),
                    0.5f,
                    "NPC1 should be placed in the expanded east bastion.");
                Assert.LessOrEqual(
                    Vector3.Distance(rewardNpc.transform.position, new Vector3(-22f, 0.5f, 21f)),
                    0.5f,
                    "RewardNPC should be placed in the expanded deep archive.");

                GameObject environment = FindDescendant(roots, "Node07_Environment");
                Assert.IsNotNull(environment, "Node07_Environment is missing.");
                GameObject[] pathTiles = environment.GetComponentsInChildren<Transform>(true)
                    .Where(item => item.name.StartsWith("PathTile"))
                    .Select(item => item.gameObject)
                    .ToArray();
                Assert.Greater(pathTiles.Length, 20, "Expected the complete Node07 route.");
                Assert.IsTrue(pathTiles.All(tile =>
                        tile.layer == LayerMask.NameToLayer("Ground") &&
                        tile.GetComponent<BoxCollider>() != null),
                    "Every path tile must be clickable ground with a collider.");

                Vector3 spawn = new Vector3(0f, 0.1f, 0f);
                Vector3 eastBastion = new Vector3(22.5f, 0.1f, 8.5f);
                Vector3 deepArchive = new Vector3(-22f, 0.1f, 21f);
                Vector3 observatory = new Vector3(0f, 0.1f, 27f);
                AssertNavMeshPoint(spawn);
                AssertNavMeshPoint(eastBastion);
                AssertNavMeshPoint(deepArchive);
                AssertNavMeshPoint(observatory);

                NavMeshPath path = new NavMeshPath();
                Assert.IsTrue(NavMesh.CalculatePath(
                        spawn,
                        eastBastion,
                        NavMesh.AllAreas,
                        path),
                    "Spawn should connect to the east bastion.");
                Assert.IsTrue(NavMesh.CalculatePath(
                        spawn,
                        deepArchive,
                        NavMesh.AllAreas,
                        path),
                    "Spawn should connect to the deep archive.");
                Assert.IsTrue(NavMesh.CalculatePath(
                        eastBastion,
                        observatory,
                        NavMesh.AllAreas,
                        path),
                    "The east bastion should connect to the observatory loop.");
                Assert.IsTrue(NavMesh.CalculatePath(
                        deepArchive,
                        observatory,
                        NavMesh.AllAreas,
                        path),
                    "The deep archive should connect to the observatory loop.");

                int groundLayer = LayerMask.NameToLayer("Ground");
                Collider[] walkableColliders = roots
                    .SelectMany(root => root.GetComponentsInChildren<Collider>(true))
                    .Where(collider =>
                        collider.gameObject.activeInHierarchy &&
                        collider.gameObject.layer == groundLayer)
                    .ToArray();
                NavMeshObstacle[] obstacles = roots
                    .SelectMany(root => root.GetComponentsInChildren<NavMeshObstacle>(true))
                    .Where(obstacle => obstacle.gameObject.activeInHierarchy)
                    .ToArray();
                Assert.Greater(obstacles.Length, 20,
                    "Expected environment colliders to carve the NavMesh.");
                Assert.IsTrue(obstacles.All(obstacle => obstacle.enabled && obstacle.carving),
                    "Every environment obstacle must actively carve the NavMesh.");
                Assert.Greater(walkableColliders.Length, 100,
                    "Expected the full walkable surface set.");
            }
            finally
            {
                if (openedForTest && scene.IsValid())
                    EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static void AssertCharacterCollision(GameObject character, string label)
        {
            Assert.IsNotNull(character, $"{label} is missing.");
            CapsuleCollider capsule = character.GetComponent<CapsuleCollider>();
            Assert.IsNotNull(capsule, $"{label} needs a capsule collider.");
            Assert.IsFalse(capsule.isTrigger, $"{label} collider must be solid.");

            NavMeshAgent agent = character.GetComponent<NavMeshAgent>();
            if (agent != null)
            {
                Assert.LessOrEqual(agent.radius, 0.4f, $"{label} NavMesh radius is too wide.");
                Assert.LessOrEqual(agent.height, 1.75f, $"{label} NavMesh height is too tall.");
            }
        }

        private static void AssertNavMeshPoint(Vector3 point)
        {
            Assert.IsTrue(
                NavMesh.SamplePosition(point, out _, 2f, NavMesh.AllAreas),
                $"No NavMesh near {point}.");
        }

        private static GameObject FindDescendant(GameObject[] roots, string name)
        {
            foreach (GameObject root in roots)
            {
                if (root.name == name) return root;
                Transform match = root.GetComponentsInChildren<Transform>(true)
                    .FirstOrDefault(item => item.name == name);
                if (match != null) return match.gameObject;
            }
            return null;
        }

    }
}
