using NUnit.Framework;
using RetroFPS.Combat;
using UnityEditor;
using UnityEngine;

namespace RetroFPS.Tests.EditMode
{
    /// <summary>Checks the prefab produced by RetroFPS/Build Bat Enemy (Build Flying Eye).</summary>
    public sealed class FlyingEyePrefabTests
    {
        private const string PrefabPath = "Assets/_Project/Prefabs/Enemies/Enemy_FlyingEye_Watcher.prefab";
        private GameObject _prefab;

        /// <summary>Loads the asset without invoking runtime AI or creating scene objects.</summary>
        [SetUp]
        public void LoadPrefab()
        {
            _prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.That(_prefab, Is.Not.Null, "The existing Flying Eye prefab must be present.");
        }

        /// <summary>Requires the complete migrated hierarchy including pixel telegraph parts.</summary>
        [TestCase("Visual")]
        [TestCase("Visual/Bat_Model")]
        [TestCase("Hitboxes")]
        [TestCase("Hitboxes/Hitbox_Head")]
        [TestCase("Sockets")]
        [TestCase("Sockets/Socket_FirePoint")]
        [TestCase("Sockets/Socket_Telegraph")]
        [TestCase("Sockets/Socket_DeathFx")]
        [TestCase("Telegraph")]
        [TestCase("Telegraph/ChargeOrb")]
        [TestCase("Telegraph/ChargeRing")]
        [TestCase("Telegraph/ChargeEmbers")]
        [TestCase("Telegraph/AimLine")]
        public void HierarchyContains(string path)
        {
            Assert.That(_prefab.transform.Find(path), Is.Not.Null, "Run RetroFPS/Build Bat Enemy first: " + path);
        }

