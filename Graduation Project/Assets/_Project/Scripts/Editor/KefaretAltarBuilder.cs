using System;
using RetroFPS.Run.Meta;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace RetroFPS.Editor
{
    /// <summary>Builds the reusable Kefaret Altar prefab and places it in the active Tower scene.</summary>
    public static class KefaretAltarBuilder
    {
        private const string PrefabDir = "Assets/_Project/Prefabs/Systems";
        private const string PrefabPath = PrefabDir + "/KefaretAltar.prefab";
        private const string MaterialDir = "Assets/_Project/Art/Materials/Level";
        private const string StoneMatPath = MaterialDir + "/Mat_KefaretAltar_Stone.mat";
        private const string CrystalMatPath = MaterialDir + "/Mat_KefaretAltar_Crystal.mat";

        /// <summary>Creates or updates the Kefaret Altar prefab and its URP Lit materials.</summary>
        [MenuItem("RetroFPS/Build Kefaret Altar Prefab", false, 24)]
        public static void BuildPrefab()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Build Kefaret Altar Prefab must run outside Play Mode.");

            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null)
                throw new InvalidOperationException("Kefaret Altar requires Universal Render Pipeline/Lit shader.");

            EnsureFolder(PrefabDir);
            EnsureFolder(MaterialDir);

            Material stoneMat = EnsureStoneMaterial(lit);
            Material crystalMat = EnsureCrystalMaterial(lit);

            Scene previousActive = SceneManager.GetActiveScene();
            Scene scratch = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            GameObject root = null;
            try
            {
                SceneManager.SetActiveScene(scratch);
                root = new GameObject("KefaretAltar");

                var trigger = root.AddComponent<SphereCollider>();
                trigger.isTrigger = true;
                trigger.radius = 2.6f;
                trigger.center = new Vector3(0f, 1f, 0f);

                var interactable = root.AddComponent<KefaretAltarInteractable>();

                CreatePart("Base", PrimitiveType.Cylinder, root.transform,
                    new Vector3(0f, 0.11f, 0f), Quaternion.identity, new Vector3(1.5f, 0.11f, 1.5f),
                    stoneMat, keepCollider: true);

                CreatePart("Pedestal", PrimitiveType.Cylinder, root.transform,
                    new Vector3(0f, 0.74f, 0f), Quaternion.identity, new Vector3(0.85f, 0.52f, 0.85f),
                    stoneMat, keepCollider: true);

                CreatePart("Cap", PrimitiveType.Cylinder, root.transform,
                    new Vector3(0f, 1.31f, 0f), Quaternion.identity, new Vector3(1.08f, 0.06f, 1.08f),
                    stoneMat, keepCollider: true);

                GameObject crystal = CreatePart("FloatingCrystal", PrimitiveType.Cube, root.transform,
                    new Vector3(0f, 1.85f, 0f), Quaternion.Euler(45f, 0f, 45f), new Vector3(0.32f, 0.32f, 0.32f),
                    crystalMat, keepCollider: false);

                var lightGo = new GameObject("ShardLight");
                lightGo.transform.SetParent(root.transform, false);
                lightGo.transform.localPosition = new Vector3(0f, 1.95f, 0f);
                var pointLight = lightGo.AddComponent<Light>();
                pointLight.type = LightType.Point;
                pointLight.color = new Color(1f, 0.76f, 0.28f, 1f);
                pointLight.intensity = 2.5f;
                pointLight.range = 6.5f;
                pointLight.shadows = LightShadows.None;

                var serialized = new SerializedObject(interactable);
                serialized.FindProperty("floatingCrystal").objectReferenceValue = crystal.transform;
                serialized.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath, out bool success);
                if (!success)
                    throw new InvalidOperationException("Failed to save prefab: " + PrefabPath);

                AssetDatabase.SaveAssets();
                Debug.Log("[KefaretAltarBuilder] Built " + PrefabPath);
            }
            finally
            {
                if (root != null) Object.DestroyImmediate(root);
                EditorSceneManager.CloseScene(scratch, true);
                if (previousActive.IsValid() && previousActive.isLoaded)
                    SceneManager.SetActiveScene(previousActive);
            }
        }

        /// <summary>Places one Kefaret Altar 4 m in front of PlayerMovement in the active scene, avoiding duplicates.</summary>
        [MenuItem("RetroFPS/Place Kefaret Altar In Active Scene", false, 25)]
        public static void PlaceInActiveScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Place Kefaret Altar must run outside Play Mode.");

            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded)
            {
                Debug.LogWarning("[KefaretAltarBuilder] No valid loaded active scene.");
                return;
            }

            KefaretAltarInteractable[] existing = Object.FindObjectsByType<KefaretAltarInteractable>(FindObjectsInactive.Include);
            for (int i = 0; i < existing.Length; i++)
            {
                if (existing[i] != null && existing[i].gameObject.scene == scene)
                {
                    Debug.Log("[KefaretAltarBuilder] Active scene already has a KefaretAltarInteractable (" + existing[i].name + "); skipping.", existing[i]);
                    return;
                }
            }

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null)
            {
                BuildPrefab();
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            }
            if (prefab == null)
                throw new InvalidOperationException("Missing Kefaret Altar prefab at " + PrefabPath);

            PlayerMovement player = Object.FindAnyObjectByType<PlayerMovement>(FindObjectsInactive.Include);
            Vector3 target;
            if (player != null)
            {
                Vector3 forward = player.transform.forward;
                forward.y = 0f;
                if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
                forward.Normalize();
                target = player.transform.position + forward * 4f;
            }
            else
            {
                target = new Vector3(0f, 0f, 4f);
            }

            Vector3 rayOrigin = target + Vector3.up * 5f;
            if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, 50f, ~0, QueryTriggerInteraction.Ignore))
                target = hit.point;
            else if (player != null)
                target.y = player.transform.position.y;

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            instance.transform.position = target;
            if (player != null)
            {
                Vector3 toPlayer = player.transform.position - target;
                toPlayer.y = 0f;
                if (toPlayer.sqrMagnitude > 0.001f)
                    instance.transform.rotation = Quaternion.LookRotation(toPlayer.normalized, Vector3.up);
            }

            Undo.RegisterCreatedObjectUndo(instance, "Place Kefaret Altar");
            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject = instance;
            Debug.Log("[KefaretAltarBuilder] Placed KefaretAltar in " + scene.name + " at " + target, instance);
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

        private static Material EnsureStoneMaterial(Shader lit)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(StoneMatPath);
            if (mat == null)
            {
                mat = new Material(lit);
                AssetDatabase.CreateAsset(mat, StoneMatPath);
            }
            mat.shader = lit;
            mat.SetColor("_BaseColor", new Color(0.09f, 0.085f, 0.10f, 1f));
            mat.SetFloat("_Metallic", 0.15f);
            mat.SetFloat("_Smoothness", 0.35f);
            mat.DisableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", Color.black);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material EnsureCrystalMaterial(Shader lit)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(CrystalMatPath);
            if (mat == null)
            {
                mat = new Material(lit);
                AssetDatabase.CreateAsset(mat, CrystalMatPath);
            }
            mat.shader = lit;
            mat.SetColor("_BaseColor", new Color(0.95f, 0.72f, 0.22f, 1f));
            mat.SetFloat("_Metallic", 0.2f);
            mat.SetFloat("_Smoothness", 0.85f);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", new Color(1.4f, 0.88f, 0.22f, 1f));
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int split = path.LastIndexOf('/');
            EnsureFolder(path.Substring(0, split));
            AssetDatabase.CreateFolder(path.Substring(0, split), path.Substring(split + 1));
        }
    }
}
