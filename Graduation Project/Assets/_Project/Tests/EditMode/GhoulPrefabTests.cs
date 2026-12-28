using System.Reflection;
using NUnit.Framework;
using RetroFPS.Combat;
using UnityEditor;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine;

namespace RetroFPS.Tests.EditMode
{
    /// <summary>Checks the prefab produced by RetroFPS/Build Ghoul Enemy.</summary>
    public sealed class GhoulPrefabTests
    {
        private const string PrefabPath = "Assets/_Project/Prefabs/Enemies/Enemy_Ghoul_Stalker.prefab";
        private const string ModelPath = "Assets/_Project/Art/Models/Enemies/Ghoul/ZombieIdle.fbx";
        private const string TextureDirectory = "Assets/_Project/Art/Textures/Enemies/Ghoul/";
        private const string MaterialDirectory = "Assets/_Project/Art/Materials/Enemies/Ghoul/";
        private static readonly string[] LegacyNames =
        {
            "Body_Pelvis", "Body_Chest", "Spine_Spike", "Head", "Shoulder_L", "Shoulder_R",
            "Arm_L", "Arm_R", "Leg_L", "Leg_R"
        };
        private GameObject _prefab;

        [SetUp]
        public void LoadPrefab()
        {
            _prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.That(_prefab, Is.Not.Null);
            Assert.That(AssetDatabase.AssetPathToGUID(PrefabPath), Is.EqualTo("9ac052f5657dabe478d13eea780617b6"));
        }

