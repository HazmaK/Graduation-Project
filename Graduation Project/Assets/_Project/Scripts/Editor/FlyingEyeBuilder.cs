using System;
using System.IO;
using RetroFPS.Combat;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace RetroFPS.Editor
{
    /// <summary>Migrates the existing Flying Eye prefab in place without replacing its root.</summary>
    public static class FlyingEyeBuilder
    {
        private const string PrefabPath = "Assets/_Project/Prefabs/Enemies/Enemy_FlyingEye_Watcher.prefab";
        private const string MaterialDirectory = "Assets/_Project/Art/Materials/Enemies/FlyingEye";
        private const string VfxTextureDirectory = "Assets/_Project/Art/Textures/VFX/Bat";
        private const string BatModelPath = "Assets/_Project/Art/Models/Enemies/Bat/bat_model_maya.fbx";
        private const string TexturePrefix = "Assets/_Project/Art/Textures/Enemies/Bat/bat_model_maya_standardSurface1_";
        private const string PixelOrbShaderName = "RetroFPS/PixelOrbBillboard";
        private const string PixelLineShaderName = "RetroFPS/PixelTelegraphLine";

        private static readonly string[] ArtNames =
        {
            "Body_Sclera", "Eye_Iris", "Pupil_Visual", "Pupil_Head", "Horn_Top", "Horn_L", "Horn_R",
            "Tendril_Center", "Tendril_L", "Tendril_R"
        };

        [MenuItem("RetroFPS/Build Bat Enemy")]
        private static void BuildBat() => BuildAll();

        /// <summary>Builds the art, hitbox, sockets and pixel telegraph hierarchy in the existing prefab.</summary>
        [MenuItem("RetroFPS/Build Flying Eye")]
        public static void BuildAll()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Build Flying Eye must run outside Play Mode.");
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) == null)
                throw new InvalidOperationException("The existing Flying Eye prefab is required.");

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
            Debug.Log("[FlyingEyeBuilder] Updated bat art, head hitbox, sockets, view and pixel gothic telegraph in place.");
        }

        /// <summary>Applies the same migration to an Eye constructed by editor setup tools.</summary>
        public static void ConfigureRoot(GameObject root)
        {
            FlyingEyeAI ai = root.GetComponent<FlyingEyeAI>();
            if (ai == null) throw new InvalidOperationException("Flying Eye root requires FlyingEyeAI.");
            GameObject batFbx = AssetDatabase.LoadAssetAtPath<GameObject>(BatModelPath);
            if (batFbx == null) throw new InvalidOperationException("Missing bat model at " + BatModelPath);
            Material batMaterial = EnsureBatMaterial();

            Shader orbShader = Shader.Find(PixelOrbShaderName) ?? Shader.Find("Universal Render Pipeline/Unlit");
            if (orbShader == null) throw new InvalidOperationException("Flying Eye requires " + PixelOrbShaderName + " or URP Unlit.");
            Shader lineShader = Shader.Find(PixelLineShaderName) ?? Shader.Find("Universal Render Pipeline/Unlit");
            if (lineShader == null) throw new InvalidOperationException("Flying Eye requires " + PixelLineShaderName + " or URP Unlit.");
            Shader particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                                 ?? Shader.Find("Universal Render Pipeline/Unlit");

            Texture2D lightOrbTex = EnsurePixelPng("Tex_Bat_LightOrb_Pixel",
                PixelBatAttackTextures.LightFrameSize * PixelBatAttackTextures.LightFrameCount,
                PixelBatAttackTextures.LightFrameSize,
                PixelBatAttackTextures.BuildLightOrbSheetPixels(), TextureWrapMode.Clamp);
            Texture2D heavyOrbTex = EnsurePixelPng("Tex_Bat_HeavyOrb_Pixel",
                PixelBatAttackTextures.HeavyFrameSize * PixelBatAttackTextures.HeavyFrameCount,
                PixelBatAttackTextures.HeavyFrameSize,
                PixelBatAttackTextures.BuildHeavyOrbSheetPixels(), TextureWrapMode.Clamp);
            EnsurePixelPng("Tex_Bat_RuneRing_Pixel",
                PixelBatAttackTextures.RuneRingSize, PixelBatAttackTextures.RuneRingSize,
                PixelBatAttackTextures.BuildOccultRuneRingPixels(), TextureWrapMode.Clamp);
            Texture2D aimLineTex = EnsurePixelPng("Tex_Bat_AimLine_Pixel", 32, 8,
                PixelBatAttackTextures.BuildAimLinePixels(), TextureWrapMode.Repeat);
            EnsurePixelPng("Tex_Bat_Trail_Pixel", 32, 8,
                PixelBatAttackTextures.BuildPixelTrailPixels(), TextureWrapMode.Clamp);
            Texture2D emberTex = EnsurePixelPng("Tex_Bat_Ember_Pixel", 32, 8,
                PixelBloodTextureGenerator.BuildEmberAtlasPixels(), TextureWrapMode.Clamp);

            Material orbMaterial = ConfigurePixelOrbMaterial("Mat_Eye_ChargeOrb", orbShader, heavyOrbTex != null ? heavyOrbTex : lightOrbTex);
            Material lineMaterial = ConfigurePixelLineMaterial("Mat_Eye_AimLine", lineShader, aimLineTex);
            Material emberMaterial = ConfigureEmberParticleMaterial("Mat_Eye_ChargeEmbers", particleShader, emberTex);

            Transform visual = Child(root.transform, "Visual");
            Transform hitboxes = Child(root.transform, "Hitboxes");
            Transform sockets = Child(root.transform, "Sockets");
            Transform telegraph = Child(root.transform, "Telegraph");
            Pose(visual, Vector3.zero);
            foreach (string part in ArtNames)
            {
                RemoveChildren(root.transform, part);
                RemoveChildren(visual, part);
            }

            var modelImporter = AssetImporter.GetAtPath(BatModelPath) as ModelImporter;
            if (modelImporter != null && modelImporter.addCollider)
            {
                modelImporter.addCollider = false;
                modelImporter.SaveAndReimport();
            }
            Transform batModel = null;
            for (int i = visual.childCount - 1; i >= 0; i--)
            {
                Transform child = visual.GetChild(i);
                if (child.name != "Bat_Model") continue;
                if (batModel == null && PrefabUtility.GetCorrespondingObjectFromOriginalSource(child.gameObject) == batFbx)
                    batModel = child;
                else Object.DestroyImmediate(child.gameObject);
            }
            if (batModel == null)
            {
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(batFbx, visual);
                instance.name = "Bat_Model";
                batModel = instance.transform;
            }
            foreach (MonoBehaviour script in visual.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (!PrefabUtility.IsPartOfPrefabInstance(script)) Object.DestroyImmediate(script);
            }
            foreach (Collider collider in visual.GetComponentsInChildren<Collider>(true))
            {
                if (!PrefabUtility.IsPartOfPrefabInstance(collider)) Object.DestroyImmediate(collider);
            }
            foreach (Transform child in visual.GetComponentsInChildren<Transform>(true))
            {
                child.gameObject.layer = root.layer;
                RecordOverrides(child.gameObject);
            }
            Renderer[] body = batModel.GetComponentsInChildren<Renderer>(true);
            foreach (Renderer renderer in body)
            {
                renderer.sharedMaterial = batMaterial;
                RecordOverrides(renderer);
            }
            batModel.localPosition = Vector3.zero;
            batModel.localRotation = Quaternion.Euler(0f, 90f, 0f) * batFbx.transform.localRotation;
            batModel.localScale = batFbx.transform.localScale;
            Bounds localBounds = ModelBounds(visual, body);
            float span = Mathf.Max(localBounds.size.x, localBounds.size.z);
            float scaleFactor = span > 0.0001f ? 2.60f / span : 21.6f;
            batModel.localScale = batFbx.transform.localScale * scaleFactor;
            batModel.localPosition = -ModelBounds(visual, body).center;
            RecordOverrides(batModel);

            RemoveChildren(hitboxes, "Hitbox_Pupil");
            Transform hitboxTransform = Child(hitboxes, "Hitbox_Head");
            Pose(hitboxTransform, new Vector3(0f, 0.29f, 0.35f));
            hitboxTransform.gameObject.layer = root.layer;
            SphereCollider sphere = Ensure<SphereCollider>(hitboxTransform.gameObject);
            sphere.radius = 0.35f;
            sphere.center = Vector3.zero;
            sphere.isTrigger = false;
            Hitbox hitbox = Ensure<Hitbox>(hitboxTransform.gameObject);
            SerializedObject hitboxData = new SerializedObject(hitbox);
            hitboxData.FindProperty("targetEntityComponent").objectReferenceValue = ai;
            hitboxData.FindProperty("damageMultiplier").floatValue = 2f;
            hitboxData.FindProperty("isCriticalZone").boolValue = true;
            hitboxData.ApplyModifiedPropertiesWithoutUndo();

            Transform fire = sockets.Find("Socket_FirePoint");
            if (fire == null)
            {
                fire = root.transform.Find("FirePoint");
                if (fire != null)
                {
                    fire.name = "Socket_FirePoint";
                    fire.SetParent(sockets, false);
                }
                else fire = Child(sockets, "Socket_FirePoint");
            }
            Pose(fire, new Vector3(0f, 0.14f, 0.79f));
            Transform chargeSocket = Child(sockets, "Socket_Telegraph");
            Pose(chargeSocket, new Vector3(0f, 0.14f, 0.98f));
            Transform death = Child(sockets, "Socket_DeathFx");
            Pose(death, Vector3.zero);

            Mesh quadMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            Transform orb = ConfigureBillboardQuad(telegraph, "ChargeOrb", quadMesh, orbMaterial, chargeSocket.localPosition);
            Renderer orbRenderer = orb.GetComponent<Renderer>();

            Transform ring = ConfigureBillboardQuad(telegraph, "ChargeRing", quadMesh, orbMaterial, chargeSocket.localPosition);
            Renderer ringRenderer = ring.GetComponent<Renderer>();

            ParticleSystem chargeEmbers = ConfigureChargeParticles(telegraph, "ChargeEmbers", emberMaterial, chargeSocket.localPosition);

            Transform lineTransform = Child(telegraph, "AimLine");
            LineRenderer line = Ensure<LineRenderer>(lineTransform.gameObject);
            line.sharedMaterial = lineMaterial;
            line.positionCount = 2;
            line.useWorldSpace = true;
            line.widthMultiplier = 1f;
            line.startWidth = 0.04f;
            line.endWidth = 0.04f;
            line.startColor = Color.white;
            line.endColor = Color.white;
            line.textureMode = LineTextureMode.Tile;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.SetPosition(0, Vector3.zero);
            line.SetPosition(1, Vector3.zero);
            line.enabled = false;

            FlyingEyeView view = Ensure<FlyingEyeView>(root);
            Renderer[] renderers = visual.GetComponentsInChildren<Renderer>(true);
            SerializedObject data = new SerializedObject(view);
            Reference(data, "visualRoot", visual);
            References(data, "tintRenderers", renderers);
            References(data, "glowRenderers", renderers);
            Reference(data, "fireSocket", fire);
            Reference(data, "telegraphSocket", chargeSocket);
            Reference(data, "deathFxSocket", death);
            Reference(data, "chargeOrb", orb);
            Reference(data, "chargeOrbRenderer", orbRenderer);
            Reference(data, "chargeRing", ring);
            Reference(data, "chargeRingRenderer", ringRenderer);
            Reference(data, "chargeParticles", chargeEmbers);
            Reference(data, "aimLine", line);
            data.FindProperty("lightColor").colorValue = PixelBatAttackTextures.LightMidColor;
            data.FindProperty("heavyColor").colorValue = PixelBatAttackTextures.HeavyMidColor;
            data.FindProperty("lockedColor").colorValue = PixelBatAttackTextures.LockedCoreColor;
            data.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject aiData = new SerializedObject(ai);
            Reference(aiData, "view", view);
            Reference(aiData, "firePoint", fire);
            aiData.FindProperty("lightColor").colorValue = PixelBatAttackTextures.LightMidColor;
            aiData.FindProperty("heavyColor").colorValue = PixelBatAttackTextures.HeavyMidColor;
            aiData.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Transform ConfigureBillboardQuad(Transform parent, string childName, Mesh quadMesh,
            Material material, Vector3 localPosition)
        {
            Transform node = parent.Find(childName);
            if (node == null)
            {
                var go = new GameObject(childName);
                go.layer = parent.gameObject.layer;
                node = go.transform;
                node.SetParent(parent, false);
            }
            foreach (Collider collider in node.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(collider);

            MeshFilter mf = Ensure<MeshFilter>(node.gameObject);
            if (quadMesh != null) mf.sharedMesh = quadMesh;
            MeshRenderer mr = Ensure<MeshRenderer>(node.gameObject);
            mr.sharedMaterial = material;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;

            node.localPosition = localPosition;
            node.localRotation = Quaternion.identity;
            node.localScale = Vector3.zero;
            node.gameObject.SetActive(false);
            return node;
        }

        private static ParticleSystem ConfigureChargeParticles(Transform parent, string childName,
            Material emberMaterial, Vector3 localPosition)
        {
            Transform node = Child(parent, childName);
            node.localPosition = localPosition;
            node.localRotation = Quaternion.identity;
            node.localScale = Vector3.one;

            ParticleSystem ps = Ensure<ParticleSystem>(node.gameObject);
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 1f;
            main.startLifetime = 0.22f;
            main.startSpeed = 0f;
            main.startSize = 0.1f;
            main.gravityModifier = 0f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 96;

            var emission = ps.emission;
            emission.enabled = false;

            var shape = ps.shape;
            shape.enabled = false;

            var sheet = ps.textureSheetAnimation;
            sheet.enabled = true;
            sheet.mode = ParticleSystemAnimationMode.Grid;
            sheet.numTilesX = 4;
            sheet.numTilesY = 1;
            sheet.animation = ParticleSystemAnimationType.WholeSheet;
            sheet.frameOverTime = 0f;
            sheet.startFrame = new ParticleSystem.MinMaxCurve(0f, 0.999f);

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 1f), new Keyframe(0.75f, 0.75f), new Keyframe(1f, 0.1f)));

            var renderer = node.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = emberMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return ps;
        }

        private static Texture2D EnsurePixelPng(string assetName, int width, int height,
            Color32[] pixels, TextureWrapMode wrap)
        {
            EnsureFolder(VfxTextureDirectory);
            string assetPath = VfxTextureDirectory + "/" + assetName + ".png";
            string fullPath = Path.Combine(Directory.GetCurrentDirectory(), assetPath);

            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            byte[] png = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);

            bool writeFile = !File.Exists(fullPath);
            if (!writeFile)
            {
                byte[] existing = File.ReadAllBytes(fullPath);
                if (existing.Length != png.Length) writeFile = true;
                else
                {
                    for (int i = 0; i < png.Length; i++)
                    {
                        if (existing[i] != png[i]) { writeFile = true; break; }
                    }
                }
            }

            if (writeFile)
            {
                File.WriteAllBytes(fullPath, png);
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            }

            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                bool dirty = false;
                if (importer.textureType != TextureImporterType.Default) { importer.textureType = TextureImporterType.Default; dirty = true; }
                if (!importer.sRGBTexture) { importer.sRGBTexture = true; dirty = true; }
                if (!importer.alphaIsTransparency) { importer.alphaIsTransparency = true; dirty = true; }
                if (importer.mipmapEnabled) { importer.mipmapEnabled = false; dirty = true; }
                if (importer.filterMode != FilterMode.Point) { importer.filterMode = FilterMode.Point; dirty = true; }
                if (importer.wrapMode != wrap) { importer.wrapMode = wrap; dirty = true; }
                if (importer.textureCompression != TextureImporterCompression.Uncompressed) { importer.textureCompression = TextureImporterCompression.Uncompressed; dirty = true; }
                if (importer.npotScale != TextureImporterNPOTScale.None) { importer.npotScale = TextureImporterNPOTScale.None; dirty = true; }
                if (dirty) importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        private static Material ConfigurePixelOrbMaterial(string name, Shader shader, Texture2D mainTex)
        {
            Material mat = MaterialAsset(name, shader);
            bool dirty = false;
            if (mat.HasProperty("_MainTex")) dirty |= SetTex(mat, "_MainTex", mainTex);
            if (mat.HasProperty("_BaseColor")) dirty |= SetCol(mat, "_BaseColor", PixelBatAttackTextures.HeavyMidColor);
            if (mat.HasProperty("_CoreColor")) dirty |= SetCol(mat, "_CoreColor", PixelBatAttackTextures.HeavyCoreColor);
            if (mat.HasProperty("_MidColor")) dirty |= SetCol(mat, "_MidColor", PixelBatAttackTextures.HeavyMidColor);
            if (mat.HasProperty("_EdgeColor")) dirty |= SetCol(mat, "_EdgeColor", PixelBatAttackTextures.HeavyEdgeColor);
            if (mat.HasProperty("_UsePalette")) dirty |= SetFlt(mat, "_UsePalette", 1f);
            if (mat.HasProperty("_GlowIntensity")) dirty |= SetFlt(mat, "_GlowIntensity", 2.2f);
            if (mat.HasProperty("_FrameCount")) dirty |= SetFlt(mat, "_FrameCount", PixelBatAttackTextures.HeavyFrameCount);
            if (mat.HasProperty("_FrameRate")) dirty |= SetFlt(mat, "_FrameRate", 12f);
            if (dirty)
            {
                EditorUtility.SetDirty(mat);
                AssetDatabase.SaveAssetIfDirty(mat);
            }
            return mat;
        }

        private static Material ConfigurePixelLineMaterial(string name, Shader shader, Texture2D lineTex)
        {
            Material mat = MaterialAsset(name, shader);
            bool dirty = false;
            if (mat.HasProperty("_MainTex")) dirty |= SetTex(mat, "_MainTex", lineTex);
            if (mat.HasProperty("_BaseColor")) dirty |= SetCol(mat, "_BaseColor", PixelBatAttackTextures.HeavyMidColor);
            if (mat.HasProperty("_CoreColor")) dirty |= SetCol(mat, "_CoreColor", PixelBatAttackTextures.HeavyCoreColor);
            if (mat.HasProperty("_ScrollSpeed")) dirty |= SetFlt(mat, "_ScrollSpeed", 3.5f);
            if (mat.HasProperty("_TileDensity")) dirty |= SetFlt(mat, "_TileDensity", 1.4f);
            if (mat.HasProperty("_GlowIntensity")) dirty |= SetFlt(mat, "_GlowIntensity", 2.0f);
            if (dirty)
            {
                EditorUtility.SetDirty(mat);
                AssetDatabase.SaveAssetIfDirty(mat);
            }
            return mat;
        }

        private static Material ConfigureEmberParticleMaterial(string name, Shader shader, Texture2D emberTex)
        {
            Material mat = MaterialAsset(name, shader);
            PixelBloodTextureGenerator.ApplyPixelBlendedMaterial(mat, emberTex, 0f,
                (int)RenderQueue.Transparent + 19);
            if (mat.HasProperty("_ColorMode")) mat.SetFloat("_ColorMode", 0f);
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssetIfDirty(mat);
            return mat;
        }

        private static void RecordOverrides(Object target)
        {
            if (PrefabUtility.IsPartOfPrefabInstance(target))
                PrefabUtility.RecordPrefabInstancePropertyModifications(target);
        }

        private static void RemoveChildren(Transform parent, string name)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
                if (parent.GetChild(i).name == name) Object.DestroyImmediate(parent.GetChild(i).gameObject);
        }

        private static Bounds ModelBounds(Transform visual, Renderer[] renderers)
        {
            if (renderers.Length == 0) throw new InvalidOperationException("No renderers in " + BatModelPath);
            Bounds result = default;
            foreach (Renderer renderer in renderers)
            {
                MeshFilter mf = renderer.GetComponent<MeshFilter>();
                Bounds bounds = mf != null && mf.sharedMesh != null ? mf.sharedMesh.bounds : renderer.localBounds;
                Matrix4x4 matrix = visual.worldToLocalMatrix * renderer.transform.localToWorldMatrix;
                Vector3 min = bounds.min;
                Vector3 max = bounds.max;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = matrix.MultiplyPoint3x4(new Vector3(
                        (i & 1) == 0 ? min.x : max.x, (i & 2) == 0 ? min.y : max.y, (i & 4) == 0 ? min.z : max.z));
                    if (renderer == renderers[0] && i == 0) result = new Bounds(corner, Vector3.zero);
                    else result.Encapsulate(corner);
                }
            }
            return result;
        }

        private static Texture2D BatTexture(string suffix, TextureImporterType type, bool srgb = false)
        {
            string path = TexturePrefix + suffix + ".png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new InvalidOperationException("Missing bat texture at " + path);
            if (importer.textureType != type || (type == TextureImporterType.Default && importer.sRGBTexture != srgb))
            {
                importer.textureType = type;
                if (type == TextureImporterType.Default) importer.sRGBTexture = srgb;
                importer.SaveAndReimport();
            }
            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture == null) throw new InvalidOperationException("Cannot load bat texture at " + path);
            return texture;
        }

        private static Material EnsureBatMaterial()
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) throw new InvalidOperationException("Bat requires the URP Lit shader.");
            Texture2D albedo = BatTexture("AlbedoTransparency", TextureImporterType.Default, true);
            Texture2D metallic = BatTexture("MetallicSmoothness", TextureImporterType.Default);
            Texture2D normal = BatTexture("Normal", TextureImporterType.NormalMap);
            Material material = MaterialAsset("Mat_Bat_Body", lit);
            bool dirty = false;
            dirty |= SetTex(material, "_BaseMap", albedo);
            dirty |= SetCol(material, "_BaseColor", Color.white);
            dirty |= SetTex(material, "_MetallicGlossMap", metallic);
            dirty |= SetFlt(material, "_Metallic", 1f);
            dirty |= SetFlt(material, "_Smoothness", 1f);
            dirty |= SetFlt(material, "_SmoothnessTextureChannel", 0f);
            dirty |= SetKey(material, "_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A", false);
            dirty |= SetKey(material, "_METALLICSPECGLOSSMAP", true);
            dirty |= SetTex(material, "_BumpMap", normal);
            dirty |= SetFlt(material, "_BumpScale", 1f);
            dirty |= SetKey(material, "_NORMALMAP", true);
            dirty |= SetCol(material, "_EmissionColor", Color.black);
            dirty |= SetKey(material, "_EMISSION", true);
            dirty |= SetFlt(material, "_Cull", 0f);
            if (dirty)
            {
                EditorUtility.SetDirty(material);
                AssetDatabase.SaveAssetIfDirty(material);
            }
            return material;
        }

        private static bool SetTex(Material m, string id, Texture value)
        {
            if (m.GetTexture(id) == value) return false;
            m.SetTexture(id, value);
            return true;
        }

        private static bool SetCol(Material m, string id, Color value)
        {
            if (m.GetColor(id) == value) return false;
            m.SetColor(id, value);
            return true;
        }

        private static bool SetFlt(Material m, string id, float value)
        {
            if (Mathf.Approximately(m.GetFloat(id), value)) return false;
            m.SetFloat(id, value);
            return true;
        }

        private static bool SetKey(Material m, string keyword, bool enabled)
        {
            if (m.IsKeywordEnabled(keyword) == enabled) return false;
            if (enabled) m.EnableKeyword(keyword);
            else m.DisableKeyword(keyword);
            return true;
        }

        private static void Reference(SerializedObject data, string name, Object value) => data.FindProperty(name).objectReferenceValue = value;

        private static void References(SerializedObject data, string name, Renderer[] values)
        {
            SerializedProperty array = data.FindProperty(name);
            array.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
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

        private static Material MaterialAsset(string name, Shader shader)
        {
            string path = MaterialDirectory + "/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
            {
                if (material.shader != shader)
                {
                    material.shader = shader;
                    EditorUtility.SetDirty(material);
                    AssetDatabase.SaveAssetIfDirty(material);
                }
                return material;
            }
            EnsureFolder(MaterialDirectory);
            material = new Material(shader) { name = name };
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", Color.white);
            AssetDatabase.CreateAsset(material, path);
            return material;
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
