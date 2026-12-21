using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using RetroFPS.Weapons;
using UnityEditor;
using UnityEngine;

namespace RetroFPS.Tests.EditMode
{
    /// <summary>Verifies crossbow migration, mesh alignment, persistent materials and warm presentation.</summary>
    public sealed class CrossbowPrefabTests
    {
        private const string PlayerPath = "Assets/_Project/Prefabs/Player/Player.prefab";
        private const string BoltPath = "Assets/_Project/Prefabs/Weapons/Crossbow_Bolt.prefab";
        private const string MaterialDirectory = "Assets/_Project/Art/Materials/Weapons/";

        /// <summary>Requires a stable in-place migration with intact Player references and forward-facing art.</summary>
        [Test]
        public void BuildCrossbow_ReplacesLegacyPrimitives_WiresPlayerPrefab_AndIsIdempotent()
        {
            string playerGuid = AssetDatabase.AssetPathToGUID(PlayerPath);
            Build();
            GameObject player = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPath);
            Transform root = Crossbow(player);
            Assert.That(root.Find("Stock"), Is.Null);
            Assert.That(root.Find("BowWings"), Is.Null);
            Assert.That(root.Find("GlowRail"), Is.Null);
            Assert.That(CountChildren(root, "Crossbow_Model"), Is.EqualTo(1));
            Transform model = root.Find("Crossbow_Model");
            AssertModel(model, "crossbow.fbx", "Mat_Crossbow.mat");
            Bounds bounds = LocalBounds(root, model);
            Assert.That(Mathf.Max(bounds.size.x, bounds.size.z), Is.EqualTo(0.42f).Within(0.0001f));
            Assert.That(Vector3.Distance(bounds.center, new Vector3(0f, 0f, 0.06f)), Is.LessThan(0.0001f));
            Transform fire = root.Find("FirePoint");
            Assert.That(fire.localPosition, Is.EqualTo(new Vector3(0f, 0.03f, 0.28f)));
            Assert.That(fire.localRotation, Is.EqualTo(Quaternion.identity));
            Assert.That(fire.localScale, Is.EqualTo(Vector3.one));
            Assert.That(fire.gameObject.layer, Is.EqualTo(root.gameObject.layer));
            foreach (Transform child in model.GetComponentsInChildren<Transform>(true))
                Assert.That(child.gameObject.layer, Is.EqualTo(root.gameObject.layer));
            var controller = new SerializedObject(player.GetComponent<WeaponController>());
            Assert.That(controller.FindProperty("rangedWeaponVisual").objectReferenceValue, Is.SameAs(root.gameObject));
            Assert.That(controller.FindProperty("firePoint").objectReferenceValue, Is.SameAs(fire));
            RepeaterArbalestWeapon weapon = root.GetComponent<RepeaterArbalestWeapon>();
            var data = new SerializedObject(weapon);
            Assert.That(data.FindProperty("firePoint").objectReferenceValue, Is.SameAs(fire));
            Assert.That(data.FindProperty("viewmodel").objectReferenceValue, Is.SameAs(root.GetComponent<ProceduralViewmodel>()));
            Assert.That(AssetDatabase.GetAssetPath(weapon.BoltVisualPrefab), Is.EqualTo(BoltPath));

            string boltGuid = AssetDatabase.AssetPathToGUID(BoltPath);
            string[] paths = { PlayerPath, BoltPath, MaterialDirectory + "Mat_Crossbow.mat", MaterialDirectory + "Mat_Crossbow_Bolt.mat" };
            byte[][] before = new byte[paths.Length][];
            for (int i = 0; i < paths.Length; i++) before[i] = File.ReadAllBytes(paths[i]);
            Build();
            Assert.That(AssetDatabase.AssetPathToGUID(PlayerPath), Is.EqualTo(playerGuid));
            Assert.That(AssetDatabase.AssetPathToGUID(BoltPath), Is.EqualTo(boltGuid));
            for (int i = 0; i < paths.Length; i++) Assert.That(File.ReadAllBytes(paths[i]), Is.EqualTo(before[i]), paths[i]);
        }

        /// <summary>Requires a centered physical bolt of the intended length, with no collision or art scripts.</summary>
        [Test]
        public void BuildCrossbow_CreatesCenteredBoltPrefab_WithoutColliders()
        {
            Build();
            GameObject bolt = AssetDatabase.LoadAssetAtPath<GameObject>(BoltPath);
            Assert.That(bolt, Is.Not.Null);
            Assert.That(bolt.name, Is.EqualTo("Crossbow_Bolt"));
            Assert.That(bolt.GetComponent<VisualArrowFlyer>(), Is.Not.Null);
            Assert.That(bolt.GetComponentsInChildren<Collider>(true), Is.Empty);
            Assert.That(CountChildren(bolt.transform, "Bolt_Model"), Is.EqualTo(1));
            Transform model = bolt.transform.Find("Bolt_Model");
            AssertModel(model, "crossbow_bolt.fbx", "Mat_Crossbow_Bolt.mat");
            Bounds bounds = LocalBounds(bolt.transform, model);
            Assert.That(bounds.size.z, Is.EqualTo(0.45f).Within(0.0001f));
            Assert.That(bounds.center.magnitude, Is.LessThan(0.0001f));
        }

