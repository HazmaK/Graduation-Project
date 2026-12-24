using System;
using RetroFPS.Run.Cards;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace RetroFPS.Editor
{
    /// <summary>Builds the reusable Purification Shrine prefab and places it in the active scene.</summary>
    public static class PurificationShrineBuilder
    {
        private const string PrefabDir = "Assets/_Project/Prefabs/Araf";
        private const string PrefabPath = PrefabDir + "/PurificationShrine.prefab";
        private const string MaterialDir = "Assets/_Project/Art/Materials/Level";
        private const string StoneMatPath = MaterialDir + "/Mat_PurificationShrine_Stone.mat";
        private const string RelicMatPath = MaterialDir + "/Mat_PurificationShrine_Relic.mat";

        /// <summary>Creates or updates the Purification Shrine prefab and its URP Lit materials.</summary>
        [MenuItem("RetroFPS/Build Purification Shrine Prefab", false, 26)]
        public static void BuildPrefab()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Build Purification Shrine Prefab must run outside Play Mode.");

            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null)
                throw new InvalidOperationException("Purification Shrine requires Universal Render Pipeline/Lit shader.");

            EnsureFolder(PrefabDir);
            EnsureFolder(MaterialDir);

            Material stoneMat = EnsureStoneMaterial(lit);
            Material relicMat = EnsureRelicMaterial(lit);

            Scene previousActive = SceneManager.GetActiveScene();
            Scene scratch = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            GameObject root = null;
            try
            {
                SceneManager.SetActiveScene(scratch);
                root = new GameObject("PurificationShrine");

                var trigger = root.AddComponent<SphereCollider>();
                trigger.isTrigger = true;
                trigger.radius = 2.8f;
                trigger.center = new Vector3(0f, 1f, 0f);

                var interactable = root.AddComponent<PurificationShrineInteractable>();

                CreatePart("Base", PrimitiveType.Cylinder, root.transform,
                    new Vector3(0f, 0.12f, 0f), Quaternion.identity, new Vector3(1.45f, 0.12f, 1.45f),
                    stoneMat, keepCollider: true);

                CreatePart("Pillar", PrimitiveType.Cylinder, root.transform,
                    new Vector3(0f, 0.78f, 0f), Quaternion.identity, new Vector3(0.72f, 0.56f, 0.72f),
                    stoneMat, keepCollider: true);

                CreatePart("Basin", PrimitiveType.Cylinder, root.transform,
                    new Vector3(0f, 1.38f, 0f), Quaternion.identity, new Vector3(1.05f, 0.08f, 1.05f),
                    stoneMat, keepCollider: true);

                GameObject relic = CreatePart("FloatingRelic", PrimitiveType.Sphere, root.transform,
                    new Vector3(0f, 1.92f, 0f), Quaternion.identity, new Vector3(0.36f, 0.36f, 0.36f),
                    relicMat, keepCollider: false);

                var lightGo = new GameObject("ShrineLight");
                lightGo.transform.SetParent(root.transform, false);
                lightGo.transform.localPosition = new Vector3(0f, 2.0f, 0f);
                var pointLight = lightGo.AddComponent<Light>();
                pointLight.type = LightType.Point;
                pointLight.color = new Color(0.55f, 0.86f, 1f, 1f);
                pointLight.intensity = 2.6f;
                pointLight.range = 7.0f;
                pointLight.shadows = LightShadows.None;

                var serialized = new SerializedObject(interactable);
                serialized.FindProperty("floatingRelic").objectReferenceValue = relic.transform;
                serialized.FindProperty("shrineLight").objectReferenceValue = pointLight;
                serialized.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath, out bool success);
                if (!success)
                    throw new InvalidOperationException("Failed to save prefab: " + PrefabPath);

                AssetDatabase.SaveAssets();
                Debug.Log("[PurificationShrineBuilder] Built " + PrefabPath);
            }
            finally
            {
                if (root != null) Object.DestroyImmediate(root);
                EditorSceneManager.CloseScene(scratch, true);
                if (previousActive.IsValid() && previousActive.isLoaded)
                    SceneManager.SetActiveScene(previousActive);
            }
        }

        /// <summary>Places one Purification Shrine near the player or origin in the active scene, avoiding duplicates.</summary>
        [MenuItem("RetroFPS/Place Purification Shrine In Active Scene", false, 27)]
        public static void PlaceInActiveScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Place Purification Shrine must run outside Play Mode.");

            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded)
            {
                Debug.LogWarning("[PurificationShrineBuilder] No valid loaded active scene.");
                return;
            }

            PurificationShrineInteractable[] existing = Object.FindObjectsByType<PurificationShrineInteractable>(FindObjectsInactive.Include);
            for (int i = 0; i < existing.Length; i++)
            {
                if (existing[i] != null && existing[i].gameObject.scene == scene)
                {
                    Debug.Log("[PurificationShrineBuilder] Active scene already has a PurificationShrineInteractable (" + existing[i].name + "); skipping.", existing[i]);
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
                throw new InvalidOperationException("Missing Purification Shrine prefab at " + PrefabPath);

            PlayerMovement player = Object.FindAnyObjectByType<PlayerMovement>(FindObjectsInactive.Include);
            Vector3 target;
            if (player != null)
            {
                Vector3 right = player.transform.right;
                right.y = 0f;
                if (right.sqrMagnitude < 0.001f) right = Vector3.right;
                right.Normalize();
                Vector3 forward = player.transform.forward;
                forward.y = 0f;
                if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
                forward.Normalize();
                target = player.transform.position + forward * 4.5f + right * 3.5f;
            }
            else
            {
                target = new Vector3(3.5f, 0f, 4.5f);
            }

            Vector3 rayOrigin = target + Vector3.up * 1.5f;
            if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, 20f, ~0, QueryTriggerInteraction.Ignore))
                target = hit.point;
            else if (player != null)
                target.y = player.transform.position.y;

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            instance.transform.position = target;

            Undo.RegisterCreatedObjectUndo(instance, "Place Purification Shrine");
            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject = instance;
            Debug.Log("[PurificationShrineBuilder] Placed PurificationShrine in " + scene.name + " at " + target, instance);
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
            mat.SetColor("_BaseColor", new Color(0.18f, 0.20f, 0.24f, 1f));
            mat.SetFloat("_Metallic", 0.1f);
            mat.SetFloat("_Smoothness", 0.45f);
            mat.DisableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", Color.black);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material EnsureRelicMaterial(Shader lit)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(RelicMatPath);
            if (mat == null)
            {
                mat = new Material(lit);
                AssetDatabase.CreateAsset(mat, RelicMatPath);
            }
            mat.shader = lit;
            mat.SetColor("_BaseColor", new Color(0.65f, 0.90f, 1f, 1f));
            mat.SetFloat("_Metallic", 0.15f);
            mat.SetFloat("_Smoothness", 0.9f);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", new Color(0.65f, 1.35f, 1.75f, 1f));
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
