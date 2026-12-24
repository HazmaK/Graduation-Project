using RetroFPS.Combat;
using RetroFPS.Run.Cards;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RetroFPS.Editor
{
    /// <summary>Wires Tower card rewards in the active scene on explicit request.</summary>
    internal static class TowerCardAltarWiring
    {
        private const string CatalogPath = "Assets/_Project/Data/Araf/Cards/CardCatalog_Default.asset";
        private const string AltarPath = "Assets/_Project/Prefabs/Araf/CardAltar.prefab";

        [MenuItem("RetroFPS/Wire Tower Card Altars")]
        private static void Wire()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded || EditorApplication.isPlayingOrWillChangePlaymode) return;

            var catalog = AssetDatabase.LoadAssetAtPath<CardCatalog>(CatalogPath);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AltarPath);
            if (catalog == null || prefab == null || !prefab.TryGetComponent(out ArafCardAltar altar))
            {
                Debug.LogError($"Tower card wiring requires a catalog at {CatalogPath} and an ArafCardAltar at {AltarPath}.");
                return;
            }

            int count = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (WaveSpawnDirector director in root.GetComponentsInChildren<WaveSpawnDirector>(true))
                {
                    if (!director.TryGetComponent(out TowerRoomCardAltarSpawner spawner))
                        spawner = Undo.AddComponent<TowerRoomCardAltarSpawner>(director.gameObject);

                    Undo.RecordObject(spawner, "Wire Tower Card Altars");
                    spawner.Configure(director, catalog, altar, spawner.SpawnAnchor);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(spawner);
                    count++;
                }
            }

            if (count > 0) EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"Wired {count} Tower card altar spawners in {scene.name}.");
        }
    }
}
