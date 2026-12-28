using System;
using RetroFPS.Run.Relics;
using RetroFPS.Combat;
using RetroFPS.Combat.Navigation;
using RetroFPS.Run.Cards;
using UnityEngine;

namespace RetroFPS.Run.Tower
{
    /// <summary>Builds and activates the procedural Tower for each run floor.</summary>
    [DisallowMultipleComponent]
    public sealed class TowerDirector : MonoBehaviour
    {
        [SerializeField] private TowerModuleCatalog moduleCatalog;
        [SerializeField] private TowerGeneratorSettings settings = TowerGeneratorSettings.CreateDefault();
        [SerializeField] private Transform generatedRoot;
        [SerializeField] private RuntimeNavMeshBaker navMeshBaker;
        [SerializeField] private WaveSetPool waveSetPool;
        [SerializeField] private WaveSetPool bonusArenaWaveSetPool;
        [SerializeField] private CardCatalog cardCatalog;
        [SerializeField] private ArafCardAltar cardAltarPrefab;
        [SerializeField] private GameObject kefaretAltarPrefab;
        [SerializeField] private GameObject purificationShrinePrefab;
        [SerializeField] private GameObject relicPedestalPrefab;
        [SerializeField] private GameObject lockedReliquaryPrefab;
        [SerializeField] private GameObject cursedReliquaryPrefab;
        [SerializeField] private GameObject boneKeyPrefab;
        [SerializeField] private bool spawnKefaretAltarEveryFloor = false;
        [SerializeField] private bool buildOnStart = true;
        [SerializeField] private bool regenerateOnFloorContinue = true;
        [SerializeField] private bool logGeneration = true;

        /// <summary>Card definitions used by this tower's reward altars.</summary>
        public CardCatalog CardCatalog => cardCatalog;

        private TowerFloorLayout _currentLayout;
        private Transform _playerSpawn;

        /// <summary>Layout of the last successfully built floor.</summary>
        public TowerFloorLayout CurrentLayout => _currentLayout;
        /// <summary>Entrance spawn used for arrival and fallback respawns.</summary>
        public Transform CurrentPlayerSpawn => _playerSpawn;
        /// <summary>Dedicated parent of generated modules.</summary>
        public Transform GeneratedRoot => generatedRoot;
        /// <summary>Zero-based floor number, or -1 before generation.</summary>
        public int CurrentFloorIndex => _currentLayout?.FloorIndex ?? -1;
        /// <summary>Raised after navigation and player placement are complete.</summary>
        public event Action<TowerFloorLayout> OnFloorBuilt;

        private void OnEnable() => RefreshSubscription();

        private void RefreshSubscription()
        {
            RunEvents.OnFloorContinued -= HandleFloorContinued;
            if (regenerateOnFloorContinue && isActiveAndEnabled && Application.isPlaying)
                RunEvents.OnFloorContinued += HandleFloorContinued;
        }

        private void OnDisable() => RunEvents.OnFloorContinued -= HandleFloorContinued;
        private void HandleFloorContinued() => BuildFloorForCurrentRun();

        private void Start()
        {
            if (buildOnStart) BuildFloorForCurrentRun();
        }

        /// <summary>Wires scene dependencies and generation options before building.</summary>
        public void Configure(TowerModuleCatalog moduleCatalog, TowerGeneratorSettings settings = null,
            Transform generatedRoot = null, RuntimeNavMeshBaker navMeshBaker = null,
            WaveSetPool waveSetPool = null, WaveSetPool bonusArenaWaveSetPool = null,
            CardCatalog cardCatalog = null, ArafCardAltar cardAltarPrefab = null,
            GameObject kefaretAltarPrefab = null, GameObject purificationShrinePrefab = null,
            bool spawnKefaretAltarEveryFloor = false, bool buildOnStart = true,
            bool regenerateOnFloorContinue = true, bool logGeneration = true,
            GameObject relicPedestalPrefab = null, GameObject lockedReliquaryPrefab = null,
            GameObject cursedReliquaryPrefab = null, GameObject boneKeyPrefab = null)
        {
            this.moduleCatalog = moduleCatalog;
            this.settings = settings ?? TowerGeneratorSettings.CreateDefault();
            if (generatedRoot != null) this.generatedRoot = generatedRoot;
            this.navMeshBaker = navMeshBaker;
            this.waveSetPool = waveSetPool;
            this.bonusArenaWaveSetPool = bonusArenaWaveSetPool;
            this.cardCatalog = cardCatalog;
            this.cardAltarPrefab = cardAltarPrefab;
            this.kefaretAltarPrefab = kefaretAltarPrefab;
            this.purificationShrinePrefab = purificationShrinePrefab;
            this.spawnKefaretAltarEveryFloor = spawnKefaretAltarEveryFloor;
            this.buildOnStart = buildOnStart;
            this.regenerateOnFloorContinue = regenerateOnFloorContinue;
            this.logGeneration = logGeneration;
            this.relicPedestalPrefab = relicPedestalPrefab;
            this.lockedReliquaryPrefab = lockedReliquaryPrefab;
            this.cursedReliquaryPrefab = cursedReliquaryPrefab;
            this.boneKeyPrefab = boneKeyPrefab;
            RefreshSubscription();
        }

