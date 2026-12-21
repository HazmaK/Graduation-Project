using System;
using RetroFPS.Combat;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RetroFPS.Editor
{
    /// <summary>Migrates Ghoul art in place, keeping gameplay on the existing prefab root.</summary>
    public static class GhoulBuilder
    {
        private const string PrefabPath = "Assets/_Project/Prefabs/Enemies/Enemy_Ghoul_Stalker.prefab";
        private const string ModelPath = "Assets/_Project/Art/Models/Enemies/Ghoul/Ghoul_Enemy.fbx";
        private const string TextureDirectory = "Assets/_Project/Art/Textures/Enemies/Ghoul";
        private const string MaterialDirectory = "Assets/_Project/Art/Materials/Enemies/Ghoul";
        private static readonly string[] ArtNames =
        {
            "Body_Pelvis", "Body_Chest", "Spine_Spike", "Head", "Shoulder_L", "Shoulder_R",
            "Arm_L", "Arm_R", "Leg_L", "Leg_R"
        };

        [MenuItem("RetroFPS/Build Ghoul Enemy")]
        public static void BuildAll()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Build Ghoul Enemy must run outside Play Mode.");
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) == null)
                throw new InvalidOperationException("The existing Ghoul prefab is required.");

            GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                ConfigureRoot(root);
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            Debug.Log("[GhoulBuilder] Updated Ghoul art, hitboxes and sockets in place.");
        }

        public static void ConfigureRoot(GameObject root)
        {
            if (root == null) throw new ArgumentNullException(nameof(root));
            BasicEnemyAI ai = root.GetComponent<BasicEnemyAI>();
            if (ai == null) throw new InvalidOperationException("Ghoul root requires BasicEnemyAI.");

            var importer = AssetImporter.GetAtPath(ModelPath) as ModelImporter;
            if (importer == null) throw new InvalidOperationException("Missing Ghoul model at " + ModelPath);
            // Keep the rig/animation import settings available for the future animated model.
            if (importer.addCollider)
            {
                importer.addCollider = false;
                importer.SaveAndReimport();
            }
            GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            if (modelAsset == null) throw new InvalidOperationException("Cannot load Ghoul model at " + ModelPath);

            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) throw new InvalidOperationException("Ghoul requires the URP Lit shader.");
            // Keep Ghoul_Albedo/Ghoul_Ember in project assets, but leave materials untextured neutral grey/white for now.
            Color untexturedGrey = new Color(0.78f, 0.78f, 0.78f, 1f);
            Material bone = EnsureMaterial("Mat_Ghoul_BoneEmber", lit, untexturedGrey, null, 0f, 0.2f, null);
            Material mantle = EnsureMaterial("Mat_Ghoul_Mantle", lit, untexturedGrey, null, 0f, 0.2f, null);
            Material shroud = EnsureMaterial("Mat_Ghoul_Shroud", lit, untexturedGrey, null, 0f, 0.2f, null);
            Material iron = EnsureMaterial("Mat_Ghoul_WornIron", lit, untexturedGrey, null, 0f, 0.2f, null);

            Transform visual = Child(root.transform, "Visual");
            Pose(visual, Vector3.zero);
            foreach (string name in ArtNames)
            {
                RemoveChildren(root.transform, name);
                RemoveChildren(visual, name);
            }

            Transform ghoulModel = null;
            for (int i = visual.childCount - 1; i >= 0; i--)
            {
                Transform child = visual.GetChild(i);
                if (child.name != "Ghoul_Model") continue;
                if (ghoulModel == null && PrefabUtility.GetCorrespondingObjectFromOriginalSource(child.gameObject) == modelAsset)
                    ghoulModel = child;
                else Object.DestroyImmediate(child.gameObject);
            }
            if (ghoulModel == null)
            {
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset, visual);
                instance.name = "Ghoul_Model";
                ghoulModel = instance.transform;
            }
            foreach (MonoBehaviour script in visual.GetComponentsInChildren<MonoBehaviour>(true))
                if (!PrefabUtility.IsPartOfPrefabInstance(script)) Object.DestroyImmediate(script);
            foreach (Collider collider in visual.GetComponentsInChildren<Collider>(true))
                if (!PrefabUtility.IsPartOfPrefabInstance(collider)) Object.DestroyImmediate(collider);
            foreach (Transform child in visual.GetComponentsInChildren<Transform>(true))
            {
                child.gameObject.layer = root.layer;
                RecordOverrides(child.gameObject);
            }

            Renderer[] renderers = ghoulModel.GetComponentsInChildren<Renderer>(true);
            foreach (Renderer renderer in renderers)
            {
                Material material = renderer.name switch
                {
                    "Ghoul_Mantle" => mantle,
                    "Ghoul_Shroud" => shroud,
                    "Ghoul_Shackles" => iron,
                    _ => bone
                };
                Material[] slots = renderer.sharedMaterials;
                for (int i = 0; i < slots.Length; i++) slots[i] = material;
                renderer.sharedMaterials = slots;
                RecordOverrides(renderer);
            }

            // Start from the imported pose on every run so normalization cannot accumulate drift.
            ghoulModel.localPosition = Vector3.zero;
            ghoulModel.localRotation = modelAsset.transform.localRotation;
            ghoulModel.localScale = modelAsset.transform.localScale;
            Bounds bounds = ModelBounds(visual, renderers);
            if (bounds.size.y <= 0.0001f) throw new InvalidOperationException("Ghoul model has no measurable height.");
            ghoulModel.localScale *= 2.20f / bounds.size.y;
            bounds = ModelBounds(visual, renderers);
            ghoulModel.localPosition = new Vector3(-bounds.center.x, -bounds.min.y, -bounds.center.z);
            RecordOverrides(ghoulModel);

            Transform hitboxes = Child(root.transform, "Hitboxes");
            Pose(hitboxes, Vector3.zero);
            Transform body = Child(hitboxes, "Hitbox_Body");
            Pose(body, new Vector3(0f, 0.99f, 0.02f));
            body.gameObject.layer = root.layer;
            BoxCollider box = Ensure<BoxCollider>(body.gameObject);
            box.center = Vector3.zero;
            box.size = new Vector3(0.84f, 1.45f, 0.57f);
            box.isTrigger = false;
            ConfigureHitbox(body.gameObject, ai, 1f, false);

            Transform head = Child(hitboxes, "Hitbox_Head");
            Pose(head, new Vector3(0f, 1.94f, 0.26f));
            head.gameObject.layer = root.layer;
            SphereCollider sphere = Ensure<SphereCollider>(head.gameObject);
            sphere.center = Vector3.zero;
            sphere.radius = 0.26f;
            sphere.isTrigger = false;
            ConfigureHitbox(head.gameObject, ai, 2f, true);

            Transform sockets = Child(root.transform, "Sockets");
            Pose(sockets, Vector3.zero);
            Pose(Child(sockets, "Socket_Head"), new Vector3(0f, 1.94f, 0.26f));
            Pose(Child(sockets, "Socket_DeathFx"), new Vector3(0f, 1.10f, 0f));

            CharacterController controller = Ensure<CharacterController>(root);
            controller.height = 2.25f;
            controller.radius = 0.55f;
            controller.center = new Vector3(0f, 1.125f, 0f);
        }

        private static void ConfigureHitbox(GameObject target, BasicEnemyAI ai, float multiplier, bool critical)
        {
            var data = new SerializedObject(Ensure<Hitbox>(target));
            data.FindProperty("targetEntityComponent").objectReferenceValue = ai;
            data.FindProperty("damageMultiplier").floatValue = multiplier;
            data.FindProperty("isCriticalZone").boolValue = critical;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Texture2D EnsureTexture(string name)
        {
            string path = TextureDirectory + "/" + name + ".png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new InvalidOperationException("Missing Ghoul texture at " + path);
            if (importer.textureType != TextureImporterType.Default || !importer.sRGBTexture)
            {
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = true;
                importer.SaveAndReimport();
            }
            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture == null) throw new InvalidOperationException("Cannot load Ghoul texture at " + path);
            return texture;
        }

        private static Material EnsureMaterial(string name, Shader shader, Color baseColor, Texture2D albedo,
            float metallic, float smoothness, Texture2D emission = null)
        {
            EnsureFolder(MaterialDirectory);
            string path = MaterialDirectory + "/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            bool dirty = false;
            if (material.shader != shader)
            {
                material.shader = shader;
                dirty = true;
            }
            dirty |= SetTexture(material, "_BaseMap", albedo);
            dirty |= SetColor(material, "_BaseColor", baseColor);
            dirty |= SetFloat(material, "_Metallic", metallic);
            dirty |= SetFloat(material, "_Smoothness", smoothness);
            if (emission != null)
            {
                dirty |= SetTexture(material, "_EmissionMap", emission);
                dirty |= SetColor(material, "_EmissionColor", new Color(4f, 4f, 4f, 1f));
                if (!material.IsKeywordEnabled("_EMISSION"))
                {
                    material.EnableKeyword("_EMISSION");
                    dirty = true;
                }
                if (material.globalIlluminationFlags != MaterialGlobalIlluminationFlags.RealtimeEmissive)
                {
                    material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                    dirty = true;
                }
            }
            else
            {
                dirty |= SetTexture(material, "_EmissionMap", null);
                dirty |= SetColor(material, "_EmissionColor", Color.black);
                if (material.IsKeywordEnabled("_EMISSION"))
                {
                    material.DisableKeyword("_EMISSION");
                    dirty = true;
                }
                if (material.globalIlluminationFlags != MaterialGlobalIlluminationFlags.EmissiveIsBlack)
                {
                    material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
                    dirty = true;
                }
            }
            if (dirty)
            {
                EditorUtility.SetDirty(material);
                AssetDatabase.SaveAssetIfDirty(material);
            }
            return material;
        }

        private static bool SetTexture(Material material, string property, Texture value)
        {
            if (material.GetTexture(property) == value) return false;
            material.SetTexture(property, value);
            return true;
        }

        private static bool SetColor(Material material, string property, Color value)
        {
            if (material.GetColor(property) == value) return false;
            material.SetColor(property, value);
            return true;
        }

        private static bool SetFloat(Material material, string property, float value)
        {
            if (Mathf.Approximately(material.GetFloat(property), value)) return false;
            material.SetFloat(property, value);
            return true;
        }

        private static Bounds ModelBounds(Transform visual, Renderer[] renderers)
        {
            if (renderers.Length == 0) throw new InvalidOperationException("No renderers in " + ModelPath);
            Bounds result = default;
            bool initialized = false;
            foreach (Renderer renderer in renderers)
            {
                Matrix4x4 matrix = visual.worldToLocalMatrix * renderer.transform.localToWorldMatrix;
                MeshFilter filter = renderer.GetComponent<MeshFilter>();
                Mesh mesh = filter != null ? filter.sharedMesh : null;
                if (mesh != null && mesh.vertexCount > 0)
                {
                    Vector3[] vertices = mesh.vertices;
                    for (int i = 0; i < vertices.Length; i++)
                    {
                        Vector3 point = matrix.MultiplyPoint3x4(vertices[i]);
                        if (!initialized)
                        {
                            result = new Bounds(point, Vector3.zero);
                            initialized = true;
                        }
                        else result.Encapsulate(point);
                    }
                    continue;
                }

                Bounds bounds = renderer.localBounds;
                Vector3 min = bounds.min;
                Vector3 max = bounds.max;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = matrix.MultiplyPoint3x4(new Vector3(
                        (i & 1) == 0 ? min.x : max.x, (i & 2) == 0 ? min.y : max.y, (i & 4) == 0 ? min.z : max.z));
                    if (!initialized)
                    {
                        result = new Bounds(corner, Vector3.zero);
                        initialized = true;
                    }
                    else result.Encapsulate(corner);
                }
            }
            return result;
        }

        private static void RecordOverrides(Object target)
        {
            if (PrefabUtility.IsPartOfPrefabInstance(target))
                PrefabUtility.RecordPrefabInstancePropertyModifications(target);
        }

        private static void RemoveChildren(Transform parent, string name)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Transform child = parent.GetChild(i);
                if (child.name == name && !PrefabUtility.IsPartOfPrefabInstance(child.gameObject))
                    Object.DestroyImmediate(child.gameObject);
            }
        }

        private static T Ensure<T>(GameObject root) where T : Component
        {
            T component = root.GetComponent<T>();
            return component != null ? component : root.AddComponent<T>();
        }

        private static Transform Child(Transform parent, string name)
        {
            Transform child = parent.Find(name);
            if (child != null) return child;
            var node = new GameObject(name);
            node.layer = parent.gameObject.layer;
            node.transform.SetParent(parent, false);
            return node.transform;
        }

        private static void Pose(Transform target, Vector3 position)
        {
            target.localPosition = position;
            target.localRotation = Quaternion.identity;
            target.localScale = Vector3.one;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int separator = path.LastIndexOf('/');
            string parent = path.Substring(0, separator);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(separator + 1));
        }
    }
}
