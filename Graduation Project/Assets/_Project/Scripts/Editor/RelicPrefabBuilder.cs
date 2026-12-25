using System;
using RetroFPS.Run.Relics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace RetroFPS.Editor
{
    /// <summary>Builds the 4 gothic placeholder prefabs for Active Relics, Reliquary chests, and Bone Key pickups.</summary>
    public static class RelicPrefabBuilder
    {
        private const string PrefabDir = "Assets/_Project/Prefabs/Relics";
        private const string MaterialDir = "Assets/_Project/Art/Materials/Relics";

        public const string PedestalPath = PrefabDir + "/Relic_Pedestal.prefab";
        public const string LockedReliquaryPath = PrefabDir + "/Relic_LockedReliquary.prefab";
        public const string CursedReliquaryPath = PrefabDir + "/Relic_CursedReliquary.prefab";
        public const string BoneKeyPath = PrefabDir + "/Pickup_BoneKey.prefab";

        private const string GhoulPrefabPath = "Assets/_Project/Prefabs/Enemies/Enemy_Ghoul_Stalker.prefab";
        private const string FlyingEyePrefabPath = "Assets/_Project/Prefabs/Enemies/Enemy_FlyingEye_Watcher.prefab";

        private const string StoneMatPath = MaterialDir + "/Mat_Relic_Stone.mat";
        private const string IronMatPath = MaterialDir + "/Mat_Relic_Iron.mat";
        private const string GoldMatPath = MaterialDir + "/Mat_Relic_Gold.mat";
        private const string OrbEmissiveMatPath = MaterialDir + "/Mat_Relic_OrbEmissive.mat";
        private const string CursedBoneMatPath = MaterialDir + "/Mat_Relic_CursedBone.mat";
        private const string CursedVeinMatPath = MaterialDir + "/Mat_Relic_CursedVein.mat";
        private const string IvoryGoldMatPath = MaterialDir + "/Mat_Relic_BoneKey.mat";

        private struct RelicMaterials
        {
            public Material Stone;
            public Material Iron;
            public Material Gold;
            public Material OrbEmissive;
            public Material CursedBone;
            public Material CursedVein;
            public Material BoneKey;
        }

        /// <summary>Menu entrypoint to build or rebuild all relic and exploration prefabs.</summary>
        [MenuItem("RetroFPS/Build Relic & Exploration Prefabs", false, 28)]
        public static void BuildMenu() => BuildAll(true);

        /// <summary>Creates missing Relic &amp; Exploration prefabs (or overwrites all when requested).</summary>
        public static void BuildAll(bool overwriteExisting = true)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("RelicPrefabBuilder must run outside Play Mode.");

            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (lit == null)
                throw new InvalidOperationException("RelicPrefabBuilder requires Universal Render Pipeline/Lit shader.");

            EnsureFolder(PrefabDir);
            EnsureFolder(MaterialDir);

            RelicMaterials mats = EnsureMaterials(lit);

            Scene previousActive = SceneManager.GetActiveScene();
            Scene scratch = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scratch);

                BuildPedestal(overwriteExisting, mats);
                BuildLockedReliquary(overwriteExisting, mats);
                BuildCursedReliquary(overwriteExisting, mats);
                BuildBoneKey(overwriteExisting, mats);

                AssetDatabase.SaveAssets();
                Debug.Log("[RelicPrefabBuilder] Relic & Exploration prefabs ready under " + PrefabDir);
            }
            finally
            {
                EditorSceneManager.CloseScene(scratch, true);
                if (previousActive.IsValid() && previousActive.isLoaded)
                    SceneManager.SetActiveScene(previousActive);
            }
        }

        private static void BuildPedestal(bool overwrite, in RelicMaterials mats)
        {
            if (!overwrite && AssetDatabase.LoadAssetAtPath<GameObject>(PedestalPath) != null) return;

            GameObject root = new GameObject("Relic_Pedestal");
            try
            {
                SphereCollider trigger = root.AddComponent<SphereCollider>();
                trigger.isTrigger = true;
                trigger.radius = 3.2f;
                trigger.center = new Vector3(0f, 1.0f, 0f);

                RelicPedestalInteractable interactable = root.AddComponent<RelicPedestalInteractable>();

                CreatePart("Base", PrimitiveType.Cylinder, root.transform,
                    new Vector3(0f, 0.12f, 0f), Quaternion.identity, new Vector3(1.4f, 0.12f, 1.4f),
                    mats.Stone, keepCollider: true);

                CreatePart("Plinth", PrimitiveType.Cylinder, root.transform,
                    new Vector3(0f, 0.68f, 0f), Quaternion.identity, new Vector3(0.75f, 0.44f, 0.75f),
                    mats.Stone, keepCollider: true);

                CreatePart("Cap", PrimitiveType.Cylinder, root.transform,
                    new Vector3(0f, 1.18f, 0f), Quaternion.identity, new Vector3(1.05f, 0.08f, 1.05f),
                    mats.Iron, keepCollider: true);

                CreatePart("TrimRing", PrimitiveType.Cube, root.transform,
                    new Vector3(0f, 1.24f, 0f), Quaternion.Euler(0f, 45f, 0f), new Vector3(0.68f, 0.06f, 0.68f),
                    mats.Gold, keepCollider: false);

                GameObject orb = CreatePart("FloatingOrb", PrimitiveType.Sphere, root.transform,
                    new Vector3(0f, 1.72f, 0f), Quaternion.identity, new Vector3(0.38f, 0.38f, 0.38f),
                    mats.OrbEmissive, keepCollider: false);

                GameObject lightGo = new GameObject("OrbLight");
                lightGo.transform.SetParent(root.transform, false);
                lightGo.transform.localPosition = new Vector3(0f, 1.78f, 0f);
                Light pointLight = lightGo.AddComponent<Light>();
                pointLight.type = LightType.Point;
                pointLight.color = new Color(1f, 0.78f, 0.32f, 1f);
                pointLight.intensity = 2.4f;
                pointLight.range = 6.5f;
                pointLight.shadows = LightShadows.None;

                SerializedObject so = new SerializedObject(interactable);
                TryAssignObject(so, orb.transform, "floatingOrb", "orbTransform", "visualTransform");
                TryAssignObject(so, orb.GetComponent<Renderer>(), "orbRenderer", "meshRenderer");
                TryAssignObject(so, pointLight, "pedestalLight", "pointLight", "orbLight");
                so.ApplyModifiedPropertiesWithoutUndo();

                SavePrefab(root, PedestalPath);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static void BuildLockedReliquary(bool overwrite, in RelicMaterials mats)
        {
            if (!overwrite && AssetDatabase.LoadAssetAtPath<GameObject>(LockedReliquaryPath) != null) return;

            GameObject root = new GameObject("Relic_LockedReliquary");
            try
            {
                SphereCollider trigger = root.AddComponent<SphereCollider>();
                trigger.isTrigger = true;
                trigger.radius = 3.2f;
                trigger.center = new Vector3(0f, 0.65f, 0f);

                LockedReliquaryInteractable interactable = root.AddComponent<LockedReliquaryInteractable>();

                CreatePart("ChestBase", PrimitiveType.Cube, root.transform,
                    new Vector3(0f, 0.36f, 0f), Quaternion.identity, new Vector3(1.36f, 0.72f, 0.88f),
                    mats.Stone, keepCollider: true);

                CreatePart("IronBand_L", PrimitiveType.Cube, root.transform,
                    new Vector3(-0.48f, 0.36f, 0f), Quaternion.identity, new Vector3(0.10f, 0.74f, 0.92f),
                    mats.Iron, keepCollider: false);

                CreatePart("IronBand_R", PrimitiveType.Cube, root.transform,
                    new Vector3(0.48f, 0.36f, 0f), Quaternion.identity, new Vector3(0.10f, 0.74f, 0.92f),
                    mats.Iron, keepCollider: false);

                GameObject lidRoot = new GameObject("Lid");
                lidRoot.transform.SetParent(root.transform, false);
                lidRoot.transform.localPosition = new Vector3(0f, 0.72f, 0.44f);

                CreatePart("LidBody", PrimitiveType.Cube, lidRoot.transform,
                    new Vector3(0f, 0.14f, -0.44f), Quaternion.identity, new Vector3(1.40f, 0.28f, 0.92f),
                    mats.Iron, keepCollider: false);

                CreatePart("LidCrown", PrimitiveType.Cube, lidRoot.transform,
                    new Vector3(0f, 0.31f, -0.44f), Quaternion.identity, new Vector3(1.22f, 0.10f, 0.62f),
                    mats.Stone, keepCollider: false);

                GameObject lockEmblem = CreatePart("GoldLockEmblem", root.transform,
                    PrimitiveType.Cube, new Vector3(0f, 0.62f, -0.47f), Quaternion.identity,
                    new Vector3(0.24f, 0.28f, 0.08f), mats.Gold, keepCollider: false);

                CreatePart("GoldLockKeyhole", lockEmblem.transform,
                    PrimitiveType.Cube, new Vector3(0f, -0.02f, -0.35f), Quaternion.identity,
                    new Vector3(0.25f, 0.40f, 0.40f), mats.Iron, keepCollider: false);

                GameObject lightGo = new GameObject("ReliquaryLight");
                lightGo.transform.SetParent(root.transform, false);
                lightGo.transform.localPosition = new Vector3(0f, 1.35f, -0.2f);
                Light pointLight = lightGo.AddComponent<Light>();
                pointLight.type = LightType.Point;
                pointLight.color = new Color(1f, 0.80f, 0.35f, 1f);
                pointLight.intensity = 1.6f;
                pointLight.range = 5.0f;
                pointLight.shadows = LightShadows.None;

                SerializedObject so = new SerializedObject(interactable);
                TryAssignObject(so, lidRoot.transform, "lidTransform", "lid", "chestLid");
                TryAssignObject(so, lockEmblem, "lockEmblem", "lockVisual", "lockObject");
                TryAssignObject(so, pointLight, "chestLight", "pointLight", "reliquaryLight");
                so.ApplyModifiedPropertiesWithoutUndo();

                SavePrefab(root, LockedReliquaryPath);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static void BuildCursedReliquary(bool overwrite, in RelicMaterials mats)
        {
            if (!overwrite && AssetDatabase.LoadAssetAtPath<GameObject>(CursedReliquaryPath) != null) return;

            GameObject root = new GameObject("Relic_CursedReliquary");
            try
            {
                SphereCollider trigger = root.AddComponent<SphereCollider>();
                trigger.isTrigger = true;
                trigger.radius = 3.2f;
                trigger.center = new Vector3(0f, 0.65f, 0f);

                CursedReliquaryInteractable interactable = root.AddComponent<CursedReliquaryInteractable>();

                CreatePart("BoneBase", PrimitiveType.Cube, root.transform,
                    new Vector3(0f, 0.36f, 0f), Quaternion.identity, new Vector3(1.38f, 0.72f, 0.90f),
                    mats.CursedBone, keepCollider: true);

                CreatePart("CrimsonVein_Front", PrimitiveType.Cube, root.transform,
                    new Vector3(0f, 0.38f, -0.46f), Quaternion.identity, new Vector3(1.12f, 0.10f, 0.05f),
                    mats.CursedVein, keepCollider: false);

                CreatePart("CrimsonVein_L", PrimitiveType.Cube, root.transform,
                    new Vector3(-0.70f, 0.38f, 0f), Quaternion.identity, new Vector3(0.05f, 0.10f, 0.74f),
                    mats.CursedVein, keepCollider: false);

                CreatePart("CrimsonVein_R", PrimitiveType.Cube, root.transform,
                    new Vector3(0.70f, 0.38f, 0f), Quaternion.identity, new Vector3(0.05f, 0.10f, 0.74f),
                    mats.CursedVein, keepCollider: false);

                CreatePart("IronRib_L", PrimitiveType.Cube, root.transform,
                    new Vector3(-0.46f, 0.36f, 0f), Quaternion.identity, new Vector3(0.10f, 0.75f, 0.94f),
                    mats.Iron, keepCollider: false);

                CreatePart("IronRib_R", PrimitiveType.Cube, root.transform,
                    new Vector3(0.46f, 0.36f, 0f), Quaternion.identity, new Vector3(0.10f, 0.75f, 0.94f),
                    mats.Iron, keepCollider: false);

                GameObject lidRoot = new GameObject("Lid");
                lidRoot.transform.SetParent(root.transform, false);
                lidRoot.transform.localPosition = new Vector3(0f, 0.72f, 0.45f);

                CreatePart("LidBone", PrimitiveType.Cube, lidRoot.transform,
                    new Vector3(0f, 0.15f, -0.45f), Quaternion.identity, new Vector3(1.42f, 0.30f, 0.94f),
                    mats.CursedBone, keepCollider: false);

                CreatePart("LidSigil", PrimitiveType.Cube, lidRoot.transform,
                    new Vector3(0f, 0.31f, -0.45f), Quaternion.Euler(0f, 45f, 0f), new Vector3(0.36f, 0.06f, 0.36f),
                    mats.CursedVein, keepCollider: false);

                GameObject lightGo = new GameObject("CursedCrimsonLight");
                lightGo.transform.SetParent(root.transform, false);
                lightGo.transform.localPosition = new Vector3(0f, 1.38f, -0.15f);
                Light pointLight = lightGo.AddComponent<Light>();
                pointLight.type = LightType.Point;
                pointLight.color = new Color(0.95f, 0.14f, 0.22f, 1f);
                pointLight.intensity = 2.6f;
                pointLight.range = 6.5f;
                pointLight.shadows = LightShadows.None;

                GameObject ghoulPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(GhoulPrefabPath);
                if (ghoulPrefab == null)
                    Debug.LogWarning("[RelicPrefabBuilder] Missing ambush prefab at " + GhoulPrefabPath);

                GameObject flyingEyePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(FlyingEyePrefabPath);
                if (flyingEyePrefab == null)
                    Debug.LogWarning("[RelicPrefabBuilder] Missing ambush prefab at " + FlyingEyePrefabPath);

                SerializedObject so = new SerializedObject(interactable);
                TryAssignObject(so, ghoulPrefab, "ghoulPrefab");
                TryAssignObject(so, flyingEyePrefab, "flyingEyePrefab");
                TryAssignObject(so, lidRoot.transform, "lidTransform", "lid", "chestLid");
                TryAssignObject(so, pointLight, "cursedLight", "chestLight", "pointLight");
                so.ApplyModifiedPropertiesWithoutUndo();

                SavePrefab(root, CursedReliquaryPath);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static void BuildBoneKey(bool overwrite, in RelicMaterials mats)
        {
            if (!overwrite && AssetDatabase.LoadAssetAtPath<GameObject>(BoneKeyPath) != null) return;

            GameObject root = new GameObject("Pickup_BoneKey");
            try
            {
                root.layer = GameLayers.Pickup;

                SphereCollider trigger = root.AddComponent<SphereCollider>();
                trigger.isTrigger = true;
                trigger.radius = 1.2f;
                trigger.center = new Vector3(0f, 0.85f, 0f);

                BoneKeyPickup pickup = root.AddComponent<BoneKeyPickup>();

                GameObject visual = new GameObject("KeyVisual");
                visual.layer = GameLayers.Pickup;
                visual.transform.SetParent(root.transform, false);
                visual.transform.localPosition = new Vector3(0f, 0.85f, 0f);
                visual.transform.localRotation = Quaternion.Euler(0f, 0f, -25f);

                CreatePart("KeyBow", PrimitiveType.Cube, visual.transform,
                    new Vector3(0f, 0.28f, 0f), Quaternion.Euler(0f, 0f, 45f), new Vector3(0.24f, 0.24f, 0.08f),
                    mats.BoneKey, keepCollider: false);

                CreatePart("KeyShaft", PrimitiveType.Cube, visual.transform,
                    new Vector3(0f, -0.06f, 0f), Quaternion.identity, new Vector3(0.08f, 0.48f, 0.08f),
                    mats.BoneKey, keepCollider: false);

                CreatePart("KeyToothA", PrimitiveType.Cube, visual.transform,
                    new Vector3(0.09f, -0.20f, 0f), Quaternion.identity, new Vector3(0.14f, 0.07f, 0.07f),
                    mats.Gold, keepCollider: false);

                CreatePart("KeyToothB", PrimitiveType.Cube, visual.transform,
                    new Vector3(0.08f, -0.08f, 0f), Quaternion.identity, new Vector3(0.11f, 0.06f, 0.07f),
                    mats.Gold, keepCollider: false);

                GameObject lightGo = new GameObject("KeyLight");
                lightGo.transform.SetParent(visual.transform, false);
                lightGo.transform.localPosition = Vector3.zero;
                Light pointLight = lightGo.AddComponent<Light>();
                pointLight.type = LightType.Point;
                pointLight.color = new Color(1f, 0.88f, 0.52f, 1f);
                pointLight.intensity = 1.4f;
                pointLight.range = 4.0f;
                pointLight.shadows = LightShadows.None;

                SerializedObject so = new SerializedObject(pickup);
                TryAssignObject(so, visual.transform, "visualTransform", "visual", "keyVisual");
                so.ApplyModifiedPropertiesWithoutUndo();

                SavePrefab(root, BoneKeyPath);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static GameObject CreatePart(string name, PrimitiveType primitive, Transform parent,
            Vector3 localPos, Quaternion localRot, Vector3 localScale, Material material, bool keepCollider)
        {
            GameObject go = GameObject.CreatePrimitive(primitive);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;

            if (!keepCollider && go.TryGetComponent(out Collider col))
                Object.DestroyImmediate(col);

            if (go.TryGetComponent(out Renderer renderer))
                renderer.sharedMaterial = material;

            return go;
        }

        private static GameObject CreatePart(string name, Transform parent, PrimitiveType primitive,
            Vector3 localPos, Quaternion localRot, Vector3 localScale, Material material, bool keepCollider) =>
            CreatePart(name, primitive, parent, localPos, localRot, localScale, material, keepCollider);

        private static RelicMaterials EnsureMaterials(Shader lit) => new RelicMaterials
        {
            Stone = EnsureMaterial(StoneMatPath, lit, new Color(0.14f, 0.135f, 0.15f, 1f), 0.10f, 0.35f, false, Color.black),
            Iron = EnsureMaterial(IronMatPath, lit, new Color(0.08f, 0.08f, 0.095f, 1f), 0.72f, 0.45f, false, Color.black),
            Gold = EnsureMaterial(GoldMatPath, lit, new Color(0.82f, 0.64f, 0.22f, 1f), 0.85f, 0.65f, true, new Color(0.35f, 0.24f, 0.05f, 1f)),
            OrbEmissive = EnsureMaterial(OrbEmissiveMatPath, lit, new Color(1f, 0.78f, 0.28f, 1f), 0.15f, 0.90f, true, new Color(1.5f, 0.95f, 0.25f, 1f)),
            CursedBone = EnsureMaterial(CursedBoneMatPath, lit, new Color(0.24f, 0.21f, 0.20f, 1f), 0.10f, 0.32f, false, Color.black),
            CursedVein = EnsureMaterial(CursedVeinMatPath, lit, new Color(0.75f, 0.08f, 0.14f, 1f), 0.15f, 0.65f, true, new Color(1.35f, 0.12f, 0.20f, 1f)),
            BoneKey = EnsureMaterial(IvoryGoldMatPath, lit, new Color(0.95f, 0.86f, 0.62f, 1f), 0.45f, 0.70f, true, new Color(0.65f, 0.50f, 0.18f, 1f))
        };

        private static Material EnsureMaterial(string path, Shader lit, Color baseColor,
            float metallic, float smoothness, bool emissive, Color emissionColor)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(lit);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = lit;
            mat.SetColor("_BaseColor", baseColor);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            if (emissive)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emissionColor);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", Color.black);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void TryAssignObject(SerializedObject so, Object value, params string[] candidatePropertyNames)
        {
            if (value == null) return;
            for (int i = 0; i < candidatePropertyNames.Length; i++)
            {
                SerializedProperty prop = so.FindProperty(candidatePropertyNames[i]);
                if (prop != null && prop.propertyType == SerializedPropertyType.ObjectReference)
                {
                    prop.objectReferenceValue = value;
                    return;
                }
            }
        }

        private static void SavePrefab(GameObject root, string path)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path, out bool success);
            if (!success || prefab == null)
                throw new InvalidOperationException("Failed to save relic prefab: " + path);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            if (slash < 0) throw new InvalidOperationException("Asset root is missing: " + path);
            EnsureFolder(path.Substring(0, slash));
            if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1))))
                throw new InvalidOperationException("Could not create folder: " + path);
        }
    }
}