        [Test]
        public void GhoulPrefab_HasExpectedVisualHierarchyAndMaterials()
        {
            Transform visual = Required(_prefab, "Visual");
            Transform model = Required(_prefab, "Visual/Ghoul_Model");
            Assert.That(visual.localPosition, Is.EqualTo(Vector3.zero));
            Assert.That(visual.localRotation, Is.EqualTo(Quaternion.identity));
            Assert.That(visual.localScale, Is.EqualTo(Vector3.one));
            Assert.That(PrefabUtility.GetCorrespondingObjectFromOriginalSource(model.gameObject),
                Is.SameAs(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath)));
            AssertVisual(_prefab);
            string[] meshNames = { "Cube", "Cube.001", "Cube.002", "Cylinder" };
            string[] materialNames = { "Mat_Ghoul_BoneEmber", "Mat_Ghoul_Mantle", "Mat_Ghoul_Shroud", "Mat_Ghoul_WornIron" };
            Texture2D atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureDirectory + "Ghoul_Color_256.png");
            Assert.That(atlas, Is.Not.Null);
            Assert.That(atlas.filterMode, Is.EqualTo(FilterMode.Point));
            Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < meshNames.Length; i++)
            {
                Renderer renderer = System.Array.Find(renderers, item => item.name == meshNames[i]);
                Assert.That(renderer, Is.Not.Null, meshNames[i]);
                Assert.That(renderer.sharedMaterials, Has.Length.EqualTo(1));
                Material material = renderer.sharedMaterial;
                Assert.That(material, Is.Not.Null);
                Assert.That(AssetDatabase.GetAssetPath(material), Is.EqualTo(MaterialDirectory + materialNames[i] + ".mat"));
                Assert.That(material.shader.name, Is.EqualTo("Universal Render Pipeline/Lit"));
                Assert.That(material.GetTexture("_BaseMap"), Is.SameAs(atlas));
                Assert.That(material.GetColor("_BaseColor"), Is.EqualTo(Color.white));
                Assert.That(material.GetFloat("_Metallic"), Is.EqualTo(0f).Within(0.0001f));
                Assert.That(material.GetFloat("_Smoothness"), Is.EqualTo(0.2f).Within(0.0001f));
                Assert.That(material.GetTexture("_EmissionMap"), Is.Null);
                Assert.That(material.IsKeywordEnabled("_EMISSION"), Is.False);
            }
            foreach (string name in new[] { "Ghoul_Albedo", "Ghoul_Ember" })
            {
                Assert.That(AssetDatabase.LoadAssetAtPath<Texture2D>(TextureDirectory + name + ".png"), Is.Not.Null, name);
            }
            Assert.That(((ModelImporter)AssetImporter.GetAtPath(ModelPath)).addCollider, Is.False);
            AssertModelBounds(visual, model);
        }

        [Test]
        public void GhoulPrefab_HasExpectedHitboxesSocketsAndCharacterController()
        {
            BasicEnemyAI ai = _prefab.GetComponent<BasicEnemyAI>();
            Assert.That(ai, Is.Not.Null);
            Assert.That(_prefab.GetComponent<EnemyHealthDropper>(), Is.Not.Null);
            Assert.That(_prefab.GetComponent<EnemyAmmoDropper>(), Is.Not.Null);
            Assert.That(Required(_prefab, "Hitboxes").localPosition, Is.EqualTo(Vector3.zero));
            Assert.That(Required(_prefab, "Sockets").localPosition, Is.EqualTo(Vector3.zero));
            Transform body = Required(_prefab, "Hitboxes/Hitbox_Body");
            Assert.That(body.localPosition, Is.EqualTo(new Vector3(0f, 0.99f, 0.02f)));
            BoxCollider box = body.GetComponent<BoxCollider>();
            Assert.That(box, Is.Not.Null);
            Assert.That(box.center, Is.EqualTo(Vector3.zero));
            Assert.That(box.size, Is.EqualTo(new Vector3(0.84f, 1.45f, 0.57f)));
            Assert.That(box.isTrigger, Is.False);
            AssertHitbox(body, ai, 1f, false);

            Transform head = Required(_prefab, "Hitboxes/Hitbox_Head");
            Assert.That(head.localPosition, Is.EqualTo(new Vector3(0f, 1.94f, 0.26f)));
            SphereCollider sphere = head.GetComponent<SphereCollider>();
            Assert.That(sphere, Is.Not.Null);
            Assert.That(sphere.center, Is.EqualTo(Vector3.zero));
            Assert.That(sphere.radius, Is.EqualTo(0.26f).Within(0.0001f));
            Assert.That(sphere.isTrigger, Is.False);
            AssertHitbox(head, ai, 2f, true);
            Assert.That(_prefab.GetComponentsInChildren<Hitbox>(true), Has.Length.EqualTo(2));
            Assert.That(Required(_prefab, "Sockets/Socket_Head").localPosition, Is.EqualTo(head.localPosition));
            Assert.That(Required(_prefab, "Sockets/Socket_DeathFx").localPosition, Is.EqualTo(new Vector3(0f, 1.10f, 0f)));
            CharacterController controller = _prefab.GetComponent<CharacterController>();
            Assert.That(controller, Is.Not.Null);
            Assert.That(controller.height, Is.EqualTo(2.25f).Within(0.0001f));
            Assert.That(controller.radius, Is.EqualTo(0.55f).Within(0.0001f));
            Assert.That(controller.center, Is.EqualTo(new Vector3(0f, 1.125f, 0f)));
        }

        [Test]
        public void GhoulBuilder_ConfigureRoot_IsIdempotentAndEnsureLimbsDoesNotSpawnPrimitives()
        {
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(_prefab);
            try
            {
                // The EditMode assembly deliberately has no compile-time dependency on editor tools.
                MethodInfo configure = Assembly.Load("RetroFPS.Editor").GetType("RetroFPS.Editor.GhoulBuilder", true)
                    .GetMethod("ConfigureRoot", BindingFlags.Public | BindingFlags.Static);
                Assert.That(configure, Is.Not.Null);
                var importer = (ModelImporter)AssetImporter.GetAtPath(ModelPath);
                ModelImporterAnimationType animationType = importer.animationType;
                BasicEnemyAI ai = instance.GetComponent<BasicEnemyAI>();
                string aiBefore = EditorJsonUtility.ToJson(ai);
                string healthBefore = EditorJsonUtility.ToJson(instance.GetComponent<EnemyHealthDropper>());
                string ammoBefore = EditorJsonUtility.ToJson(instance.GetComponent<EnemyAmmoDropper>());
                configure.Invoke(null, new object[] { instance });
                Transform firstModel = Required(instance, "Visual/Ghoul_Model");
                Vector3 position = firstModel.localPosition;
                Vector3 scale = firstModel.localScale;
                Quaternion rotation = firstModel.localRotation;
                configure.Invoke(null, new object[] { instance });
                ai.EnsureLimbsExist();
                Transform model = Required(instance, "Visual/Ghoul_Model");
                Assert.That(model, Is.SameAs(firstModel));
                Assert.That(model.localPosition, Is.EqualTo(position));
                Assert.That(model.localRotation, Is.EqualTo(rotation));
                Assert.That(model.localScale, Is.EqualTo(scale));
                Assert.That(importer.animationType, Is.EqualTo(animationType));
                Assert.That(EditorJsonUtility.ToJson(ai), Is.EqualTo(aiBefore));
                Assert.That(EditorJsonUtility.ToJson(instance.GetComponent<EnemyHealthDropper>()), Is.EqualTo(healthBefore));
                Assert.That(EditorJsonUtility.ToJson(instance.GetComponent<EnemyAmmoDropper>()), Is.EqualTo(ammoBefore));
                AssertVisual(instance);
                AssertModelBounds(Required(instance, "Visual"), model);
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        private static Transform Required(GameObject root, string path)
        {
            Transform child = root.transform.Find(path);
            Assert.That(child, Is.Not.Null, "Run RetroFPS/Build Ghoul Enemy first: " + path);
            return child;
        }

        private static void AssertVisual(GameObject root)
        {
            Transform visual = Required(root, "Visual");
            Assert.That(visual.GetComponentsInChildren<Collider>(true), Is.Empty);
            Assert.That(visual.GetComponentsInChildren<MonoBehaviour>(true), Is.Empty);
            Assert.That(visual.GetComponentsInChildren<Renderer>(true), Has.Length.EqualTo(4));
            int modelCount = 0;
            foreach (Transform child in visual.GetComponentsInChildren<Transform>(true))
            {
                Assert.That(child.gameObject.layer, Is.EqualTo(root.layer));
                if (child.name == "Ghoul_Model") modelCount++;
            }
            Assert.That(modelCount, Is.EqualTo(1));
            foreach (string name in LegacyNames)
            {
                Assert.That(root.transform.Find(name), Is.Null, name);
                Assert.That(visual.Find(name), Is.Null, name);
            }
        }

        private static void AssertHitbox(Transform target, BasicEnemyAI ai, float multiplier, bool critical)
        {
            Assert.That(target.gameObject.layer, Is.EqualTo(ai.gameObject.layer));
            Assert.That(target.localScale, Is.EqualTo(Vector3.one));
            Hitbox hitbox = target.GetComponent<Hitbox>();
            Assert.That(hitbox, Is.Not.Null);
            Assert.That(hitbox.DamageMultiplier, Is.EqualTo(multiplier));
            Assert.That(hitbox.IsCriticalZone, Is.EqualTo(critical));
            var data = new SerializedObject(hitbox);
            Assert.That(data.FindProperty("targetEntityComponent").objectReferenceValue, Is.SameAs(ai));
        }

        [Test]
        public void GhoulAnimations_BindToSkeletonAndRunInPlace()
        {
            var view = new SerializedObject(_prefab.GetComponent<GhoulAnimation>());
            var animator = (Animator)view.FindProperty("animator").objectReferenceValue;
            Assert.That(animator.applyRootMotion, Is.False);
            Assert.That(view.FindProperty("strideSpeed").floatValue, Is.InRange(3f, 7f));
            foreach (string key in new[] { "idle", "run", "attack", "hit", "death" })
            {
                var clip = (AnimationClip)view.FindProperty(key).objectReferenceValue;
                Assert.That(clip, Is.Not.Null, key);
                Assert.That(clip.isLooping, Is.EqualTo(key == "idle" || key == "run"), key);
                foreach (var binding in AnimationUtility.GetCurveBindings(clip))
                    if (binding.type == typeof(Transform))
                        Assert.That(animator.transform.Find(binding.path), Is.Not.Null, binding.path);
                if (key != "run") continue;
                var z = AnimationUtility.GetEditorCurve(clip,
                    EditorCurveBinding.FloatCurve("mixamorig:Hips", typeof(Transform), "m_LocalPosition.z"));
                Assert.That(z.Evaluate(clip.length), Is.EqualTo(z.Evaluate(0f)).Within(0.001f));
            }
        }

        [Test]
        public void MovingAttack_UsesRunningLegsAndKeepsAttackSpine()
        {
            GameObject instance = Object.Instantiate(_prefab);
            GhoulAnimation view = instance.GetComponent<GhoulAnimation>();
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var type = typeof(GhoulAnimation);
            try
            {
                type.GetMethod("Awake", flags).Invoke(view, null);
                type.GetMethod("OnEnable", flags).Invoke(view, null);
                var graph = (PlayableGraph)type.GetField("_graph", flags).GetValue(view);
                var mixer = (AnimationMixerPlayable)type.GetField("_mixer", flags).GetValue(view);
                var inputs = (AnimationClipPlayable[])type.GetField("_inputs", flags).GetValue(view);
                var step = type.GetMethod("UpdateFootwork", flags);
                object attack = System.Enum.Parse(step.GetParameters()[0].ParameterType, "Attack");
                Transform hips = instance.transform.Find("Visual/Ghoul_Model/mixamorig:Hips");
                Transform spine = hips.Find("mixamorig:Spine");
                Transform leg = hips.Find("mixamorig:LeftUpLeg");
                mixer.SetInputWeight(0, 0f);
                mixer.SetInputWeight(2, 1f);
                inputs[2].SetTime(1.4);
                graph.Evaluate(0);
                Quaternion torso = spine.localRotation;
                Quaternion planted = leg.localRotation;
                step.Invoke(view, new[] { attack, 0.4f, 0.1f });
                graph.Evaluate(0);
                Quaternion first = leg.localRotation;
                step.Invoke(view, new[] { attack, 0.4f, 0.1f });
                graph.Evaluate(0);
                Assert.That(Quaternion.Angle(first, leg.localRotation), Is.GreaterThan(1f));
                Assert.That(Quaternion.Angle(torso, spine.localRotation), Is.LessThan(0.1f));
                step.Invoke(view, new[] { attack, 0f, 0.1f });
                graph.Evaluate(0);
                Assert.That(Quaternion.Angle(planted, leg.localRotation), Is.LessThan(0.1f));
            }
            finally
            {
                type.GetMethod("OnDestroy", flags).Invoke(view, null);
                Object.DestroyImmediate(instance);
            }
        }

        private static void AssertModelBounds(Transform visual, Transform model)
        {
            // Read mesh vertices independently of the builder's bounds calculation.
            Bounds bounds = default;
            bool initialized = false;
            Mesh mesh = new Mesh();
            try
            {
                foreach (var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    Assert.That(skin.bones, Is.Not.Empty);
                    skin.BakeMesh(mesh);
                    foreach (Vector3 vertex in mesh.vertices)
                    {
                        Vector3 point = visual.InverseTransformPoint(skin.transform.position + skin.transform.rotation * vertex);
                        if (!initialized) bounds = new Bounds(point, Vector3.zero);
                        else bounds.Encapsulate(point);
                        initialized = true;
                    }
                }
            }
            finally { Object.DestroyImmediate(mesh); }
            Assert.That(initialized, Is.True);
            Assert.That(bounds.size.y, Is.EqualTo(2.20f).Within(0.001f));
            Assert.That(bounds.size.y * visual.lossyScale.y, Is.EqualTo(1.90f).Within(0.001f));
            Assert.That(bounds.min.y, Is.EqualTo(0f).Within(0.001f));
            Assert.That(model.localPosition.x, Is.Zero);
            Assert.That(model.localPosition.z, Is.Zero);
        }
    }
}