        /// <summary>Builds the active run floor or a standalone first floor.</summary>
        public bool BuildFloorForCurrentRun()
        {
            RunState run = RunEvents.CurrentRun;
            return BuildFloor(run?.Seed ?? Environment.TickCount, run?.FloorIndex ?? 0, run?.TowerOath ?? 0);
        }

        /// <summary>Replaces generated content with the specified seeded floor.</summary>
        public bool BuildFloor(int runSeed, int floorIndex) => BuildFloor(runSeed, floorIndex, runSeed);

        private bool BuildFloor(int runSeed, int floorIndex, int oath)
        {
            if (moduleCatalog == null || settings == null || (generatedRoot != null && transform.IsChildOf(generatedRoot)))
                return false;

            TowerModuleSet set = moduleCatalog.BuildModuleSet();
            if (set.Entrances.Length == 0 || set.Arenas.Length == 0 || set.BossArenas.Length == 0)
                return false;

            // Keep the playable floor intact if the search exhausts its budget.
            TowerFloorProfile profile = TowerFloorEscalation.GetProfile(floorIndex, settings.ArenaCount);
            var effective = TowerGeneratorSettings.CreateDefault();
            effective.Configure(profile.ArenaCount, settings.MinSideRooms, settings.MaxSideRooms,
                settings.SideBranchChance, settings.ClimbTransitionChance, settings.MinClimbTransitions,
                settings.AllowRepeatArenas, settings.OverlapTolerance, settings.MaxBacktrackRetries,
                settings.MaxLayoutAttempts);
            TowerFloorLayout layout = TowerGenerator.Generate(effective, set,
                TowerGenerator.DeriveFloorRng(runSeed, floorIndex), floorIndex, runSeed);
            if (layout == null) return false;

            if (generatedRoot == null)
            {
                generatedRoot = new GameObject("_GeneratedTower").transform;
                generatedRoot.SetParent(transform, false);
            }

            // Configure encounters before Awake selects prefab waves and prewarms pools.
            generatedRoot.gameObject.SetActive(false);
            for (int i = generatedRoot.childCount - 1; i >= 0; i--)
            {
                Transform old = generatedRoot.GetChild(i);
                old.gameObject.SetActive(false);
                old.SetParent(null, true);
                if (Application.isPlaying) Destroy(old.gameObject);
                else DestroyImmediate(old.gameObject);
            }

            _currentLayout = layout;
            _entranceModule = null;
            _tutorialEntranceGate = null;
            int floorEncounterSeed = unchecked(runSeed ^ (floorIndex * 7919));
            TowerOathFork pendingChoice = null;
            RunRandom variantRng = RunRandom.Derive(floorEncounterSeed, RunStream.Cosmetic);
            RunRandom modRng = RunRandom.Derive(floorEncounterSeed ^ 0x4D4F44, RunStream.Cosmetic);
            foreach (TowerPlacedModule placed in layout.Modules)
            {
                TowerModule prefab = moduleCatalog.ResolvePrefab(placed.Spec.Kind, placed.Spec.CatalogIndex);
                TowerModule module = Instantiate(prefab, placed.WorldPosition,
                    Quaternion.Euler(0f, placed.QuarterTurns * 90f, 0f), generatedRoot);
                if (module.TryGetComponent(out TowerInteriorVariant variant) && variant.VariantCount > 0)
                    variant.SelectVariant(variantRng.Range(0, variant.VariantCount));
                if (module.TryGetComponent(out TowerOathFork fork))
                {
                    fork.SetPair(oath, floorIndex);
                    pendingChoice = fork;
                }
                switch (placed.Spec.Kind)
                {
                    case TowerModuleKind.SideSecret:
                        GameObject vault = SpawnAt(lockedReliquaryPrefab, module.LockedReliquaryAnchor);
                        if (vault != null) vault.GetComponentInChildren<LockedReliquaryInteractable>(true)?.ConfigureSecret();
                        break;
                    case TowerModuleKind.Entrance:
                        _entranceModule = module;
                        _playerSpawn = module.PlayerSpawnAnchor != null ? module.PlayerSpawnAnchor : module.transform;
                        RunDirector run = FindAnyObjectByType<RunDirector>();
                        if (run != null) run.SetTowerFallbackRespawn(_playerSpawn);
                        if (floorIndex == 0 || spawnKefaretAltarEveryFloor)
                            SpawnAt(kefaretAltarPrefab, module.KefaretAltarAnchor);
                        break;
                    case TowerModuleKind.Arena:
                    case TowerModuleKind.SideBonusArena:
                        bool bonus = placed.Spec.Kind == TowerModuleKind.SideBonusArena;
                        if (bonus) MarkTrialBranch(layout, placed, module);
                        int stage = placed.CompletedArenas;
                        float progress = (stage - 1f) / Mathf.Max(1, profile.ArenaCount - 1);
                        float chance = bonus ? 1f : profile.ModifierChance * progress;
                        var rule = pendingChoice != null ? TowerRoomModifierKind.None :
                            TowerRoomModifierCatalog.RollModifier(modRng, chance);
                        ConfigureArena(module, profile, rule, pendingChoice, bonus, progress);
                        if (!bonus) pendingChoice = null;
                        PlaceClearReward(module, stage, profile.ArenaCount, bonus);
                        break;
                    case TowerModuleKind.SideShrine:
                        SpawnAt(purificationShrinePrefab, module.PurificationShrineAnchor);
                        break;
                }
            }

            generatedRoot.gameObject.SetActive(true);
            if (floorIndex == 0 && _pendingTutorialEntranceLock)
                BuildTutorialEntranceGate();
            Physics.SyncTransforms();
            if (navMeshBaker == null) navMeshBaker = GetComponent<RuntimeNavMeshBaker>();
            if (navMeshBaker != null) navMeshBaker.Bake(generatedRoot);
            Teleport(_playerSpawn.position, _playerSpawn.eulerAngles.y);
            if (logGeneration) Debug.Log($"Tower floor {floorIndex}, seed {runSeed}, {layout.Modules.Length} modules.", this);
            if (RunEvents.CurrentRun == null || RunEvents.CurrentRun.Phase == RunPhase.Tower)
            {
                ApplyFloorAtmosphere(profile);
                RunEvents.RaiseTowerBanner(profile.FloorTitle, profile.FloorSubtitle);
            }
            OnFloorBuilt?.Invoke(_currentLayout);
            return true;
        }