        [Test]
        public void BatUsesLitBodyMaterial()
        {
            Transform model = Required("Visual/Bat_Model");
            Assert.That(PrefabUtility.GetCorrespondingObjectFromOriginalSource(model.gameObject),
                Is.SameAs(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Models/Enemies/Bat/bat_model_maya.fbx")));
            MeshRenderer[] renderers = model.GetComponentsInChildren<MeshRenderer>(true);
            Assert.That(renderers, Is.Not.Empty);
            foreach (MeshRenderer renderer in renderers)
            {
                Material material = renderer.sharedMaterial;
                Assert.That(material, Is.Not.Null);
                Assert.That(AssetDatabase.GetAssetPath(material),
                    Is.EqualTo("Assets/_Project/Art/Materials/Enemies/FlyingEye/Mat_Bat_Body.mat"));
                Assert.That(material.shader.name, Is.EqualTo("Universal Render Pipeline/Lit"));
                Assert.That(material.GetTexture("_BaseMap"), Is.Not.Null);
                Assert.That(material.GetTexture("_MetallicGlossMap"), Is.Not.Null);
                Assert.That(material.GetTexture("_BumpMap"), Is.Not.Null);
                Assert.That(material.IsKeywordEnabled("_EMISSION"), Is.True);
                Assert.That(material.GetFloat("_Cull"), Is.Zero);
            }
        }

        [Test]
        public void SocketsMatchBatOffsets()
        {
            Assert.That(Required("Sockets/Socket_FirePoint").localPosition, Is.EqualTo(new Vector3(0f, 0.14f, 0.79f)));
            Assert.That(Required("Sockets/Socket_Telegraph").localPosition, Is.EqualTo(new Vector3(0f, 0.14f, 0.98f)));
            Assert.That(Required("Sockets/Socket_DeathFx").localPosition, Is.EqualTo(Vector3.zero));
        }

        /// <summary>Ensures replacement art has no gameplay components.</summary>
        [Test]
        public void VisualContainsOnlyArt()
        {
            Transform visual = Required("Visual");
            Assert.That(visual.GetComponentsInChildren<Collider>(true), Is.Empty);
            Assert.That(visual.GetComponentsInChildren<MonoBehaviour>(true), Is.Empty);
        }

        /// <summary>Requires an independent, fully wired head critical zone.</summary>
        [Test]
        public void HeadHitboxIsIndependentCriticalSphere()
        {
            Assert.That(_prefab.transform.Find("Hitboxes/Hitbox_Pupil"), Is.Null);
            Transform head = Required("Hitboxes/Hitbox_Head");
            SphereCollider sphere = head.GetComponent<SphereCollider>();
            Assert.That(sphere, Is.Not.Null);
            Assert.That(sphere.radius, Is.EqualTo(0.35f).Within(0.0001f));
            Assert.That(head.localPosition, Is.EqualTo(new Vector3(0f, 0.29f, 0.35f)));
            Assert.That(sphere.isTrigger, Is.False);
            Assert.That(sphere.center, Is.EqualTo(Vector3.zero));
            Assert.That(head.gameObject.layer, Is.EqualTo(_prefab.layer));
            Assert.That(head.localScale, Is.EqualTo(Vector3.one));
            Hitbox hitbox = head.GetComponent<Hitbox>();
            Assert.That(hitbox, Is.Not.Null);
            Assert.That(hitbox.IsCriticalZone, Is.True);
            Assert.That(hitbox.DamageMultiplier, Is.EqualTo(2f));
            var data = new SerializedObject(hitbox);
            Assert.That(data.FindProperty("targetEntityComponent").objectReferenceValue, Is.SameAs(_prefab.GetComponent<FlyingEyeAI>()));
        }

        /// <summary>Requires one view and all authored references, including both renderer arrays.</summary>
        [Test]
        public void ViewAndAiReferencesAreAssigned()
        {
            FlyingEyeView[] views = _prefab.GetComponentsInChildren<FlyingEyeView>(true);
            Assert.That(views, Has.Length.EqualTo(1));
            Assert.That(views[0].gameObject, Is.SameAs(_prefab));
            var data = new SerializedObject(views[0]);
            string[] names =
            {
                "visualRoot", "fireSocket", "telegraphSocket", "deathFxSocket",
                "chargeOrb", "chargeOrbRenderer", "chargeRing", "chargeRingRenderer",
                "chargeParticles", "aimLine"
            };
            foreach (string name in names) AssertReference(data, name);
            string[] arrays = { "tintRenderers", "glowRenderers" };
            foreach (string name in arrays)
            {
                SerializedProperty array = data.FindProperty(name);
                Assert.That(array, Is.Not.Null, name);
                Assert.That(array.arraySize, Is.GreaterThan(0), name);
                for (int i = 0; i < array.arraySize; i++)
                {
                    var renderer = array.GetArrayElementAtIndex(i).objectReferenceValue as Renderer;
                    Assert.That(renderer, Is.Not.Null, name);
                    Assert.That(renderer.transform.IsChildOf(Required("Visual")), Is.True, name);
                }
            }
            var aiData = new SerializedObject(_prefab.GetComponent<FlyingEyeAI>());
            Assert.That(aiData.FindProperty("view").objectReferenceValue, Is.SameAs(views[0]));
            Assert.That(aiData.FindProperty("firePoint").objectReferenceValue, Is.SameAs(Required("Sockets/Socket_FirePoint")));
            Assert.That(_prefab.GetComponent<CharacterController>(), Is.Not.Null);
            Assert.That(_prefab.GetComponent<EnemyHealthDropper>(), Is.Not.Null);
            Assert.That(_prefab.GetComponent<EnemyAmmoDropper>(), Is.Not.Null);
        }

        /// <summary>Requires prebuilt pixel telegraphs with no colliders and persistent pixel shader materials.</summary>
        [Test]
        public void TelegraphStartsHiddenWithPersistentMaterials()
        {
            Vector3 socketPos = Required("Sockets/Socket_Telegraph").localPosition;

            Transform orb = Required("Telegraph/ChargeOrb");
            Assert.That(orb.localPosition, Is.EqualTo(socketPos));
            Assert.That(orb.gameObject.activeSelf, Is.False);
            Assert.That(orb.localScale, Is.EqualTo(Vector3.zero));
            Assert.That(orb.GetComponentsInChildren<Collider>(true), Is.Empty);
            AssertPersistentMaterial(orb.GetComponent<Renderer>(), "RetroFPS/PixelOrbBillboard");

            Transform ring = Required("Telegraph/ChargeRing");
            Assert.That(ring.localPosition, Is.EqualTo(socketPos));
            Assert.That(ring.gameObject.activeSelf, Is.False);
            Assert.That(ring.localScale, Is.EqualTo(Vector3.zero));
            Assert.That(ring.GetComponentsInChildren<Collider>(true), Is.Empty);
            AssertPersistentMaterial(ring.GetComponent<Renderer>(), "RetroFPS/PixelOrbBillboard");

            ParticleSystem embers = Required("Telegraph/ChargeEmbers").GetComponent<ParticleSystem>();
            Assert.That(embers, Is.Not.Null);
            Assert.That(embers.main.playOnAwake, Is.False);
            Assert.That(embers.emission.enabled, Is.False);
            AssertPersistentMaterial(embers.GetComponent<ParticleSystemRenderer>(), "Universal Render Pipeline/Particles/Unlit");

            LineRenderer line = Required("Telegraph/AimLine").GetComponent<LineRenderer>();
            Assert.That(line, Is.Not.Null);
            Assert.That(line.enabled, Is.False);
            Assert.That(line.positionCount, Is.EqualTo(2));
            Assert.That(line.useWorldSpace, Is.True);
            Assert.That(line.startWidth, Is.EqualTo(0.04f).Within(0.0001f));
            Assert.That(line.endWidth, Is.EqualTo(0.04f).Within(0.0001f));
            AssertPersistentMaterial(line, "RetroFPS/PixelTelegraphLine");
        }

        [Test]
        public void FlyingEyeView_TickAndWindup_UpdatesPresentationWithoutErrors()
        {
            var root = new GameObject("Temporary bat");
            try
            {
                FlyingEyeView view = root.AddComponent<FlyingEyeView>();
                Transform visual = new GameObject("Visual").transform;
                visual.SetParent(root.transform, false);
                MeshRenderer renderer = visual.gameObject.AddComponent<MeshRenderer>();
                var data = new SerializedObject(view);
                data.FindProperty("visualRoot").objectReferenceValue = visual;
                foreach (string field in new[] { "tintRenderers", "glowRenderers" })
                {
                    SerializedProperty array = data.FindProperty(field);
                    array.arraySize = 1;
                    array.GetArrayElementAtIndex(0).objectReferenceValue = renderer;
                }
                data.ApplyModifiedPropertiesWithoutUndo();
                // EditMode does not automatically invoke Awake on this runtime component.
                view.SendMessage("Awake");
                view.ShowWindup(FlyingEyeAttack.Light, 0.5f, Vector3.forward, false);
                view.Tick(0.016f);
                Assert.That(visual.localScale, Is.Not.EqualTo(Vector3.one));
                root.transform.position = Vector3.right;
                view.ShowWindup(FlyingEyeAttack.Heavy, 1f, Vector3.forward, true);
                view.Tick(0.016f);
                var block = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(block);
                Assert.That(block.GetColor("_EmissionColor").r, Is.EqualTo(1.35f).Within(0.001f));
                view.SetGrounded(true);
                view.Tick(0.016f);
                Assert.That(visual.localScale, Is.EqualTo(Vector3.one));
                renderer.GetPropertyBlock(block);
                Assert.That(block.GetColor("_EmissionColor"), Is.EqualTo(Color.black));
                view.Flash(Color.red, 0.1f);
                view.Tick(0.016f);
                renderer.GetPropertyBlock(block);
                Assert.That(block.GetColor("_BaseColor"), Is.EqualTo(Color.red));
                view.SetGrounded(false);
                view.HideWindup();
                view.SetVisible(false);
                Assert.That(visual.gameObject.activeSelf, Is.False);
                view.SetVisible(true);
                Assert.That(visual.gameObject.activeSelf, Is.True);
                Assert.That(visual.localPosition, Is.EqualTo(Vector3.zero));
                Assert.That(visual.localRotation, Is.EqualTo(Quaternion.identity));
                Assert.That(visual.localScale, Is.EqualTo(Vector3.one));
                root.transform.position = Vector3.left;
                view.Tick(0.016f);
                Assert.That(visual.localRotation, Is.EqualTo(Quaternion.identity));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private Transform Required(string path)
        {
            Transform child = _prefab.transform.Find(path);
            Assert.That(child, Is.Not.Null, "Run RetroFPS/Build Bat Enemy first: " + path);
            return child;
        }

        private static void AssertReference(SerializedObject data, string name)
        {
            SerializedProperty property = data.FindProperty(name);
            Assert.That(property, Is.Not.Null, name);
            Assert.That(property.objectReferenceValue, Is.Not.Null, name);
        }

        private static void AssertPersistentMaterial(Renderer renderer, string expectedShader)
        {
            Assert.That(renderer, Is.Not.Null);
            Assert.That(renderer.sharedMaterial, Is.Not.Null);
            Assert.That(AssetDatabase.GetAssetPath(renderer.sharedMaterial), Does.StartWith("Assets/_Project/Art/Materials/Enemies/FlyingEye/"));
            Assert.That(renderer.sharedMaterial.shader.name, Is.EqualTo(expectedShader));
        }
    }
}
