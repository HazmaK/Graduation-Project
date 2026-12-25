using System;
using System.Collections.Generic;
using RetroFPS.Combat;
using RetroFPS.Run.Cards;
using RetroFPS.Run.Tower;
using RetroFPS.Weapons;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace RetroFPS.Editor
{
    /// <summary>Builds the 15 modular Tower prefabs and the default TowerModuleCatalog asset.</summary>
    public static class TowerPrefabBuilder
    {
        private const string PrefabRoot = "Assets/_Project/Prefabs/Tower";
        private const string MeshRoot = PrefabRoot + "/Meshes";
        private const string CatalogPath = "Assets/_Project/Data/Tower/TowerModuleCatalog_Default.asset";
        private const string LevelMaterialRoot = "Assets/_Project/Art/Materials/Level";
        private const string WaveDir = "Assets/_Project/Data/Waves";
        private const string BossPrefabPath = "Assets/_Project/Prefabs/Enemies/Boss_Judge.prefab";
        private const string AmmoCachePrefabPath = "Assets/_Project/Prefabs/Enemies/Judge_ArenaAmmoCache.prefab";
        private const string CardCatalogPath = "Assets/_Project/Data/Araf/Cards/CardCatalog_Default.asset";
        private const string CardAltarPrefabPath = "Assets/_Project/Prefabs/Araf/CardAltar.prefab";
        private const string NormalTorchPrefabPath = "Assets/_Project/Prefabs/Level/Torch_Gauntlet.prefab";
        private const string RedTorchPrefabPath = "Assets/_Project/Prefabs/Level/Torch_Gauntlet_Red.prefab";

        private const float WallThickness = 0.6f;
        private const float SlabThickness = 0.5f;
        private const float DoorWidth = TowerDoorSocket.StandardWidth;
        private const float DoorHeight = TowerDoorSocket.StandardHeight;

        private enum TorchStyle
        {
            Normal,
            BossCorridor,
            BossArena
        }

        private struct TowerMaterials
        {
            public Material Floor;
            public Material Wall;
            public Material Ceil;
            public Material Plat;
            public Material Pillar;
            public Material Trim;
            public Material BossFloor;
            public Material Iron;
            public Material Flame;
            public Material Gate;
        }

        private readonly struct WallOpening
        {
            public readonly char Side;
            public readonly float CenterAlongWall;
            public readonly float BottomY;
            public readonly float TopY;

            public WallOpening(char side, float centerAlongWall, float bottomY = 0f, float topY = DoorHeight)
            {
                Side = side;
                CenterAlongWall = centerAlongWall;
                BottomY = bottomY;
                TopY = topY;
            }
        }

        private readonly struct SpawnPointDef
        {
            public readonly Vector3 Position;
            public readonly bool AllowGround;
            public readonly bool AllowAir;

            public SpawnPointDef(Vector3 position, bool allowGround, bool allowAir)
            {
                Position = position;
                AllowGround = allowGround;
                AllowAir = allowAir;
            }
        }

        [MenuItem("RetroFPS/Tower/Build Tower Prefabs (Missing Only)", false, 40)]
        private static void BuildMissingMenu() => BuildAll(false);

        [MenuItem("RetroFPS/Tower/Rebuild Tower Prefabs", false, 41)]
        private static void RebuildMenu()
        {
            if (EditorUtility.DisplayDialog("Rebuild Tower Prefabs",
                "Replace all 15 Tower prefabs and TowerModuleCatalog_Default.asset? Custom prefab edits will be overwritten.",
                "Rebuild", "Cancel"))
                BuildAll(true);
        }

        /// <summary>Unattended batchmode entrypoint to rebuild all Tower prefabs and catalog.</summary>
        public static void RebuildAllBatch() => BuildAll(true);

        /// <summary>Creates missing Tower prefabs (or overwrites all when requested) and updates the default catalog.</summary>
        public static void BuildAll(bool overwriteExisting)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("TowerPrefabBuilder must run outside Play Mode.");

            TowerMaterials mats = LoadMaterials();
            Scene preview = EditorSceneManager.NewPreviewScene();
            try
            {
                TowerModule entrance = Module(BuildEntranceHall(overwriteExisting, preview, mats));

                TowerModule[] flatTransitions =
                {
                    Module(BuildTransStraight(overwriteExisting, preview, mats)),
                    Module(BuildTransTurn(false, overwriteExisting, preview, mats)),
                    Module(BuildTransTurn(true, overwriteExisting, preview, mats))
                };

                TowerModule[] climbTransitions =
                {
                    Module(BuildTransClimbRamp(overwriteExisting, preview, mats)),
                    Module(BuildTransClimbSwitchback(overwriteExisting, preview, mats))
                };

                TowerModule[] arenas =
                {
                    Module(BuildArenaPit(overwriteExisting, preview, mats)),
                    Module(BuildArenaBalcony(overwriteExisting, preview, mats)),
                    Module(BuildArenaBridge(overwriteExisting, preview, mats))
                };

                TowerModule[] sideShrines =
                {
                    Module(BuildSidePurificationShrine(overwriteExisting, preview, mats))
                };

                TowerModule[] sideArmories =
                {
                    Module(BuildSideArmory(overwriteExisting, preview, mats))
                };

                TowerModule[] sideBonusArenas =
                {
                    Module(BuildSideBonusArena(overwriteExisting, preview, mats))
                };

                TowerModule[] bossTransitions =
                {
                    Module(BuildTransBossHall(overwriteExisting, preview, mats))
                };

                TowerModule[] bossArenas =
                {
                    Module(BuildArenaBossJudge(overwriteExisting, preview, mats))
                };

                TowerModule[] wallCaps =
                {
                    Module(BuildCapWall(overwriteExisting, preview, mats))
                };

                EnsureCatalog(overwriteExisting,
                    new[] { entrance }, flatTransitions, climbTransitions, arenas,
                    sideShrines, sideArmories, sideBonusArenas,
                    bossTransitions, bossArenas, wallCaps);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(preview);
            }

            Debug.Log("[TowerPrefabBuilder] Tower prefabs and catalog ready.");
        }

        // ───────────────────────────── MODULE BUILDERS ─────────────────────────────

        private static GameObject BuildEntranceHall(bool overwrite, Scene preview, in TowerMaterials mats)
        {
            const string id = "Entrance_Hall";
            const string path = PrefabRoot + "/Entrance/" + id + ".prefab";
            if (!overwrite && TryLoadExisting(path, out GameObject existing)) return existing;

            const float w = 16f, h = 7f, d = 16f;
            GameObject root = CreateRoot(id, preview);
            try
            {
                TowerModule module = root.AddComponent<TowerModule>();
                Transform visual = Child(root.transform, "Visual");
                Transform sockets = Child(root.transform, "Sockets");
                Transform anchors = Child(root.transform, "Anchors");

                BuildShell(visual, w, h, d, mats, new[] { new WallOpening('N', 0f) });
                BuildPillar(visual, "Pillar_NW", -5.5f, 5.5f, h - SlabThickness, 1.2f, mats.Pillar, true);
                BuildPillar(visual, "Pillar_NE", 5.5f, 5.5f, h - SlabThickness, 1.2f, mats.Pillar, true);
                BuildPillar(visual, "Pillar_SW", -5.5f, -5.5f, h - SlabThickness, 1.2f, mats.Pillar, true);
                BuildPillar(visual, "Pillar_SE", 5.5f, -5.5f, h - SlabThickness, 1.2f, mats.Pillar, true);
                BuildDoorFrame(visual, 'N', 0f, 0f, w, d, mats.Trim);

                Transform lighting = Child(visual, "Lighting");
                AddTorch(lighting, new Vector3(-7.4f, 3.0f, -3f), 90f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(7.4f, 3.0f, -3f), -90f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(-7.4f, 3.0f, 3f), 90f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(7.4f, 3.0f, 3f), -90f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(-4.5f, 3.0f, -7.4f), 0f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(4.5f, 3.0f, -7.4f), 0f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(-5.5f, 3.0f, 7.4f), 180f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(5.5f, 3.0f, 7.4f), 180f, TorchStyle.Normal, mats);
                AddChandelier(lighting, new Vector3(0f, 4.9f, 0f), h - SlabThickness, 1.0f, 22f, 55f, TorchStyle.Normal, mats);

                AddSocket(sockets, "Socket_MainExit", new Vector3(0f, 0f, 8f), TowerDir.North, TowerSocketRole.MainExit);

                Transform playerSpawn = Child(anchors, "PlayerSpawnAnchor");
                playerSpawn.localPosition = new Vector3(0f, 0.1f, -4f);
                Transform kefaretAltar = Child(anchors, "KefaretAltarAnchor");
                kefaretAltar.localPosition = new Vector3(0f, 0f, 2f);

                module.ConfigureMetadata(id, TowerModuleKind.Entrance,
                    new Bounds(new Vector3(0f, h * 0.5f, 0f), new Vector3(w, h, d)), 1f, 0);
                module.ConfigureAnchors(playerSpawn, kefaretAltar, null, null);
                module.RefreshSocketsFromChildren();

                return SavePrefab(root, path);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static GameObject BuildTransStraight(bool overwrite, Scene preview, in TowerMaterials mats)
        {
            const string id = "Trans_Straight";
            const string path = PrefabRoot + "/Transitions/" + id + ".prefab";
            if (!overwrite && TryLoadExisting(path, out GameObject existing)) return existing;

            const float w = 10f, h = 6f, d = 18f;
            GameObject root = CreateRoot(id, preview);
            try
            {
                TowerModule module = root.AddComponent<TowerModule>();
                Transform visual = Child(root.transform, "Visual");
                Transform sockets = Child(root.transform, "Sockets");
                Transform anchors = Child(root.transform, "Anchors");

                BuildShell(visual, w, h, d, mats, new[]
                {
                    new WallOpening('S', 0f),
                    new WallOpening('N', 0f),
                    new WallOpening('E', 0f)
                });
                BuildDoorFrame(visual, 'S', 0f, 0f, w, d, mats.Trim);
                BuildDoorFrame(visual, 'N', 0f, 0f, w, d, mats.Trim);
                BuildDoorFrame(visual, 'E', 0f, 0f, w, d, mats.Trim);

                // Two low 0.6m bhop hurdles clear of the z in [-3, +3] SideBranch opening.
                Cube(visual, "BhopHurdle_S", new Vector3(0f, 0.3f, -5.2f), new Vector3(w - WallThickness * 2f, 0.6f, 0.6f), mats.Plat, true, 2f);
                Cube(visual, "BhopHurdle_N", new Vector3(0f, 0.3f, 5.2f), new Vector3(w - WallThickness * 2f, 0.6f, 0.6f), mats.Plat, true, 2f);

                // Decorative ceiling ribs.
                Cube(visual, "CeilingRib_S", new Vector3(0f, h - SlabThickness - 0.15f, -5.2f), new Vector3(w - WallThickness * 2f, 0.3f, 0.4f), mats.Trim, false, 2f);
                Cube(visual, "CeilingRib_N", new Vector3(0f, h - SlabThickness - 0.15f, 5.2f), new Vector3(w - WallThickness * 2f, 0.3f, 0.4f), mats.Trim, false, 2f);

                Transform lighting = Child(visual, "Lighting");
                AddTorch(lighting, new Vector3(-4.4f, 2.7f, -4.5f), 90f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(-4.4f, 2.7f, 4.5f), 90f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(4.4f, 2.7f, -5.5f), -90f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(4.4f, 2.7f, 5.5f), -90f, TorchStyle.Normal, mats);

                AddSocket(sockets, "Socket_Entry", new Vector3(0f, 0f, -9f), TowerDir.South, TowerSocketRole.Entry);
                AddSocket(sockets, "Socket_MainExit", new Vector3(0f, 0f, 9f), TowerDir.North, TowerSocketRole.MainExit);
                AddSocket(sockets, "Socket_SideBranch", new Vector3(5f, 0f, 0f), TowerDir.East, TowerSocketRole.SideBranch);

                module.ConfigureMetadata(id, TowerModuleKind.TransitionFlat,
                    new Bounds(new Vector3(0f, h * 0.5f, 0f), new Vector3(w, h, d)), 1.2f, 0);
                module.RefreshSocketsFromChildren();

                return SavePrefab(root, path);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static GameObject BuildTransTurn(bool turnRight, bool overwrite, Scene preview, in TowerMaterials mats)
        {
            string id = turnRight ? "Trans_TurnR" : "Trans_TurnL";
            string path = PrefabRoot + "/Transitions/" + id + ".prefab";
            if (!overwrite && TryLoadExisting(path, out GameObject existing)) return existing;

            const float w = 14f, h = 6f, d = 14f;
            char exitSide = turnRight ? 'E' : 'W';
            TowerDir exitDir = turnRight ? TowerDir.East : TowerDir.West;
            Vector3 exitPos = turnRight ? new Vector3(7f, 0f, 0f) : new Vector3(-7f, 0f, 0f);

            GameObject root = CreateRoot(id, preview);
            try
            {
                TowerModule module = root.AddComponent<TowerModule>();
                Transform visual = Child(root.transform, "Visual");
                Transform sockets = Child(root.transform, "Sockets");
                Transform anchors = Child(root.transform, "Anchors");

                BuildShell(visual, w, h, d, mats, new[]
                {
                    new WallOpening('S', 0f),
                    new WallOpening(exitSide, 0f)
                });
                BuildDoorFrame(visual, 'S', 0f, 0f, w, d, mats.Trim);
                BuildDoorFrame(visual, exitSide, 0f, 0f, w, d, mats.Trim);

                // Inner turn pier for clear spatial framing without blocking the 6m corridor flow.
                float pierX = turnRight ? 4.2f : -4.2f;
                BuildPillar(visual, "TurnPier", pierX, -4.2f, h - SlabThickness, 1.0f, mats.Pillar, true);

                Transform lighting = Child(visual, "Lighting");
                AddTorch(lighting, new Vector3(-3.5f, 2.7f, 6.4f), 180f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(3.5f, 2.7f, 6.4f), 180f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(turnRight ? -6.4f : 6.4f, 2.7f, -3.5f), turnRight ? 90f : -90f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(turnRight ? -6.4f : 6.4f, 2.7f, 3.5f), turnRight ? 90f : -90f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(turnRight ? 4.8f : -4.8f, 2.7f, -6.4f), 0f, TorchStyle.Normal, mats);

                AddSocket(sockets, "Socket_Entry", new Vector3(0f, 0f, -7f), TowerDir.South, TowerSocketRole.Entry);
                AddSocket(sockets, "Socket_MainExit", exitPos, exitDir, TowerSocketRole.MainExit);

                module.ConfigureMetadata(id, TowerModuleKind.TransitionFlat,
                    new Bounds(new Vector3(0f, h * 0.5f, 0f), new Vector3(w, h, d)), 1f, 0);
                module.RefreshSocketsFromChildren();

                return SavePrefab(root, path);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static GameObject BuildTransClimbRamp(bool overwrite, Scene preview, in TowerMaterials mats)
        {
            const string id = "Trans_ClimbRamp";
            const string path = PrefabRoot + "/Transitions/" + id + ".prefab";
            if (!overwrite && TryLoadExisting(path, out GameObject existing)) return existing;

            const float w = 10f, h = 10f, d = 20f;
            GameObject root = CreateRoot(id, preview);
            try
            {
                TowerModule module = root.AddComponent<TowerModule>();
                Transform visual = Child(root.transform, "Visual");
                Transform sockets = Child(root.transform, "Sockets");
                Transform anchors = Child(root.transform, "Anchors");

                // Base slab + ceiling (yBottom = 9.5m -> 5.5m clearance at +4m exit!) + outer walls.
                BuildShell(visual, w, h, d, mats, new[]
                {
                    new WallOpening('S', 0f, 0f, DoorHeight),
                    new WallOpening('N', 0f, 4f, 4f + DoorHeight)
                });
                BuildDoorFrame(visual, 'S', 0f, 0f, w, d, mats.Trim);
                BuildDoorFrame(visual, 'N', 0f, 4f, w, d, mats.Trim);

                float innerW = w - WallThickness * 2f;
                // Walkable ramp rising smoothly from z=-7 (y=0) to z=+7 (y=+4).
                BuildRamp(visual, "ClimbRamp", new Vector3(0f, 0f, -7f), new Vector3(0f, 4f, 7f), innerW, mats.Plat);
                // Solid upper exit landing y=4 from z=+7 to z=+9.4 inside walls; Wall_N_Sill completes z=+9.4..+10.
                Cube(visual, "UpperLanding", new Vector3(0f, 2.0f, 8.2f), new Vector3(innerW, 4.0f, 2.4f), mats.Floor, true, 4f);
                // Solid structural plinth beneath upper half of ramp (kept below sloped soffit).
                Cube(visual, "RampSupport_N", new Vector3(0f, 0.7f, 3.5f), new Vector3(innerW, 1.4f, 7.0f), mats.Wall, true, 4f);

                AddJumpPad(visual, "JumpPad_Bottom", new Vector3(0f, 0f, -8.0f), 0f, new Vector3(0f, 12.5f, 11.5f), mats);
                AddHookAnchor(visual, "HookAnchor_Top", new Vector3(0f, 7.6f, 6.0f), h - SlabThickness, mats);

                Transform lighting = Child(visual, "Lighting");
                AddTorch(lighting, new Vector3(-4.4f, 2.7f, -6f), 90f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(4.4f, 2.7f, -6f), -90f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(-4.4f, 5.2f, 2f), 90f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(4.4f, 5.2f, 2f), -90f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(-4.4f, 6.7f, 7.5f), 90f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(4.4f, 6.7f, 7.5f), -90f, TorchStyle.Normal, mats);

                AddSocket(sockets, "Socket_Entry", new Vector3(0f, 0f, -10f), TowerDir.South, TowerSocketRole.Entry);
                AddSocket(sockets, "Socket_MainExit", new Vector3(0f, 4f, 10f), TowerDir.North, TowerSocketRole.MainExit);

                module.ConfigureMetadata(id, TowerModuleKind.TransitionClimb,
                    new Bounds(new Vector3(0f, h * 0.5f, 0f), new Vector3(w, h, d)), 1.2f, 0);
                module.RefreshSocketsFromChildren();

                return SavePrefab(root, path);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static GameObject BuildTransClimbSwitchback(bool overwrite, Scene preview, in TowerMaterials mats)
        {
            const string id = "Trans_ClimbSwitchback";
            const string path = PrefabRoot + "/Transitions/" + id + ".prefab";
            if (!overwrite && TryLoadExisting(path, out GameObject existing)) return existing;

            const float w = 16f, h = 10f, d = 14f;
            GameObject root = CreateRoot(id, preview);
            try
            {
                TowerModule module = root.AddComponent<TowerModule>();
                Transform visual = Child(root.transform, "Visual");
                Transform sockets = Child(root.transform, "Sockets");
                Transform anchors = Child(root.transform, "Anchors");

                BuildShell(visual, w, h, d, mats, new[]
                {
                    new WallOpening('S', -4f, 0f, DoorHeight),
                    new WallOpening('W', 0f, 0f, DoorHeight),
                    new WallOpening('E', 0f, 4f, 4f + DoorHeight)
                });
                BuildDoorFrame(visual, 'S', -4f, 0f, w, d, mats.Trim);
                BuildDoorFrame(visual, 'W', 0f, 0f, w, d, mats.Trim);
                BuildDoorFrame(visual, 'E', 0f, 4f, w, d, mats.Trim);

                // Ramp 1 (North lane, z in [+3.0, +6.4]): x=-5.5 (y=0) -> x=-1.5 (y=+2.0).
                BuildRamp(visual, "Ramp_LowerToMid", new Vector3(-5.5f, 0f, 4.7f), new Vector3(-1.5f, 2f, 4.7f), 3.4f, mats.Plat);
                // Mid-Landing (y=+2.0): x in [-1.5, +2.0], z in [-2.5, +6.4] -> solid plinth height 2m.
                Cube(visual, "MidLanding", new Vector3(0.25f, 1.0f, 1.95f), new Vector3(3.5f, 2.0f, 8.9f), mats.Floor, true, 4f);
                // Ramp 2 (Center lane, z in [-3.0, +3.0]): x=+2.0 (y=+2.0) -> x=+6.0 (y=+4.0).
                BuildRamp(visual, "Ramp_MidToUpper", new Vector3(2.0f, 2f, 0f), new Vector3(6.0f, 4f, 0f), 6.0f, mats.Plat);
                // Structural support block under Ramp 2 (kept below sloped soffit).
                Cube(visual, "Ramp2_Support", new Vector3(4.0f, 0.7f, 0f), new Vector3(4.0f, 1.4f, 6.0f), mats.Wall, true, 4f);
                // Upper East Landing (y=+4.0): x in [+6.0, +7.4], z in [-3.0, +3.0]; Wall_E_Sill completes x=+7.4..+8.0.
                Cube(visual, "UpperLanding", new Vector3(6.7f, 2.0f, 0f), new Vector3(1.4f, 4.0f, 6.0f), mats.Floor, true, 4f);
                // Guard parapets framing the drop edges cleanly.
                Cube(visual, "Parapet_SouthMid", new Vector3(4.7f, 2.25f, -4.7f), new Vector3(5.4f, 4.5f, 3.4f), mats.Wall, true, 4f);

                AddJumpPad(visual, "JumpPad_Bottom", new Vector3(-4.0f, 0f, -2.5f), 45f, new Vector3(0f, 13.5f, 9.0f), mats);
                AddHookAnchor(visual, "HookAnchor_Top", new Vector3(4.5f, 7.6f, 0f), h - SlabThickness, mats);

                Transform lighting = Child(visual, "Lighting");
                AddTorch(lighting, new Vector3(-7.4f, 2.7f, -4.8f), 90f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(-4f, 4.7f, 6.4f), 180f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(4f, 6.5f, 6.4f), 180f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(7.4f, 6.7f, 4.6f), -90f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(4f, 6.2f, -6.4f), 0f, TorchStyle.Normal, mats);

                AddSocket(sockets, "Socket_Entry", new Vector3(-4f, 0f, -7f), TowerDir.South, TowerSocketRole.Entry);
                AddSocket(sockets, "Socket_MainExit", new Vector3(8f, 4f, 0f), TowerDir.East, TowerSocketRole.MainExit);
                AddSocket(sockets, "Socket_SideBranch", new Vector3(-8f, 0f, 0f), TowerDir.West, TowerSocketRole.SideBranch);

                Transform secretCache = CreateAnchor(anchors, "SecretCacheAnchor_0", new Vector3(5.4f, 4.5f, -4.8f));

                module.ConfigureMetadata(id, TowerModuleKind.TransitionClimb,
                    new Bounds(new Vector3(0f, h * 0.5f, 0f), new Vector3(w, h, d)), 1f, 0);
                module.ConfigureRelicAnchors(null, null, new[] { secretCache });
                module.RefreshSocketsFromChildren();

                return SavePrefab(root, path);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static GameObject BuildArenaPit(bool overwrite, Scene preview, in TowerMaterials mats)
        {
            const string id = "Arena_Pit";
            const string path = PrefabRoot + "/Arenas/" + id + ".prefab";
            if (!overwrite && TryLoadExisting(path, out GameObject existing)) return existing;

            const float w = 28f, h = 8f, d = 28f;
            GameObject root = CreateRoot(id, preview);
            try
            {
                TowerModule module = root.AddComponent<TowerModule>();
                TowerInteriorVariant interiorVariant = root.AddComponent<TowerInteriorVariant>();
                Transform visual = Child(root.transform, "Visual");
                Transform sockets = Child(root.transform, "Sockets");
                Transform anchors = Child(root.transform, "Anchors");

                BuildShell(visual, w, h, d, mats, new[]
                {
                    new WallOpening('S', 0f),
                    new WallOpening('N', 0f),
                    new WallOpening('E', 0f)
                });
                BuildDoorFrame(visual, 'S', 0f, 0f, w, d, mats.Trim);
                BuildDoorFrame(visual, 'N', 0f, 0f, w, d, mats.Trim);
                BuildDoorFrame(visual, 'E', 0f, 0f, w, d, mats.Trim);

                float ceilBottom = h - SlabThickness;
                Transform variantsRoot = Child(visual, "Variants");

                // Variant A: Sütunlu Lahit
                Transform vA = Child(variantsRoot, "Variant_A");
                BuildPillar(vA, "Pillar_NW", -6f, 5f, ceilBottom, 1.8f, mats.Pillar, true);
                BuildPillar(vA, "Pillar_NE", 6f, 5f, ceilBottom, 1.8f, mats.Pillar, true);
                BuildPillar(vA, "Pillar_SW", -6f, -5f, ceilBottom, 1.8f, mats.Pillar, true);
                BuildPillar(vA, "Pillar_SE", 6f, -5f, ceilBottom, 1.8f, mats.Pillar, true);
                Cube(vA, "Sarcophagus", new Vector3(0f, 0.5f, 0f), new Vector3(5f, 1f, 3.5f), mats.Plat, true, 2f);
                Cube(vA, "Cover_W", new Vector3(-10.5f, 0.4f, 0f), new Vector3(2.8f, 0.8f, 2.8f), mats.Plat, true, 2f);
                Cube(vA, "Cover_S", new Vector3(0f, 0.4f, -8.5f), new Vector3(3.2f, 0.8f, 1.8f), mats.Plat, true, 2f);
                AddJumpPad(vA, "JumpPad_SW", new Vector3(-8.5f, 0f, -8.5f), 32f, new Vector3(0f, 14f, 5f), mats);
                AddJumpPad(vA, "JumpPad_SE", new Vector3(8.5f, 0f, -8.5f), -32f, new Vector3(0f, 14f, 5f), mats);
                AddHookAnchor(vA, "HookAnchor_Center", new Vector3(0f, 5.4f, 0f), ceilBottom, mats);

                // Variant B: Yükseltilmiş Platform
                Transform vB = Child(variantsRoot, "Variant_B");
                Cube(vB, "CenterDais", new Vector3(0f, 1.2f, 0f), new Vector3(8f, 2.4f, 8f), mats.Plat, true, 2f);
                for (int i = 0; i < 4; i++)
                {
                    float bx = (i & 1) == 0 ? -3.5f : 3.5f;
                    float bz = (i & 2) == 0 ? -3.5f : 3.5f;
                    Cube(vB, "DaisBollard_" + i, new Vector3(bx, 2.75f, bz), new Vector3(0.6f, 0.7f, 0.6f), mats.Trim, false, 2f);
                }
                BuildRamp(vB, "Ramp_S", new Vector3(0f, 0f, -7.2f), new Vector3(0f, 2.4f, -4.0f), 3.2f, mats.Plat);
                BuildRamp(vB, "Ramp_N", new Vector3(0f, 0f, 7.2f), new Vector3(0f, 2.4f, 4.0f), 3.2f, mats.Plat);
                AddJumpPad(vB, "JumpPad_W", new Vector3(-7.5f, 0f, 0f), 90f, new Vector3(0f, 13f, 7.5f), mats);
                AddJumpPad(vB, "JumpPad_E", new Vector3(7.5f, 0f, 0f), -90f, new Vector3(0f, 13f, 7.5f), mats);
                AddHookAnchor(vB, "HookAnchor_W", new Vector3(-6.5f, 5.6f, 0f), ceilBottom, mats);
                AddHookAnchor(vB, "HookAnchor_E", new Vector3(6.5f, 5.6f, 0f), ceilBottom, mats);

                // Variant C: Kolezyum Halkası
                Transform vC = Child(variantsRoot, "Variant_C");
                BuildPillar(vC, "RingPillar_NE", 3.9f, 6.75f, ceilBottom, 1.4f, mats.Pillar, true);
                BuildPillar(vC, "RingPillar_NW", -3.9f, 6.75f, ceilBottom, 1.4f, mats.Pillar, true);
                BuildPillar(vC, "RingPillar_SE", 3.9f, -6.75f, ceilBottom, 1.4f, mats.Pillar, true);
                BuildPillar(vC, "RingPillar_SW", -3.9f, -6.75f, ceilBottom, 1.4f, mats.Pillar, true);
                BuildPillar(vC, "RingPillar_E", 7.8f, 0f, ceilBottom, 1.4f, mats.Pillar, true);
                BuildPillar(vC, "RingPillar_W", -7.8f, 0f, ceilBottom, 1.4f, mats.Pillar, true);
                Cube(vC, "FlankPerch_W", new Vector3(-11.2f, 1.3f, 7.2f), new Vector3(4.4f, 2.6f, 4.4f), mats.Plat, true, 2f);
                Cube(vC, "FlankPerch_E", new Vector3(11.2f, 1.3f, 7.2f), new Vector3(4.4f, 2.6f, 4.4f), mats.Plat, true, 2f);
                AddJumpPad(vC, "JumpPad_PerchW", new Vector3(-7.2f, 0f, 7.2f), -90f, new Vector3(0f, 12f, 5f), mats);
                AddJumpPad(vC, "JumpPad_PerchE", new Vector3(7.2f, 0f, 7.2f), 90f, new Vector3(0f, 12f, 5f), mats);
                AddHookAnchor(vC, "HookAnchor_S", new Vector3(0f, 5.6f, -6f), ceilBottom, mats);
                AddHookAnchor(vC, "HookAnchor_N", new Vector3(0f, 5.6f, 6f), ceilBottom, mats);

                interiorVariant.Configure(new[] { vA.gameObject, vB.gameObject, vC.gameObject });
                vB.gameObject.SetActive(false);
                vC.gameObject.SetActive(false);

                Transform lighting = Child(visual, "Lighting");
                AddTorch(lighting, new Vector3(-8.5f, 3.4f, -13.4f), 0f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(8.5f, 3.4f, -13.4f), 0f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(-8.5f, 3.4f, 13.4f), 180f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(8.5f, 3.4f, 13.4f), 180f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(-13.4f, 3.4f, -7.5f), 90f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(-13.4f, 3.4f, 0f), 90f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(-13.4f, 3.4f, 7.5f), 90f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(13.4f, 3.4f, -7.5f), -90f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(13.4f, 3.4f, 7.5f), -90f, TorchStyle.Normal, mats);
                AddChandelier(lighting, new Vector3(0f, 6.1f, -9.5f), ceilBottom, 1.1f, 28f, 75f, TorchStyle.Normal, mats);
                AddChandelier(lighting, new Vector3(0f, 6.1f, 9.5f), ceilBottom, 1.1f, 28f, 75f, TorchStyle.Normal, mats);

                AddSocket(sockets, "Socket_Entry", new Vector3(0f, 0f, -14f), TowerDir.South, TowerSocketRole.Entry);
                AddSocket(sockets, "Socket_MainExit", new Vector3(0f, 0f, 14f), TowerDir.North, TowerSocketRole.MainExit);
                AddSocket(sockets, "Socket_SideBranch", new Vector3(14f, 0f, 0f), TowerDir.East, TowerSocketRole.SideBranch);

                Transform cardAltar = Child(anchors, "CardAltarAnchor");
                cardAltar.localPosition = new Vector3(0f, 0f, 9.2f);

                SpawnPointDef[] spawns =
                {
                    new SpawnPointDef(new Vector3(-11f, 0.05f, -10.5f), true, false),
                    new SpawnPointDef(new Vector3(11f, 0.05f, -10.5f), true, false),
                    new SpawnPointDef(new Vector3(-11f, 0.05f, -4.5f), true, false),
                    new SpawnPointDef(new Vector3(11f, 0.05f, -5.5f), true, false),
                    new SpawnPointDef(new Vector3(-9.8f, 0.05f, -2.8f), true, false),
                    new SpawnPointDef(new Vector3(9.8f, 0.05f, -2.8f), true, false),
                    new SpawnPointDef(new Vector3(-11f, 0.05f, 11.5f), true, false),
                    new SpawnPointDef(new Vector3(11f, 0.05f, 11.5f), true, false),
                    new SpawnPointDef(new Vector3(-6.5f, 0.05f, 11.2f), true, false),
                    new SpawnPointDef(new Vector3(6.5f, 0.05f, 11.2f), true, false),
                    new SpawnPointDef(new Vector3(-8.5f, 4.8f, 6.5f), false, true),
                    new SpawnPointDef(new Vector3(8.5f, 4.8f, 6.5f), false, true),
                    new SpawnPointDef(new Vector3(0f, 4.8f, -10.0f), false, true)
                };

                Transform gates = Child(root.transform, "Gates");
                GameObject[] barriers =
                {
                    CreateBarrierGate(gates, "Gate_Entry", new Vector3(0f, DoorHeight * 0.5f, -13.7f), true, mats.Gate),
                    CreateBarrierGate(gates, "Gate_Exit", new Vector3(0f, DoorHeight * 0.5f, 13.7f), true, mats.Gate),
                    CreateBarrierGate(gates, "Gate_Side", new Vector3(13.7f, DoorHeight * 0.5f, 0f), false, mats.Gate)
                };

                Transform checkpoint = Child(anchors, "RetryCheckpoint");
                checkpoint.localPosition = new Vector3(0f, 0.1f, -10.5f);

                Cube(visual, "SecretPerch_W", new Vector3(-12.4f, 1.2f, 2.8f), new Vector3(2.0f, 2.4f, 2.2f), mats.Plat, true, 2f);
                Transform secretCache = CreateAnchor(anchors, "SecretCacheAnchor_0", new Vector3(-12.4f, 2.4f, 2.8f));

                ConfigureCombatArena(root, module, "Arena: Crypt Pit", w, h, d,
                    spawns, barriers, checkpoint, cardAltar, "WaveSet_Gauntlet_R1_Crypt");

                module.ConfigureMetadata(id, TowerModuleKind.Arena,
                    new Bounds(new Vector3(0f, h * 0.5f, 0f), new Vector3(w, h, d)), 1f, 0);
                module.ConfigureAnchors(null, null, null, cardAltar);
                module.ConfigureRelicAnchors(null, null, new[] { secretCache });
                module.RefreshSocketsFromChildren();

                return SavePrefab(root, path);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static GameObject BuildArenaBalcony(bool overwrite, Scene preview, in TowerMaterials mats)
        {
            const string id = "Arena_Balcony";
            const string path = PrefabRoot + "/Arenas/" + id + ".prefab";
            if (!overwrite && TryLoadExisting(path, out GameObject existing)) return existing;

            const float w = 28f, h = 10f, d = 32f;
            GameObject root = CreateRoot(id, preview);
            try
            {
                TowerModule module = root.AddComponent<TowerModule>();
                TowerInteriorVariant interiorVariant = root.AddComponent<TowerInteriorVariant>();
                Transform visual = Child(root.transform, "Visual");
                Transform sockets = Child(root.transform, "Sockets");
                Transform anchors = Child(root.transform, "Anchors");

                BuildShell(visual, w, h, d, mats, new[]
                {
                    new WallOpening('S', 0f),
                    new WallOpening('N', 0f),
                    new WallOpening('W', 0f)
                });
                BuildDoorFrame(visual, 'S', 0f, 0f, w, d, mats.Trim);
                BuildDoorFrame(visual, 'N', 0f, 0f, w, d, mats.Trim);
                BuildDoorFrame(visual, 'W', 0f, 0f, w, d, mats.Trim);

                float ceilBottom = h - SlabThickness;
                Transform variantsRoot = Child(visual, "Variants");

                // Variant A: Çift Balkon
                Transform vA = Child(variantsRoot, "Variant_A");
                Cube(vA, "Balcony_W", new Vector3(-8.8f, 1.5f, 9.95f), new Vector3(9.2f, 3f, 10.9f), mats.Plat, true, 2f);
                Cube(vA, "Balcony_E", new Vector3(8.8f, 1.5f, 9.95f), new Vector3(9.2f, 3f, 10.9f), mats.Plat, true, 2f);
                BuildRamp(vA, "Ramp_W", new Vector3(-5.8f, 0f, -2.5f), new Vector3(-5.8f, 3f, 4.5f), 3.2f, mats.Plat);
                BuildRamp(vA, "Ramp_E", new Vector3(5.8f, 0f, -2.5f), new Vector3(5.8f, 3f, 4.5f), 3.2f, mats.Plat);
                BuildPillar(vA, "Pillar_SW", -5.5f, -8.5f, ceilBottom, 1.8f, mats.Pillar, true);
                BuildPillar(vA, "Pillar_SE", 5.5f, -8.5f, ceilBottom, 1.8f, mats.Pillar, true);
                Cube(vA, "Sarcophagus", new Vector3(0f, 0.5f, -4.5f), new Vector3(3.6f, 1f, 2.8f), mats.Plat, true, 2f);
                AddJumpPad(vA, "JumpPad_W", new Vector3(-10.4f, 0f, -4.2f), 0f, new Vector3(0f, 14f, 9f), mats);
                AddJumpPad(vA, "JumpPad_E", new Vector3(10.4f, 0f, -4.2f), 0f, new Vector3(0f, 14f, 9f), mats);
                AddHookAnchor(vA, "HookAnchor_W", new Vector3(-5f, 7.0f, 4f), ceilBottom, mats);
                AddHookAnchor(vA, "HookAnchor_E", new Vector3(5f, 7.0f, 4f), ceilBottom, mats);

                // Variant B: Katmanlı Amfi
                Transform vB = Child(variantsRoot, "Variant_B");
                Cube(vB, "MidTier", new Vector3(0f, 0.7f, 6.25f), new Vector3(26.8f, 1.4f, 5.5f), mats.Plat, true, 2f);
                Cube(vB, "NorthTier_W", new Vector3(-8.8f, 1.4f, 12.2f), new Vector3(9.2f, 2.8f, 6.4f), mats.Plat, true, 2f);
                Cube(vB, "NorthTier_E", new Vector3(8.8f, 1.4f, 12.2f), new Vector3(9.2f, 2.8f, 6.4f), mats.Plat, true, 2f);
                BuildRamp(vB, "Ramp_FloorToMid_W", new Vector3(-9.5f, 0f, 0.5f), new Vector3(-9.5f, 1.4f, 3.5f), 3.4f, mats.Plat);
                BuildRamp(vB, "Ramp_FloorToMid_E", new Vector3(9.5f, 0f, 0.5f), new Vector3(9.5f, 1.4f, 3.5f), 3.4f, mats.Plat);
                BuildRamp(vB, "Ramp_MidToNorth_W", new Vector3(-9.5f, 1.4f, 6.0f), new Vector3(-9.5f, 2.8f, 9.0f), 3.2f, mats.Plat);
                BuildRamp(vB, "Ramp_MidToNorth_E", new Vector3(9.5f, 1.4f, 6.0f), new Vector3(9.5f, 2.8f, 9.0f), 3.2f, mats.Plat);
                BuildRamp(vB, "Ramp_MidToExit", new Vector3(0f, 1.4f, 9.0f), new Vector3(0f, 0f, 11.8f), 4.2f, mats.Plat);
                Cube(vB, "Cover_SW", new Vector3(-6.5f, 0.45f, -7.5f), new Vector3(3.2f, 0.9f, 1.8f), mats.Plat, true, 2f);
                Cube(vB, "Cover_SE", new Vector3(6.5f, 0.45f, -7.5f), new Vector3(3.2f, 0.9f, 1.8f), mats.Plat, true, 2f);
                AddJumpPad(vB, "JumpPad_W", new Vector3(-11.2f, 0f, -4.5f), 0f, new Vector3(0f, 13.5f, 8.5f), mats);
                AddJumpPad(vB, "JumpPad_E", new Vector3(11.2f, 0f, -4.5f), 0f, new Vector3(0f, 13.5f, 8.5f), mats);
                AddHookAnchor(vB, "HookAnchor_S", new Vector3(0f, 7.2f, -3f), ceilBottom, mats);
                AddHookAnchor(vB, "HookAnchor_N", new Vector3(0f, 7.2f, 7f), ceilBottom, mats);

                // Variant C: Merkez Kule & Asma İskele
                Transform vC = Child(variantsRoot, "Variant_C");
                Cube(vC, "CentralTower", new Vector3(0f, 1.6f, 3.0f), new Vector3(7f, 3.2f, 7f), mats.Plat, true, 2f);
                Cube(vC, "MiniBalcony_W", new Vector3(-10.9f, 1.6f, 6.5f), new Vector3(5.0f, 3.2f, 6.0f), mats.Plat, true, 2f);
                Cube(vC, "MiniBalcony_E", new Vector3(10.9f, 1.6f, 6.5f), new Vector3(5.0f, 3.2f, 6.0f), mats.Plat, true, 2f);
                Cube(vC, "Catwalk_W", new Vector3(-6.0f, 3.0f, 5.0f), new Vector3(5.2f, 0.4f, 2.4f), mats.Plat, true, 2f);
                Cube(vC, "Catwalk_E", new Vector3(6.0f, 3.0f, 5.0f), new Vector3(5.2f, 0.4f, 2.4f), mats.Plat, true, 2f);
                BuildRamp(vC, "Ramp_Tower_W", new Vector3(-1.8f, 0f, -6.5f), new Vector3(-1.8f, 3.2f, -0.5f), 2.6f, mats.Plat);
                BuildRamp(vC, "Ramp_Tower_E", new Vector3(1.8f, 0f, -6.5f), new Vector3(1.8f, 3.2f, -0.5f), 2.6f, mats.Plat);
                AddJumpPad(vC, "JumpPad_W", new Vector3(-9.5f, 0f, -5.0f), 15f, new Vector3(0f, 14f, 7f), mats);
                AddJumpPad(vC, "JumpPad_E", new Vector3(9.5f, 0f, -5.0f), -15f, new Vector3(0f, 14f, 7f), mats);
                AddHookAnchor(vC, "HookAnchor_S", new Vector3(0f, 7.4f, -5.5f), ceilBottom, mats);
                AddHookAnchor(vC, "HookAnchor_NW", new Vector3(-6.5f, 7.4f, 5.0f), ceilBottom, mats);
                AddHookAnchor(vC, "HookAnchor_NE", new Vector3(6.5f, 7.4f, 5.0f), ceilBottom, mats);

                interiorVariant.Configure(new[] { vA.gameObject, vB.gameObject, vC.gameObject });
                vB.gameObject.SetActive(false);
                vC.gameObject.SetActive(false);

                Transform lighting = Child(visual, "Lighting");
                AddTorch(lighting, new Vector3(-8.5f, 3.6f, -15.4f), 0f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(8.5f, 3.6f, -15.4f), 0f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(-8.5f, 5.6f, 15.4f), 180f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(8.5f, 5.6f, 15.4f), 180f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(-13.4f, 3.6f, -8f), 90f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(-13.4f, 5.6f, 9f), 90f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(13.4f, 3.6f, -9f), -90f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(13.4f, 4.6f, 0f), -90f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(13.4f, 5.6f, 9f), -90f, TorchStyle.Normal, mats);
                AddChandelier(lighting, new Vector3(0f, 7.2f, 0f), ceilBottom, 1.5f, 36f, 125f, TorchStyle.Normal, mats);

                AddSocket(sockets, "Socket_Entry", new Vector3(0f, 0f, -16f), TowerDir.South, TowerSocketRole.Entry);
                AddSocket(sockets, "Socket_MainExit", new Vector3(0f, 0f, 16f), TowerDir.North, TowerSocketRole.MainExit);
                AddSocket(sockets, "Socket_SideBranch", new Vector3(-14f, 0f, 0f), TowerDir.West, TowerSocketRole.SideBranch);

                Transform cardAltar = Child(anchors, "CardAltarAnchor");
                cardAltar.localPosition = new Vector3(0f, 0f, 13.4f);

                SpawnPointDef[] spawns =
                {
                    new SpawnPointDef(new Vector3(-10.8f, 0.05f, -13.0f), true, false),
                    new SpawnPointDef(new Vector3(10.8f, 0.05f, -13.0f), true, false),
                    new SpawnPointDef(new Vector3(-10.8f, 0.05f, -7.8f), true, false),
                    new SpawnPointDef(new Vector3(10.8f, 0.05f, -7.8f), true, false),
                    new SpawnPointDef(new Vector3(-10.8f, 0.05f, -2.5f), true, false),
                    new SpawnPointDef(new Vector3(10.8f, 0.05f, -2.5f), true, false),
                    new SpawnPointDef(new Vector3(-5.8f, 0.05f, -12.5f), true, false),
                    new SpawnPointDef(new Vector3(5.8f, 0.05f, -12.5f), true, false),
                    new SpawnPointDef(new Vector3(0f, 0.05f, -9.5f), true, false),
                    new SpawnPointDef(new Vector3(-1.8f, 0.05f, 13.6f), true, false),
                    new SpawnPointDef(new Vector3(1.8f, 0.05f, 13.6f), true, false),
                    new SpawnPointDef(new Vector3(-6f, 7.0f, -1.0f), false, true),
                    new SpawnPointDef(new Vector3(6f, 7.0f, -1.0f), false, true),
                    new SpawnPointDef(new Vector3(0f, 7.0f, -10.0f), false, true),
                    new SpawnPointDef(new Vector3(0f, 7.0f, 10.5f), false, true)
                };

                Transform gates = Child(root.transform, "Gates");
                GameObject[] barriers =
                {
                    CreateBarrierGate(gates, "Gate_Entry", new Vector3(0f, DoorHeight * 0.5f, -15.7f), true, mats.Gate),
                    CreateBarrierGate(gates, "Gate_Exit", new Vector3(0f, DoorHeight * 0.5f, 15.7f), true, mats.Gate),
                    CreateBarrierGate(gates, "Gate_Side", new Vector3(-13.7f, DoorHeight * 0.5f, 0f), false, mats.Gate)
                };

                Transform checkpoint = Child(anchors, "RetryCheckpoint");
                checkpoint.localPosition = new Vector3(0f, 0.1f, -12.5f);

                Cube(visual, "SecretPerch_NW", new Vector3(-11.8f, 1.5f, 13.5f), new Vector3(3.2f, 3.0f, 3.2f), mats.Plat, true, 2f);
                Cube(visual, "SecretPerch_NE", new Vector3(11.8f, 1.5f, 13.5f), new Vector3(3.2f, 3.0f, 3.2f), mats.Plat, true, 2f);
                Transform[] secretCaches =
                {
                    CreateAnchor(anchors, "SecretCacheAnchor_0", new Vector3(-11.8f, 3.0f, 13.5f)),
                    CreateAnchor(anchors, "SecretCacheAnchor_1", new Vector3(11.8f, 3.0f, 13.5f))
                };

                ConfigureCombatArena(root, module, "Arena: Bone Balcony", w, h, d,
                    spawns, barriers, checkpoint, cardAltar, "WaveSet_Gauntlet_R2_BoneHall");

                module.ConfigureMetadata(id, TowerModuleKind.Arena,
                    new Bounds(new Vector3(0f, h * 0.5f, 0f), new Vector3(w, h, d)), 1f, 0);
                module.ConfigureAnchors(null, null, null, cardAltar);
                module.ConfigureRelicAnchors(null, null, secretCaches);
                module.RefreshSocketsFromChildren();

                return SavePrefab(root, path);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static GameObject BuildArenaBridge(bool overwrite, Scene preview, in TowerMaterials mats)
        {
            const string id = "Arena_Bridge";
            const string path = PrefabRoot + "/Arenas/" + id + ".prefab";
            if (!overwrite && TryLoadExisting(path, out GameObject existing)) return existing;

            const float w = 32f, h = 11f, d = 36f;
            GameObject root = CreateRoot(id, preview);
            try
            {
                TowerModule module = root.AddComponent<TowerModule>();
                TowerInteriorVariant interiorVariant = root.AddComponent<TowerInteriorVariant>();
                Transform visual = Child(root.transform, "Visual");
                Transform sockets = Child(root.transform, "Sockets");
                Transform anchors = Child(root.transform, "Anchors");

                BuildShell(visual, w, h, d, mats, new[]
                {
                    new WallOpening('S', 0f),
                    new WallOpening('N', 0f)
                });
                BuildDoorFrame(visual, 'S', 0f, 0f, w, d, mats.Trim);
                BuildDoorFrame(visual, 'N', 0f, 0f, w, d, mats.Trim);

                float ceilBottom = h - SlabThickness;
                Transform variantsRoot = Child(visual, "Variants");

                // Variant A: Kemik Köprüsü
                Transform vA = Child(variantsRoot, "Variant_A");
                Cube(vA, "Balcony_W", new Vector3(-12.4f, 2.0f, 6.0f), new Vector3(6.0f, 4.0f, 16.0f), mats.Plat, true, 2f);
                Cube(vA, "Balcony_E", new Vector3(12.4f, 2.0f, 6.0f), new Vector3(6.0f, 4.0f, 16.0f), mats.Plat, true, 2f);
                BuildRamp(vA, "Ramp_W", new Vector3(-12.4f, 0f, -12f), new Vector3(-12.4f, 4f, -2f), 6.0f, mats.Plat);
                BuildRamp(vA, "Ramp_E", new Vector3(12.4f, 0f, -12f), new Vector3(12.4f, 4f, -2f), 6.0f, mats.Plat);
                Cube(vA, "CentralBridge", new Vector3(0f, 3.7f, 6.0f), new Vector3(18.8f, 0.6f, 4.0f), mats.Plat, true, 2f);
                BuildPillar(vA, "Pillar_SW", -6f, -8f, ceilBottom, 1.8f, mats.Pillar, true);
                BuildPillar(vA, "Pillar_SE", 6f, -8f, ceilBottom, 1.8f, mats.Pillar, true);
                BuildPillar(vA, "Pillar_NW", -6f, 0f, ceilBottom, 1.8f, mats.Pillar, true);
                BuildPillar(vA, "Pillar_NE", 6f, 0f, ceilBottom, 1.8f, mats.Pillar, true);
                Cube(vA, "CentralDais", new Vector3(0f, 0.5f, -6.5f), new Vector3(5f, 1f, 4.5f), mats.Plat, true, 2f);
                AddJumpPad(vA, "JumpPad_UnderW", new Vector3(-4.5f, 0f, 1.5f), 0f, new Vector3(0f, 16f, 4.5f), mats);
                AddJumpPad(vA, "JumpPad_UnderE", new Vector3(4.5f, 0f, 1.5f), 0f, new Vector3(0f, 16f, 4.5f), mats);
                AddHookAnchor(vA, "HookAnchor_W", new Vector3(-6f, 8.2f, 0f), ceilBottom, mats);
                AddHookAnchor(vA, "HookAnchor_E", new Vector3(6f, 8.2f, 0f), ceilBottom, mats);

                // Variant B: Çifte Köprü
                Transform vB = Child(variantsRoot, "Variant_B");
                Cube(vB, "Ledge_W", new Vector3(-12.4f, 1.9f, 1.0f), new Vector3(6.0f, 3.8f, 18.0f), mats.Plat, true, 2f);
                Cube(vB, "Ledge_E", new Vector3(12.4f, 1.9f, 1.0f), new Vector3(6.0f, 3.8f, 18.0f), mats.Plat, true, 2f);
                Cube(vB, "Bridge_S", new Vector3(0f, 3.5f, -5.0f), new Vector3(18.8f, 0.6f, 3.6f), mats.Plat, true, 2f);
                Cube(vB, "Bridge_N", new Vector3(0f, 3.5f, 7.0f), new Vector3(18.8f, 0.6f, 3.6f), mats.Plat, true, 2f);
                BuildRamp(vB, "Ramp_W", new Vector3(-12.4f, 0f, -14.5f), new Vector3(-12.4f, 3.8f, -8.0f), 4.5f, mats.Plat);
                BuildRamp(vB, "Ramp_E", new Vector3(12.4f, 0f, -14.5f), new Vector3(12.4f, 3.8f, -8.0f), 4.5f, mats.Plat);
                AddJumpPad(vB, "JumpPad_SW", new Vector3(-6.5f, 0f, -12.0f), 0f, new Vector3(0f, 15.5f, 6.0f), mats);
                AddJumpPad(vB, "JumpPad_SE", new Vector3(6.5f, 0f, -12.0f), 0f, new Vector3(0f, 15.5f, 6.0f), mats);
                AddJumpPad(vB, "JumpPad_NW", new Vector3(-6.5f, 0f, 12.5f), 180f, new Vector3(0f, 15.5f, 5.5f), mats);
                AddJumpPad(vB, "JumpPad_NE", new Vector3(6.5f, 0f, 12.5f), 180f, new Vector3(0f, 15.5f, 5.5f), mats);
                AddHookAnchor(vB, "HookAnchor_Center", new Vector3(0f, 8.2f, 1.0f), ceilBottom, mats);
                AddHookAnchor(vB, "HookAnchor_W", new Vector3(-7.5f, 8.2f, 1.0f), ceilBottom, mats);
                AddHookAnchor(vB, "HookAnchor_E", new Vector3(7.5f, 8.2f, 1.0f), ceilBottom, mats);

                // Variant C: Katedral Haçı
                Transform vC = Child(variantsRoot, "Variant_C");
                Cube(vC, "Cross_NS", new Vector3(0f, 1.5f, 0f), new Vector3(6.4f, 3.0f, 16.0f), mats.Plat, true, 2f);
                Cube(vC, "Cross_WE", new Vector3(0f, 1.5f, 0f), new Vector3(18.0f, 3.0f, 6.4f), mats.Plat, true, 2f);
                BuildRamp(vC, "Ramp_S", new Vector3(0f, 0f, -12.2f), new Vector3(0f, 3.0f, -8.0f), 4.0f, mats.Plat);
                BuildRamp(vC, "Ramp_N", new Vector3(0f, 0f, 12.2f), new Vector3(0f, 3.0f, 8.0f), 4.0f, mats.Plat);
                BuildRamp(vC, "Ramp_W", new Vector3(-13.2f, 0f, 0f), new Vector3(-9.0f, 3.0f, 0f), 4.0f, mats.Plat);
                BuildRamp(vC, "Ramp_E", new Vector3(13.2f, 0f, 0f), new Vector3(9.0f, 3.0f, 0f), 4.0f, mats.Plat);
                AddJumpPad(vC, "JumpPad_SW", new Vector3(-11.5f, 0f, -9.5f), 45f, new Vector3(0f, 14.5f, 6.5f), mats);
                AddJumpPad(vC, "JumpPad_SE", new Vector3(11.5f, 0f, -9.5f), -45f, new Vector3(0f, 14.5f, 6.5f), mats);
                AddJumpPad(vC, "JumpPad_NW", new Vector3(-11.5f, 0f, 9.5f), 135f, new Vector3(0f, 14.5f, 6.5f), mats);
                AddJumpPad(vC, "JumpPad_NE", new Vector3(11.5f, 0f, 9.5f), -135f, new Vector3(0f, 14.5f, 6.5f), mats);
                AddHookAnchor(vC, "HookAnchor_W", new Vector3(-7f, 8.2f, 0f), ceilBottom, mats);
                AddHookAnchor(vC, "HookAnchor_E", new Vector3(7f, 8.2f, 0f), ceilBottom, mats);

                interiorVariant.Configure(new[] { vA.gameObject, vB.gameObject, vC.gameObject });
                vB.gameObject.SetActive(false);
                vC.gameObject.SetActive(false);

                Transform lighting = Child(visual, "Lighting");
                AddTorch(lighting, new Vector3(-9.5f, 4.2f, -17.4f), 0f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(9.5f, 4.2f, -17.4f), 0f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(-9.5f, 4.2f, 17.4f), 180f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(9.5f, 4.2f, 17.4f), 180f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(-15.4f, 4.2f, -10f), 90f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(15.4f, 4.2f, -10f), -90f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(-15.4f, 6.2f, 0f), 90f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(15.4f, 6.2f, 0f), -90f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(-15.4f, 6.6f, 10f), 90f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(15.4f, 6.6f, 10f), -90f, TorchStyle.Normal, mats);
                AddChandelier(lighting, new Vector3(0f, 8.2f, -7f), ceilBottom, 1.4f, 36f, 140f, TorchStyle.Normal, mats);
                AddChandelier(lighting, new Vector3(0f, 8.2f, 7f), ceilBottom, 1.4f, 36f, 140f, TorchStyle.Normal, mats);

                AddSocket(sockets, "Socket_Entry", new Vector3(0f, 0f, -18f), TowerDir.South, TowerSocketRole.Entry);
                AddSocket(sockets, "Socket_MainExit", new Vector3(0f, 0f, 18f), TowerDir.North, TowerSocketRole.MainExit);

                Transform cardAltar = Child(anchors, "CardAltarAnchor");
                cardAltar.localPosition = new Vector3(0f, 0f, 14.2f);

                SpawnPointDef[] spawns =
                {
                    new SpawnPointDef(new Vector3(-6.5f, 0.05f, -15.5f), true, false),
                    new SpawnPointDef(new Vector3(6.5f, 0.05f, -15.5f), true, false),
                    new SpawnPointDef(new Vector3(-6.5f, 0.05f, 15.5f), true, false),
                    new SpawnPointDef(new Vector3(6.5f, 0.05f, 15.5f), true, false),
                    new SpawnPointDef(new Vector3(-6.0f, 0.05f, -11.5f), true, false),
                    new SpawnPointDef(new Vector3(6.0f, 0.05f, -11.5f), true, false),
                    new SpawnPointDef(new Vector3(-6.0f, 0.05f, 11.5f), true, false),
                    new SpawnPointDef(new Vector3(6.0f, 0.05f, 11.5f), true, false),
                    new SpawnPointDef(new Vector3(-6.0f, 0.05f, -5.0f), true, false),
                    new SpawnPointDef(new Vector3(6.0f, 0.05f, -5.0f), true, false),
                    new SpawnPointDef(new Vector3(-6.0f, 0.05f, 5.0f), true, false),
                    new SpawnPointDef(new Vector3(6.0f, 0.05f, 5.0f), true, false),
                    new SpawnPointDef(new Vector3(-8.5f, 7.8f, -10f), false, true),
                    new SpawnPointDef(new Vector3(8.5f, 7.8f, -10f), false, true),
                    new SpawnPointDef(new Vector3(-8.5f, 7.8f, 10f), false, true),
                    new SpawnPointDef(new Vector3(8.5f, 7.8f, 10f), false, true)
                };

                Transform gates = Child(root.transform, "Gates");
                GameObject[] barriers =
                {
                    CreateBarrierGate(gates, "Gate_Entry", new Vector3(0f, DoorHeight * 0.5f, -17.7f), true, mats.Gate),
                    CreateBarrierGate(gates, "Gate_Exit", new Vector3(0f, DoorHeight * 0.5f, 17.7f), true, mats.Gate)
                };

                Transform checkpoint = Child(anchors, "RetryCheckpoint");
                checkpoint.localPosition = new Vector3(0f, 0.1f, -14f);

                Cube(visual, "SecretPerch_W", new Vector3(-13.4f, 2.0f, 5.5f), new Vector3(4.0f, 4.0f, 4.0f), mats.Plat, true, 2f);
                Cube(visual, "SecretPerch_E", new Vector3(13.4f, 2.0f, 5.5f), new Vector3(4.0f, 4.0f, 4.0f), mats.Plat, true, 2f);
                Transform[] secretCaches =
                {
                    CreateAnchor(anchors, "SecretCacheAnchor_0", new Vector3(-13.4f, 4.0f, 5.5f)),
                    CreateAnchor(anchors, "SecretCacheAnchor_1", new Vector3(13.4f, 4.0f, 5.5f))
                };

                ConfigureCombatArena(root, module, "Arena: Ossuary Bridge", w, h, d,
                    spawns, barriers, checkpoint, cardAltar, "WaveSet_Gauntlet_R3_Ossuary");

                module.ConfigureMetadata(id, TowerModuleKind.Arena,
                    new Bounds(new Vector3(0f, h * 0.5f, 0f), new Vector3(w, h, d)), 1f, 0);
                module.ConfigureAnchors(null, null, null, cardAltar);
                module.ConfigureRelicAnchors(null, null, secretCaches);
                module.RefreshSocketsFromChildren();

                return SavePrefab(root, path);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static GameObject BuildSidePurificationShrine(bool overwrite, Scene preview, in TowerMaterials mats)
        {
            const string id = "Side_PurificationShrine";
            const string path = PrefabRoot + "/SideRooms/" + id + ".prefab";
            if (!overwrite && TryLoadExisting(path, out GameObject existing)) return existing;

            const float w = 14f, h = 7f, d = 14f;
            GameObject root = CreateRoot(id, preview);
            try
            {
                TowerModule module = root.AddComponent<TowerModule>();
                Transform visual = Child(root.transform, "Visual");
                Transform sockets = Child(root.transform, "Sockets");
                Transform anchors = Child(root.transform, "Anchors");

                BuildShell(visual, w, h, d, mats, new[] { new WallOpening('S', 0f) });
                BuildDoorFrame(visual, 'S', 0f, 0f, w, d, mats.Trim);

                BuildPillar(visual, "Pillar_NW", -4.5f, 4.5f, h - SlabThickness, 1.0f, mats.Pillar, true);
                BuildPillar(visual, "Pillar_NE", 4.5f, 4.5f, h - SlabThickness, 1.0f, mats.Pillar, true);
                BuildPillar(visual, "Pillar_SW", -4.5f, -4.5f, h - SlabThickness, 1.0f, mats.Pillar, true);
                BuildPillar(visual, "Pillar_SE", 4.5f, -4.5f, h - SlabThickness, 1.0f, mats.Pillar, true);
                Cube(visual, "SanctuaryBorder_L", new Vector3(-2.1f, 0.06f, 2f), new Vector3(0.25f, 0.12f, 4.4f), mats.Plat, false, 2f);
                Cube(visual, "SanctuaryBorder_R", new Vector3(2.1f, 0.06f, 2f), new Vector3(0.25f, 0.12f, 4.4f), mats.Plat, false, 2f);

                Transform lighting = Child(visual, "Lighting");
                AddTorch(lighting, new Vector3(-6.4f, 2.8f, 0f), 90f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(6.4f, 2.8f, 0f), -90f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(-3.5f, 2.8f, 6.4f), 180f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(3.5f, 2.8f, 6.4f), 180f, TorchStyle.Normal, mats);
                AddChandelier(lighting, new Vector3(0f, 4.9f, 0f), h - SlabThickness, 0.9f, 20f, 55f, TorchStyle.Normal, mats);

                AddSocket(sockets, "Socket_Entry", new Vector3(0f, 0f, -7f), TowerDir.South, TowerSocketRole.Entry);

                Transform shrineAnchor = Child(anchors, "PurificationShrineAnchor");
                shrineAnchor.localPosition = new Vector3(0f, 0f, 2f);

                module.ConfigureMetadata(id, TowerModuleKind.SideShrine,
                    new Bounds(new Vector3(0f, h * 0.5f, 0f), new Vector3(w, h, d)), 1f, 1);
                module.ConfigureAnchors(null, null, shrineAnchor, null);
                module.RefreshSocketsFromChildren();

                return SavePrefab(root, path);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static GameObject BuildSideArmory(bool overwrite, Scene preview, in TowerMaterials mats)
        {
            const string id = "Side_Armory";
            const string path = PrefabRoot + "/SideRooms/" + id + ".prefab";
            if (!overwrite && TryLoadExisting(path, out GameObject existing)) return existing;

            const float w = 12f, h = 6f, d = 12f;
            GameObject root = CreateRoot(id, preview);
            try
            {
                TowerModule module = root.AddComponent<TowerModule>();
                Transform visual = Child(root.transform, "Visual");
                Transform sockets = Child(root.transform, "Sockets");
                Transform anchors = Child(root.transform, "Anchors");

                BuildShell(visual, w, h, d, mats, new[] { new WallOpening('S', 0f) });
                BuildDoorFrame(visual, 'S', 0f, 0f, w, d, mats.Trim);

                Vector3[] plinthPositions =
                {
                    new Vector3(-2.4f, 0f, 0.5f),
                    new Vector3(2.4f, 0f, 0.5f),
                    new Vector3(0f, 0f, 2.8f)
                };
                AmmoType[] ammoTypes = { AmmoType.Shells, AmmoType.Bolts, AmmoType.Shells };
                int[] ammoAmounts = { 8, 16, 6 };

                for (int i = 0; i < plinthPositions.Length; i++)
                {
                    Vector3 p = plinthPositions[i];
                    Cube(visual, "ArmoryPlinth_" + i, p + Vector3.up * 0.35f, new Vector3(1.1f, 0.7f, 1.1f), mats.Plat, true, 2f);
                    bool bolts = ammoTypes[i] == AmmoType.Bolts;
                    GameObject pickup = Cube(anchors, "AmmoPickup_" + ammoTypes[i] + "_" + i,
                        p + Vector3.up * 0.9f,
                        bolts ? new Vector3(0.20f, 0.18f, 0.45f) : new Vector3(0.28f, 0.22f, 0.38f),
                        mats.Plat, true, 1f);
                    pickup.layer = GameLayers.Pickup;
                    pickup.GetComponent<BoxCollider>().isTrigger = true;
                    AmmoPickup ammo = pickup.AddComponent<AmmoPickup>();
                    SerializedObject so = new SerializedObject(ammo);
                    so.FindProperty("ammoType").enumValueIndex = (int)ammoTypes[i];
                    so.FindProperty("ammoAmount").intValue = ammoAmounts[i];
                    so.FindProperty("lifetime").floatValue = 0f;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }

                Cube(visual, "LockedReliquaryDais", new Vector3(0f, 0.12f, 4.15f), new Vector3(2.6f, 0.24f, 1.8f), mats.Plat, true, 2f);
                Transform pedestalAnchor = CreateAnchor(anchors, "RelicPedestalAnchor", new Vector3(0f, 0f, -1.2f));
                Transform lockedAnchor = CreateAnchor(anchors, "LockedReliquaryAnchor", new Vector3(0f, 0.24f, 4.0f));

                Transform lighting = Child(visual, "Lighting");
                AddTorch(lighting, new Vector3(-5.4f, 2.7f, 0f), 90f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(5.4f, 2.7f, 0f), -90f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(0f, 2.7f, 5.4f), 180f, TorchStyle.Normal, mats);
                AddChandelier(lighting, new Vector3(0f, 4.3f, 0f), h - SlabThickness, 0.8f, 18f, 45f, TorchStyle.Normal, mats);

                AddSocket(sockets, "Socket_Entry", new Vector3(0f, 0f, -6f), TowerDir.South, TowerSocketRole.Entry);

                module.ConfigureMetadata(id, TowerModuleKind.SideArmory,
                    new Bounds(new Vector3(0f, h * 0.5f, 0f), new Vector3(w, h, d)), 1f, 0);
                module.ConfigureRelicAnchors(pedestalAnchor, lockedAnchor, null);
                module.RefreshSocketsFromChildren();

                return SavePrefab(root, path);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static GameObject BuildSideBonusArena(bool overwrite, Scene preview, in TowerMaterials mats)
        {
            const string id = "Side_BonusArena";
            const string path = PrefabRoot + "/SideRooms/" + id + ".prefab";
            if (!overwrite && TryLoadExisting(path, out GameObject existing)) return existing;

            const float w = 22f, h = 8f, d = 22f;
            GameObject root = CreateRoot(id, preview);
            try
            {
                TowerModule module = root.AddComponent<TowerModule>();
                TowerInteriorVariant interiorVariant = root.AddComponent<TowerInteriorVariant>();
                Transform visual = Child(root.transform, "Visual");
                Transform sockets = Child(root.transform, "Sockets");
                Transform anchors = Child(root.transform, "Anchors");

                BuildShell(visual, w, h, d, mats, new[] { new WallOpening('S', 0f) });
                BuildDoorFrame(visual, 'S', 0f, 0f, w, d, mats.Trim);

                float ceilBottom = h - SlabThickness;
                Transform variantsRoot = Child(visual, "Variants");

                // Variant A: Dört Sütun
                Transform vA = Child(variantsRoot, "Variant_A");
                BuildPillar(vA, "Pillar_NW", -5f, 4.5f, ceilBottom, 1.5f, mats.Pillar, true);
                BuildPillar(vA, "Pillar_NE", 5f, 4.5f, ceilBottom, 1.5f, mats.Pillar, true);
                BuildPillar(vA, "Pillar_SW", -5f, -4.5f, ceilBottom, 1.5f, mats.Pillar, true);
                BuildPillar(vA, "Pillar_SE", 5f, -4.5f, ceilBottom, 1.5f, mats.Pillar, true);
                Cube(vA, "CentralAltarCover", new Vector3(0f, 0.45f, 0f), new Vector3(3.2f, 0.9f, 2.4f), mats.Plat, true, 2f);
                AddJumpPad(vA, "JumpPad_SW", new Vector3(-7.5f, 0f, -5.0f), 45f, new Vector3(0f, 13.5f, 6.5f), mats);
                AddJumpPad(vA, "JumpPad_SE", new Vector3(7.5f, 0f, -5.0f), -45f, new Vector3(0f, 13.5f, 6.5f), mats);
                AddHookAnchor(vA, "HookAnchor_Center", new Vector3(0f, 5.5f, 0f), ceilBottom, mats);

                // Variant B: Merkez Kule
                Transform vB = Child(variantsRoot, "Variant_B");
                Cube(vB, "CentralTower", new Vector3(0f, 1.1f, 0f), new Vector3(6f, 2.2f, 6f), mats.Plat, true, 2f);
                BuildRamp(vB, "Ramp_S", new Vector3(0f, 0f, -6.0f), new Vector3(0f, 2.2f, -3.0f), 2.8f, mats.Plat);
                BuildRamp(vB, "Ramp_N", new Vector3(0f, 0f, 6.0f), new Vector3(0f, 2.2f, 3.0f), 2.8f, mats.Plat);
                AddJumpPad(vB, "JumpPad_W", new Vector3(-7.2f, 0f, 0f), 90f, new Vector3(0f, 12.5f, 6.5f), mats);
                AddJumpPad(vB, "JumpPad_E", new Vector3(7.2f, 0f, 0f), -90f, new Vector3(0f, 12.5f, 6.5f), mats);
                AddHookAnchor(vB, "HookAnchor_W", new Vector3(-5f, 5.6f, 0f), ceilBottom, mats);
                AddHookAnchor(vB, "HookAnchor_E", new Vector3(5f, 5.6f, 0f), ceilBottom, mats);

                // Variant C: Siper Meydanı
                Transform vC = Child(variantsRoot, "Variant_C");
                GameObject bSW = Cube(vC, "Bunker_SW", new Vector3(-4.2f, 0.7f, -3.2f), new Vector3(4.4f, 1.4f, 0.9f), mats.Plat, true, 2f);
                bSW.transform.localRotation = Quaternion.Euler(0f, 25f, 0f);
                GameObject bSE = Cube(vC, "Bunker_SE", new Vector3(4.2f, 0.7f, -3.2f), new Vector3(4.4f, 1.4f, 0.9f), mats.Plat, true, 2f);
                bSE.transform.localRotation = Quaternion.Euler(0f, -25f, 0f);
                GameObject bNW = Cube(vC, "Bunker_NW", new Vector3(-4.2f, 0.7f, 3.2f), new Vector3(4.4f, 1.4f, 0.9f), mats.Plat, true, 2f);
                bNW.transform.localRotation = Quaternion.Euler(0f, -25f, 0f);
                GameObject bNE = Cube(vC, "Bunker_NE", new Vector3(4.2f, 0.7f, 3.2f), new Vector3(4.4f, 1.4f, 0.9f), mats.Plat, true, 2f);
                bNE.transform.localRotation = Quaternion.Euler(0f, 25f, 0f);
                Cube(vC, "CenterPlinth", new Vector3(0f, 0.45f, 0f), new Vector3(1.8f, 0.9f, 1.8f), mats.Plat, true, 2f);
                AddJumpPad(vC, "JumpPad_CornerSW", new Vector3(-7.8f, 0f, -7.8f), 45f, new Vector3(0f, 13.5f, 7f), mats);
                AddJumpPad(vC, "JumpPad_CornerSE", new Vector3(7.8f, 0f, -7.8f), -45f, new Vector3(0f, 13.5f, 7f), mats);
                AddHookAnchor(vC, "HookAnchor_Center", new Vector3(0f, 5.6f, 0f), ceilBottom, mats);

                interiorVariant.Configure(new[] { vA.gameObject, vB.gameObject, vC.gameObject });
                vB.gameObject.SetActive(false);
                vC.gameObject.SetActive(false);

                Transform lighting = Child(visual, "Lighting");
                AddTorch(lighting, new Vector3(-6.5f, 3.2f, -10.4f), 0f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(6.5f, 3.2f, -10.4f), 0f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(-6.5f, 3.2f, 10.4f), 180f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(6.5f, 3.2f, 10.4f), 180f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(-10.4f, 3.2f, -4.5f), 90f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(-10.4f, 3.2f, 4.5f), 90f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(10.4f, 3.2f, -4.5f), -90f, TorchStyle.Normal, mats);
                AddTorch(lighting, new Vector3(10.4f, 3.2f, 4.5f), -90f, TorchStyle.Normal, mats);
                AddChandelier(lighting, new Vector3(0f, 6.0f, -6.5f), ceilBottom, 1.0f, 24f, 60f, TorchStyle.Normal, mats);
                AddChandelier(lighting, new Vector3(0f, 6.0f, 6.5f), ceilBottom, 1.0f, 24f, 60f, TorchStyle.Normal, mats);

                AddSocket(sockets, "Socket_Entry", new Vector3(0f, 0f, -11f), TowerDir.South, TowerSocketRole.Entry);

                Transform cardAltar = Child(anchors, "CardAltarAnchor");
                cardAltar.localPosition = new Vector3(0f, 0f, 8.0f);

                SpawnPointDef[] spawns =
                {
                    new SpawnPointDef(new Vector3(-8.5f, 0.05f, -8.2f), true, false),
                    new SpawnPointDef(new Vector3(8.5f, 0.05f, -8.2f), true, false),
                    new SpawnPointDef(new Vector3(-8.5f, 0.05f, 0f), true, false),
                    new SpawnPointDef(new Vector3(8.5f, 0.05f, 0f), true, false),
                    new SpawnPointDef(new Vector3(-8.5f, 0.05f, 8.2f), true, false),
                    new SpawnPointDef(new Vector3(8.5f, 0.05f, 8.2f), true, false),
                    new SpawnPointDef(new Vector3(-3.8f, 0.05f, 8.5f), true, false),
                    new SpawnPointDef(new Vector3(3.8f, 0.05f, 8.5f), true, false),
                    new SpawnPointDef(new Vector3(-7.5f, 4.8f, 4.5f), false, true),
                    new SpawnPointDef(new Vector3(7.5f, 4.8f, 4.5f), false, true),
                    new SpawnPointDef(new Vector3(0f, 4.8f, -6.5f), false, true)
                };

                Transform gates = Child(root.transform, "Gates");
                GameObject[] barriers =
                {
                    CreateBarrierGate(gates, "Gate_Entry", new Vector3(0f, DoorHeight * 0.5f, -10.7f), true, mats.Gate)
                };

                Transform checkpoint = Child(anchors, "RetryCheckpoint");
                checkpoint.localPosition = new Vector3(0f, 0.1f, -8.5f);

                ConfigureCombatArena(root, module, "Arena: Bonus Trial", w, h, d,
                    spawns, barriers, checkpoint, cardAltar, "WaveSet_Gauntlet_R1_Crypt");

                module.ConfigureMetadata(id, TowerModuleKind.SideBonusArena,
                    new Bounds(new Vector3(0f, h * 0.5f, 0f), new Vector3(w, h, d)), 1f, 1);
                module.ConfigureAnchors(null, null, null, cardAltar);
                module.RefreshSocketsFromChildren();

                return SavePrefab(root, path);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static GameObject BuildTransBossHall(bool overwrite, Scene preview, in TowerMaterials mats)
        {
            const string id = "Trans_BossHall";
            const string path = PrefabRoot + "/Boss/" + id + ".prefab";
            if (!overwrite && TryLoadExisting(path, out GameObject existing)) return existing;

            const float w = 10f, h = 7f, d = 18f;
            GameObject root = CreateRoot(id, preview);
            try
            {
                TowerModule module = root.AddComponent<TowerModule>();
                Transform visual = Child(root.transform, "Visual");
                Transform sockets = Child(root.transform, "Sockets");
                Transform anchors = Child(root.transform, "Anchors");

                BuildShell(visual, w, h, d, mats, new[]
                {
                    new WallOpening('S', 0f),
                    new WallOpening('N', 0f)
                });
                BuildDoorFrame(visual, 'S', 0f, 0f, w, d, mats.Trim);
                BuildDoorFrame(visual, 'N', 0f, 0f, w, d, mats.Trim);

                // Grand ceremonial pilasters.
                for (int i = -1; i <= 1; i++)
                {
                    float z = i * 5.2f;
                    Cube(visual, "Pilaster_W_" + i, new Vector3(-4.15f, (h - SlabThickness) * 0.5f, z), new Vector3(0.5f, h - SlabThickness, 0.7f), mats.Pillar, true, 2f);
                    Cube(visual, "Pilaster_E_" + i, new Vector3(4.15f, (h - SlabThickness) * 0.5f, z), new Vector3(0.5f, h - SlabThickness, 0.7f), mats.Pillar, true, 2f);
                }

                Transform lighting = Child(visual, "Lighting");
                AddTorch(lighting, new Vector3(-4.4f, 3.0f, -6f), 90f, TorchStyle.BossCorridor, mats);
                AddTorch(lighting, new Vector3(4.4f, 3.0f, -6f), -90f, TorchStyle.BossCorridor, mats);
                AddTorch(lighting, new Vector3(-4.4f, 3.0f, 0f), 90f, TorchStyle.BossCorridor, mats);
                AddTorch(lighting, new Vector3(4.4f, 3.0f, 0f), -90f, TorchStyle.BossCorridor, mats);
                AddTorch(lighting, new Vector3(-4.4f, 3.0f, 6f), 90f, TorchStyle.BossCorridor, mats);
                AddTorch(lighting, new Vector3(4.4f, 3.0f, 6f), -90f, TorchStyle.BossCorridor, mats);

                AddSocket(sockets, "Socket_Entry", new Vector3(0f, 0f, -9f), TowerDir.South, TowerSocketRole.Entry);
                AddSocket(sockets, "Socket_MainExit", new Vector3(0f, 0f, 9f), TowerDir.North, TowerSocketRole.MainExit);

                module.ConfigureMetadata(id, TowerModuleKind.BossTransition,
                    new Bounds(new Vector3(0f, h * 0.5f, 0f), new Vector3(w, h, d)), 1f, 0);
                module.RefreshSocketsFromChildren();

                return SavePrefab(root, path);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static GameObject BuildArenaBossJudge(bool overwrite, Scene preview, in TowerMaterials mats)
        {
            const string id = "Arena_Boss_Judge";
            const string path = PrefabRoot + "/Boss/" + id + ".prefab";
            if (!overwrite && TryLoadExisting(path, out GameObject existing)) return existing;

            const float w = 48f, h = 16f, d = 48f;
            GameObject root = CreateRoot(id, preview);
            try
            {
                TowerModule module = root.AddComponent<TowerModule>();
                Transform visual = Child(root.transform, "Visual");
                Transform sockets = Child(root.transform, "Sockets");
                Transform anchors = Child(root.transform, "Anchors");

                TowerMaterials bossMats = mats;
                bossMats.Floor = mats.BossFloor;
                BuildShell(visual, w, h, d, bossMats, new[] { new WallOpening('S', 0f) });
                BuildDoorFrame(visual, 'S', 0f, 0f, w, d, mats.Trim);

                // Two-tier altar dais + 6 massive gothic pillars.
                Cube(visual, "Dais_Tier1", new Vector3(0f, 0.2f, 10f), new Vector3(24f, 0.4f, 16f), mats.Plat, true, 2f);
                Cube(visual, "Dais_Tier2", new Vector3(0f, 0.6f, 12f), new Vector3(16f, 0.4f, 12f), mats.Plat, true, 2f);

                Transform lighting = Child(visual, "Lighting");
                for (int i = 0; i < 3; i++)
                {
                    float z = -14f + i * 14f;
                    BuildPillar(visual, "Pillar_L" + i, -17f, z, h - SlabThickness, 2.4f, mats.Pillar, true);
                    BuildPillar(visual, "Pillar_R" + i, 17f, z, h - SlabThickness, 2.4f, mats.Pillar, true);
                    AddTorch(lighting, new Vector3(-15.8f, 4.2f, z), 90f, TorchStyle.BossArena, mats);
                    AddTorch(lighting, new Vector3(15.8f, 4.2f, z), -90f, TorchStyle.BossArena, mats);
                }

                AddTorch(lighting, new Vector3(-15f, 5.5f, -23.4f), 0f, TorchStyle.BossArena, mats);
                AddTorch(lighting, new Vector3(-6f, 5.5f, -23.4f), 0f, TorchStyle.BossArena, mats);
                AddTorch(lighting, new Vector3(6f, 5.5f, -23.4f), 0f, TorchStyle.BossArena, mats);
                AddTorch(lighting, new Vector3(15f, 5.5f, -23.4f), 0f, TorchStyle.BossArena, mats);
                AddTorch(lighting, new Vector3(-15f, 5.5f, 23.4f), 180f, TorchStyle.BossArena, mats);
                AddTorch(lighting, new Vector3(-5f, 5.5f, 23.4f), 180f, TorchStyle.BossArena, mats);
                AddTorch(lighting, new Vector3(5f, 5.5f, 23.4f), 180f, TorchStyle.BossArena, mats);
                AddTorch(lighting, new Vector3(15f, 5.5f, 23.4f), 180f, TorchStyle.BossArena, mats);
                AddTorch(lighting, new Vector3(-23.4f, 5.5f, -14f), 90f, TorchStyle.BossArena, mats);
                AddTorch(lighting, new Vector3(-23.4f, 5.5f, 0f), 90f, TorchStyle.BossArena, mats);
                AddTorch(lighting, new Vector3(-23.4f, 5.5f, 14f), 90f, TorchStyle.BossArena, mats);
                AddTorch(lighting, new Vector3(23.4f, 5.5f, -14f), -90f, TorchStyle.BossArena, mats);
                AddTorch(lighting, new Vector3(23.4f, 5.5f, 0f), -90f, TorchStyle.BossArena, mats);
                AddTorch(lighting, new Vector3(23.4f, 5.5f, 14f), -90f, TorchStyle.BossArena, mats);
                AddChandelier(lighting, new Vector3(0f, 11.2f, -8f), h - SlabThickness, 2.2f, 48f, 220f, TorchStyle.BossArena, mats);
                AddChandelier(lighting, new Vector3(0f, 11.2f, 8f), h - SlabThickness, 2.2f, 48f, 220f, TorchStyle.BossArena, mats);

                AddSocket(sockets, "Socket_Entry", new Vector3(0f, 0f, -24f), TowerDir.South, TowerSocketRole.Entry);

                // BossEncounter + trigger inset 2m from walls.
                BoxCollider arenaTrigger = root.AddComponent<BoxCollider>();
                arenaTrigger.isTrigger = true;
                arenaTrigger.center = new Vector3(0f, h * 0.5f, 0f);
                arenaTrigger.size = new Vector3(w - 4f, h - SlabThickness, d - 4f);

                BossEncounter bossEncounter = root.AddComponent<BossEncounter>();

                Transform bossSpawnAnchor = Child(anchors, "Boss_SpawnAnchor");
                bossSpawnAnchor.localPosition = new Vector3(0f, 0.85f, 12f);
                bossSpawnAnchor.localRotation = Quaternion.Euler(0f, 180f, 0f);

                Transform checkpoint = Child(anchors, "RetryCheckpoint");
                checkpoint.localPosition = new Vector3(0f, 0.1f, -19f);

                Transform gates = Child(root.transform, "Gates");
                GameObject entryGate = CreateBarrierGate(gates, "Gate_Entry", new Vector3(0f, DoorHeight * 0.5f, -23.7f), true, mats.Gate);

                GameObject bossPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BossPrefabPath);
                JudgeBossAI bossAi = null;
                if (bossPrefab != null)
                {
                    GameObject bossInst = (GameObject)PrefabUtility.InstantiatePrefab(bossPrefab, preview);
                    if (bossInst != null)
                    {
                        bossInst.transform.SetParent(root.transform, false);
                        bossInst.transform.localPosition = bossSpawnAnchor.localPosition;
                        bossInst.transform.localRotation = bossSpawnAnchor.localRotation;
                        bossAi = bossInst.GetComponent<JudgeBossAI>();
                        if (bossAi != null)
                        {
                            SerializedObject bossSo = new SerializedObject(bossAi);
                            bossSo.FindProperty("groundReference").objectReferenceValue = checkpoint;
                            bossSo.ApplyModifiedPropertiesWithoutUndo();
                        }
                    }
                }

                GameObject cachePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(AmmoCachePrefabPath);
                var cacheList = new List<ArenaAmmoCache>(4);
                if (cachePrefab != null)
                {
                    Vector3[] cacheOffsets =
                    {
                        new Vector3(-13f, 0f, -18f),
                        new Vector3(13f, 0f, -18f),
                        new Vector3(-13f, 0f, 18f),
                        new Vector3(13f, 0f, 18f)
                    };
                    for (int i = 0; i < cacheOffsets.Length; i++)
                    {
                        GameObject cacheInst = (GameObject)PrefabUtility.InstantiatePrefab(cachePrefab, preview);
                        if (cacheInst == null) continue;
                        cacheInst.name = "Boss_AmmoCache_" + i;
                        cacheInst.transform.SetParent(anchors, false);
                        cacheInst.transform.localPosition = cacheOffsets[i];
                        cacheInst.transform.localRotation = Quaternion.identity;
                        ArenaAmmoCache cache = cacheInst.GetComponent<ArenaAmmoCache>();
                        if (cache != null) cacheList.Add(cache);
                    }
                }

                SerializedObject encSo = new SerializedObject(bossEncounter);
                encSo.FindProperty("boss").objectReferenceValue = bossAi;
                encSo.FindProperty("arenaTrigger").objectReferenceValue = arenaTrigger;
                encSo.FindProperty("retryCheckpoint").objectReferenceValue = checkpoint;
                encSo.FindProperty("bossSpawnAnchor").objectReferenceValue = bossSpawnAnchor;
                SetObjectReferences(encSo.FindProperty("barriers"), new Object[] { entryGate });
                SetObjectReferences(encSo.FindProperty("ammoCaches"), cacheList.ToArray());
                encSo.ApplyModifiedPropertiesWithoutUndo();

                module.ConfigureMetadata(id, TowerModuleKind.BossArena,
                    new Bounds(new Vector3(0f, h * 0.5f, 0f), new Vector3(w, h, d)), 1f, 0);
                module.RefreshSocketsFromChildren();

                return SavePrefab(root, path);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static GameObject BuildCapWall(bool overwrite, Scene preview, in TowerMaterials mats)
        {
            const string id = "Cap_Wall";
            const string path = PrefabRoot + "/Kit/" + id + ".prefab";
            if (!overwrite && TryLoadExisting(path, out GameObject existing)) return existing;

            const float w = DoorWidth, h = DoorHeight, d = WallThickness;
            GameObject root = CreateRoot(id, preview);
            try
            {
                TowerModule module = root.AddComponent<TowerModule>();
                Transform visual = Child(root.transform, "Visual");
                Transform sockets = Child(root.transform, "Sockets");
                Transform anchors = Child(root.transform, "Anchors");

                Cube(visual, "CapWallBody", new Vector3(0f, h * 0.5f, 0f), new Vector3(w, h, d), mats.Wall, true, 4f);
                // Recessed lintel/plinth inside the 6x5x0.6 envelope on the South (-Z) room-facing side.
                Cube(visual, "CapTrim_Top", new Vector3(0f, h - 0.175f, -0.26f), new Vector3(w - 0.4f, 0.35f, 0.08f), mats.Trim, false, 2f);
                Cube(visual, "CapTrim_Base", new Vector3(0f, 0.12f, -0.26f), new Vector3(w - 0.4f, 0.24f, 0.08f), mats.Trim, false, 2f);

                AddSocket(sockets, "Socket_Entry", new Vector3(0f, 0f, -d * 0.5f), TowerDir.South, TowerSocketRole.Entry);

                module.ConfigureMetadata(id, TowerModuleKind.WallCap,
                    new Bounds(new Vector3(0f, h * 0.5f, 0f), new Vector3(w, h, d)), 1f, 0);
                module.RefreshSocketsFromChildren();

                return SavePrefab(root, path);
            }
            finally { Object.DestroyImmediate(root); }
        }

        // ───────────────────────────── ENCOUNTER WIRING ─────────────────────────────

        private static void ConfigureCombatArena(
            GameObject root,
            TowerModule module,
            string displayName,
            float width,
            float height,
            float depth,
            SpawnPointDef[] spawnDefs,
            GameObject[] barriers,
            Transform checkpoint,
            Transform cardAltarAnchor,
            string preferredWaveSetName)
        {
            BoxCollider areaBox = root.AddComponent<BoxCollider>();
            areaBox.isTrigger = true;
            areaBox.center = new Vector3(0f, height * 0.5f, 0f);
            areaBox.size = new Vector3(width - 4f, height - SlabThickness, depth - 4f);

            EncounterArea area = root.AddComponent<EncounterArea>();
            WaveSpawnDirector director = root.AddComponent<WaveSpawnDirector>();
            TowerRoomCardAltarSpawner cardSpawner = root.AddComponent<TowerRoomCardAltarSpawner>();

            // Dedicated trigger child so EncounterTriggerVolume.disableAfterTrigger never disables the arena root.
            Transform triggerGo = Child(root.transform, "EncounterTrigger");
            triggerGo.localPosition = new Vector3(0f, height * 0.5f, 0f);
            BoxCollider triggerBox = triggerGo.gameObject.AddComponent<BoxCollider>();
            triggerBox.isTrigger = true;
            triggerBox.size = new Vector3(width - 4f, height - SlabThickness, depth - 4f);
            EncounterTriggerVolume triggerVol = triggerGo.gameObject.AddComponent<EncounterTriggerVolume>();
            SerializedObject trigSo = new SerializedObject(triggerVol);
            trigSo.FindProperty("waveDirector").objectReferenceValue = director;
            trigSo.FindProperty("disableAfterTrigger").boolValue = true;
            trigSo.ApplyModifiedPropertiesWithoutUndo();

            Transform spRoot = Child(root.transform, "SpawnPoints");
            var spList = new Object[spawnDefs.Length];
            for (int i = 0; i < spawnDefs.Length; i++)
            {
                SpawnPointDef def = spawnDefs[i];
                string spName = (def.AllowAir ? "Air_" : "Ground_") + (i + 1).ToString("D2");
                Transform spT = Child(spRoot, spName);
                spT.localPosition = def.Position;
                Vector3 look = new Vector3(-def.Position.x, 0f, -def.Position.z);
                if (look.sqrMagnitude > 0.01f) spT.localRotation = Quaternion.LookRotation(look);
                EncounterSpawnPoint sp = spT.gameObject.AddComponent<EncounterSpawnPoint>();
                sp.Configure(def.AllowGround, def.AllowAir, string.Empty, def.AllowAir ? 2.5f : 1.6f);
                spList[i] = sp;
            }

            SerializedObject areaSo = new SerializedObject(area);
            areaSo.FindProperty("waveDirector").objectReferenceValue = director;
            areaSo.FindProperty("autoDetectEnemiesInBounds").boolValue = false;
            areaSo.FindProperty("autoGenerateSpawnPointsIfEmpty").boolValue = false;
            areaSo.FindProperty("delayBeforeWaveStart").floatValue = 0.5f;
            areaSo.ApplyModifiedPropertiesWithoutUndo();

            WaveSet waveSet = LoadWaveSet(preferredWaveSetName);

            SerializedObject dirSo = new SerializedObject(director);
            dirSo.FindProperty("waveSet").objectReferenceValue = waveSet;
            dirSo.FindProperty("encounterArea").objectReferenceValue = area;
            dirSo.FindProperty("roomDisplayName").stringValue = displayName;
            dirSo.FindProperty("autoStartOnPlay").boolValue = false;
            dirSo.FindProperty("minSpawnDistance").floatValue = 6f;
            dirSo.FindProperty("maxSpawnDistance").floatValue = 60f;
            dirSo.FindProperty("retryCheckpoint").objectReferenceValue = checkpoint;
            SetObjectReferences(dirSo.FindProperty("arenaBarriers"), barriers);
            SetObjectReferences(dirSo.FindProperty("spawnPoints"), spList);
            dirSo.ApplyModifiedPropertiesWithoutUndo();

            CardCatalog cardCatalog = AssetDatabase.LoadAssetAtPath<CardCatalog>(CardCatalogPath);
            GameObject altarPrefabGo = AssetDatabase.LoadAssetAtPath<GameObject>(CardAltarPrefabPath);
            ArafCardAltar altarPrefab = altarPrefabGo != null ? altarPrefabGo.GetComponent<ArafCardAltar>() : null;
            cardSpawner.Configure(director, cardCatalog, altarPrefab, cardAltarAnchor);
        }

        private static WaveSet LoadWaveSet(string preferredName)
        {
            WaveSet preferred = AssetDatabase.LoadAssetAtPath<WaveSet>(WaveDir + "/" + preferredName + ".asset");
            if (preferred != null) return preferred;

            string[] guids = AssetDatabase.FindAssets("t:WaveSet", new[] { WaveDir });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                WaveSet found = AssetDatabase.LoadAssetAtPath<WaveSet>(path);
                if (found != null) return found;
            }
            return null;
        }

        private static GameObject CreateBarrierGate(Transform parent, string name, Vector3 localPos, bool alongX, Material gateMat)
        {
            Vector3 size = alongX
                ? new Vector3(DoorWidth + 0.2f, DoorHeight, 0.8f)
                : new Vector3(0.8f, DoorHeight, DoorWidth + 0.2f);
            GameObject gate = Cube(parent, name, localPos, size, gateMat, true, 2f);
            NavMeshModifier nav = gate.AddComponent<NavMeshModifier>();
            nav.ignoreFromBuild = true;
            return gate;
        }

        // ───────────────────────────── SHELL & GEOMETRY HELPERS ─────────────────────────────

        private static void BuildShell(Transform visual, float width, float height, float depth,
            in TowerMaterials mats, WallOpening[] openings)
        {
            Cube(visual, "Floor", new Vector3(0f, -SlabThickness * 0.5f, 0f),
                new Vector3(width, SlabThickness, depth), mats.Floor, true, 4f);
            Cube(visual, "Ceiling", new Vector3(0f, height - SlabThickness * 0.5f, 0f),
                new Vector3(width, SlabThickness, depth), mats.Ceil, true, 4f);

            float wallHeight = height - SlabThickness;
            float cornerX = width * 0.5f - WallThickness * 0.5f;
            float cornerZ = depth * 0.5f - WallThickness * 0.5f;
            Vector3 cornerSize = new Vector3(WallThickness, wallHeight, WallThickness);
            Cube(visual, "Corner_NW", new Vector3(-cornerX, wallHeight * 0.5f, cornerZ), cornerSize, mats.Wall, true, 4f);
            Cube(visual, "Corner_NE", new Vector3(cornerX, wallHeight * 0.5f, cornerZ), cornerSize, mats.Wall, true, 4f);
            Cube(visual, "Corner_SW", new Vector3(-cornerX, wallHeight * 0.5f, -cornerZ), cornerSize, mats.Wall, true, 4f);
            Cube(visual, "Corner_SE", new Vector3(cornerX, wallHeight * 0.5f, -cornerZ), cornerSize, mats.Wall, true, 4f);

            BuildWallSide(visual, 'N', width, wallHeight, depth, mats.Wall, openings);
            BuildWallSide(visual, 'S', width, wallHeight, depth, mats.Wall, openings);
            BuildWallSide(visual, 'E', width, wallHeight, depth, mats.Wall, openings);
            BuildWallSide(visual, 'W', width, wallHeight, depth, mats.Wall, openings);
        }

        private static void BuildWallSide(Transform visual, char side, float width, float wallHeight, float depth,
            Material wallMat, WallOpening[] openings)
        {
            bool alongX = side == 'N' || side == 'S';
            float spanLength = alongX ? width : depth;
            float spanMin = -spanLength * 0.5f + WallThickness;
            float spanMax = spanLength * 0.5f - WallThickness;
            if (spanMax <= spanMin) return;

            float wallCenterCoord = (alongX ? depth : width) * 0.5f - WallThickness * 0.5f;
            if (side == 'S' || side == 'W') wallCenterCoord = -wallCenterCoord;

            bool hasOpening = false;
            WallOpening opening = default;
            if (openings != null)
            {
                for (int i = 0; i < openings.Length; i++)
                {
                    if (openings[i].Side == side)
                    {
                        hasOpening = true;
                        opening = openings[i];
                        break;
                    }
                }
            }

            if (!hasOpening)
            {
                PlaceWallBox("Wall_" + side, spanMin, spanMax, 0f, wallHeight);
                return;
            }

            float openMin = Mathf.Max(spanMin, opening.CenterAlongWall - DoorWidth * 0.5f);
            float openMax = Mathf.Min(spanMax, opening.CenterAlongWall + DoorWidth * 0.5f);

            if (openMin > spanMin + 0.001f)
                PlaceWallBox("Wall_" + side + "_L", spanMin, openMin, 0f, wallHeight);
            if (openMax < spanMax - 0.001f)
                PlaceWallBox("Wall_" + side + "_R", openMax, spanMax, 0f, wallHeight);
            if (opening.BottomY > 0.001f)
                PlaceWallBox("Wall_" + side + "_Sill", openMin, openMax, 0f, opening.BottomY);
            if (opening.TopY < wallHeight - 0.001f)
                PlaceWallBox("Wall_" + side + "_Header", openMin, openMax, opening.TopY, wallHeight);

            void PlaceWallBox(string name, float a0, float a1, float y0, float y1)
            {
                float len = a1 - a0;
                float h = y1 - y0;
                if (len <= 0.001f || h <= 0.001f) return;
                float midA = (a0 + a1) * 0.5f;
                float midY = (y0 + y1) * 0.5f;
                Vector3 pos = alongX ? new Vector3(midA, midY, wallCenterCoord) : new Vector3(wallCenterCoord, midY, midA);
                Vector3 size = alongX ? new Vector3(len, h, WallThickness) : new Vector3(WallThickness, h, len);
                Cube(visual, name, pos, size, wallMat, true, 4f);
            }
        }

        private static void BuildDoorFrame(Transform visual, char side, float centerAlongWall, float floorY,
            float width, float depth, Material trimMat)
        {
            bool alongX = side == 'N' || side == 'S';
            float wallCenterCoord = (alongX ? depth : width) * 0.5f - WallThickness * 0.5f;
            if (side == 'S' || side == 'W') wallCenterCoord = -wallCenterCoord;

            Vector3 lintelPos = alongX
                ? new Vector3(centerAlongWall, floorY + DoorHeight - 0.175f, wallCenterCoord)
                : new Vector3(wallCenterCoord, floorY + DoorHeight - 0.175f, centerAlongWall);
            Vector3 lintelSize = alongX
                ? new Vector3(DoorWidth, 0.35f, WallThickness)
                : new Vector3(WallThickness, 0.35f, DoorWidth);
            Cube(visual, "DoorLintel_" + side, lintelPos, lintelSize, trimMat, false, 2f);
        }

        private static void BuildPillar(Transform parent, string name, float x, float z, float height, float size,
            Material mat, bool collider)
        {
            Cube(parent, name, new Vector3(x, height * 0.5f, z), new Vector3(size, height, size), mat, collider, 2f);
        }

        private static void BuildRamp(Transform parent, string name, Vector3 startBottom, Vector3 endTop,
            float width, Material mat)
        {
            Vector3 horiz = new Vector3(endTop.x - startBottom.x, 0f, endTop.z - startBottom.z);
            float run = horiz.magnitude;
            float rise = endTop.y - startBottom.y;
            if (run <= 0.001f) return;

            Vector3 dir = horiz / run;
            float len = Mathf.Sqrt(run * run + rise * rise);
            float angle = Mathf.Atan2(rise, run);
            Vector3 slopeForward = dir * Mathf.Cos(angle) + Vector3.up * Mathf.Sin(angle);
            Vector3 normal = -dir * Mathf.Sin(angle) + Vector3.up * Mathf.Cos(angle);
            Vector3 mid = (startBottom + endTop) * 0.5f;
            Vector3 center = mid - normal * (SlabThickness * 0.5f);

            GameObject ramp = Cube(parent, name, center, new Vector3(width, SlabThickness, len), mat, true, 2f);
            ramp.transform.localRotation = Quaternion.LookRotation(slopeForward, normal);
        }

        private static void AddSocket(Transform parent, string name, Vector3 localPos, TowerDir outwardDir, TowerSocketRole role)
        {
            Transform t = Child(parent, name);
            t.localPosition = localPos;
            t.localRotation = Quaternion.LookRotation(outwardDir.ToVector3());
            TowerDoorSocket socket = t.gameObject.AddComponent<TowerDoorSocket>();
            socket.Configure(role);
        }

        private static void AddTorch(Transform parent, Vector3 localPos, float yaw, TorchStyle style, in TowerMaterials mats)
        {
            string prefabPath = style == TorchStyle.Normal ? NormalTorchPrefabPath : RedTorchPrefabPath;
            GameObject torchPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);

            GameObject torchGo;
            if (torchPrefab != null)
            {
                torchGo = (GameObject)PrefabUtility.InstantiatePrefab(torchPrefab, parent.gameObject.scene);
                torchGo.name = "Torch_" + parent.childCount;
                torchGo.transform.SetParent(parent, false);
                torchGo.transform.localPosition = localPos;
                torchGo.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            }
            else
            {
                torchGo = CreateFallbackTorch(parent, localPos, yaw, style, mats);
            }

            if (style == TorchStyle.BossArena)
            {
                Transform lightT = torchGo.transform.Find("Torch_PointLight");
                if (lightT != null)
                {
                    Color bossColor = new Color(1f, 0.45f, 0.13f, 1f);
                    Color bossEmber = new Color(0.95f, 0.26f, 0.07f, 1f);
                    Light light = lightT.GetComponent<Light>();
                    if (light != null)
                    {
                        light.color = bossColor;
                        light.intensity = 10f;
                        light.range = 20f;
                        light.shadows = LightShadows.None;
                    }

                    GothicTorchFlicker flicker = lightT.GetComponent<GothicTorchFlicker>();
                    if (flicker != null)
                    {
                        ApplyFlickerProperties(flicker, 10f, 0.9f, bossColor, bossEmber, true, 3.5f);
                    }
                }
            }
        }

        private static GameObject CreateFallbackTorch(Transform parent, Vector3 localPos, float yaw, TorchStyle style, in TowerMaterials mats)
        {
            GameObject torchGo = new GameObject("Torch_" + parent.childCount);
            torchGo.transform.SetParent(parent, false);
            torchGo.transform.localPosition = localPos;
            torchGo.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            if (style != TorchStyle.Normal)
                torchGo.transform.localScale = Vector3.one * 1.6f;

            CreatePrimitivePart(PrimitiveType.Cube, "Bracket", torchGo.transform, new Vector3(0f, -0.10f, 0.20f), new Vector3(0.08f, 0.28f, 0.38f), mats.Iron);
            CreatePrimitivePart(PrimitiveType.Cylinder, "Cup", torchGo.transform, new Vector3(0f, 0.04f, 0.36f), new Vector3(0.20f, 0.10f, 0.20f), mats.Iron);
            CreatePrimitivePart(PrimitiveType.Sphere, "Flame", torchGo.transform, new Vector3(0f, 0.16f, 0.36f), new Vector3(0.15f, 0.20f, 0.15f), mats.Flame);

            GameObject lightGo = new GameObject("Torch_PointLight");
            lightGo.transform.SetParent(torchGo.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.22f, 0.38f);
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.shadows = LightShadows.None;

            Color flameCol;
            Color emberCol;
            float intensity;
            float range;
            float flickerAmp;

            switch (style)
            {
                case TorchStyle.BossArena:
                    flameCol = new Color(1f, 0.45f, 0.13f, 1f);
                    emberCol = new Color(0.95f, 0.26f, 0.07f, 1f);
                    intensity = 10f;
                    range = 20f;
                    flickerAmp = 0.9f;
                    break;
                case TorchStyle.BossCorridor:
                    flameCol = new Color(1f, 0.28f, 0.12f, 1f);
                    emberCol = new Color(0.8f, 0.12f, 0.05f, 1f);
                    intensity = 5.5f;
                    range = 20f;
                    flickerAmp = 0.9f;
                    break;
                default:
                    flameCol = new Color(1f, 0.55f, 0.18f, 1f);
                    emberCol = new Color(0.95f, 0.35f, 0.08f, 1f);
                    intensity = 10f;
                    range = 14f;
                    flickerAmp = 0.5f;
                    break;
            }

            light.color = flameCol;
            light.intensity = intensity;
            light.range = range;

            GothicTorchFlicker flicker = lightGo.AddComponent<GothicTorchFlicker>();
            ApplyFlickerProperties(flicker, intensity, flickerAmp, flameCol, emberCol, true, 3.5f);
            return torchGo;
        }

        private static void AddChandelier(Transform parent, Vector3 ringPos, float ceilingBottomY, float radius,
            float lightRange, float lightIntensity, TorchStyle style, in TowerMaterials mats)
        {
            GameObject chandelierGo = new GameObject("Chandelier_" + parent.childCount);
            chandelierGo.transform.SetParent(parent, false);
            chandelierGo.transform.localPosition = ringPos;

            float chainLen = Mathf.Max(0.1f, ceilingBottomY - ringPos.y);
            Cube(chandelierGo.transform, "Chain", new Vector3(0f, chainLen * 0.5f, 0f),
                new Vector3(0.10f, chainLen, 0.10f), mats.Iron, false, 2f);
            Cube(chandelierGo.transform, "CeilingMount", new Vector3(0f, chainLen - 0.07f, 0f),
                new Vector3(0.5f, 0.14f, 0.5f), mats.Iron, false, 2f);

            float rimSpan = radius * 2f + 0.12f;
            float sideSpan = Mathf.Max(0.1f, radius * 2f - 0.12f);
            Cube(chandelierGo.transform, "Rim_N", new Vector3(0f, 0f, radius), new Vector3(rimSpan, 0.16f, 0.12f), mats.Iron, false, 2f);
            Cube(chandelierGo.transform, "Rim_S", new Vector3(0f, 0f, -radius), new Vector3(rimSpan, 0.16f, 0.12f), mats.Iron, false, 2f);
            Cube(chandelierGo.transform, "Rim_E", new Vector3(radius, 0f, 0f), new Vector3(0.12f, 0.16f, sideSpan), mats.Iron, false, 2f);
            Cube(chandelierGo.transform, "Rim_W", new Vector3(-radius, 0f, 0f), new Vector3(0.12f, 0.16f, sideSpan), mats.Iron, false, 2f);

            float spokeLen = radius * 2f * 1.41421356f;
            GameObject spokeA = Cube(chandelierGo.transform, "Spoke_A", Vector3.zero, new Vector3(0.10f, 0.10f, spokeLen), mats.Iron, false, 2f);
            spokeA.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            GameObject spokeB = Cube(chandelierGo.transform, "Spoke_B", Vector3.zero, new Vector3(0.10f, 0.10f, spokeLen), mats.Iron, false, 2f);
            spokeB.transform.localRotation = Quaternion.Euler(0f, -45f, 0f);

            for (int i = 0; i < 4; i++)
            {
                float cx = (i & 1) == 0 ? -radius : radius;
                float cz = (i & 2) == 0 ? -radius : radius;
                CreatePrimitivePart(PrimitiveType.Cylinder, "CandleCup_" + i, chandelierGo.transform,
                    new Vector3(cx, 0.08f, cz), new Vector3(0.22f, 0.06f, 0.22f), mats.Iron);
                CreatePrimitivePart(PrimitiveType.Sphere, "Flame_" + i, chandelierGo.transform,
                    new Vector3(cx, 0.16f, cz), new Vector3(0.16f, 0.22f, 0.16f), mats.Flame);
            }

            bool isBossArena = style == TorchStyle.BossArena;
            Color col = isBossArena ? new Color(1f, 0.45f, 0.13f) : new Color(1f, 0.55f, 0.18f);
            Color emberCol = isBossArena ? new Color(0.95f, 0.26f, 0.07f) : new Color(0.95f, 0.35f, 0.08f);
            float flickerAmp = lightIntensity * (isBossArena ? 0.05f : 0.04f);

            GameObject lightGo = new GameObject("Chandelier_PointLight");
            lightGo.transform.SetParent(chandelierGo.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, -0.15f, 0f);
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.shadows = LightShadows.None;
            light.range = lightRange;
            light.intensity = lightIntensity;
            light.color = col;

            GothicTorchFlicker flicker = lightGo.AddComponent<GothicTorchFlicker>();
            ApplyFlickerProperties(flicker, lightIntensity, flickerAmp, col, emberCol, true, 4.5f, 7.5f);
        }

        private static void AddJumpPad(Transform parent, string name, Vector3 localPos, float yaw,
            Vector3 localLaunchVelocity, in TowerMaterials mats)
        {
            GameObject padGo = new GameObject(name);
            padGo.transform.SetParent(parent, false);
            padGo.transform.localPosition = localPos;
            padGo.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);

            Cube(padGo.transform, "PadBase", new Vector3(0f, 0.08f, 0f), new Vector3(1.8f, 0.16f, 1.8f), mats.Iron, false, 2f);
            Cube(padGo.transform, "RunePlate", new Vector3(0f, 0.09f, 0f), new Vector3(1.2f, 0.18f, 1.2f), mats.Flame, false, 2f);
            for (int i = 0; i < 4; i++)
            {
                float sx = (i & 1) == 0 ? -0.76f : 0.76f;
                float sz = (i & 2) == 0 ? -0.76f : 0.76f;
                Cube(padGo.transform, "Stud_" + i, new Vector3(sx, 0.16f, sz), new Vector3(0.24f, 0.12f, 0.24f), mats.Trim, false, 2f);
            }

            GameObject triggerGo = new GameObject("JumpPad_Trigger");
            int ignoreRaycast = LayerMask.NameToLayer("Ignore Raycast");
            triggerGo.layer = ignoreRaycast >= 0 ? ignoreRaycast : 2;
            triggerGo.transform.SetParent(padGo.transform, false);
            BoxCollider col = triggerGo.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(1.8f, 0.8f, 1.8f);
            col.center = new Vector3(0f, 0.4f, 0f);
            TowerJumpPad pad = triggerGo.AddComponent<TowerJumpPad>();
            pad.Configure(localLaunchVelocity, 0.35f);
        }

        private static void AddHookAnchor(Transform parent, string name, Vector3 localPos,
            float ceilingBottomY, in TowerMaterials mats)
        {
            GameObject anchorGo = new GameObject(name);
            anchorGo.transform.SetParent(parent, false);
            anchorGo.transform.localPosition = localPos;
            anchorGo.transform.localRotation = Quaternion.identity;

            float span = Mathf.Max(0.2f, ceilingBottomY - localPos.y);
            float chainBottom = Mathf.Min(0.50f, span * 0.5f);
            float chainHeight = Mathf.Max(0.1f, span - chainBottom);
            Cube(anchorGo.transform, "Chain", new Vector3(0f, chainBottom + chainHeight * 0.5f, 0f),
                new Vector3(0.10f, chainHeight, 0.10f), mats.Iron, false, 2f);
            Cube(anchorGo.transform, "CeilingMount", new Vector3(0f, span - 0.06f, 0f),
                new Vector3(0.40f, 0.12f, 0.40f), mats.Iron, false, 2f);

            Cube(anchorGo.transform, "Ring_Top", new Vector3(0f, 0.49f, 0f), new Vector3(1.1f, 0.12f, 0.14f), mats.Iron, false, 2f);
            Cube(anchorGo.transform, "Ring_Bottom", new Vector3(0f, -0.49f, 0f), new Vector3(1.1f, 0.12f, 0.14f), mats.Iron, false, 2f);
            Cube(anchorGo.transform, "Ring_Left", new Vector3(-0.49f, 0f, 0f), new Vector3(0.12f, 0.86f, 0.14f), mats.Iron, false, 2f);
            Cube(anchorGo.transform, "Ring_Right", new Vector3(0.49f, 0f, 0f), new Vector3(0.12f, 0.86f, 0.14f), mats.Iron, false, 2f);
            CreatePrimitivePart(PrimitiveType.Sphere, "CoreFlame", anchorGo.transform, Vector3.zero, Vector3.one * 0.38f, mats.Flame);

            GameObject hookPointGo = new GameObject("HookPoint");
            hookPointGo.layer = 0; // Default layer (included in GameLayers.PlayerAttackMask).
            hookPointGo.transform.SetParent(anchorGo.transform, false);
            hookPointGo.transform.localPosition = Vector3.zero;
            SphereCollider hookCol = hookPointGo.AddComponent<SphereCollider>();
            hookCol.radius = 0.85f;
            hookCol.isTrigger = false;

            TowerHookAnchor hookAnchor = anchorGo.AddComponent<TowerHookAnchor>();
            hookAnchor.Configure(hookPointGo.transform, requireWill: false);
        }

        private static void ApplyFlickerProperties(GothicTorchFlicker flicker, float baseIntensity, float flickerIntensity,
            Color flameColor, Color emberColor, bool enableEmbers, float emberRateOverTime, float flickerSpeed = 7.5f)
        {
            SerializedObject so = new SerializedObject(flicker);
            so.FindProperty("baseIntensity").floatValue = baseIntensity;
            so.FindProperty("flickerIntensity").floatValue = flickerIntensity;
            so.FindProperty("flickerSpeed").floatValue = flickerSpeed;
            so.FindProperty("flameColor").colorValue = flameColor;
            so.FindProperty("emberColor").colorValue = emberColor;
            so.FindProperty("enableEmbers").boolValue = enableEmbers;
            so.FindProperty("emberRateOverTime").floatValue = emberRateOverTime;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreatePrimitivePart(PrimitiveType type, string name, Transform parent,
            Vector3 localPos, Vector3 localScale, Material mat)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.name = name;
            Collider col = part.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPos;
            part.transform.localScale = localScale;
            MeshRenderer mr = part.GetComponent<MeshRenderer>();
            if (mr != null) mr.sharedMaterial = mat;
        }

        // ───────────────────────────── ASSET & PREFAB HELPERS ─────────────────────────────

        private static GameObject CreateRoot(string name, Scene preview)
        {
            GameObject root = new GameObject(name);
            SceneManager.MoveGameObjectToScene(root, preview);
            return root;
        }

        private static Transform Child(Transform parent, string name)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        private static Transform CreateAnchor(Transform parent, string name, Vector3 localPos)
        {
            Transform t = Child(parent, name);
            t.localPosition = localPos;
            return t;
        }

        private static GameObject Cube(Transform parent, string name, Vector3 localPos, Vector3 size, Material mat,
            bool collider, float tileMeters)
        {
            GameObject go = new GameObject(name);
            go.layer = 0; // Default layer (included in GameLayers.GroundMask).
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = Vector3.one;
            go.AddComponent<MeshFilter>().sharedMesh = BoxMesh(size, tileMeters);
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            if (collider) go.AddComponent<BoxCollider>().size = size;
            return go;
        }

        private static Mesh BoxMesh(Vector3 size, float tileMeters)
        {
            string meshName = FormattableString.Invariant($"TowerBox_{size.x:R}_{size.y:R}_{size.z:R}_Tile_{tileMeters:R}");
            string path = MeshRoot + "/" + meshName + ".asset";
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null) return existing;

            Vector3[] vertices = new Vector3[24];
            Vector3[] normals = new Vector3[24];
            Vector2[] uv = new Vector2[24];
            int[] triangles = new int[36];
            Vector3 half = size * 0.5f;
            Face(0, Vector3.forward * half.z, Vector3.right * size.x, Vector3.up * size.y);
            Face(1, Vector3.back * half.z, Vector3.left * size.x, Vector3.up * size.y);
            Face(2, Vector3.right * half.x, Vector3.back * size.z, Vector3.up * size.y);
            Face(3, Vector3.left * half.x, Vector3.forward * size.z, Vector3.up * size.y);
            Face(4, Vector3.up * half.y, Vector3.right * size.x, Vector3.back * size.z);
            Face(5, Vector3.down * half.y, Vector3.right * size.x, Vector3.forward * size.z);

            Mesh mesh = new Mesh { name = meshName, vertices = vertices, normals = normals, uv = uv, triangles = triangles };
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            EnsureFolder(MeshRoot);
            AssetDatabase.CreateAsset(mesh, path);
            AssetDatabase.SaveAssetIfDirty(mesh);
            return mesh;

            void Face(int face, Vector3 center, Vector3 horizontal, Vector3 vertical)
            {
                int v = face * 4;
                vertices[v] = center - horizontal * 0.5f - vertical * 0.5f;
                vertices[v + 1] = center + horizontal * 0.5f - vertical * 0.5f;
                vertices[v + 2] = center + horizontal * 0.5f + vertical * 0.5f;
                vertices[v + 3] = center - horizontal * 0.5f + vertical * 0.5f;
                Vector3 normal = Vector3.Cross(horizontal, vertical).normalized;
                for (int i = 0; i < 4; i++) normals[v + i] = normal;
                float halfU = (horizontal.magnitude / tileMeters) * 0.5f;
                float halfW = (vertical.magnitude / tileMeters) * 0.5f;
                uv[v] = new Vector2(-halfU, -halfW);
                uv[v + 1] = new Vector2(halfU, -halfW);
                uv[v + 2] = new Vector2(halfU, halfW);
                uv[v + 3] = new Vector2(-halfU, halfW);
                int t = face * 6;
                triangles[t] = v;
                triangles[t + 1] = v + 1;
                triangles[t + 2] = v + 2;
                triangles[t + 3] = v;
                triangles[t + 4] = v + 2;
                triangles[t + 5] = v + 3;
            }
        }

        private static TowerMaterials LoadMaterials()
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? lit;

            return new TowerMaterials
            {
                Floor = LoadOrFallback("Mat_L_Floor 1", "Mat_L_Floor", lit, new Color(0.22f, 0.21f, 0.20f)),
                Wall = LoadOrFallback("Mat_L_Wall 1", "Mat_L_Wall", lit, new Color(0.20f, 0.21f, 0.23f)),
                Ceil = LoadOrFallback("Mat_L_Ceil", null, lit, new Color(0.14f, 0.14f, 0.16f)),
                Plat = LoadOrFallback("Mat_L_Wall 3", "Mat_L_Plat", lit, new Color(0.24f, 0.23f, 0.22f)),
                Pillar = LoadOrFallback("Mat_L_Wall 2", "Mat_L_Trim", lit, new Color(0.16f, 0.15f, 0.17f)),
                Trim = LoadOrFallback("Mat_L_Trim", null, lit, new Color(0.16f, 0.15f, 0.17f)),
                BossFloor = LoadOrFallback("Mat_L_BossFloor", null, lit, new Color(0.16f, 0.11f, 0.13f)),
                Iron = LoadOrFallback("Mat_L_TorchIron", null, lit, new Color(0.08f, 0.08f, 0.09f)),
                Flame = LoadOrFallback("Mat_L_TorchFlame", null, unlit, new Color(1f, 0.55f, 0.12f), emissive: true),
                Gate = LoadOrFallback("Mat_ArenaGate", null, lit, new Color(0.55f, 0.06f, 0.06f))
            };
        }

        private static Material LoadOrFallback(string primaryName, string secondaryName, Shader fallbackShader, Color fallbackColor, bool emissive = false)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(LevelMaterialRoot + "/" + primaryName + ".mat");
            if (mat != null) return mat;

            if (!string.IsNullOrEmpty(secondaryName))
            {
                mat = AssetDatabase.LoadAssetAtPath<Material>(LevelMaterialRoot + "/" + secondaryName + ".mat");
                if (mat != null) return mat;
            }

            Material fallback = new Material(fallbackShader) { name = primaryName + "_Fallback" };
            if (fallback.HasProperty("_BaseColor")) fallback.SetColor("_BaseColor", fallbackColor);
            if (emissive)
            {
                fallback.EnableKeyword("_EMISSION");
                if (fallback.HasProperty("_EmissionColor")) fallback.SetColor("_EmissionColor", fallbackColor * 2f);
            }
            return fallback;
        }

        private static void EnsureCatalog(bool overwrite,
            TowerModule[] entrances, TowerModule[] flatTransitions, TowerModule[] climbTransitions,
            TowerModule[] arenas, TowerModule[] sideShrines, TowerModule[] sideArmories,
            TowerModule[] sideBonusArenas, TowerModule[] bossTransitions, TowerModule[] bossArenas,
            TowerModule[] wallCaps)
        {
            EnsureFolder("Assets/_Project/Data/Tower");
            TowerModuleCatalog catalog = AssetDatabase.LoadAssetAtPath<TowerModuleCatalog>(CatalogPath);
            bool created = catalog == null;
            if (created)
            {
                catalog = ScriptableObject.CreateInstance<TowerModuleCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }

            if (created || overwrite)
            {
                catalog.ConfigurePools(entrances, flatTransitions, climbTransitions, arenas,
                    sideShrines, sideArmories, sideBonusArenas, bossTransitions, bossArenas, wallCaps);
                EditorUtility.SetDirty(catalog);
                AssetDatabase.SaveAssetIfDirty(catalog);
            }
        }

        private static TowerModule Module(GameObject prefab)
        {
            if (prefab == null || !prefab.TryGetComponent(out TowerModule module))
                throw new InvalidOperationException("Prefab requires TowerModule: " + (prefab != null ? prefab.name : "null"));
            return module;
        }

        private static bool TryLoadExisting(string path, out GameObject existing)
        {
            existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            return existing != null;
        }

        private static GameObject SavePrefab(GameObject root, string path)
        {
            EnsureFolder(path.Substring(0, path.LastIndexOf('/')));
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path, out bool success);
            if (!success || prefab == null)
                throw new InvalidOperationException("Could not save Tower prefab: " + path);
            return prefab;
        }

        private static void SetObjectReferences(SerializedProperty property, Object[] references)
        {
            property.arraySize = references.Length;
            for (int i = 0; i < references.Length; i++)
                property.GetArrayElementAtIndex(i).objectReferenceValue = references[i];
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
