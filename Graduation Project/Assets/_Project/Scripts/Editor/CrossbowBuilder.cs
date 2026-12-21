using System;
using RetroFPS.Weapons;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RetroFPS.Editor
{
    /// <summary>Builds crossbow art and pooled bolt assets while preserving existing prefab GUIDs.</summary>
    public static class CrossbowBuilder
    {
        private const string ModelDirectory = "Assets/_Project/Art/Models/Weapons/Crossbow/";
        private const string TextureDirectory = "Assets/_Project/Art/Textures/Weapons/Crossbow/";
        private const string MaterialDirectory = "Assets/_Project/Art/Materials/Weapons";
        private const string BoltPath = "Assets/_Project/Prefabs/Weapons/Crossbow_Bolt.prefab";
        private const string PlayerPath = "Assets/_Project/Prefabs/Player/Player.prefab";

        /// <summary>Migrates the Player crossbow and creates its reusable bolt prefab outside Play Mode.</summary>
        [MenuItem("RetroFPS/Build Crossbow")]
        public static void BuildAll()
        {
            GuardEditMode();
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPath) == null)
                throw new InvalidOperationException("The existing Player prefab is required.");
            GameObject player = PrefabUtility.LoadPrefabContents(PlayerPath);
            try
            {
                Transform crossbow = null;
                foreach (Transform child in player.GetComponentsInChildren<Transform>(true))
                    if (child.name == "Weapon_Crossbow") { crossbow = child; break; }
                if (crossbow == null) throw new InvalidOperationException("Player requires Weapon_Crossbow.");
                if (!TryConfigureCrossbow(crossbow))
                    throw new InvalidOperationException("Both crossbow FBX assets are required.");
                WeaponController controller = player.GetComponent<WeaponController>();
                if (controller == null) throw new InvalidOperationException("Player requires WeaponController on its root.");
                var data = new SerializedObject(controller);
                data.FindProperty("rangedWeaponVisual").objectReferenceValue = crossbow.gameObject;
                data.FindProperty("firePoint").objectReferenceValue = crossbow.Find("FirePoint");
                data.ApplyModifiedPropertiesWithoutUndo();
                RecordOverrides(controller);
                PrefabUtility.SaveAsPrefabAsset(player, PlayerPath);
                Debug.Log("[CrossbowBuilder] Updated crossbow model, PBR materials, bolt prefab, and Player.prefab wiring.");
            }
            finally { PrefabUtility.UnloadPrefabContents(player); }
        }

        /// <summary>Configures editor-created crossbows; returns false when either model is missing or target is a prefab instance.</summary>
        public static bool TryConfigureCrossbow(Transform crossbowRoot)
        {
            GuardEditMode();
            if (crossbowRoot == null) throw new ArgumentNullException(nameof(crossbowRoot));
            if (PrefabUtility.IsPartOfPrefabInstance(crossbowRoot.gameObject)) return false;
            if (AssetDatabase.LoadAssetAtPath<GameObject>(ModelDirectory + "crossbow.fbx") == null ||
                AssetDatabase.LoadAssetAtPath<GameObject>(ModelDirectory + "crossbow_bolt.fbx") == null) return false;
            EnsureModelImporter(ModelDirectory + "crossbow.fbx");
            EnsureModelImporter(ModelDirectory + "crossbow_bolt.fbx");
            EnsureMaterial("Mat_Crossbow", "crossbow_openPBR_shader1_");
            Material boltMaterial = EnsureMaterial("Mat_Crossbow_Bolt", "crossbow_bolt_openPBR_shader1_");
            GameObject boltPrefab = BuildBolt(boltMaterial);
            ConfigureCrossbowRoot(crossbowRoot, boltPrefab);
            return true;
        }

        private static void GuardEditMode()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Build Crossbow must run outside Play Mode.");
        }

        private static void EnsureModelImporter(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null || !importer.addCollider) return;
            importer.addCollider = false;
            importer.SaveAndReimport();
        }

        private static GameObject BuildBolt(Material material)
        {
            EnsureFolder("Assets/_Project/Prefabs/Weapons");
            bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(BoltPath) != null;
            GameObject root = exists ? PrefabUtility.LoadPrefabContents(BoltPath) : new GameObject("Crossbow_Bolt");
            try
            {
                root.name = "Crossbow_Bolt";
                root.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                root.transform.localScale = Vector3.one;
                if (root.GetComponent<VisualArrowFlyer>() == null) root.AddComponent<VisualArrowFlyer>();
                GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(ModelDirectory + "crossbow_bolt.fbx");
                ConfigureModel(root.transform, fbx, "Bolt_Model", material, 0.45f, 42f, Vector3.zero, true);
                return PrefabUtility.SaveAsPrefabAsset(root, BoltPath);
            }
            finally
            {
                if (exists) PrefabUtility.UnloadPrefabContents(root);
                else Object.DestroyImmediate(root);
            }
        }

        private static void ConfigureCrossbowRoot(Transform crossbowRoot, GameObject boltPrefab)
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(MaterialDirectory + "/Mat_Crossbow.mat");
            for (int i = crossbowRoot.childCount - 1; i >= 0; i--)
            {
                Transform child = crossbowRoot.GetChild(i);
                if ((child.name == "Stock" || child.name == "BowWings" || child.name == "GlowRail") && CanDestroy(child.gameObject))
                    Object.DestroyImmediate(child.gameObject);
            }
            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(ModelDirectory + "crossbow.fbx");
            ConfigureModel(crossbowRoot, fbx, "Crossbow_Model", material, 0.42f, 23.5f, new Vector3(0f, 0f, 0.06f), false);
            Transform fire = crossbowRoot.Find("FirePoint");
            if (fire == null)
            {
                fire = new GameObject("FirePoint").transform;
                fire.SetParent(crossbowRoot, false);
            }
            fire.SetLocalPositionAndRotation(new Vector3(0f, 0.03f, 0.28f), Quaternion.identity);
            fire.localScale = Vector3.one;
            fire.gameObject.layer = crossbowRoot.gameObject.layer;
            RecordOverrides(fire);
            RecordOverrides(fire.gameObject);
            ProceduralViewmodel viewmodel = crossbowRoot.GetComponent<ProceduralViewmodel>();
            if (viewmodel == null) viewmodel = crossbowRoot.gameObject.AddComponent<ProceduralViewmodel>();
            RepeaterArbalestWeapon weapon = crossbowRoot.GetComponent<RepeaterArbalestWeapon>();
            if (weapon == null) weapon = crossbowRoot.gameObject.AddComponent<RepeaterArbalestWeapon>();
            var data = new SerializedObject(weapon);
            data.FindProperty("firePoint").objectReferenceValue = fire;
            data.FindProperty("viewmodel").objectReferenceValue = viewmodel;
            data.FindProperty("boltVisualPrefab").objectReferenceValue = boltPrefab;
            data.FindProperty("tracerColor").colorValue = new Color(0.95f, 0.72f, 0.35f, 0.85f);
            data.FindProperty("primaryMuzzleFlashColor").colorValue = new Color(1f, 0.72f, 0.32f, 1f);
            data.FindProperty("altMuzzleFlashColor").colorValue = new Color(1f, 0.85f, 0.25f, 1f);
            data.ApplyModifiedPropertiesWithoutUndo();
            RecordOverrides(weapon);
        }

        private static void ConfigureModel(Transform parent, GameObject fbx, string name, Material material,
            float targetSpan, float fallback, Vector3 center, bool bolt)
        {
            Transform model = null;
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Transform child = parent.GetChild(i);
                if (child.name != name) continue;
                if (model == null && PrefabUtility.GetCorrespondingObjectFromOriginalSource(child.gameObject) == fbx)
                    model = child;
                else if (CanDestroy(child.gameObject)) Object.DestroyImmediate(child.gameObject);
            }
            if (model == null)
            {
                model = ((GameObject)PrefabUtility.InstantiatePrefab(fbx, parent)).transform;
                model.name = name;
                RecordOverrides(model.gameObject);
            }
            foreach (Collider collider in model.GetComponentsInChildren<Collider>(true))
                if (!PrefabUtility.IsPartOfPrefabInstance(collider) || PrefabUtility.IsAddedComponentOverride(collider))
                    Object.DestroyImmediate(collider);
            foreach (MonoBehaviour script in model.GetComponentsInChildren<MonoBehaviour>(true))
                if (script != null && (!PrefabUtility.IsPartOfPrefabInstance(script) || PrefabUtility.IsAddedComponentOverride(script)))
                    Object.DestroyImmediate(script);
            foreach (Transform child in model.GetComponentsInChildren<Transform>(true))
            {
                child.gameObject.layer = parent.gameObject.layer;
                RecordOverrides(child.gameObject);
            }
            Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
            foreach (Renderer renderer in renderers)
            {
                Material[] materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++) materials[i] = material;
                renderer.sharedMaterials = materials;
                RecordOverrides(renderer);
            }
            model.localPosition = Vector3.zero;
            model.localRotation = Quaternion.Euler(0f, 180f, 0f) * fbx.transform.localRotation;
            model.localScale = fbx.transform.localScale;
            Bounds bounds = ModelBounds(parent, renderers);
            float span = bolt ? bounds.size.z : Mathf.Max(bounds.size.x, bounds.size.z);
            model.localScale = fbx.transform.localScale * (span > 0.0001f ? targetSpan / span : fallback);
            model.localPosition = center - ModelBounds(parent, renderers).center;
            RecordOverrides(model);
        }

        private static Bounds ModelBounds(Transform parent, Renderer[] renderers)
        {
            if (renderers.Length == 0) throw new InvalidOperationException("Crossbow model requires renderers.");
            Bounds result = default;
            for (int r = 0; r < renderers.Length; r++)
            {
                Renderer renderer = renderers[r];
                MeshFilter filter = renderer.GetComponent<MeshFilter>();
                Bounds bounds = filter != null && filter.sharedMesh != null ? filter.sharedMesh.bounds : renderer.localBounds;
                Matrix4x4 matrix = parent.worldToLocalMatrix * renderer.transform.localToWorldMatrix;
                Vector3 min = bounds.min;
                Vector3 max = bounds.max;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = matrix.MultiplyPoint3x4(new Vector3(
                        (i & 1) == 0 ? min.x : max.x, (i & 2) == 0 ? min.y : max.y, (i & 4) == 0 ? min.z : max.z));
                    if (r == 0 && i == 0) result = new Bounds(corner, Vector3.zero);
                    else result.Encapsulate(corner);
                }
            }
            return result;
        }

        private static Texture2D EnsureTexture(string prefix, string suffix, TextureImporterType type, bool srgb)
        {
            string path = TextureDirectory + prefix + suffix + ".png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new InvalidOperationException("Missing crossbow texture: " + path);
            if (importer.textureType != type || (type == TextureImporterType.Default && importer.sRGBTexture != srgb))
            {
                importer.textureType = type;
                if (type == TextureImporterType.Default) importer.sRGBTexture = srgb;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Material EnsureMaterial(string name, string prefix)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) throw new InvalidOperationException("Crossbow requires URP Lit.");
            Texture2D albedo = EnsureTexture(prefix, "AlbedoTransparency", TextureImporterType.Default, true);
            Texture2D metallic = EnsureTexture(prefix, "MetallicSmoothness", TextureImporterType.Default, false);
            Texture2D normal = EnsureTexture(prefix, "Normal", TextureImporterType.NormalMap, false);
            EnsureFolder(MaterialDirectory);
            string path = MaterialDirectory + "/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            bool dirty = material.shader != shader;
            if (dirty) material.shader = shader;
            dirty |= SetTexture(material, "_BaseMap", albedo);
            dirty |= SetTexture(material, "_MetallicGlossMap", metallic);
            dirty |= SetTexture(material, "_BumpMap", normal);
            if (material.GetColor("_BaseColor") != Color.white)
            {
                material.SetColor("_BaseColor", Color.white);
                dirty = true;
            }
            dirty |= SetFloat(material, "_Metallic", 1f);
            dirty |= SetFloat(material, "_Smoothness", 1f);
            dirty |= SetFloat(material, "_SmoothnessTextureChannel", 0f);
            dirty |= SetFloat(material, "_BumpScale", 1f);
            dirty |= SetKeyword(material, "_METALLICSPECGLOSSMAP", true);
            dirty |= SetKeyword(material, "_NORMALMAP", true);
            dirty |= SetKeyword(material, "_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A", false);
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

        private static bool SetFloat(Material material, string property, float value)
        {
            if (Mathf.Approximately(material.GetFloat(property), value)) return false;
            material.SetFloat(property, value);
            return true;
        }

        private static bool SetKeyword(Material material, string keyword, bool enabled)
        {
            if (material.IsKeywordEnabled(keyword) == enabled) return false;
            if (enabled) material.EnableKeyword(keyword);
            else material.DisableKeyword(keyword);
            return true;
        }

        private static bool CanDestroy(GameObject target)
        {
            return !PrefabUtility.IsPartOfPrefabInstance(target) || PrefabUtility.IsAddedGameObjectOverride(target);
        }

        private static void RecordOverrides(Object target)
        {
            if (PrefabUtility.IsPartOfPrefabInstance(target))
                PrefabUtility.RecordPrefabInstancePropertyModifications(target);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int separator = path.LastIndexOf('/');
            EnsureFolder(path.Substring(0, separator));
            AssetDatabase.CreateFolder(path.Substring(0, separator), path.Substring(separator + 1));
        }
    }
}
