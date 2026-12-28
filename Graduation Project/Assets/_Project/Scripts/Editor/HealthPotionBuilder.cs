using System;
using RetroFPS.Combat;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace RetroFPS.Editor
{
    /// <summary>
    /// Builds the full PBR URP materials and pooled HealthOrb_Potion prefab from Heal_Potion_SP.fbx,
    /// then wires it into CombatSystems.prefab's HealthOrbManager.
    /// </summary>
    public static class HealthPotionBuilder
    {
        public const string ModelPath = "Assets/_Project/Art/Models/Pickups/Heal_Potion_SP.fbx";
        public const string TextureDir = "Assets/_Project/Art/Textures/Pickups/HealthPotion";
        public const string MaterialDir = "Assets/_Project/Art/Materials/Pickups/HealthPotion";
        public const string PrefabPath = "Assets/_Project/Resources/Pickups/HealthOrb_Potion.prefab";
        public const string CombatSystemsPath = "Assets/_Project/Prefabs/Systems/CombatSystems.prefab";

        private const float TargetPotionHeight = 0.52f;

        private struct PotionMaterials
        {
            public Material Cork;
            public Material Glass;
            public Material Iron;
            public Material Liquid;
        }

        /// <summary>Menu entrypoint to build the Health Potion PBR materials, prefab, and CombatSystems wiring.</summary>
        [MenuItem("RetroFPS/Build Health Potion Prefab", false, 29)]
        public static void BuildAll()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Build Health Potion Prefab must run outside Play Mode.");

            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            if (fbx == null)
                throw new InvalidOperationException("Missing health potion model: " + ModelPath);

            EnsureModelImporter(ModelPath);
            PotionMaterials mats = EnsureMaterials();
            GameObject prefab = BuildPotionPrefab(fbx, mats);
            WireCombatSystemsPrefab(prefab);

            AssetDatabase.SaveAssets();
            Debug.Log("[HealthPotionBuilder] Built HealthOrb_Potion prefab from Heal_Potion_SP.fbx with full PBR materials and wired CombatSystems.prefab.");
        }

        private static void EnsureModelImporter(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null) return;

            bool dirty = false;
            if (importer.addCollider)
            {
                importer.addCollider = false;
                dirty = true;
            }
            if (importer.importAnimation)
            {
                importer.importAnimation = false;
                dirty = true;
            }

            if (dirty) importer.SaveAndReimport();
        }

        private static Texture2D EnsureTexture(string fileName, TextureImporterType type, bool srgb,
            bool alphaIsTransparency, out bool sourceHasAlpha)
        {
            string path = TextureDir + "/" + fileName;
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                sourceHasAlpha = false;
                return null;
            }

            sourceHasAlpha = importer.DoesSourceTextureHaveAlpha();

            bool dirty = false;
            if (importer.textureType != type)
            {
                importer.textureType = type;
                dirty = true;
            }
            if (type == TextureImporterType.Default && importer.sRGBTexture != srgb)
            {
                importer.sRGBTexture = srgb;
                dirty = true;
            }
            if (type == TextureImporterType.Default && importer.alphaIsTransparency != alphaIsTransparency)
            {
                importer.alphaIsTransparency = alphaIsTransparency;
                dirty = true;
            }

            if (dirty) importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static PotionMaterials EnsureMaterials()
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null)
                throw new InvalidOperationException("HealthPotionBuilder requires Universal Render Pipeline/Lit shader.");

            EnsureFolder(MaterialDir);

            return new PotionMaterials
            {
                Cork = EnsurePbrMaterial(lit, "Mat_HealthPotion_Cork", "Heal_Potion_SP_Cork_", false, false, Color.black),
                Iron = EnsurePbrMaterial(lit, "Mat_HealthPotion_Iron", "Heal_Potion_SP_Iron_", false, false, Color.black),
                Liquid = EnsurePbrMaterial(lit, "Mat_HealthPotion_Liquid", "Heal_Potion_SP_Liquid_", false, true,
                    new Color(1.65f, 1.65f, 1.65f, 1f)),
                Glass = EnsurePbrMaterial(lit, "Mat_HealthPotion_Glass", "Heal_Potion_SP_Glass_", true, false, Color.black)
            };
        }

        private static Material EnsurePbrMaterial(Shader shader, string name, string prefix,
            bool transparent, bool useEmission, Color emissionColor)
        {
            Texture2D albedo = EnsureTexture(prefix + "AlbedoTransparency.png", TextureImporterType.Default, true,
                transparent, out bool sourceHasAlpha);
            if (albedo == null)
                throw new InvalidOperationException("Missing health potion albedo texture: " + prefix + "AlbedoTransparency.png");

            Texture2D metallic = EnsureTexture(prefix + "MetallicSmoothness.png", TextureImporterType.Default, false, false, out _);
            Texture2D normal = EnsureTexture(prefix + "Normal.png", TextureImporterType.NormalMap, false, false, out _);
            Texture2D emission = useEmission
                ? EnsureTexture(prefix + "Emission.png", TextureImporterType.Default, true, false, out _)
                : null;

            string path = MaterialDir + "/" + name + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(mat, path);
            }

            mat.shader = shader;
            mat.SetTexture("_BaseMap", albedo);

            if (metallic != null)
            {
                mat.SetTexture("_MetallicGlossMap", metallic);
                mat.SetFloat("_Metallic", 1f);
                mat.SetFloat("_Smoothness", 1f);
                mat.SetFloat("_SmoothnessTextureChannel", 0f);
                mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                mat.DisableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
            }
            else
            {
                mat.SetTexture("_MetallicGlossMap", null);
                mat.SetFloat("_Metallic", 0f);
                mat.SetFloat("_Smoothness", transparent ? 0.92f : 0.45f);
                mat.DisableKeyword("_METALLICSPECGLOSSMAP");
            }

            if (normal != null)
            {
                mat.SetTexture("_BumpMap", normal);
                mat.SetFloat("_BumpScale", 1f);
                mat.EnableKeyword("_NORMALMAP");
            }
            else
            {
                mat.SetTexture("_BumpMap", null);
                mat.DisableKeyword("_NORMALMAP");
            }

            if (transparent)
            {
                mat.SetColor("_BaseColor", sourceHasAlpha ? Color.white : new Color(0.90f, 0.96f, 1.0f, 0.30f));
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetFloat("_AlphaClip", 0f);
                mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                mat.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
                mat.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
                mat.SetFloat("_ZWrite", 0f);
                mat.SetFloat("_Cull", (float)CullMode.Back);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.renderQueue = (int)RenderQueue.Transparent;
            }
            else
            {
                mat.SetColor("_BaseColor", Color.white);
                mat.SetFloat("_Surface", 0f);
                mat.SetFloat("_Blend", 0f);
                mat.SetFloat("_AlphaClip", 0f);
                mat.SetFloat("_SrcBlend", (float)BlendMode.One);
                mat.SetFloat("_DstBlend", (float)BlendMode.Zero);
                mat.SetFloat("_ZWrite", 1f);
                mat.SetFloat("_Cull", (float)CullMode.Back);
                mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.SetOverrideTag("RenderType", "Opaque");
                mat.renderQueue = (int)RenderQueue.Geometry;
            }

            if (emission != null)
            {
                mat.SetTexture("_EmissionMap", emission);
                mat.SetColor("_EmissionColor", emissionColor);
                mat.EnableKeyword("_EMISSION");
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else
            {
                mat.SetTexture("_EmissionMap", null);
                mat.SetColor("_EmissionColor", Color.black);
                mat.DisableKeyword("_EMISSION");
            }

            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssetIfDirty(mat);
            return mat;
        }

        private static GameObject BuildPotionPrefab(GameObject fbx, in PotionMaterials mats)
        {
            EnsureFolder("Assets/_Project/Resources/Pickups");
            bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null;
            GameObject root = exists ? PrefabUtility.LoadPrefabContents(PrefabPath) : new GameObject("HealthOrb_Potion");

            try
            {
                root.name = "HealthOrb_Potion";
                root.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                root.transform.localScale = Vector3.one;

                if (root.GetComponent<HealthOrb>() == null)
                    root.AddComponent<HealthOrb>();

                Transform model = null;
                for (int i = root.transform.childCount - 1; i >= 0; i--)
                {
                    Transform child = root.transform.GetChild(i);
                    if (child.name == "Potion_Model" &&
                        model == null &&
                        PrefabUtility.GetCorrespondingObjectFromOriginalSource(child.gameObject) == fbx)
                    {
                        model = child;
                    }
                    else if (!PrefabUtility.IsPartOfPrefabInstance(child.gameObject) ||
                             PrefabUtility.IsAddedGameObjectOverride(child.gameObject))
                    {
                        Object.DestroyImmediate(child.gameObject);
                    }
                }

                if (model == null)
                {
                    model = ((GameObject)PrefabUtility.InstantiatePrefab(fbx, root.transform)).transform;
                    model.name = "Potion_Model";
                }

                foreach (Collider col in model.GetComponentsInChildren<Collider>(true))
                {
                    if (!PrefabUtility.IsPartOfPrefabInstance(col) || PrefabUtility.IsAddedComponentOverride(col))
                        Object.DestroyImmediate(col);
                }

                Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
                if (renderers.Length == 0)
                    throw new InvalidOperationException("Heal_Potion_SP.fbx contains no Renderer components.");

                AssignPotionMaterials(renderers, mats);

                // Normalize scale so the bottle stands at TargetPotionHeight meters and rotates around its visual center.
                model.localPosition = Vector3.zero;
                model.localRotation = fbx.transform.localRotation;
                model.localScale = fbx.transform.localScale;

                Bounds bounds = ComputeLocalBounds(root.transform, renderers);
                float height = bounds.size.y > 0.0001f
                    ? bounds.size.y
                    : Mathf.Max(bounds.size.x, bounds.size.z);
                if (height > 0.0001f)
                {
                    model.localScale = fbx.transform.localScale * (TargetPotionHeight / height);
                }

                Bounds scaledBounds = ComputeLocalBounds(root.transform, renderers);
                model.localPosition = -scaledBounds.center;

                return PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                if (exists) PrefabUtility.UnloadPrefabContents(root);
                else Object.DestroyImmediate(root);
            }
        }

        private static void AssignPotionMaterials(Renderer[] renderers, in PotionMaterials mats)
        {
            for (int r = 0; r < renderers.Length; r++)
            {
                Renderer renderer = renderers[r];
                renderer.shadowCastingMode = ShadowCastingMode.Off;

                Material[] current = renderer.sharedMaterials;
                if (current == null || current.Length == 0) continue;

                Material[] assigned = new Material[current.Length];
                for (int i = 0; i < current.Length; i++)
                {
                    string slotName = current[i] != null ? current[i].name : string.Empty;
                    Material matched = MatchMaterialByName(slotName, mats)
                        ?? MatchMaterialByName(renderer.gameObject.name, mats);

                    if (matched == null)
                    {
                        Debug.LogWarning($"[HealthPotionBuilder] Unmatched material slot [{i}] '{slotName}' on '{renderer.gameObject.name}', defaulting to Iron.");
                        matched = mats.Iron;
                    }
                    else
                    {
                        Debug.Log($"[HealthPotionBuilder] Assigned '{matched.name}' to '{renderer.gameObject.name}' slot [{i}] ('{slotName}').");
                    }

                    assigned[i] = matched;
                }

                renderer.sharedMaterials = assigned;
            }
        }

        private static Material MatchMaterialByName(string rawName, in PotionMaterials mats)
        {
            if (string.IsNullOrEmpty(rawName)) return null;
            string key = rawName.ToLowerInvariant();
            if (key.Contains("glass")) return mats.Glass;
            if (key.Contains("liquid")) return mats.Liquid;
            if (key.Contains("cork") || key.Contains("wood") || key.Contains("cap")) return mats.Cork;
            if (key.Contains("iron") || key.Contains("metal") || key.Contains("ring") || key.Contains("band") || key.Contains("cage")) return mats.Iron;
            return null;
        }

        private static void WireCombatSystemsPrefab(GameObject potionPrefab)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(CombatSystemsPath) == null)
            {
                Debug.LogWarning("[HealthPotionBuilder] CombatSystems.prefab not found at " + CombatSystemsPath);
                return;
            }

            GameObject combatSystems = PrefabUtility.LoadPrefabContents(CombatSystemsPath);
            try
            {
                HealthOrbManager manager = combatSystems.GetComponentInChildren<HealthOrbManager>(true);
                if (manager == null)
                {
                    Debug.LogWarning("[HealthPotionBuilder] HealthOrbManager not found on CombatSystems.prefab.");
                    return;
                }

                var so = new SerializedObject(manager);
                so.FindProperty("healthOrbPrefab").objectReferenceValue = potionPrefab;
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(combatSystems, CombatSystemsPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(combatSystems);
            }
        }

        private static Bounds ComputeLocalBounds(Transform parent, Renderer[] renderers)
        {
            Bounds result = default;
            bool initialized = false;

            for (int r = 0; r < renderers.Length; r++)
            {
                Renderer renderer = renderers[r];
                MeshFilter filter = renderer.GetComponent<MeshFilter>();
                Bounds meshBounds = filter != null && filter.sharedMesh != null
                    ? filter.sharedMesh.bounds
                    : renderer.localBounds;

                Matrix4x4 matrix = parent.worldToLocalMatrix * renderer.transform.localToWorldMatrix;
                Vector3 min = meshBounds.min;
                Vector3 max = meshBounds.max;

                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = matrix.MultiplyPoint3x4(new Vector3(
                        (i & 1) == 0 ? min.x : max.x,
                        (i & 2) == 0 ? min.y : max.y,
                        (i & 4) == 0 ? min.z : max.z));

                    if (!initialized)
                    {
                        result = new Bounds(corner, Vector3.zero);
                        initialized = true;
                    }
                    else
                    {
                        result.Encapsulate(corner);
                    }
                }
            }

            return result;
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