        public static void ApplyFloorAtmosphere(in TowerFloorProfile profile)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = profile.FogColor;
            RenderSettings.ambientLight = profile.AmbientColor;
            RenderSettings.fogStartDistance = profile.FogStart;
            RenderSettings.fogEndDistance = profile.FogEnd;
        }

        private static void MarkTrialBranch(TowerFloorLayout layout, TowerPlacedModule room, TowerModule module)
        {
            Transform sign = module.transform.Find("Visual/TrialSign");
            if (sign == null) return;
            while (room.BranchDepth > 1) room = layout.GetModule(room.ParentIndex);
            var entrance = layout.Connections[room.Index - 1];
            Vector3 forward = entrance.WorldDirection.ToVector3();
            sign.SetPositionAndRotation(entrance.WorldPosition - forward * .9f, Quaternion.LookRotation(forward));
        }

        private void PlaceClearReward(TowerModule module, int stage, int last, bool bonus)
        {
            // Key and chests are never pooled together. Each reward belongs to one cleared encounter.
            if (!bonus && stage != 1 && stage != 2 && stage != last) return;
            var director = module.GetComponentInChildren<WaveSpawnDirector>(true);
            if (director == null) return;
            bool cursed = !bonus && stage == last && stage > 2;
            var prefab = bonus ? boneKeyPrefab : cursed ? cursedReliquaryPrefab : lockedReliquaryPrefab;
            var reward = SpawnAt(prefab, module.LockedReliquaryAnchor);
            if (reward == null) return;
            if (!bonus && stage == 1)
                reward.GetComponentInChildren<LockedReliquaryInteractable>(true)?.ConfigureSupplies();
            module.gameObject.AddComponent<TowerClearReward>().Configure(director, reward, bonus);
        }

