using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using RetroFPS.Combat;
using RetroFPS.Run.Cards;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RetroFPS.Run.Tower.Tests
{
    /// <summary>Validates all 15 Tower prefabs, catalog generation, non-destructive rebuilds and arena encounters.</summary>
    [TestFixture]
    public sealed class TowerPrefabBuilderTests
    {
        private const string PrefabRoot = "Assets/_Project/Prefabs/Tower/";
        private const string CatalogPath = "Assets/_Project/Data/Tower/TowerModuleCatalog_Default.asset";

        private static readonly string[] ExpectedPrefabPaths =
        {
            PrefabRoot + "Entrance/Entrance_Hall.prefab",
            PrefabRoot + "Transitions/Trans_Straight.prefab",
            PrefabRoot + "Transitions/Trans_TurnL.prefab",
            PrefabRoot + "Transitions/Trans_TurnR.prefab",
            PrefabRoot + "Transitions/Trans_ClimbRamp.prefab",
            PrefabRoot + "Transitions/Trans_ClimbSwitchback.prefab",
            PrefabRoot + "Arenas/Arena_Pit.prefab",
            PrefabRoot + "Arenas/Arena_Balcony.prefab",
            PrefabRoot + "Arenas/Arena_Bridge.prefab",
            PrefabRoot + "SideRooms/Side_PurificationShrine.prefab",
            PrefabRoot + "SideRooms/Side_Armory.prefab",
            PrefabRoot + "SideRooms/Side_BonusArena.prefab",
            PrefabRoot + "Boss/Trans_BossHall.prefab",
            PrefabRoot + "Boss/Arena_Boss_Judge.prefab",
            PrefabRoot + "Kit/Cap_Wall.prefab"
        };

        private static readonly string[] CombatArenaPaths =
        {
            PrefabRoot + "Arenas/Arena_Pit.prefab",
            PrefabRoot + "Arenas/Arena_Balcony.prefab",
            PrefabRoot + "Arenas/Arena_Bridge.prefab",
            PrefabRoot + "SideRooms/Side_BonusArena.prefab"
        };

        [OneTimeSetUp]
        public void EnsureBuiltIfMissing()
        {
            InvokeBuildAll(false);
        }

        private static void InvokeBuildAll(bool overwriteExisting)
        {
            Type builderType = Type.GetType("RetroFPS.Editor.TowerPrefabBuilder, RetroFPS.Editor");
            Assert.IsNotNull(builderType, "TowerPrefabBuilder type must exist in RetroFPS.Editor.");
            MethodInfo method = builderType.GetMethod("BuildAll", BindingFlags.Public | BindingFlags.Static);
            Assert.IsNotNull(method, "TowerPrefabBuilder.BuildAll(bool) method must exist.");
            method.Invoke(null, new object[] { overwriteExisting });
        }

        private static TowerModule LoadModule(string assetPath)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            Assert.IsNotNull(prefab, "Missing prefab: " + assetPath);
            TowerModule module = prefab.GetComponent<TowerModule>();
            Assert.IsNotNull(module, "Missing TowerModule on: " + assetPath);
            return module;
        }

        /// <summary>Verifies every module socket outward direction, rotation convention and climb elevation delta.</summary>
        [Test]
        public void Sockets_OutwardDirectionsAndElevationsMatchSpec()
        {
            for (int i = 0; i < ExpectedPrefabPaths.Length; i++)
            {
                TowerModule module = LoadModule(ExpectedPrefabPaths[i]);
                TowerModuleSpec spec = module.ToSpec(i);
                Assert.Greater(spec.Sockets.Length, 0, spec.ModuleId);

                for (int s = 0; s < module.Sockets.Length; s++)
                {
                    TowerDoorSocket socket = module.Sockets[s];
                    Assert.IsNotNull(socket, spec.ModuleId + " socket " + s);
                    TowerDir computed = socket.ComputeLocalOutwardDir(module.transform);
                    Assert.AreEqual(spec.Sockets[s].LocalOutwardDir, computed, spec.ModuleId + " socket " + s);

                    // Unity Quaternion.Euler(0, q * 90, 0) must rotate +Z clockwise in sync with TowerDirExtensions.
                    for (int q = 0; q < 4; q++)
                    {
                        Vector3 unityRotated = Quaternion.Euler(0f, q * 90f, 0f) * computed.ToVector3();
                        Vector3 dirRotated = computed.RotateCW(q).ToVector3();
                        Assert.Less(Vector3.Distance(unityRotated, dirRotated), 0.001f,
                            $"{spec.ModuleId} socket {s} quarterTurn {q}");
                    }
                }
            }

            TowerModuleSpec ramp = LoadModule(PrefabRoot + "Transitions/Trans_ClimbRamp.prefab").ToSpec();
            Assert.AreEqual(4f, ramp.ElevationDelta, 0.001f);
            Assert.AreEqual(new Vector3(0f, 4f, 10f), ramp.Sockets[ramp.MainExitSocketIndex].LocalPosition);

            TowerModuleSpec switchback = LoadModule(PrefabRoot + "Transitions/Trans_ClimbSwitchback.prefab").ToSpec();
            Assert.AreEqual(4f, switchback.ElevationDelta, 0.001f);
            Assert.AreEqual(new Vector3(8f, 4f, 0f), switchback.Sockets[switchback.MainExitSocketIndex].LocalPosition);
            Assert.AreEqual(TowerDir.East, switchback.Sockets[switchback.MainExitSocketIndex].LocalOutwardDir);

            TowerModuleSpec shrine = LoadModule(PrefabRoot + "SideRooms/Side_PurificationShrine.prefab").ToSpec();
            Assert.AreEqual(1, shrine.MaxPerFloor);

            TowerModuleSpec bonus = LoadModule(PrefabRoot + "SideRooms/Side_BonusArena.prefab").ToSpec();
            Assert.AreEqual(1, bonus.MaxPerFloor);
        }

        /// <summary>Verifies Missing Only build does not touch existing prefabs and catalog generates valid floors.</summary>
        [Test]
        public void BuildAllMissingOnly_DoesNotOverwriteAndCatalogGeneratesValidFloors()
        {
            var timestamps = new DateTime[ExpectedPrefabPaths.Length];
            for (int i = 0; i < ExpectedPrefabPaths.Length; i++)
            {
                string fullPath = Path.GetFullPath(ExpectedPrefabPaths[i]);
                Assert.IsTrue(File.Exists(fullPath), "Missing prefab file: " + ExpectedPrefabPaths[i]);
                timestamps[i] = File.GetLastWriteTimeUtc(fullPath);
            }

            InvokeBuildAll(false);

            for (int i = 0; i < ExpectedPrefabPaths.Length; i++)
            {
                string fullPath = Path.GetFullPath(ExpectedPrefabPaths[i]);
                Assert.AreEqual(timestamps[i], File.GetLastWriteTimeUtc(fullPath),
                    "BuildAll(false) overwrote existing prefab: " + ExpectedPrefabPaths[i]);
            }

            TowerModuleCatalog catalog = AssetDatabase.LoadAssetAtPath<TowerModuleCatalog>(CatalogPath);
            Assert.IsNotNull(catalog, "Missing catalog: " + CatalogPath);
            Assert.AreEqual(1, catalog.Entrances.Length);
            Assert.AreEqual(3, catalog.FlatTransitions.Length);
            Assert.AreEqual(2, catalog.ClimbTransitions.Length);
            Assert.AreEqual(3, catalog.Arenas.Length);
            Assert.AreEqual(1, catalog.SideShrines.Length);
            Assert.AreEqual(1, catalog.SideArmories.Length);
            Assert.AreEqual(1, catalog.SideBonusArenas.Length);
            Assert.AreEqual(1, catalog.BossTransitions.Length);
            Assert.AreEqual(1, catalog.BossArenas.Length);
            Assert.AreEqual(1, catalog.WallCaps.Length);

            TowerModuleSet moduleSet = catalog.BuildModuleSet();
            TowerGeneratorSettings settings = TowerGeneratorSettings.CreateDefault();
            for (int seed = 0; seed < 50; seed++)
            {
                TowerFloorLayout floor = TowerGenerator.Generate(
                    settings, moduleSet, TowerGenerator.DeriveFloorRng(seed, seed % 3), seed % 3, seed);
                Assert.IsNotNull(floor, "Failed to generate floor with real catalog at seed " + seed);
                Assert.IsTrue(floor.IsValid, "Invalid floor at seed " + seed);
                Assert.AreEqual(settings.ArenaCount, floor.ArenaCount);
                Assert.GreaterOrEqual(floor.ClimbTransitionCount, settings.MinClimbTransitions);

                foreach (TowerSocketConnection edge in floor.Connections)
                {
                    TowerPlacedModule parent = floor.GetModule(edge.FromModuleIndex);
                    TowerPlacedModule child = floor.GetModule(edge.ToModuleIndex);
                    Assert.Less(Vector3.Distance(
                        parent.GetSocketWorldPosition(edge.FromSocketIndex),
                        child.GetSocketWorldPosition(edge.ToSocketIndex)), 0.001f);
                    Assert.AreEqual(
                        parent.GetSocketWorldDir(edge.FromSocketIndex).Opposite(),
                        child.GetSocketWorldDir(edge.ToSocketIndex));
                }
            }
        }

        /// <summary>Verifies every combat arena is self-contained and passes EncounterValidator with zero errors.</summary>
        [Test]
        public void CombatArenas_PassEncounterValidatorWithZeroErrors()
        {
            Scene previous = SceneManager.GetActiveScene();
            string previousPath = previous.IsValid() ? previous.path : string.Empty;
            var issues = new List<ValidationIssue>();

            try
            {
                for (int i = 0; i < CombatArenaPaths.Length; i++)
                {
                    Scene testScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                    GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CombatArenaPaths[i]);
                    Assert.IsNotNull(prefab, CombatArenaPaths[i]);

                    GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, testScene);
                    Assert.IsNotNull(instance);
                    Physics.SyncTransforms();

                    TowerModule module = instance.GetComponent<TowerModule>();
                    EncounterArea area = instance.GetComponent<EncounterArea>();
                    WaveSpawnDirector director = instance.GetComponent<WaveSpawnDirector>();
                    EncounterTriggerVolume trigger = instance.GetComponentInChildren<EncounterTriggerVolume>(true);
                    TowerRoomCardAltarSpawner spawner = instance.GetComponent<TowerRoomCardAltarSpawner>();

                    Assert.IsNotNull(module, CombatArenaPaths[i]);
                    Assert.IsNotNull(area, CombatArenaPaths[i]);
                    Assert.IsNotNull(director, CombatArenaPaths[i]);
                    Assert.IsNotNull(trigger, CombatArenaPaths[i]);
                    Assert.IsNotNull(spawner, CombatArenaPaths[i]);
                    Assert.IsNotNull(module.CardAltarAnchor, CombatArenaPaths[i]);
                    Assert.AreSame(module.CardAltarAnchor, spawner.SpawnAnchor, CombatArenaPaths[i]);
                    Assert.GreaterOrEqual(director.PeekRoomSpawnPoints().Length, 8, CombatArenaPaths[i]);
                    Assert.IsNotNull(director.ArenaBarriers, CombatArenaPaths[i]);
                    Assert.GreaterOrEqual(director.ArenaBarriers.Length, 1, CombatArenaPaths[i]);

                    TowerInteriorVariant interiorVariant = instance.GetComponent<TowerInteriorVariant>();
                    Assert.IsNotNull(interiorVariant, CombatArenaPaths[i]);
                    Assert.AreEqual(3, interiorVariant.VariantCount, CombatArenaPaths[i]);
                    Assert.GreaterOrEqual(instance.GetComponentsInChildren<TowerJumpPad>(true).Length, 1, CombatArenaPaths[i]);
                    Assert.GreaterOrEqual(instance.GetComponentsInChildren<TowerHookAnchor>(true).Length, 1, CombatArenaPaths[i]);

                    for (int v = 0; v < interiorVariant.VariantCount; v++)
                    {
                        Assert.AreEqual(v, interiorVariant.SelectVariant(v), $"{CombatArenaPaths[i]} variant {v}");
                        Physics.SyncTransforms();

                        Assert.GreaterOrEqual(instance.GetComponentsInChildren<TowerJumpPad>(false).Length, 1,
                            $"{CombatArenaPaths[i]} variant {v} needs active TowerJumpPad");
                        Assert.GreaterOrEqual(instance.GetComponentsInChildren<TowerHookAnchor>(false).Length, 1,
                            $"{CombatArenaPaths[i]} variant {v} needs active TowerHookAnchor");

                        issues.Clear();
                        EncounterValidator.ValidateRoom(director, issues);
                        int errorCount = EncounterValidator.CountSeverity(issues, ValidationSeverity.Error);
                        if (errorCount > 0)
                        {
                            string details = string.Join("\n", issues.ConvertAll(issue => $"[{issue.Severity}] {issue.Message}"));
                            Assert.Fail($"{CombatArenaPaths[i]} (Variant {v}) had {errorCount} EncounterValidator errors:\n{details}");
                        }
                    }
                }
            }
            finally
            {
                if (!string.IsNullOrEmpty(previousPath))
                    EditorSceneManager.OpenScene(previousPath, OpenSceneMode.Single);
                else
                    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        /// <summary>Verifies Entrance, Shrine, Armory and Boss room anchors and BossEncounter wiring.</summary>
        [Test]
        public void SpecialRoomsAndBoss_HaveExpectedAnchorsAndWiring()
        {
            TowerModule entrance = LoadModule(PrefabRoot + "Entrance/Entrance_Hall.prefab");
            Assert.IsNotNull(entrance.PlayerSpawnAnchor);
            Assert.IsNotNull(entrance.KefaretAltarAnchor);

            TowerModule shrine = LoadModule(PrefabRoot + "SideRooms/Side_PurificationShrine.prefab");
            Assert.IsNotNull(shrine.PurificationShrineAnchor);

            TowerModule armory = LoadModule(PrefabRoot + "SideRooms/Side_Armory.prefab");
            Assert.GreaterOrEqual(armory.GetComponentsInChildren<AmmoPickup>(true).Length, 3);

            GameObject bossArenaPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabRoot + "Boss/Arena_Boss_Judge.prefab");
            Assert.IsNotNull(bossArenaPrefab);
            BossEncounter bossEncounter = bossArenaPrefab.GetComponent<BossEncounter>();
            Assert.IsNotNull(bossEncounter);

            SerializedObject encSo = new SerializedObject(bossEncounter);
            Assert.IsNotNull(encSo.FindProperty("arenaTrigger").objectReferenceValue);
            Assert.IsNotNull(encSo.FindProperty("retryCheckpoint").objectReferenceValue);
            Assert.IsNotNull(encSo.FindProperty("bossSpawnAnchor").objectReferenceValue);
            Assert.GreaterOrEqual(encSo.FindProperty("barriers").arraySize, 1);

            if (AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Enemies/Boss_Judge.prefab") != null)
                Assert.IsNotNull(encSo.FindProperty("boss").objectReferenceValue);
            if (AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Enemies/Judge_ArenaAmmoCache.prefab") != null)
                Assert.GreaterOrEqual(encSo.FindProperty("ammoCaches").arraySize, 4);
        }
    }
}
