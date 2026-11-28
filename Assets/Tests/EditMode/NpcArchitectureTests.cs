using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Game.World;

namespace Game.Tests
{
    public class NpcArchitectureTests
    {
        [Test]
        public void LanProfileExistsAndUsesCorrectFacing()
        {
            NpcProfile profile = AssetDatabase.LoadAssetAtPath<NpcProfile>("Assets/Data/NPC/Lan.asset");

            Assert.IsNotNull(profile);
            Assert.AreEqual("lan", profile.npcId);
            Assert.AreEqual(0f, profile.visualYawOffset);
            Assert.IsFalse(profile.immobile);
        }

        [Test]
        public void BattleNpcPrefabContainsSharedControllerStack()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Prefabs/NPC/BattleNpc.prefab");

            Assert.IsNotNull(prefab);
            Assert.IsNotNull(prefab.GetComponent<NpcController>());
            Assert.IsNotNull(prefab.GetComponent<BattleNpcInteraction>());
            Assert.IsNotNull(prefab.GetComponent<NpcController>().profile);

            Transform visual = prefab.transform.Find("Visual_NPC1");
            Assert.IsNotNull(visual);
            Assert.That(Quaternion.Angle(Quaternion.identity, visual.localRotation), Is.LessThan(0.1f));
        }
    }
}
