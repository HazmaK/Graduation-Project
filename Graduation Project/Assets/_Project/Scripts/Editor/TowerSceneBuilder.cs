using System;
using System.Collections.Generic;
using RetroFPS.Combat;
using RetroFPS.Combat.Navigation;
using RetroFPS.Run.Cards;
using RetroFPS.Run.Tower;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace RetroFPS.Editor
{
    /// <summary>Builds the clean ProceduralTower.unity scene and registers it in Build Settings.</summary>
    public static class TowerSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/ProceduralTower.unity";
        private const string CatalogPath = "Assets/_Project/Data/Tower/TowerModuleCatalog_Default.asset";
        private const string PlayerPrefabPath = "Assets/_Project/Prefabs/Player/Player.prefab";
        private const string CombatSystemsPrefabPath = "Assets/_Project/Prefabs/Systems/CombatSystems.prefab";
        private const string RunDirectorPrefabPath = "Assets/_Project/Prefabs/Systems/RunDirector.prefab";
        private const string WaveSetPoolPath = "Assets/_Project/Data/Waves/WaveSetPool_Gauntlet.asset";
        private const string CardCatalogPath = "Assets/_Project/Data/Araf/Cards/CardCatalog_Default.asset";
        private const string CardAltarPrefabPath = "Assets/_Project/Prefabs/Araf/CardAltar.prefab";
        private const string KefaretAltarPrefabPath = "Assets/_Project/Prefabs/Systems/KefaretAltar.prefab";
        private const string PurificationShrinePrefabPath = "Assets/_Project/Prefabs/Araf/PurificationShrine.prefab";
        private const string RelicPedestalPrefabPath = "Assets/_Project/Prefabs/Relics/Relic_Pedestal.prefab";
        private const string LockedReliquaryPrefabPath = "Assets/_Project/Prefabs/Relics/Relic_LockedReliquary.prefab";
        private const string CursedReliquaryPrefabPath = "Assets/_Project/Prefabs/Relics/Relic_CursedReliquary.prefab";
        private const string BoneKeyPrefabPath = "Assets/_Project/Prefabs/Relics/Pickup_BoneKey.prefab";

        [MenuItem("RetroFPS/Tower/Build Procedural Tower Scene", false, 42)]
        private static void BuildSceneMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("[TowerSceneBuilder] Must run outside Play Mode.");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BuildScene();
        }

        /// <summary>Generates missing Tower prefabs, creates ProceduralTower.unity, and updates Build Settings.</summary>
        public static void BuildScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("TowerSceneBuilder must run outside Play Mode.");

            TowerPrefabBuilder.BuildAll(overwriteExisting: false);
            RelicPrefabBuilder.BuildAll(overwriteExisting: false);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Load scene assets after NewScene so unused-asset unloading does not clear them.
            TowerModuleCatalog catalog = AssetDatabase.LoadAssetAtPath<TowerModuleCatalog>(CatalogPath);
            if (catalog == null)
                throw new InvalidOperationException("Missing TowerModuleCatalog at " + CatalogPath);

            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            if (playerPrefab == null)
                throw new InvalidOperationException("Missing Player prefab at " + PlayerPrefabPath);

            GameObject combatSystemsPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CombatSystemsPrefabPath);
            GameObject runDirectorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RunDirectorPrefabPath);

            WaveSetPool waveSetPool = AssetDatabase.LoadAssetAtPath<WaveSetPool>(WaveSetPoolPath);
            CardCatalog cardCatalog = AssetDatabase.LoadAssetAtPath<CardCatalog>(CardCatalogPath);
            GameObject cardAltarGo = AssetDatabase.LoadAssetAtPath<GameObject>(CardAltarPrefabPath);
            ArafCardAltar cardAltarPrefab = cardAltarGo != null ? cardAltarGo.GetComponentInChildren<ArafCardAltar>(true) : null;
            GameObject kefaretAltarPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(KefaretAltarPrefabPath);
            GameObject purificationShrinePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PurificationShrinePrefabPath);
            GameObject relicPedestalPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RelicPedestalPrefabPath);
            GameObject lockedReliquaryPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(LockedReliquaryPrefabPath);
            GameObject cursedReliquaryPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CursedReliquaryPrefabPath);
            GameObject boneKeyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BoneKeyPrefabPath);

            ApplyAtmosphere();

            GameObject player = PrefabUtility.InstantiatePrefab(playerPrefab, scene) as GameObject;
            if (player != null)
                player.transform.SetPositionAndRotation(new Vector3(0f, 1f, 0f), Quaternion.identity);

            if (combatSystemsPrefab != null)
                PrefabUtility.InstantiatePrefab(combatSystemsPrefab, scene);

            if (runDirectorPrefab != null)
                PrefabUtility.InstantiatePrefab(runDirectorPrefab, scene);

            GameObject towerLevel = new GameObject("TowerLevel");
            RuntimeNavMeshBaker navMeshBaker = towerLevel.AddComponent<RuntimeNavMeshBaker>();
            SetBakeOnStart(navMeshBaker, false);

            TowerDirector towerDirector = towerLevel.AddComponent<TowerDirector>();
            towerDirector.Configure(
                moduleCatalog: catalog,
                settings: TowerGeneratorSettings.CreateDefault(),
                generatedRoot: null,
                navMeshBaker: navMeshBaker,
                waveSetPool: waveSetPool,
                bonusArenaWaveSetPool: null,
                cardCatalog: cardCatalog,
                cardAltarPrefab: cardAltarPrefab,
                kefaretAltarPrefab: kefaretAltarPrefab,
                purificationShrinePrefab: purificationShrinePrefab,
                spawnKefaretAltarEveryFloor: false,
                buildOnStart: true,
                regenerateOnFloorContinue: true,
                logGeneration: true,
                relicPedestalPrefab: relicPedestalPrefab,
                lockedReliquaryPrefab: lockedReliquaryPrefab,
                cursedReliquaryPrefab: cursedReliquaryPrefab,
                boneKeyPrefab: boneKeyPrefab);

            EditorUtility.SetDirty(navMeshBaker);
            EditorUtility.SetDirty(towerDirector);

            EnsureFolder("Assets/Scenes");
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException("Failed to save scene at " + ScenePath);

            AddToBuildSettings();
            AssetDatabase.SaveAssets();
            Debug.Log("[TowerSceneBuilder] Procedural Tower scene ready: " + ScenePath);
        }

        internal static void ApplyAtmosphere()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.035f, 0.03f, 0.045f, 1f);
            RenderSettings.fogStartDistance = 14f;
            RenderSettings.fogEndDistance = 60f;
            RenderSettings.fogDensity = 0.01f;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.16f, 0.16f, 0.21f, 1f);
            RenderSettings.ambientIntensity = 1f;
            RenderSettings.subtractiveShadowColor = new Color(0.42f, 0.478f, 0.627f, 1f);
            RenderSettings.sun = null;
        }

        private static void SetBakeOnStart(RuntimeNavMeshBaker baker, bool value)
        {
            SerializedObject so = new SerializedObject(baker);
            SerializedProperty prop = so.FindProperty("bakeOnStart");
            if (prop != null)
            {
                prop.boolValue = value;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void AddToBuildSettings()
        {
            EditorBuildSettingsScene[] current = EditorBuildSettings.scenes;
            for (int i = 0; i < current.Length; i++)
            {
                if (current[i].path == ScenePath) return;
            }

            List<EditorBuildSettingsScene> updated = new List<EditorBuildSettingsScene>(current)
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };
            EditorBuildSettings.scenes = updated.ToArray();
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