        /// <summary>Checks authored and default tracer/flash colors stay in the warm ember palette.</summary>
        [Test]
        public void ArbalestVisualColors_AreWarmGothic_NotBlue()
        {
            Build();
            AssertWarmColors(Crossbow(AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPath)).GetComponent<RepeaterArbalestWeapon>());
            var root = new GameObject("Default arbalest color test");
            root.SetActive(false);
            try { AssertWarmColors(root.AddComponent<RepeaterArbalestWeapon>()); }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        private static void AssertWarmColors(RepeaterArbalestWeapon weapon)
        {
            Assert.That(weapon.TracerColor, Is.EqualTo(new Color(0.95f, 0.72f, 0.35f, 0.85f)));
            Assert.That(weapon.PrimaryMuzzleFlashColor, Is.EqualTo(new Color(1f, 0.72f, 0.32f, 1f)));
            var data = new SerializedObject(weapon);
            Assert.That(data.FindProperty("altMuzzleFlashColor").colorValue, Is.EqualTo(new Color(1f, 0.85f, 0.25f, 1f)));
            foreach (string field in new[] { "tracerColor", "primaryMuzzleFlashColor", "altMuzzleFlashColor" })
            {
                Color color = data.FindProperty(field).colorValue;
                Assert.That(color.r, Is.GreaterThan(color.g), field);
                Assert.That(color.g, Is.GreaterThan(color.b), field);
            }
        }

        private static void AssertModel(Transform model, string fbxName, string materialName)
        {
            Assert.That(model, Is.Not.Null);
            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Models/Weapons/Crossbow/" + fbxName);
            Assert.That(PrefabUtility.GetCorrespondingObjectFromOriginalSource(model.gameObject), Is.SameAs(fbx));
            Assert.That(Quaternion.Angle(model.localRotation, Quaternion.Euler(0f, 180f, 0f) * fbx.transform.localRotation), Is.LessThan(0.001f));
            Assert.That(model.GetComponentsInChildren<Collider>(true), Is.Empty);
            Assert.That(model.GetComponentsInChildren<MonoBehaviour>(true), Is.Empty);
            Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
            Assert.That(renderers, Is.Not.Empty);
            foreach (Renderer renderer in renderers)
            foreach (Material material in renderer.sharedMaterials)
            {
                Assert.That(AssetDatabase.GetAssetPath(material), Is.EqualTo(MaterialDirectory + materialName));
                Assert.That(material.shader.name, Is.EqualTo("Universal Render Pipeline/Lit"));
                Assert.That(material.GetColor("_BaseColor"), Is.EqualTo(Color.white));
                Assert.That(material.GetFloat("_SmoothnessTextureChannel"), Is.EqualTo(0f).Within(0.001f));
                Assert.That(material.IsKeywordEnabled("_METALLICSPECGLOSSMAP"), Is.True);
                Assert.That(material.IsKeywordEnabled("_NORMALMAP"), Is.True);
                Assert.That(material.IsKeywordEnabled("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A"), Is.False);
                foreach (string property in new[] { "_BaseMap", "_MetallicGlossMap", "_BumpMap" })
                    Assert.That(material.GetTexture(property), Is.Not.Null, property);
                var normal = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(material.GetTexture("_BumpMap")));
                Assert.That(normal.textureType, Is.EqualTo(TextureImporterType.NormalMap));
                var metallic = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(material.GetTexture("_MetallicGlossMap")));
                Assert.That(metallic.sRGBTexture, Is.False);
            }
            Assert.That(((ModelImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(fbx))).addCollider, Is.False);
        }

        private static Bounds LocalBounds(Transform parent, Transform model)
        {
            Bounds result = default;
            bool first = true;
            foreach (MeshFilter filter in model.GetComponentsInChildren<MeshFilter>(true))
            {
                Bounds bounds = filter.sharedMesh.bounds;
                Matrix4x4 matrix = parent.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = matrix.MultiplyPoint3x4(new Vector3(
                        (i & 1) == 0 ? bounds.min.x : bounds.max.x,
                        (i & 2) == 0 ? bounds.min.y : bounds.max.y,
                        (i & 4) == 0 ? bounds.min.z : bounds.max.z));
                    if (first) { result = new Bounds(corner, Vector3.zero); first = false; }
                    else result.Encapsulate(corner);
                }
            }
            Assert.That(first, Is.False, "Model requires mesh bounds.");
            return result;
        }

        private static int CountChildren(Transform root, string name)
        {
            int count = 0;
            for (int i = 0; i < root.childCount; i++) if (root.GetChild(i).name == name) count++;
            return count;
        }

        private static Transform Crossbow(GameObject player)
        {
            foreach (Transform child in player.GetComponentsInChildren<Transform>(true))
                if (child.name == "Weapon_Crossbow") return child;
            Assert.Fail("Player requires Weapon_Crossbow.");
            return null;
        }

        private static void Build()
        {
            Type builder = Type.GetType("RetroFPS.Editor.CrossbowBuilder, RetroFPS.Editor", true);
            try { builder.GetMethod("BuildAll", BindingFlags.Public | BindingFlags.Static).Invoke(null, null); }
            catch (TargetInvocationException exception) { throw exception.InnerException ?? exception; }
        }
    }
}
