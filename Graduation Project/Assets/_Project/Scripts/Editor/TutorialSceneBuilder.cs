using System;
using RetroFPS.Run.Cards;
using RetroFPS.Run.Tower;
using System.Collections.Generic;
using RetroFPS.Combat;
using RetroFPS.Combat.Navigation;
using RetroFPS.Player;
using RetroFPS.Run.Tutorial;
using RetroFPS.Tutorial;
using RetroFPS.Weapons;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static RetroFPS.Editor.TowerPrefabBuilder;

namespace RetroFPS.Editor
{
    /// <summary>Builds the four-section gothic Proving Grounds Tutorial scene and registers it in Build Settings.</summary>
    public static class TutorialSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/Tutorial.unity";
        private const string PlayerPrefabPath = "Assets/_Project/Prefabs/Player/Player.prefab";
        private const string CombatSystemsPrefabPath = "Assets/_Project/Prefabs/Systems/CombatSystems.prefab";
        private const string GhoulPrefabPath = "Assets/_Project/Prefabs/Enemies/Enemy_Ghoul_Stalker.prefab";
        private const string WatcherPrefabPath = "Assets/_Project/Prefabs/Enemies/Enemy_FlyingEye_Watcher.prefab";

        [MenuItem("RetroFPS/Tutorial/Build Tutorial Scene", false, 43)]
        private static void BuildSceneMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("[TutorialSceneBuilder] Must run outside Play Mode.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BuildScene();
        }

        /// <summary>Creates or rebuilds Assets/Scenes/Tutorial.unity idempotently and adds it to Build Settings.</summary>
        public static void BuildScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("TutorialSceneBuilder must run outside Play Mode.");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            TowerSceneBuilder.ApplyAtmosphere();
            TowerDirector.ApplyFloorAtmosphere(TowerFloorEscalation.GetProfile(0));

            TowerMaterials mats = LoadMaterials();
            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            if (playerPrefab == null)
                throw new InvalidOperationException("Missing Player prefab at " + PlayerPrefabPath);

