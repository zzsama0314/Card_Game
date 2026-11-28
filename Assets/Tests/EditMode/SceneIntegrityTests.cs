using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Game.Battle;
using Game.UI;

namespace Game.Tests
{
    public class SceneIntegrityTests
    {
        private const string SampleScenePath = "Assets/Scenes/SampleScene.unity";
        private const string BattleScenePath = "Assets/Scenes/BattleScene.unity";

        [Test]
        public void SampleSceneHasNoMissingScripts()
        {
            AssertSceneHasNoMissingScripts(SampleScenePath);
        }

        [Test]
        public void BattleSceneHasNoMissingScripts()
        {
            AssertSceneHasNoMissingScripts(BattleScenePath);
        }

        [Test]
        public void BattleSceneWiringIsComplete()
        {
            Scene scene = OpenSceneForTest(BattleScenePath, out bool openedForTest);
            try
            {
                BattleManager battle = FindComponent<BattleManager>(scene);
                UIManager ui = FindComponent<UIManager>(scene);

                Assert.IsNotNull(battle, "BattleManager is missing from BattleScene.");
                Assert.IsNotNull(ui, "UIManager is missing from BattleScene.");
                Assert.AreSame(ui, battle.uiManager, "BattleManager does not reference UIManager.");
                Assert.AreSame(battle, ui.battleManager, "UIManager does not reference BattleManager.");

                Assert.IsNotNull(ui.handContent, "handContent is not assigned.");
                Assert.IsNotNull(ui.cardPrefab, "cardPrefab is not assigned.");
                Assert.IsNotNull(ui.creaturePrefab, "creaturePrefab is not assigned.");
                AssertFirstThreeAssigned(ui.lanePlayerZones, "lanePlayerZones");
                AssertFirstThreeAssigned(ui.laneEnemyZones, "laneEnemyZones");
                AssertFirstThreeAssigned(ui.laneOccupiedZones, "laneOccupiedZones");
                AssertFirstThreeAssigned(ui.lanePlayerPowerTexts, "lanePlayerPowerTexts");
                AssertFirstThreeAssigned(ui.laneEnemyPowerTexts, "laneEnemyPowerTexts");
                AssertFirstThreeAssigned(ui.laneButtons, "laneButtons");

                Assert.IsNotNull(ui.endTurnButton, "endTurnButton is not assigned.");
                Assert.IsNotNull(ui.surrenderButton, "surrenderButton is not assigned.");
                Assert.IsNotNull(ui.returnButton, "returnButton is not assigned.");
                Assert.IsNotNull(ui.detailPanel, "detailPanel is not assigned.");
                Assert.IsNotNull(ui.detailNameText, "detailNameText is not assigned.");
                Assert.IsNotNull(ui.detailCostText, "detailCostText is not assigned.");
                Assert.IsNotNull(ui.detailStatsText, "detailStatsText is not assigned.");
                Assert.IsNotNull(ui.detailDescText, "detailDescText is not assigned.");
            }
            finally
            {
                CloseSceneIfOpened(scene, openedForTest);
            }
        }

        [Test]
        public void BuildSettingsStartFromSampleScene()
        {
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;

            Assert.GreaterOrEqual(scenes.Length, 2, "Both scenes should be present in Build Settings.");
            Assert.IsTrue(scenes[0].enabled, "The first build scene must be enabled.");
            Assert.AreEqual(
                SampleScenePath,
                scenes[0].path,
                "SampleScene must be the first build scene so the built game starts in the world.");
            Assert.IsTrue(
                scenes.Any(scene => scene.enabled && scene.path == BattleScenePath),
                "BattleScene must stay enabled in Build Settings.");
        }

        private static void AssertSceneHasNoMissingScripts(string path)
        {
            Scene scene = OpenSceneForTest(path, out bool openedForTest);
            try
            {
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    foreach (Transform item in root.GetComponentsInChildren<Transform>(true))
                    {
                        Component[] components = item.gameObject.GetComponents<Component>();
                        for (int i = 0; i < components.Length; i++)
                        {
                            Assert.IsNotNull(
                                components[i],
                                $"Missing script on '{item.gameObject.name}' at component index {i}.");
                        }
                    }
                }
            }
            finally
            {
                CloseSceneIfOpened(scene, openedForTest);
            }
        }

        private static Scene OpenSceneForTest(string path, out bool openedForTest)
        {
            Scene scene = SceneManager.GetSceneByPath(path);
            openedForTest = !(scene.IsValid() && scene.isLoaded);
            if (openedForTest)
                scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            return scene;
        }

        private static void CloseSceneIfOpened(Scene scene, bool openedForTest)
        {
            if (openedForTest && scene.IsValid() && scene.isLoaded)
                EditorSceneManager.CloseScene(scene, true);
        }

        private static T FindComponent<T>(Scene scene) where T : Component
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                T component = root.GetComponentInChildren<T>(true);
                if (component != null) return component;
            }
            return null;
        }

        private static void AssertFirstThreeAssigned(Object[] items, string label)
        {
            Assert.IsNotNull(items, $"{label} is null.");
            Assert.GreaterOrEqual(items.Length, 3, $"{label} needs at least three entries.");
            for (int i = 0; i < 3; i++)
                Assert.IsNotNull(items[i], $"{label}[{i}] is not assigned.");
        }
    }
}
