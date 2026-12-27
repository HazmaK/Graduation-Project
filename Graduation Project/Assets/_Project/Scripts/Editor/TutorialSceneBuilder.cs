using System;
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
    /// <summary>Builds the 6-room gothic Proving Grounds Tutorial scene and registers it in Build Settings.</summary>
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
            ApplyAtmosphere();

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

            if (combatSystemsPrefab != null)
                PrefabUtility.InstantiatePrefab(combatSystemsPrefab, scene);

            Transform spawnPoint = CreateAnchor(levelRoot.transform, "PlayerSpawn", new Vector3(0f, 4.1f, 2.5f));

            // ── Room 1: Movement & Will (Z = 0..34, Y = 4; chasm pit at Y = 1) ──
            BuildRoom1Movement(geometryRoot.transform, triggersRoot, director, mats);

            // ── Room 2: Arbalest Gallery (Z = 34..64, Y = 8) ──
            BuildRoom2Arbalest(geometryRoot.transform, triggersRoot, director, mats,
                out GameObject room2ExitGate, out Transform[] arbalestSpawns);

            // ── Room 3: Executioner Blade Arena & Ember Seal (Z = 64..98, Y = 8) ──
            BladeSecretWall sealWall = BuildRoom3Blade(geometryRoot.transform, triggersRoot, director, mats,
                out Transform[] bladeLungeSpawns, out Transform[] bladeSlamSpawns);

            // ── Room 4: Shotgun & Meat Hook Bridge (Z = 98..130, Y = 8; sunken pit at Y = 5) ──
            BuildRoom4Shotgun(geometryRoot.transform, triggersRoot, director, mats,
                out GameObject room4ExitGate, out Transform shotgunGhoulSpawn, out Transform shotgunEyeSpawn);

            // ── Room 5: Counter-Verdict Parry & Health Orbs (Z = 130..156, Y = 8) ──
            BuildRoom5Parry(geometryRoot.transform, triggersRoot, director, mats,
                out GameObject room5EntryGate, out GameObject room5ExitGate, out Transform parrySpawn);

            // ── Room 6: Free Practice Sanctum & Tower Portal (Z = 156..184, Y = 8) ──
            BuildRoom6Sanctum(geometryRoot.transform, triggersRoot, director, mats);

            // ── Wire TutorialDirector ──
            PlayerMovement movement = FindPlayerComponent<PlayerMovement>(player);
            PlayerHealth health = FindPlayerComponent<PlayerHealth>(player);
            PlayerParryController parry = FindPlayerComponent<PlayerParryController>(player);
            WeaponController weapons = FindPlayerComponent<WeaponController>(player);
            PlayerAmmoInventory ammo = FindPlayerComponent<PlayerAmmoInventory>(player);
            PlayerEnergy energy = FindPlayerComponent<PlayerEnergy>(player);

            director.Configure(movement, health, parry, weapons, ammo, energy,
                spawnPoint, sealWall, room5EntryGate, room5ExitGate, parrySpawn, watcherPrefab);
            director.ConfigureWeaponRooms(ghoulPrefab, room2ExitGate, arbalestSpawns,
                bladeLungeSpawns, bladeSlamSpawns, room4ExitGate, shotgunGhoulSpawn, shotgunEyeSpawn);

            EditorUtility.SetDirty(navBaker);
            EditorUtility.SetDirty(director);

            EnsureFolder("Assets/Scenes");
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException("Failed to save Tutorial scene at " + ScenePath);

            AddToBuildSettings();
            AssetDatabase.SaveAssets();
            Debug.Log("[TutorialSceneBuilder] 6-room Tutorial scene built: " + ScenePath);
        }

        private static void BuildRoom1Movement(Transform geometryRoot, Transform triggersRoot,
            TutorialDirector director, in TowerMaterials mats)
        {
            const float w = 14f, h = 10f, d = 34f;
            Transform room = Child(geometryRoot, "Room1_Movement");
            room.localPosition = new Vector3(0f, 4f, 17f);
            Transform visual = Child(room, "Visual");

            // Outer shell (custom split floor for chasm at Z = 16..23 -> localZ = -1..6)
            Cube(visual, "Ceiling", new Vector3(0f, h - SlabThickness * 0.5f, 0f), new Vector3(w, SlabThickness, d), mats.Ceil, true, 4f);
            Cube(visual, "Wall_S", new Vector3(0f, (h - SlabThickness) * 0.5f, -d * 0.5f + WallThickness * 0.5f),
                new Vector3(w, h - SlabThickness, WallThickness), mats.Wall, true, 4f);
            Cube(visual, "Wall_W", new Vector3(-w * 0.5f + WallThickness * 0.5f, (h - SlabThickness) * 0.5f, 0f),
                new Vector3(WallThickness, h - SlabThickness, d), mats.Wall, true, 4f);
            Cube(visual, "Wall_E", new Vector3(w * 0.5f - WallThickness * 0.5f, (h - SlabThickness) * 0.5f, 0f),
                new Vector3(WallThickness, h - SlabThickness, d), mats.Wall, true, 4f);

            // North wall with +4m exit opening into Room 2
            float wallZ = d * 0.5f - WallThickness * 0.5f;
            float sideW = (w - DoorWidth) * 0.5f;
            Cube(visual, "Wall_N_L", new Vector3(-(DoorWidth * 0.5f + sideW * 0.5f), (h - SlabThickness) * 0.5f, wallZ),
                new Vector3(sideW, h - SlabThickness, WallThickness), mats.Wall, true, 4f);
            Cube(visual, "Wall_N_R", new Vector3(DoorWidth * 0.5f + sideW * 0.5f, (h - SlabThickness) * 0.5f, wallZ),
                new Vector3(sideW, h - SlabThickness, WallThickness), mats.Wall, true, 4f);
            Cube(visual, "Wall_N_Sill", new Vector3(0f, 2f, wallZ),
                new Vector3(DoorWidth, 4f, WallThickness), mats.Wall, true, 4f);
            Cube(visual, "Wall_N_Header", new Vector3(0f, 4f + DoorHeight + (h - SlabThickness - (4f + DoorHeight)) * 0.5f, wallZ),
                new Vector3(DoorWidth, Mathf.Max(0.2f, h - SlabThickness - (4f + DoorHeight)), WallThickness), mats.Wall, true, 4f);
            BuildDoorFrame(visual, 'N', 0f, 4f, w, d, mats.Trim);

            // Floor segments: Z = 0..16.5 (local -17..-0.5) and Z = 21.7..34 (local 4.7..17) -> 5.2m chasm
            Cube(visual, "Floor_Entry", new Vector3(0f, -SlabThickness * 0.5f, -8.75f), new Vector3(w, SlabThickness, 16.5f), mats.Floor, true, 4f);
            Cube(visual, "Floor_Pad", new Vector3(0f, -SlabThickness * 0.5f, 10.85f), new Vector3(w, SlabThickness, 12.3f), mats.Floor, true, 4f);

            // Chasm Pit (Z = 16.5..21.7 -> localZ = -0.5..4.7, world Y = 1 -> localY = -3)
            Cube(visual, "Chasm_PitFloor", new Vector3(0f, -3f - SlabThickness * 0.5f, 2.1f), new Vector3(w, SlabThickness, 5.2f), mats.Floor, true, 4f);
            Cube(visual, "Chasm_LipS", new Vector3(0f, -1.5f, -0.75f), new Vector3(w, 3f, 0.5f), mats.Wall, true, 4f);
            Cube(visual, "Chasm_LipN", new Vector3(0f, -1.5f, 4.95f), new Vector3(w, 3f, 0.5f), mats.Wall, true, 4f);
            Cube(visual, "Chasm_PitWallW", new Vector3(-w * 0.5f + WallThickness * 0.5f, -1.5f, 2.1f), new Vector3(WallThickness, 3f, 5.2f), mats.Wall, true, 4f);
            Cube(visual, "Chasm_PitWallE", new Vector3(w * 0.5f - WallThickness * 0.5f, -1.5f, 2.1f), new Vector3(WallThickness, 3f, 5.2f), mats.Wall, true, 4f);
            // Safe return ramp along right side back to Z = 16.5 (localZ = -0.5)
            BuildRamp(visual, "Chasm_ReturnRamp", new Vector3(4.6f, -3f, 4.4f), new Vector3(4.6f, 0f, -0.5f), 3.2f, mats.Plat);

            // Station 1A: Low Archway at Z = 10 (localZ = -7), 1.45m clearance
            Cube(visual, "SlideArch_Top", new Vector3(0f, 1.45f + (h - SlabThickness - 1.45f) * 0.5f, -7f),
                new Vector3(w - WallThickness * 2f, h - SlabThickness - 1.45f, 1.4f), mats.Wall, true, 4f);
            Cube(visual, "SlideArch_SideL", new Vector3(-4.4f, 0.725f, -7f), new Vector3(4.0f, 1.45f, 1.4f), mats.Pillar, true, 2f);
            Cube(visual, "SlideArch_SideR", new Vector3(4.4f, 0.725f, -7f), new Vector3(4.0f, 1.45f, 1.4f), mats.Pillar, true, 2f);
            Cube(visual, "SlideArch_Trim", new Vector3(0f, 1.45f, -7f), new Vector3(4.8f, 0.16f, 1.5f), mats.Flame, false, 2f);

            // Station 1C: Upper ledge at Z = 31.5..34 (localZ = 14.5..17, Y = 4) + JumpPad at Z = 28.5 (localZ = 11.5)
            Deck(visual, 0f, 15.6f, w - WallThickness * 2f, 2.8f, 4f, mats);
            AddJumpPad(visual, "Tutorial_JumpPad_Room1", new Vector3(0f, 0f, 11.5f), 0f, new Vector3(0f, 15.5f, 9.5f), mats);

            // Torches & Chandeliers
            Transform lighting = Child(visual, "Lighting");
            AddTorch(lighting, new Vector3(-6.4f, 2.8f, -13f), 90f, TorchStyle.Normal, mats);
            AddTorch(lighting, new Vector3(6.4f, 2.8f, -13f), -90f, TorchStyle.Normal, mats);
            AddTorch(lighting, new Vector3(-6.4f, 2.8f, -3f), 90f, TorchStyle.Normal, mats);
            AddTorch(lighting, new Vector3(6.4f, 2.8f, -3f), -90f, TorchStyle.Normal, mats);
            AddTorch(lighting, new Vector3(-6.4f, 2.8f, 8f), 90f, TorchStyle.Normal, mats);
            AddTorch(lighting, new Vector3(6.4f, 2.8f, 8f), -90f, TorchStyle.Normal, mats);
            AddChandelier(lighting, new Vector3(0f, 7.2f, -11f), h - SlabThickness, 1.0f, 22f, 55f, TorchStyle.Normal, mats);
            AddChandelier(lighting, new Vector3(0f, 7.2f, 3f), h - SlabThickness, 1.0f, 24f, 60f, TorchStyle.Normal, mats);
            AddChandelier(lighting, new Vector3(0f, 7.8f, 13f), h - SlabThickness, 1.0f, 22f, 55f, TorchStyle.Normal, mats);

            // Station Triggers (world coordinates; BaseY = +4m)
            CreateStationTrigger(triggersRoot, "Station_1A_Slide", new Vector3(0f, 5.5f, 6.8f), new Vector3(11f, 3f, 5.5f),
                director, TutorialRoom.Movement, "hud.tutorial.slide.title", "hud.tutorial.slide.body", false, TutorialStep.Slide, true);
            CreateStationTrigger(triggersRoot, "Station_1A_SlideDone", new Vector3(0f, 5.5f, 12.2f), new Vector3(11f, 3f, 2.2f),
                director, TutorialRoom.Movement, "hud.tutorial.slide.title", "hud.tutorial.slide.body", true, TutorialStep.Slide, true);
            CreateStationTrigger(triggersRoot, "Station_1B_Dash", new Vector3(0f, 5.5f, 14.8f), new Vector3(11f, 3f, 3.2f),
                director, TutorialRoom.Movement, "hud.tutorial.dash.title", "hud.tutorial.dash.body", false, TutorialStep.Dash, true);
            CreateStationTrigger(triggersRoot, "Station_1B_DashDone", new Vector3(0f, 5.5f, 23.2f), new Vector3(11f, 3f, 2.4f),
                director, TutorialRoom.Movement, "hud.tutorial.dash.title", "hud.tutorial.dash.body", true, TutorialStep.Dash, true);
            CreateStationTrigger(triggersRoot, "Station_1C_JumpPad", new Vector3(0f, 5.5f, 27.6f), new Vector3(11f, 3f, 4.2f),
                director, TutorialRoom.Movement, "hud.tutorial.jumppad.title", "hud.tutorial.jumppad.body", false, TutorialStep.JumpPad, true);
            CreateStationTrigger(triggersRoot, "Station_1C_JumpPadDone", new Vector3(0f, 9.5f, 32.8f), new Vector3(11f, 3f, 2.6f),
                director, TutorialRoom.Movement, "hud.tutorial.jumppad.title", "hud.tutorial.jumppad.body", true, TutorialStep.JumpPad, true);
        }

        private static void BuildRoom2Arbalest(Transform geometryRoot, Transform triggersRoot,
            TutorialDirector director, in TowerMaterials mats,
            out GameObject exitGate, out Transform[] arbalestSpawns)
        {
            const float w = 16f, h = 9f, d = 30f;
            Transform room = Child(geometryRoot, "Room2_Arbalest");
            room.localPosition = new Vector3(0f, 8f, 49f);
            Transform visual = Child(room, "Visual");

            BuildShell(visual, w, h, d, mats, new[]
            {
                new WallOpening('S', 0f),
                new WallOpening('N', 0f)
            });
            BuildDoorFrame(visual, 'S', 0f, 0f, w, d, mats.Trim);
            BuildDoorFrame(visual, 'N', 0f, 0f, w, d, mats.Trim);
            Arch(visual, 6.8f, 7.6f, -9f, mats);
            Arch(visual, 6.8f, 7.6f, 9f, mats);

            // Two pairs of symmetrical stone cover pillars along the firing nave.
            BuildPillar(visual, "CoverPillar_SW", -4.2f, -4f, 4.2f, 1.4f, mats.Pillar, true);
            BuildPillar(visual, "CoverPillar_SE", 4.2f, -4f, 4.2f, 1.4f, mats.Pillar, true);
            BuildPillar(visual, "CoverPillar_NW", -4.2f, 4f, 4.2f, 1.4f, mats.Pillar, true);
            BuildPillar(visual, "CoverPillar_NE", 4.2f, 4f, 4.2f, 1.4f, mats.Pillar, true);

            // Permanent Bolts ammo cache near entry (world: -3.5, 8.5, 39 -> local: -3.5, 0.5, -10).
            CreatePermanentAmmo(visual, new Vector3(-3.5f, 0.5f, -10f), AmmoType.Bolts, 12, mats.Plat);

            // 2 Ghoul spawn anchors facing -Z toward player (world: (-3.5, 8.1, 56) & (+3.5, 8.1, 58)).
            arbalestSpawns = new[]
            {
                CreateFacingAnchor(room, "Arbalest_GhoulSpawn_L", new Vector3(-3.5f, 0.1f, 7f), 180f),
                CreateFacingAnchor(room, "Arbalest_GhoulSpawn_R", new Vector3(3.5f, 0.1f, 9f), 180f)
            };

            // Iron exit gate at North door (world Z = 63.65 -> local Z = 14.65); closed until cleared.
            exitGate = Cube(visual, "Room2_ExitGate", new Vector3(0f, DoorHeight * 0.5f, d * 0.5f - 0.35f),
                new Vector3(DoorWidth, DoorHeight, 0.5f), mats.Gate, true, 2f);
            exitGate.SetActive(true);

            Transform lighting = Child(visual, "Lighting");
            AddTorch(lighting, new Vector3(-7.4f, 3.0f, -10f), 90f, TorchStyle.Normal, mats);
            AddTorch(lighting, new Vector3(7.4f, 3.0f, -10f), -90f, TorchStyle.Normal, mats);
            AddTorch(lighting, new Vector3(-7.4f, 3.0f, 0f), 90f, TorchStyle.Normal, mats);
            AddTorch(lighting, new Vector3(7.4f, 3.0f, 0f), -90f, TorchStyle.Normal, mats);
            AddTorch(lighting, new Vector3(-7.4f, 3.0f, 10f), 90f, TorchStyle.Normal, mats);
            AddTorch(lighting, new Vector3(7.4f, 3.0f, 10f), -90f, TorchStyle.Normal, mats);
            AddChandelier(lighting, new Vector3(0f, 6.4f, -6f), h - SlabThickness, 1.0f, 24f, 60f, TorchStyle.Normal, mats);
            AddChandelier(lighting, new Vector3(0f, 6.4f, 6f), h - SlabThickness, 1.0f, 24f, 60f, TorchStyle.Normal, mats);

            CreateStationTrigger(triggersRoot, "Station_2_Arbalest", new Vector3(0f, 9.5f, 49f), new Vector3(14f, 4f, 24f),
                director, TutorialRoom.Arbalest, "hud.tutorial.arbalest.title", "hud.tutorial.arbalest.body",
                false, TutorialStep.ArbalestSuperDetonate, false);
        }

        private static BladeSecretWall BuildRoom3Blade(Transform geometryRoot, Transform triggersRoot,
            TutorialDirector director, in TowerMaterials mats,
            out Transform[] bladeLungeSpawns, out Transform[] bladeSlamSpawns)
        {
            const float w = 18f, h = 11f, d = 34f;
            Transform room = Child(geometryRoot, "Room3_Blade");
            room.localPosition = new Vector3(0f, 8f, 81f);
            Transform visual = Child(room, "Visual");

            BuildShell(visual, w, h, d, mats, new[]
            {
                new WallOpening('S', 0f),
                new WallOpening('N', 0f)
            });
            BuildDoorFrame(visual, 'S', 0f, 0f, w, d, mats.Trim);
            BuildDoorFrame(visual, 'N', 0f, 0f, w, d, mats.Trim);
            Arch(visual, 7.6f, 9.2f, -11f, mats);
            Arch(visual, 7.6f, 9.2f, 11f, mats);

            // Left elevated overlook balcony (world: X = -5.8, Y = 11.6, 5.5 x 9 m at Z = 79..88 -> local Z = 2.5).
            Deck(visual, -5.8f, 2.5f, 5.5f, 9f, 3.6f, mats);
            AddJumpPad(visual, "Room3_OverlookJumpPad", new Vector3(-5.8f, 0f, -8f), 0f, new Vector3(0f, 11.5f, 7f), mats);
            BuildRamp(visual, "Room3_OverlookRamp", new Vector3(-5.8f, 0f, 14f), new Vector3(-5.8f, 3.6f, 7f), 4.5f, mats.Plat);

            // Stage 3A (Lunge) & Stage 3B (Meteor Slam) Ghoul spawns facing -Z.
            bladeLungeSpawns = new[]
            {
                CreateFacingAnchor(room, "Blade_LungeSpawn_L", new Vector3(-2.5f, 0.1f, -5f), 180f),
                CreateFacingAnchor(room, "Blade_LungeSpawn_R", new Vector3(2.5f, 0.1f, -4f), 180f)
            };
            bladeSlamSpawns = new[]
            {
                CreateFacingAnchor(room, "Blade_SlamSpawn_A", new Vector3(0.5f, 0.1f, 2f), 180f),
                CreateFacingAnchor(room, "Blade_SlamSpawn_B", new Vector3(3.2f, 0.1f, 4f), 180f)
            };

            // Glowing Cracked Ember Seal at North exit (world Z = 97.7 -> local Z = 16.7).
            GameObject sealGo = Cube(visual, "EmberSeal_BladeWall", new Vector3(0f, DoorHeight * 0.5f, d * 0.5f - WallThickness * 0.5f),
                new Vector3(DoorWidth, DoorHeight, WallThickness), mats.Wall, true, 4f);
            Vector2[] seam =
            {
                new Vector2(-0.55f, 1.75f), new Vector2(0.12f, 0.85f), new Vector2(-0.24f, 0.25f),
                new Vector2(0.42f, -0.35f), new Vector2(0.14f, -0.95f), new Vector2(0.48f, -1.70f)
            };
            for (int i = 1; i < seam.Length; i++)
            {
                Vector2 dir = seam[i] - seam[i - 1];
                Vector2 mid = (seam[i] + seam[i - 1]) * 0.5f;
                Cube(sealGo.transform, "Fissure_" + i, new Vector3(mid.x, mid.y, -0.31f),
                    new Vector3(0.06f, dir.magnitude + 0.03f, 0.025f), mats.Flame, false, 2f)
                    .transform.localRotation = Quaternion.Euler(0f, 0f, Vector2.SignedAngle(Vector2.up, dir));
            }
            BladeSecretWall sealWall = sealGo.AddComponent<BladeSecretWall>();
            sealWall.Configure(null);

            Transform lighting = Child(visual, "Lighting");
            AddTorch(lighting, new Vector3(-8.4f, 3.0f, -11f), 90f, TorchStyle.Normal, mats);
            AddTorch(lighting, new Vector3(8.4f, 3.0f, -11f), -90f, TorchStyle.Normal, mats);
            AddTorch(lighting, new Vector3(-8.4f, 3.0f, 0f), 90f, TorchStyle.Normal, mats);
            AddTorch(lighting, new Vector3(8.4f, 3.0f, 0f), -90f, TorchStyle.Normal, mats);
            AddTorch(lighting, new Vector3(-8.4f, 3.0f, 11f), 90f, TorchStyle.Normal, mats);
            AddTorch(lighting, new Vector3(8.4f, 3.0f, 11f), -90f, TorchStyle.Normal, mats);
            AddChandelier(lighting, new Vector3(0f, 8.2f, -7f), h - SlabThickness, 1.0f, 26f, 65f, TorchStyle.Normal, mats);
            AddChandelier(lighting, new Vector3(0f, 8.2f, 7f), h - SlabThickness, 1.0f, 26f, 65f, TorchStyle.Normal, mats);

            CreateStationTrigger(triggersRoot, "Station_3_Blade", new Vector3(0f, 10.5f, 81f), new Vector3(16f, 6f, 28f),
                director, TutorialRoom.Blade, "hud.tutorial.blade_lunge.title", "hud.tutorial.blade_lunge.body",
                false, TutorialStep.BladeLunge, false);

            return sealWall;
        }

        private static void BuildRoom4Shotgun(Transform geometryRoot, Transform triggersRoot,
            TutorialDirector director, in TowerMaterials mats,
            out GameObject exitGate, out Transform shotgunGhoulSpawn, out Transform shotgunEyeSpawn)
        {
            const float w = 18f, h = 11f, d = 32f;
            Transform room = Child(geometryRoot, "Room4_Shotgun");
            room.localPosition = new Vector3(0f, 8f, 114f);
            Transform visual = Child(room, "Visual");

            // Outer walls + ceiling with South & North doorways (split floor accommodates sunken pit at Y = 5).
            float wallH = h - SlabThickness;
            Cube(visual, "Ceiling", new Vector3(0f, h - SlabThickness * 0.5f, 0f), new Vector3(w, SlabThickness, d), mats.Ceil, true, 4f);
            Cube(visual, "Wall_W", new Vector3(-w * 0.5f + WallThickness * 0.5f, wallH * 0.5f, 0f),
                new Vector3(WallThickness, wallH, d), mats.Wall, true, 4f);
            Cube(visual, "Wall_E", new Vector3(w * 0.5f - WallThickness * 0.5f, wallH * 0.5f, 0f),
                new Vector3(WallThickness, wallH, d), mats.Wall, true, 4f);

            float sideW = (w - DoorWidth) * 0.5f - WallThickness;
            float sideCenterX = DoorWidth * 0.5f + sideW * 0.5f;
            float headerH = Mathf.Max(0.2f, wallH - DoorHeight);
            float headerY = DoorHeight + headerH * 0.5f;
            foreach (int end in new[] { -1, 1 })
            {
                string tag = end < 0 ? "S" : "N";
                float wallZ = end * (d * 0.5f - WallThickness * 0.5f);
                Cube(visual, "Wall_" + tag + "_L", new Vector3(-sideCenterX, wallH * 0.5f, wallZ),
                    new Vector3(sideW, wallH, WallThickness), mats.Wall, true, 4f);
                Cube(visual, "Wall_" + tag + "_R", new Vector3(sideCenterX, wallH * 0.5f, wallZ),
                    new Vector3(sideW, wallH, WallThickness), mats.Wall, true, 4f);
                Cube(visual, "Wall_" + tag + "_Header", new Vector3(0f, headerY, wallZ),
                    new Vector3(DoorWidth, headerH, WallThickness), mats.Wall, true, 4f);
            }
            BuildDoorFrame(visual, 'S', 0f, 0f, w, d, mats.Trim);
            BuildDoorFrame(visual, 'N', 0f, 0f, w, d, mats.Trim);
            Arch(visual, 7.6f, 9.2f, -11f, mats);
            Arch(visual, 7.6f, 9.2f, 11f, mats);

            // Split floor: Entry deck (Z = 98..108 -> local -16..-6), Sunken pit (Z = 108..118 -> local -6..4, Y = 5), Far deck (Z = 118..130 -> local 4..16).
            Cube(visual, "Floor_Entry", new Vector3(0f, -SlabThickness * 0.5f, -11f), new Vector3(w, SlabThickness, 10f), mats.Floor, true, 4f);
            Cube(visual, "Floor_Far", new Vector3(0f, -SlabThickness * 0.5f, 10f), new Vector3(w, SlabThickness, 12f), mats.Floor, true, 4f);
            Cube(visual, "Pit_Floor", new Vector3(0f, -3f - SlabThickness * 0.5f, -1f), new Vector3(w, SlabThickness, 10f), mats.Floor, true, 4f);
            Cube(visual, "Pit_LipS", new Vector3(0f, -1.5f, -6.25f), new Vector3(w, 3f, 0.5f), mats.Wall, true, 4f);
            Cube(visual, "Pit_LipN", new Vector3(0f, -1.5f, 4.25f), new Vector3(w, 3f, 0.5f), mats.Wall, true, 4f);
            Cube(visual, "Pit_WallW", new Vector3(-w * 0.5f + WallThickness * 0.5f, -1.5f, -1f), new Vector3(WallThickness, 3f, 10f), mats.Wall, true, 4f);
            Cube(visual, "Pit_WallE", new Vector3(w * 0.5f - WallThickness * 0.5f, -1.5f, -1f), new Vector3(WallThickness, 3f, 10f), mats.Wall, true, 4f);

            // Two wide return ramps along West & East walls back to Y = 8 (NavMesh connected).
            BuildRamp(visual, "Pit_ReturnRamp_W", new Vector3(-6.6f, -3f, -3.5f), new Vector3(-6.6f, 0f, 4f), 3.2f, mats.Plat);
            BuildRamp(visual, "Pit_ReturnRamp_E", new Vector3(6.6f, -3f, 1.5f), new Vector3(6.6f, 0f, -6f), 3.2f, mats.Plat);

            // Raised stone combat dais on far deck (Y = 9.5 -> local +1.5, 8 x 6 m at Z = 120..126 -> local Z = 9) with side ramps.
            Deck(visual, 0f, 9f, 8f, 6f, 1.5f, mats);
            BuildRamp(visual, "Dais_Ramp_W", new Vector3(-7f, 0f, 9f), new Vector3(-4f, 1.5f, 9f), 4.5f, mats.Plat);
            BuildRamp(visual, "Dais_Ramp_E", new Vector3(7f, 0f, 9f), new Vector3(4f, 1.5f, 9f), 4.5f, mats.Plat);

            // Overhead Meat Hook anchor above pit (world: 0, 13.8, 113 -> local: 0, 5.8, -1).
            AddHookAnchor(visual, "HookAnchor_Room4", new Vector3(0f, 5.8f, -1f), h - SlabThickness, mats);

            // Permanent Shells ammo cache on Entry deck.
            CreatePermanentAmmo(visual, new Vector3(-3.5f, 0.5f, -11f), AmmoType.Shells, 8, mats.Plat);

            // Real Enemy Spawns facing -Z.
            shotgunGhoulSpawn = CreateFacingAnchor(room, "Shotgun_GhoulSpawn", new Vector3(0f, 1.6f, 7f), 180f);
            shotgunEyeSpawn = CreateFacingAnchor(room, "Shotgun_EyeSpawn", new Vector3(0f, 3.4f, 2f), 180f);

            // Iron exit gate at North door (world Z = 129.65 -> local Z = 15.65); closed until cleared.
            exitGate = Cube(visual, "Room4_ExitGate", new Vector3(0f, DoorHeight * 0.5f, d * 0.5f - 0.35f),
                new Vector3(DoorWidth, DoorHeight, 0.5f), mats.Gate, true, 2f);
            exitGate.SetActive(true);

            Transform lighting = Child(visual, "Lighting");
            AddTorch(lighting, new Vector3(-8.4f, 3.0f, -10f), 90f, TorchStyle.Normal, mats);
            AddTorch(lighting, new Vector3(8.4f, 3.0f, -10f), -90f, TorchStyle.Normal, mats);
            AddTorch(lighting, new Vector3(-8.4f, 3.0f, 0f), 90f, TorchStyle.Normal, mats);
            AddTorch(lighting, new Vector3(8.4f, 3.0f, 0f), -90f, TorchStyle.Normal, mats);
            AddTorch(lighting, new Vector3(-8.4f, 3.0f, 10f), 90f, TorchStyle.Normal, mats);
            AddTorch(lighting, new Vector3(8.4f, 3.0f, 10f), -90f, TorchStyle.Normal, mats);
            AddChandelier(lighting, new Vector3(0f, 8.2f, -7f), h - SlabThickness, 1.0f, 26f, 65f, TorchStyle.Normal, mats);
            AddChandelier(lighting, new Vector3(0f, 8.2f, 7f), h - SlabThickness, 1.0f, 26f, 65f, TorchStyle.Normal, mats);

            CreateStationTrigger(triggersRoot, "Station_4_Shotgun", new Vector3(0f, 10.5f, 114f), new Vector3(16f, 6f, 26f),
                director, TutorialRoom.Shotgun, "hud.tutorial.shotgun.title", "hud.tutorial.shotgun.body",
                false, TutorialStep.ShotgunHook, false);
        }

        private static void BuildRoom5Parry(Transform geometryRoot, Transform triggersRoot,
            TutorialDirector director, in TowerMaterials mats,
            out GameObject entryGate, out GameObject exitGate, out Transform parrySpawn)
        {
            const float w = 16f, h = 9f, d = 26f;
            Transform room = Child(geometryRoot, "Room5_Parry");
            room.localPosition = new Vector3(0f, 8f, 143f);
            Transform visual = Child(room, "Visual");

            BuildShell(visual, w, h, d, mats, new[]
            {
                new WallOpening('S', 0f),
                new WallOpening('N', 0f)
            });
            BuildDoorFrame(visual, 'S', 0f, 0f, w, d, mats.Trim);
            BuildDoorFrame(visual, 'N', 0f, 0f, w, d, mats.Trim);
            Seal(visual, 4f, 0f, mats.Trim);

            // Gates (entry starts open/inactive, exit starts closed/active until parry victory).
            entryGate = Cube(visual, "Room5_EntryGate", new Vector3(0f, DoorHeight * 0.5f, -d * 0.5f + 0.35f),
                new Vector3(DoorWidth, DoorHeight, 0.5f), mats.Gate, true, 2f);
            entryGate.SetActive(false);

            exitGate = Cube(visual, "Room5_ExitGate", new Vector3(0f, DoorHeight * 0.5f, d * 0.5f - 0.35f),
                new Vector3(DoorWidth, DoorHeight, 0.5f), mats.Gate, true, 2f);
            exitGate.SetActive(true);

            parrySpawn = CreateFacingAnchor(room, "ParryEnemySpawn", new Vector3(0f, 2.6f, 5f), 180f);

            Transform lighting = Child(visual, "Lighting");
            AddTorch(lighting, new Vector3(-7.4f, 3.0f, -7f), 90f, TorchStyle.BossCorridor, mats);
            AddTorch(lighting, new Vector3(7.4f, 3.0f, -7f), -90f, TorchStyle.BossCorridor, mats);
            AddTorch(lighting, new Vector3(-7.4f, 3.0f, 7f), 90f, TorchStyle.BossCorridor, mats);
            AddTorch(lighting, new Vector3(7.4f, 3.0f, 7f), -90f, TorchStyle.BossCorridor, mats);
            AddChandelier(lighting, new Vector3(0f, 6.4f, 0f), h - SlabThickness, 1.0f, 24f, 65f, TorchStyle.Normal, mats);

            // South edge at Z = 133 (2.65m clear of Room5_EntryGate at Z = 130.35 so player capsule cannot overlap).
            CreateStationTrigger(triggersRoot, "Station_5_Parry", new Vector3(0f, 9.5f, 143f), new Vector3(14f, 4.0f, 20f),
                director, TutorialRoom.Parry, "hud.tutorial.parry.title", "hud.tutorial.parry.body",
                false, TutorialStep.ParryVictory, false);
        }

        private static void BuildRoom6Sanctum(Transform geometryRoot, Transform triggersRoot,
            TutorialDirector director, in TowerMaterials mats)
        {
            const float w = 20f, h = 10f, d = 28f;
            Transform room = Child(geometryRoot, "Room6_Sanctum");
            room.localPosition = new Vector3(0f, 8f, 170f);
            Transform visual = Child(room, "Visual");

            BuildShell(visual, w, h, d, mats, new[]
            {
                new WallOpening('S', 0f)
            });
            BuildDoorFrame(visual, 'S', 0f, 0f, w, d, mats.Trim);
            Seal(visual, 4.5f, 0f, mats.Trim);

            // Practice Targets & Traversal Sandbox
            CreateCombatDummy(visual, "Sanctum_Dummy_Floor", new Vector3(-5.5f, 0f, -2f), mats.Plat);
            Deck(visual, 6.0f, 1f, 5.5f, 6.5f, 2.8f, mats);
            CreateCombatDummy(visual, "Sanctum_Dummy_Balcony", new Vector3(6.0f, 2.8f, 1f), mats.Plat);
            AddJumpPad(visual, "Sanctum_JumpPad", new Vector3(3.2f, 0f, -7f), 0f, new Vector3(0f, 13f, 7.5f), mats);
            AddHookAnchor(visual, "Sanctum_HookAnchor", new Vector3(0f, 6.6f, 0f), h - SlabThickness, mats);

            CreatePermanentAmmo(visual, new Vector3(-2.5f, 0.5f, -7f), AmmoType.Bolts, 12, mats.Plat);
            CreatePermanentAmmo(visual, new Vector3(0.5f, 0.5f, -7f), AmmoType.Shells, 8, mats.Plat);

            // Glowing Gothic Kule Kapisi (Tower Portal) at world (0, 8, 180) -> local (0, 0, 10)
            Transform portalArch = Child(visual, "KuleKapisi_Portal");
            portalArch.localPosition = new Vector3(0f, 0f, 10f);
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
            portal.Configure(director, 3.2f, "hud.tutorial.portal.prompt");

            Transform lighting = Child(visual, "Lighting");
            AddTorch(lighting, new Vector3(-9.4f, 3.0f, -7f), 90f, TorchStyle.Normal, mats);
            AddTorch(lighting, new Vector3(9.4f, 3.0f, -7f), -90f, TorchStyle.Normal, mats);
            AddTorch(lighting, new Vector3(-9.4f, 3.0f, 5f), 90f, TorchStyle.Normal, mats);
            AddTorch(lighting, new Vector3(9.4f, 3.0f, 5f), -90f, TorchStyle.Normal, mats);
            AddChandelier(lighting, new Vector3(0f, 7.2f, -2f), h - SlabThickness, 1.1f, 26f, 65f, TorchStyle.Normal, mats);

            CreateStationTrigger(triggersRoot, "Station_6_Sanctum", new Vector3(0f, 9.5f, 168f), new Vector3(16f, 4.0f, 18f),
                director, TutorialRoom.Sanctum, "hud.tutorial.sanctum.title", "hud.tutorial.sanctum.body",
                false, TutorialStep.EnterTowerPortal, false);
        }

        private static Transform CreateFacingAnchor(Transform parent, string name, Vector3 localPos, float yawDegrees)
        {
            Transform anchor = CreateAnchor(parent, name, localPos);
            anchor.localRotation = Quaternion.Euler(0f, yawDegrees, 0f);
            return anchor;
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

        private static void CreateCombatDummy(Transform parent, string name, Vector3 localPos, Material mat)
        {
            GameObject dummyGo = new GameObject(name);
            dummyGo.layer = GameLayers.Enemy;
            dummyGo.transform.SetParent(parent, false);
            dummyGo.transform.localPosition = localPos;

            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            body.name = "Body";
            body.layer = GameLayers.Enemy;
            body.transform.SetParent(dummyGo.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.8f, 0f);
            body.transform.localScale = new Vector3(0.55f, 0.8f, 0.4f);
            body.GetComponent<Renderer>().sharedMaterial = mat;

            GameObject head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "Head";
            head.layer = GameLayers.Enemy;
            head.transform.SetParent(dummyGo.transform, false);
            head.transform.localPosition = new Vector3(0f, 1.82f, 0f);
            head.transform.localScale = Vector3.one * 0.42f;
            head.GetComponent<Renderer>().sharedMaterial = mat;

            dummyGo.AddComponent<CombatDummy>();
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

        private static void ApplyAtmosphere()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.035f, 0.03f, 0.045f, 1f);
            RenderSettings.fogStartDistance = 14f;
            RenderSettings.fogEndDistance = 60f;
            RenderSettings.fogDensity = 0.01f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.16f, 0.16f, 0.21f, 1f);
            RenderSettings.ambientIntensity = 1f;
            RenderSettings.subtractiveShadowColor = new Color(0.42f, 0.478f, 0.627f, 1f);
            RenderSettings.sun = null;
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