        private static GameObject SpawnAt(GameObject prefab, Transform anchor)
        {
            return prefab != null && anchor != null ? Instantiate(prefab, anchor.position, anchor.rotation, anchor) : null;
        }

        private void ConfigureArena(TowerModule module, in TowerFloorProfile profile, TowerRoomModifierKind modifier,
            TowerOathFork choice, bool bonus, float progress)
        {
            WaveSpawnDirector director = module.GetComponentInChildren<WaveSpawnDirector>(true);
            WaveSetPool pool = bonus && bonusArenaWaveSetPool != null ? bonusArenaWaveSetPool : waveSetPool;
            // The Gauntlet catalog is ordered from the shortest encounter to the longest.
            if (director != null && pool != null && pool.ValidCount > 0)
            {
                int tier = bonus ? 0 : Mathf.RoundToInt(progress * (pool.ValidCount - 1));
                director.SetWaveSet(pool.GetWaveSet(tier));
            }

            var spawner = module.GetComponentInChildren<TowerRoomCardAltarSpawner>(true);
            if (cardCatalog != null && cardAltarPrefab != null)
            {
                if (spawner == null) spawner = module.gameObject.AddComponent<TowerRoomCardAltarSpawner>();
                spawner.Configure(director, cardCatalog, cardAltarPrefab, module.CardAltarAnchor);
            }
            if (spawner != null)
                spawner.SetRarityMultipliers(1f, bonus ? .8f : .25f + progress * .45f,
                    bonus ? .05f : progress * .12f);
            if (!module.TryGetComponent(out TowerRoomModifierController controller))
                controller = module.gameObject.AddComponent<TowerRoomModifierController>();
            controller.Configure(director, spawner, modifier, profile.EnemyDamageMultiplier,
                profile.EnemySpeedMultiplier, profile.EnemyHealthMultiplier);
            if (choice != null) controller.BindChoice(choice, spawner, profile);
        }

        private TowerModule _entranceModule;
        private GameObject _tutorialEntranceGate;
        private bool _pendingTutorialEntranceLock;

        /// <summary>Whether the Floor 1 Entrance Hall exit is currently sealed pending the Kefaret Altar lesson.</summary>
        public bool IsEntranceExitLocked => _pendingTutorialEntranceLock || (_tutorialEntranceGate != null && _tutorialEntranceGate.activeSelf);

        /// <summary>Seals the Floor 1 Entrance Hall main exit with an iron gate until the player inspects the Kefaret Altar.</summary>
        public bool LockEntranceExitForTutorial()
        {
            _pendingTutorialEntranceLock = true;
            if (_tutorialEntranceGate != null)
            {
                _tutorialEntranceGate.SetActive(true);
                _pendingTutorialEntranceLock = false;
                return true;
            }
            if (_entranceModule == null) return true; // Deferred until BuildFloor instantiates Entrance_Hall.
            return BuildTutorialEntranceGate();
        }

