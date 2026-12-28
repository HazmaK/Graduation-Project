using NUnit.Framework;
using RetroFPS.Combat;
using UnityEditor;
using UnityEngine;

namespace RetroFPS.Tests.EditMode
{
    public class HealthOrbPotionTests
    {
        private const string PotionPrefabPath = "Assets/_Project/Resources/Pickups/HealthOrb_Potion.prefab";
        private const string CombatSystemsPath = "Assets/_Project/Prefabs/Systems/CombatSystems.prefab";
        [Test]
        public void HealthOrb_WithMultipleChildRenderers_DoesNotCreateFallbackSphereAndEnablesAllOnSpawn()
        {
            GameObject root = new GameObject("TestPotionOrb");
            try
            {
                string[] parts = { "Cork", "Glass", "Iron", "Liquid" };
                Renderer[] renderers = new Renderer[parts.Length];
                for (int i = 0; i < parts.Length; i++)
                {
                    GameObject child = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    child.name = parts[i];
                    child.transform.SetParent(root.transform, false);
                    Object.DestroyImmediate(child.GetComponent<Collider>());
                    renderers[i] = child.GetComponent<Renderer>();
                    renderers[i].enabled = false;
                }

                HealthOrb orb = root.AddComponent<HealthOrb>();
                Assert.IsNull(root.transform.Find("OrbVisual"), "Multi-mesh potion orb should not spawn a fallback sphere.");

                orb.Spawn(Vector3.zero, 15f, null);
                Assert.IsTrue(orb.IsActive);
                for (int i = 0; i < renderers.Length; i++)
                {
                    Assert.IsTrue(renderers[i].enabled, $"Renderer '{parts[i]}' should be enabled on Spawn.");
                }

                orb.Despawn();
                Assert.IsFalse(orb.IsActive);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void HealthOrb_WithoutRenderers_CreatesFallbackSphere()
        {
            GameObject root = new GameObject("TestBareOrb");
            try
            {
                root.AddComponent<HealthOrb>();
                Assert.IsNotNull(root.transform.Find("OrbVisual"), "Bare HealthOrb should create procedural fallback sphere.");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void HealthPotionPrefab_WhenBuilt_HasMaterialsAndCombatSystemsWiring()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PotionPrefabPath);
            if (prefab == null)
            {
                Assert.Inconclusive("Run 'RetroFPS/Build Health Potion Prefab' in Unity Editor first.");
                return;
            }

            Assert.IsNotNull(prefab.GetComponent<HealthOrb>(), "HealthOrb_Potion.prefab must have a HealthOrb component.");

            Renderer[] renderers = prefab.GetComponentsInChildren<Renderer>(true);
            Assert.Greater(renderers.Length, 0, "HealthOrb_Potion.prefab must contain potion mesh renderers.");
            for (int r = 0; r < renderers.Length; r++)
            {
                Material[] mats = renderers[r].sharedMaterials;
                Assert.Greater(mats.Length, 0, $"Renderer '{renderers[r].name}' has no materials.");
                for (int i = 0; i < mats.Length; i++)
                {
                    Assert.IsNotNull(mats[i], $"Renderer '{renderers[r].name}' has a null material at slot {i}.");
                }
            }

            GameObject combatSystems = AssetDatabase.LoadAssetAtPath<GameObject>(CombatSystemsPath);
            Assert.IsNotNull(combatSystems, "CombatSystems.prefab must exist.");
            HealthOrbManager manager = combatSystems.GetComponentInChildren<HealthOrbManager>(true);
            Assert.IsNotNull(manager, "CombatSystems.prefab must contain HealthOrbManager.");

            var so = new SerializedObject(manager);
            Assert.AreEqual(prefab, so.FindProperty("healthOrbPrefab").objectReferenceValue,
                "CombatSystems.prefab HealthOrbManager.healthOrbPrefab should reference HealthOrb_Potion.prefab.");
        }
    }
}