            GameObject combatSystemsPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CombatSystemsPrefabPath);
            GameObject ghoulPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(GhoulPrefabPath);
            if (ghoulPrefab == null)
                throw new InvalidOperationException("Missing Ghoul enemy prefab at " + GhoulPrefabPath);
            GameObject watcherPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(WatcherPrefabPath);
            if (watcherPrefab == null)
                throw new InvalidOperationException("Missing Watcher enemy prefab at " + WatcherPrefabPath);

            GameObject levelRoot = new GameObject("TutorialLevel");
            GameObject geometryRoot = Child(levelRoot.transform, "Geometry").gameObject;
            Transform triggersRoot = Child(levelRoot.transform, "Triggers");

            GameObject systemsRoot = new GameObject("TutorialSystems");
            RuntimeNavMeshBaker navBaker = systemsRoot.AddComponent<RuntimeNavMeshBaker>();
            SetBakeRootAndAutoStart(navBaker, geometryRoot.transform, true);
            TutorialDirector director = systemsRoot.AddComponent<TutorialDirector>();

            // ── Player & CombatSystems (No RunDirector; BaseY = +4m so chasm pit stays > Y=0) ──
            GameObject player = PrefabUtility.InstantiatePrefab(playerPrefab, scene) as GameObject;
            if (player == null)
                throw new InvalidOperationException("Failed to instantiate Player prefab.");
            player.transform.SetPositionAndRotation(new Vector3(0f, 4.1f, 2.5f), Quaternion.identity);

            PrefabUtility.RecordPrefabInstancePropertyModifications(player.transform);
            if (combatSystemsPrefab == null) throw new InvalidOperationException(CombatSystemsPrefabPath);
            PrefabUtility.InstantiatePrefab(combatSystemsPrefab, scene);

            var catalog = AssetDatabase.LoadAssetAtPath<CardCatalog>("Assets/_Project/Data/Araf/Cards/CardCatalog_Default.asset");
            if (catalog == null) throw new InvalidOperationException("Missing tutorial card catalog.");
            var root = geometryRoot.transform;
            var south = new WallOpening('S', 0f);
            var north = new WallOpening('N', 0f);
            Transform Hall(string name, float width, float from, float to, bool split, params WallOpening[] doors)
            {
                float depth = to - from;
                Transform hall = CreateAnchor(root, name, new Vector3(0, 4, (from + to) / 2));
                BuildShell(hall, width, (name == "BladeChamber" ? 15 : 11) + SlabThickness, depth, mats, doors);
                if (split) UnityEngine.Object.DestroyImmediate(hall.Find("Floor").gameObject);
                for (float z = 5 - depth / 2; z < depth / 2 - 2; z += 10)
                {
                    foreach (int side in new[] { -1, 1 })
                        AddTorch(hall, new Vector3(side * (width / 2 - 0.65f), 3, z), -90 * side, TorchStyle.Normal, mats);
                    if (name != "BladeChamber" && (name != "ShotgunHook" || Mathf.Abs(z) > 7))
                        AddChandelier(hall, new Vector3(0, 8.6f, z), 11, 1, 24, 60, TorchStyle.Normal, mats);
                }
                Arch(hall, width / 2 - 1.2f, 9.5f, depth / 2 - 3, mats);
                return hall;
            }

            GameObject Block(string name, float x, float y, float z, float w, float h, float d, Material material) =>
                Cube(root, name, new Vector3(x,y,z), new Vector3(w,h,d), material, true, 4);
            void Deck(string name, float width, float from, float to, float y = 4) =>
                Block(name, 0, y - 0.25f, (from + to) / 2, width, 0.5f, to - from, mats.Floor);
            void Station(TutorialRoom room, TutorialStep step, float z, bool credit = false) =>
                CreateStationTrigger(triggersRoot, "Station_" + step, new Vector3(0, 9, z), new Vector3(22, 11, 3),
                    director, room, null, null, credit, step, false);

            var entrance = Hall("Entrance", 8, 0, 32, true, north);
            Deck("Entry", 8, 0, 23);
            Deck("Landing", 8, 24.5f, 32);
            Block("JumpRecovery", 0, 3.58f, 23.75f, 8, 0.3f, 1.6f, mats.Floor)
                .transform.localRotation = Quaternion.Euler(-20, 0, 0);
            foreach (int side in new[] { -1, 1 })
            {
                AddTorch(entrance, new Vector3(side * 3, 2.2f, -5.8f), 180, TorchStyle.Normal, mats);
                AddTorch(entrance, new Vector3(side * 3, 1.9f, 6), 180, TorchStyle.Normal, mats);
            }
            Block("LowArch", 0, 9.95f, 11, 8, 9, 1.2f, mats.Wall);
            Block("ArchTrim", 0, 5.65f, 11, 8, 0.4f, 1.3f, mats.Trim);
            Block("Takeoff", 0, 4.1f, 21, 8, 0.2f, 3, mats.Trim);
            Block("Vault", 0, 4.525f, 22.75f, 8, 1.05f, 0.5f, mats.Pillar);
            Station(TutorialRoom.EntranceAndBlade, TutorialStep.Slide, 15, true);
            Station(TutorialRoom.EntranceAndBlade, TutorialStep.Jump, 27, true);

            var blade = Hall("BladeChamber", 18, 32, 64, true, south, north);
            Deck("BladeApproach", 18, 32, 45);
            Deck("SlamPit", 18, 49, 55, 2.5f);
            Deck("BladeExit", 18, 59, 64);
            AddJumpPad(blade, "OverlookPad", new Vector3(0, 0, -4), 0, new Vector3(0, 17, 5), mats);
            foreach (int side in new[] { -1, 1 })
            {
                Block("BladeRamp", 0, 3.11f, 52 + side * 5, 18, 0.3f, 4.28f, mats.Plat)
                    .transform.localRotation = Quaternion.Euler(-side * Mathf.Atan2(1.5f, 4) * Mathf.Rad2Deg, 0, 0);
                Block("PitWall", side * 8.8f, 3.25f, 52, 0.4f, 1.5f, 14, mats.Wall);
                Block("Overlook", side * 6, 4.85f, 45, 4, 0.4f, 4, mats.Plat);
                Block("OverlookRamp", side * 6, 4.38f, 41, 4, 0.3f, 4.14f, mats.Plat)
                    .transform.localRotation = Quaternion.Euler(-14.7f, 0, 0);
                BuildPillar(blade, "Pillar", side * 6, 12, 15, 1.2f, mats.Pillar, true);
                AddTorch(blade, new Vector3(side * 4.3f, 2, -1), 180, TorchStyle.Normal, mats);
            }
            Station(TutorialRoom.EntranceAndBlade, TutorialStep.BladeLunge, 37);

            var gallery = Hall("Arbalest", 16, 64, 98, false, south, north);
            foreach (int side in new[] { -1, 1 })
                foreach (int z in new[] { -7, 0, 7 })
                    BuildPillar(gallery, "GalleryPillar", side * 5, z, 11, 1.2f, mats.Pillar, true);
            foreach (int side in new[] { -1, 1 })
                Block("GalleryCover", side * 3.7f, 4.55f, 77, 2.4f, 1.1f, 1, mats.Trim);
            Station(TutorialRoom.Arbalest, TutorialStep.ArbalestPrimary, 69);

            var bridge = Hall("ShotgunHook", 18, 98, 134, true, south, north);
            Deck("NearDeck", 18, 98, 110);
            Deck("FarDeck", 18, 122, 134);
            Deck("HookPit", 18, 110, 122, 1);
            foreach (int side in new[] { -1, 1 })
            {
                Block("PitWall", side * 8.8f, 2.5f, 116, 0.4f, 3, 12, mats.Wall);
                Block("PitLip", 0, 2.5f, 116 + side * 6.25f, 18, 3, 0.5f, mats.Wall);
            }
            Block("ReturnRamp", -6.5f, 2.35f, 114, 3, 0.3f, Mathf.Sqrt(73), mats.Plat)
                .transform.localRotation = Quaternion.Euler(Mathf.Atan2(3, 8) * Mathf.Rad2Deg, 0, 0);
            AddHookAnchor(bridge, "ChasmAnchor", new Vector3(0, 7, 2), 11, mats);
            Station(TutorialRoom.ShotgunHook, TutorialStep.ShotgunHook, 103);

            var arena = Hall("ArenaAndCards", 22, 134, 172, false, south);
            // Two metres of entry vestibule lead into the 36 m fighting floor.
            Arch(arena, 9.5f, 9.5f, -17, mats);
            foreach (int side in new[] { -1, 1 })
            {
                foreach (int z in new[] { -8, 8 })
                    BuildPillar(arena, "ArenaPillar", side * 6, z, 11, 1.4f, mats.Pillar, true);
                Block("Gallery", side * 9, 6.7f, 153, 3, 0.6f, 12, mats.Plat);
                AddJumpPad(arena, "GalleryPad", new Vector3(side * 8, 0, -10), 0, new Vector3(0, 15, 7), mats);
            }
            AddHookAnchor(arena, "ArenaAnchor", new Vector3(0, 6.5f, 1), 11, mats);
            CreatePermanentAmmo(arena, new Vector3(-3, 0.5f, -9), AmmoType.Bolts, 12, mats.Plat);
            CreatePermanentAmmo(arena, new Vector3(3, 0.5f, -9), AmmoType.Shells, 8, mats.Plat);
            Arch(arena, 5, 8, -11, mats);
            foreach (int side in new[] { -1, 1 })
                AddTorch(arena, new Vector3(side * 4.4f, 2.7f, -11.6f), 180, TorchStyle.BossCorridor, mats);
            Station(TutorialRoom.ArenaAndCards, TutorialStep.Parry, 139);
            GameObject portal = BuildPortal(arena, director, mats);
            GameObject Gate(string name, float z) =>
                Block(name, 0, 4 + DoorHeight / 2, z, DoorWidth, DoorHeight, 0.5f, mats.Iron);
            var gates = new[] { Gate("Room1_ExitGate", 64), Gate("Room2_ExitGate", 98), Gate("Room3_ExitGate", 134) };

            Transform enemies = Child(levelRoot.transform, "Encounters");
            GameObject Actor(float x, float z, bool eye = false, float height = 4.1f)
            {
                var actor = (GameObject)PrefabUtility.InstantiatePrefab(eye ? watcherPrefab : ghoulPrefab, enemies);
                actor.SetActive(false);
                actor.transform.SetPositionAndRotation(new Vector3(x, eye ? 7.5f : height, z), Quaternion.Euler(0, 180, 0));
                PrefabUtility.RecordPrefabInstancePropertyModifications(actor);
                PrefabUtility.RecordPrefabInstancePropertyModifications(actor.transform);
                return actor;
            }
            TutorialDirector.Wave Cluster() => new TutorialDirector.Wave(Actor(-1.5f, 89), Actor(0, 90), Actor(1.5f, 89));
            TutorialDirector.Wave Duel()
            {
                var watcher = Actor(0, 151, true);
                var drops = watcher.GetComponent<EnemyHealthDropper>();
                drops.GuaranteePair();
                PrefabUtility.RecordPrefabInstancePropertyModifications(drops);
                return new TutorialDirector.Wave(watcher);
            }
            var encounters = new[]
            {
                new TutorialDirector.Wave(Actor(0, 42)),
                new TutorialDirector.Wave(Actor(-1.5f, 52, false, 2.6f), Actor(0, 53, false, 2.6f), Actor(1.5f, 52, false, 2.6f)),
                new TutorialDirector.Wave(Actor(-2, 85), Actor(2, 86)),
                Cluster(), Cluster(),
                new TutorialDirector.Wave(Actor(0, 127), Actor(3, 124, true)),
                new TutorialDirector.Wave(Actor(-3, 153), Actor(3, 153), Actor(0, 161), Actor(4, 163, true)),
                new TutorialDirector.Wave(Actor(-4, 162), Actor(4, 162), Actor(0, 148), Actor(-4, 150, true), Actor(4, 157, true)),
                Duel(), Duel()
            };
            director.Configure(FindPlayerComponent<PlayerMovement>(player), FindPlayerComponent<PlayerHealth>(player),
                FindPlayerComponent<WeaponController>(player), FindPlayerComponent<PlayerAmmoInventory>(player),
                gates, portal, catalog, encounters);

            EditorUtility.SetDirty(navBaker);
            EditorUtility.SetDirty(director);

            EnsureFolder("Assets/Scenes");
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException("Failed to save Tutorial scene at " + ScenePath);

            AddToBuildSettings();
            AssetDatabase.SaveAssets();
            Debug.Log("[TutorialSceneBuilder] four-section Tutorial scene built: " + ScenePath);
        }

        private static GameObject BuildPortal(Transform visual, TutorialDirector director, TowerMaterials mats)
        {
            Transform portalArch = Child(visual, "KuleKapisi_Portal");
            portalArch.localPosition = new Vector3(0f, 0f, 16f);
            Cube(portalArch, "Portal_PillarL", new Vector3(-2.1f, 2.4f, 0f), new Vector3(0.7f, 4.8f, 0.8f), mats.Pillar, true, 2f);
            Cube(portalArch, "Portal_PillarR", new Vector3(2.1f, 2.4f, 0f), new Vector3(0.7f, 4.8f, 0.8f), mats.Pillar, true, 2f);
            Cube(portalArch, "Portal_Lintel", new Vector3(0f, 4.95f, 0f), new Vector3(5.2f, 0.6f, 1.0f), mats.Trim, true, 2f);
            Cube(portalArch, "Portal_Step", new Vector3(0f, 0.12f, -0.4f), new Vector3(4.6f, 0.24f, 2.0f), mats.Trim, true, 2f);
            Cube(portalArch, "Portal_EnergyCore", new Vector3(0f, 2.4f, 0.05f), new Vector3(3.4f, 4.4f, 0.18f), mats.Flame, false, 2f);

            GameObject portalLightGo = new GameObject("Portal_PointLight");
            portalLightGo.transform.SetParent(portalArch, false);
            portalLightGo.transform.localPosition = new Vector3(0f, 2.6f, -1.0f);
            Light portalLight = portalLightGo.AddComponent<Light>();
            portalLight.type = LightType.Point;
            portalLight.color = new Color(1f, 0.56f, 0.18f, 1f);
            portalLight.intensity = 14f;
            portalLight.range = 16f;
            portalLight.shadows = LightShadows.None;

            TutorialPortalInteractable portal = portalArch.gameObject.AddComponent<TutorialPortalInteractable>();
            portal.Configure(director);

            portalArch.gameObject.SetActive(false);
            return portalArch.gameObject;
        }

        private static void CreateStationTrigger(Transform parent, string name, Vector3 worldPos, Vector3 size,
            TutorialDirector director, TutorialRoom room, string titleKey, string bodyKey,
            bool markStepOnEnter, TutorialStep stepOnEnter, bool clearOnExit)
        {
            GameObject go = new GameObject(name);
            int ignoreRaycast = LayerMask.NameToLayer("Ignore Raycast");
            go.layer = ignoreRaycast >= 0 ? ignoreRaycast : 2;
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;
            BoxCollider box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = size;
            TutorialStationTrigger trigger = go.AddComponent<TutorialStationTrigger>();
            trigger.Configure(director, room, titleKey, bodyKey, markStepOnEnter, stepOnEnter, clearOnExit);
        }

        private static void CreatePermanentAmmo(Transform parent, Vector3 localPos, AmmoType type, int amount, Material mat)
        {
            bool bolts = type == AmmoType.Bolts;
            GameObject pickupGo = Cube(parent, "TutorialAmmo_" + type, localPos,
                bolts ? new Vector3(0.22f, 0.20f, 0.48f) : new Vector3(0.30f, 0.24f, 0.40f),
                mat, true, 1f);
            pickupGo.layer = GameLayers.Pickup;
            pickupGo.GetComponent<BoxCollider>().isTrigger = true;
            AmmoPickup ammo = pickupGo.AddComponent<AmmoPickup>();
            ammo.SetLifetime(0f);
            SerializedObject so = new SerializedObject(ammo);
            so.FindProperty("ammoType").enumValueIndex = (int)type;
            so.FindProperty("ammoAmount").intValue = amount;
            so.FindProperty("lifetime").floatValue = 0f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetBakeRootAndAutoStart(RuntimeNavMeshBaker baker, Transform root, bool bakeOnStart)
        {
            SerializedObject so = new SerializedObject(baker);
            so.FindProperty("root").objectReferenceValue = root;
            so.FindProperty("bakeOnStart").boolValue = bakeOnStart;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static T FindPlayerComponent<T>(GameObject player) where T : Component
        {
            T direct = player.GetComponent<T>();
            return direct != null ? direct : player.GetComponentInChildren<T>(true);
        }

        private static void AddToBuildSettings()
        {
            EditorBuildSettingsScene[] current = EditorBuildSettings.scenes;
            var updated = new List<EditorBuildSettingsScene>(current.Length + 1);
            bool found = false;
            for (int i = 0; i < current.Length; i++)
            {
                if (current[i].path == ScenePath)
                {
                    found = true;
                    updated.Add(new EditorBuildSettingsScene(ScenePath, true));
                }
                else
                {
                    updated.Add(current[i]);
                }
            }
            if (!found)
                updated.Add(new EditorBuildSettingsScene(ScenePath, true));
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