        private bool BuildTutorialEntranceGate()
        {
            if (_entranceModule == null) return false;
            TowerDoorSocket exitSocket = null;
            TowerDoorSocket[] sockets = _entranceModule.Sockets;
            if (sockets == null || sockets.Length == 0)
                sockets = _entranceModule.GetComponentsInChildren<TowerDoorSocket>(true);
            for (int i = 0; i < sockets.Length; i++)
            {
                if (sockets[i] != null && sockets[i].Role == TowerSocketRole.MainExit)
                {
                    exitSocket = sockets[i];
                    break;
                }
            }
            if (exitSocket == null) return false;
            _pendingTutorialEntranceLock = false;

            GameObject gateRoot = new GameObject("Tutorial_EntranceExitGate");
            gateRoot.transform.SetParent(_entranceModule.transform, false);
            gateRoot.transform.SetPositionAndRotation(exitSocket.transform.position, exitSocket.transform.rotation);

            BoxCollider blocker = gateRoot.AddComponent<BoxCollider>();
            blocker.center = new Vector3(0f, TowerDoorSocket.StandardHeight * 0.5f, 0f);
            blocker.size = new Vector3(TowerDoorSocket.StandardWidth, TowerDoorSocket.StandardHeight, 0.5f);

            Material ironMat = null;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (shader != null)
            {
                ironMat = new Material(shader);
                ironMat.color = new Color(0.14f, 0.13f, 0.16f, 1f);
            }

            // Build gothic iron bars across the 6m x 5m exit doorway.
            const int barCount = 9;
            float spacing = (TowerDoorSocket.StandardWidth - 0.6f) / (barCount - 1);
            for (int i = 0; i < barCount; i++)
            {
                GameObject bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                bar.name = "Bar_" + i;
                Destroy(bar.GetComponent<Collider>());
                bar.transform.SetParent(gateRoot.transform, false);
                bar.transform.localPosition = new Vector3(-2.7f + i * spacing, TowerDoorSocket.StandardHeight * 0.5f, 0f);
                bar.transform.localScale = new Vector3(0.14f, TowerDoorSocket.StandardHeight, 0.18f);
                if (ironMat != null) bar.GetComponent<Renderer>().sharedMaterial = ironMat;
            }
            for (int r = 0; r < 2; r++)
            {
                GameObject rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
                rail.name = "Rail_" + r;
                Destroy(rail.GetComponent<Collider>());
                rail.transform.SetParent(gateRoot.transform, false);
                rail.transform.localPosition = new Vector3(0f, r == 0 ? 1.4f : 3.6f, 0f);
                rail.transform.localScale = new Vector3(TowerDoorSocket.StandardWidth, 0.22f, 0.24f);
                if (ironMat != null) rail.GetComponent<Renderer>().sharedMaterial = ironMat;
            }

            _tutorialEntranceGate = gateRoot;
            return true;
        }

        /// <summary>Opens the tutorial-sealed Entrance Hall exit gate once the player has inspected the Kefaret Altar.</summary>
        public void UnlockEntranceExit()
        {
            bool wasLocked = _pendingTutorialEntranceLock || (_tutorialEntranceGate != null && _tutorialEntranceGate.activeSelf);
            _pendingTutorialEntranceLock = false;
            if (_tutorialEntranceGate != null && _tutorialEntranceGate.activeSelf)
                _tutorialEntranceGate.SetActive(false);
            if (wasLocked && Application.isPlaying && CombatAudio.Instance != null)
                CombatAudio.Instance.PlayAmmoPickup();
        }

        private static bool Teleport(Vector3 position, float yaw)
        {
            PlayerMovement player = FindAnyObjectByType<PlayerMovement>();
            if (player == null) return false;
            player.TeleportTo(position, Quaternion.Euler(0f, yaw, 0f));
            if (player.TryGetComponent(out PlayerLook look)) look.ResetView(yaw);
            return true;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>Rebuilds this floor with an offset from its last seed.</summary>
        public bool DevRegenerateCurrentFloor(int seedOffset = 1)
        {
            RunState run = RunEvents.CurrentRun;
            if (run != null && run.Phase != RunPhase.Tower) return false;
            return BuildFloor(unchecked((_currentLayout?.Seed ?? run?.Seed ?? Environment.TickCount) + seedOffset),
                _currentLayout?.FloorIndex ?? run?.FloorIndex ?? 0);
        }

        /// <summary>Moves the player to the boss checkpoint or through its entry socket.</summary>
        public bool DevTeleportToBossRoom()
        {
            RunState run = RunEvents.CurrentRun;
            if (run != null && run.Phase != RunPhase.Tower) return false;
            if (_currentLayout == null || generatedRoot == null) return false;
            int index = _currentLayout.BossModuleIndex;
            if (index < 0 || index >= generatedRoot.childCount) return false;
            var boss = generatedRoot.GetChild(index).GetComponent<TowerModule>();
            if (boss == null) return false;
            var encounter = boss.GetComponentInChildren<BossEncounter>(true);
            Transform checkpoint = encounter != null ? encounter.DevRetryCheckpoint : null;
            if (checkpoint == null) checkpoint = boss.PlayerSpawnAnchor;
            if (checkpoint != null) return Teleport(checkpoint.position, checkpoint.eulerAngles.y);
            TowerPlacedModule placed = _currentLayout.Modules[index];
            int entry = placed.Spec.EntrySocketIndex;
            if (entry < 0) return false;
            Vector3 inward = -placed.GetSocketWorldDir(entry).ToVector3();
            return Teleport(placed.GetSocketWorldPosition(entry), Quaternion.LookRotation(inward).eulerAngles.y);
        }
#endif
    }
}
