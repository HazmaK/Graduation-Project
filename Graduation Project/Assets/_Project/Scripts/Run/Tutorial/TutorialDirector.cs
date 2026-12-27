using RetroFPS.Combat;
using RetroFPS.Meta;
using RetroFPS.Pause;
using RetroFPS.Player;
using RetroFPS.Tutorial;
using RetroFPS.Weapons;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RetroFPS.Run.Tutorial
{
    /// <summary>Coordinates a non-lethal visit to the six Proving Grounds rooms.</summary>
    public sealed class TutorialDirector : MonoBehaviour
    {
        [SerializeField] private PlayerMovement playerMovement;
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private PlayerParryController playerParry;
        [SerializeField] private WeaponController weaponController;
        [SerializeField] private PlayerAmmoInventory ammoInventory;
        [SerializeField] private PlayerEnergy playerEnergy;
        [SerializeField] private Transform playerSpawnPoint;
        [SerializeField] private BladeSecretWall room2SealWall;
        [SerializeField] private GameObject room3EntryGate;
        [SerializeField] private GameObject room3ExitGate;
        [SerializeField] private Transform parryEnemySpawnPoint;
        [SerializeField] private GameObject flyingEyePrefab;
        [SerializeField] private float safeRegenDelay = 2f;
        [SerializeField] private float safeRegenRate = 20f;
        [SerializeField] private float safeRegenFloor = 65f;
        [SerializeField] private float parryRoomEntryHealth = 75f;
        [SerializeField] private int minBoltsSafety = 12;
        [SerializeField] private int minShellsSafety = 6;
        [SerializeField] private float ammoSafetyCheckInterval = 1.25f;
        [SerializeField] private float parryRespawnDelay = 1.5f;

        private readonly TutorialFlowState _flow = new TutorialFlowState();
        [SerializeField] private GameObject ghoulPrefab;
        [SerializeField] private GameObject room2ArbalestExitGate;
        [SerializeField] private Transform[] room2ArbalestSpawns;
        [SerializeField] private Transform[] room3BladeLungeSpawns;
        [SerializeField] private Transform[] room3BladeSlamSpawns;
        [SerializeField] private GameObject room4ShotgunExitGate;
        [SerializeField] private Transform room4ShotgunGhoulSpawn;
        [SerializeField] private Transform room4ShotgunEyeSpawn;
        private readonly IEncounterEnemy[] _arbalestEnemies = new IEncounterEnemy[8];
        private readonly IEncounterEnemy[] _bladeEnemies = new IEncounterEnemy[8];
        private readonly IEncounterEnemy[] _shotgunEnemies = new IEncounterEnemy[8];
        private System.Action<IEncounterEnemy> _roomEnemyDeath;
        private int _arbalestCount, _bladeCount, _shotgunCount;
        private bool _arbalestStarted, _shotgunStarted;
        private bool _superDetonatedInArbalest, _hookedInShotgun;
        private int _bladeStage;
        private float _arbalestRespawnTimer = -1f;
        private float _shotgunRespawnTimer = -1f;
        private int _arbalestClearFrame, _shotgunClearFrame;
        private float _bladeAdvanceTimer = -1f;
        private FlyingEyeAI _activePracticeEye;
        private System.Action<IEncounterEnemy> _eyeDeath;
        private bool _listening;
        private bool _previousPreventDeath;
        private bool _isLoadingNextScene;
        private bool _parryEncounterStarted;
        private bool _parriedCurrentEye;
        private float _timeSinceDamage;
        private float _ammoTimer;
        private float _parryRespawnTimer = -1f;

        /// <summary>Progress for this visit.</summary>
        public TutorialFlowState Flow => _flow;
        /// <summary>Player target shared with the portal and practice enemy.</summary>
        public Transform PlayerTransform => playerMovement != null ? playerMovement.transform : null;
        /// <summary>Whether the portal has begun a scene transition.</summary>
        public bool IsLoadingNextScene => _isLoadingNextScene;

        /// <summary>Binds the player, seal, gates and practice spawn supplied by the scene builder.</summary>
        public void Configure(PlayerMovement movement, PlayerHealth health, PlayerParryController parry,
            WeaponController weapons, PlayerAmmoInventory ammo, PlayerEnergy energy, Transform spawnPoint,
            BladeSecretWall sealWall, GameObject entryGate, GameObject exitGate, Transform parrySpawn, GameObject eyePrefab)
        {
            bool rebind = _listening;
            if (rebind) OnDisable();
            playerMovement = movement;
            playerHealth = health;
            playerParry = parry;
            weaponController = weapons;
            ammoInventory = ammo;
            playerEnergy = energy;
            playerSpawnPoint = spawnPoint;
            room2SealWall = sealWall;
            room3EntryGate = entryGate;
            room3ExitGate = exitGate;
            parryEnemySpawnPoint = parrySpawn;
            flyingEyePrefab = eyePrefab;
            if (rebind) OnEnable();
        }

        /// <summary>Binds the weapon rooms' enemies, gates and wave positions.</summary>
        public void ConfigureWeaponRooms(
            GameObject ghoulPrefabRef,
            GameObject arbalestExitGateRef,
            Transform[] arbalestSpawns,
            Transform[] bladeLungeSpawns,
            Transform[] bladeSlamSpawns,
            GameObject shotgunExitGateRef,
            Transform shotgunGhoulSpawn,
            Transform shotgunEyeSpawn)
        {
            ghoulPrefab = ghoulPrefabRef;
            room2ArbalestExitGate = arbalestExitGateRef;
            room2ArbalestSpawns = arbalestSpawns;
            room3BladeLungeSpawns = bladeLungeSpawns;
            room3BladeSlamSpawns = bladeSlamSpawns;
            room4ShotgunExitGate = shotgunExitGateRef;
            room4ShotgunGhoulSpawn = shotgunGhoulSpawn;
            room4ShotgunEyeSpawn = shotgunEyeSpawn;
            if (_listening) SyncWeaponGates();
        }

        private void SyncWeaponGates()
        {
            if (room2ArbalestExitGate != null) room2ArbalestExitGate.SetActive(!_flow.IsArbalestRoomCleared);
            if (room4ShotgunExitGate != null) room4ShotgunExitGate.SetActive(!_flow.IsShotgunRoomCleared);
        }

        private void OnEnable()
        {
            if (_listening) return;
            _listening = true;
            if (playerMovement == null) playerMovement = FindAnyObjectByType<PlayerMovement>();
            if (playerHealth == null) playerHealth = FindAnyObjectByType<PlayerHealth>();
            if (playerParry == null) playerParry = FindAnyObjectByType<PlayerParryController>();
            if (weaponController == null) weaponController = FindAnyObjectByType<WeaponController>();
            if (ammoInventory == null) ammoInventory = FindAnyObjectByType<PlayerAmmoInventory>();
            if (playerEnergy == null) playerEnergy = FindAnyObjectByType<PlayerEnergy>();

            TutorialEvents.EnterTutorial();
            if (playerHealth != null)
            {
                _previousPreventDeath = playerHealth.PreventDeath;
                playerHealth.PreventDeath = true;
                playerHealth.OnDamageTaken += OnDamageTaken;
            }
            if (playerMovement != null)
            {
                playerMovement.OnSlideStarted += OnSlideStarted;
                playerMovement.OnDashStarted += OnDashStarted;
                playerMovement.OnGrappleEnded += OnGrappleEnded;
            }
            if (playerParry != null) playerParry.OnParrySuccess += OnParrySuccess;
            ArbalestImpalerBolt.OnImpalerDetonated += OnImpalerDetonated;
            ExecutionerBladeWeapon.OnBladeLungeExecuted += OnLunge;
            ExecutionerBladeWeapon.OnMeteorSlamLandedEvent += OnSlam;
            GothicShotgunWeapon.OnMeatHookLatched += OnHook;
            _roomEnemyDeath ??= HandleRoomEnemyDeath;
            BindEnemies(true);
            SyncWeaponGates();
            _eyeDeath ??= HandlePracticeEyeDeath;
            if (_activePracticeEye != null) _activePracticeEye.OnEnemyDeath += _eyeDeath;
            SetGates(_parryEncounterStarted && !_flow.IsParryRoomCleared, !_flow.IsParryRoomCleared);
        }

        private void OnDestroy() => OnDisable();

        private void OnDisable()
        {
            if (!_listening) return;
            _listening = false;
            if (playerMovement != null)
            {
                playerMovement.OnSlideStarted -= OnSlideStarted;
                playerMovement.OnDashStarted -= OnDashStarted;
                playerMovement.OnGrappleEnded -= OnGrappleEnded;
            }
            if (playerHealth != null)
            {
                playerHealth.OnDamageTaken -= OnDamageTaken;
                playerHealth.PreventDeath = _previousPreventDeath;
            }
            if (playerParry != null) playerParry.OnParrySuccess -= OnParrySuccess;
            ArbalestImpalerBolt.OnImpalerDetonated -= OnImpalerDetonated;
            if (_activePracticeEye != null) _activePracticeEye.OnEnemyDeath -= _eyeDeath;
            ExecutionerBladeWeapon.OnBladeLungeExecuted -= OnLunge;
            ExecutionerBladeWeapon.OnMeteorSlamLandedEvent -= OnSlam;
            GothicShotgunWeapon.OnMeatHookLatched -= OnHook;
            BindEnemies(false);
            if (TutorialEvents.IsInTutorial) TutorialEvents.ExitTutorial();
        }

        /// <summary>Starts room encounters and pins outstanding instructions until completed.</summary>
        public void HandleStationEntered(TutorialStationTrigger station)
        {
            if (!_listening || station == null) return;
            if (station.MarksStepOnEnter)
            {
                TryCompleteStep(station.EnterStep, station.TitleKey);
                return;
            }

            switch (station.Room)
            {
                case TutorialRoom.Arbalest:
                    if (_flow.IsArbalestRoomCleared) return;
                    _flow.EnterRoom(station.Room);
                    if (!_arbalestStarted)
                    {
                        _arbalestStarted = true;
                        if (weaponController != null) weaponController.EquipWeapon(WeaponSlot.RepeaterArbalest);
                        ShowArbalest();
                        SpawnArbalest();
                    }
                    else if (!_flow.IsStepDone(TutorialStep.ArbalestSuperDetonate)) ShowArbalest();
                    return;
                case TutorialRoom.Shotgun:
                    if (_flow.IsShotgunRoomCleared) return;
                    _flow.EnterRoom(station.Room);
                    if (!_shotgunStarted)
                    {
                        _shotgunStarted = true;
                        if (weaponController != null) weaponController.EquipWeapon(WeaponSlot.GothicShotgun);
                        ShowShotgun();
                        SpawnShotgun();
                    }
                    else if (!_flow.IsStepDone(TutorialStep.ShotgunHook)) ShowShotgun();
                    return;
                case TutorialRoom.Blade:
                    if (_flow.IsStepDone(TutorialStep.BladeBreakSeal)) return;
                    _flow.EnterRoom(station.Room);
                    if (_bladeStage == 0)
                    {
                        _bladeStage = 1;
                        if (weaponController != null) weaponController.EquipWeapon(WeaponSlot.ExecutionerBlade);
                        ShowBlade();
                        SpawnGhouls(room3BladeLungeSpawns, _bladeEnemies, ref _bladeCount);
                        CheckBladeProgress();
                    }
                    else ShowBlade();
                    return;
                case TutorialRoom.Parry:
                    if (_flow.IsParryRoomCleared) return;
                    _flow.EnterRoom(station.Room);
                    StartParryEncounter();
                    ShowParry();
                    return;
                case TutorialRoom.Sanctum:
                    if (_flow.IsTutorialFinished) return;
                    _flow.EnterRoom(station.Room);
                    TutorialEvents.SetStationPrompt(true, "hud.tutorial.sanctum.title", "hud.tutorial.sanctum.body");
                    return;
                case TutorialRoom.Movement:
                    if (IsCompletedMovement(station.TitleKey)) return;
                    _flow.EnterRoom(station.Room);
                    TutorialEvents.SetStationPrompt(true, station.TitleKey, station.BodyKey);
                    return;
            }
        }

        private string ArbalestTitle => _flow.ArbalestNonSuperClears > 0
            ? "hud.tutorial.arbalest_retry.title" : "hud.tutorial.arbalest.title";

        private void ShowArbalest()
        {
            if (_flow.CurrentRoom != TutorialRoom.Arbalest) return;
            TutorialEvents.SetStationPrompt(true, ArbalestTitle, _flow.ArbalestNonSuperClears > 0
                ? "hud.tutorial.arbalest_retry.body" : "hud.tutorial.arbalest.body");
        }

        private string ShotgunTitle => _flow.ShotgunNonHookClears > 0
            ? "hud.tutorial.shotgun_retry.title" : "hud.tutorial.shotgun.title";

        private void ShowShotgun()
        {
            if (_flow.CurrentRoom != TutorialRoom.Shotgun) return;
            TutorialEvents.SetStationPrompt(true, ShotgunTitle, _flow.ShotgunNonHookClears > 0
                ? "hud.tutorial.shotgun_retry.body" : "hud.tutorial.shotgun.body");
        }

        private string ParryTitle => _flow.ParryRoomNonParryKills > 0
            ? "hud.tutorial.parry_retry.title" : "hud.tutorial.parry.title";

        private void ShowParry()
        {
            if (_flow.CurrentRoom != TutorialRoom.Parry) return;
            TutorialEvents.SetStationPrompt(true, ParryTitle, _flow.ParryRoomNonParryKills > 0
                ? "hud.tutorial.parry_retry.body" : "hud.tutorial.parry.body");
        }

        private bool IsCompletedMovement(string title) => title switch
        {
            "hud.tutorial.slide.title" => _flow.IsStepDone(TutorialStep.Slide),
            "hud.tutorial.dash.title" => _flow.IsStepDone(TutorialStep.Dash),
            "hud.tutorial.jumppad.title" => _flow.IsStepDone(TutorialStep.JumpPad),
            _ => false
        };

        /// <summary>Exiting never dismisses an instruction. Completion owns dismissal.</summary>
        public void HandleStationExited(TutorialStationTrigger station) { }

        private void OnSlideStarted() => TryCompleteStep(TutorialStep.Slide, "hud.tutorial.slide.title");
        private void OnDashStarted() => TryCompleteStep(TutorialStep.Dash, "hud.tutorial.dash.title");
        private void OnDamageTaken(float _) => _timeSinceDamage = 0f;
        private void OnGrappleEnded() => OnHook(false);

        private void OnHook(bool hookedEnemy)
        {
            // Both anchor and enemy latches count.
            if (!_shotgunStarted && room4ShotgunExitGate != null) return;
            _hookedInShotgun = true;
            TryCompleteStep(TutorialStep.ShotgunHook, ShotgunTitle);
            // Weapon damage can kill the final target before its technique event fires.
            if (_shotgunRespawnTimer >= 0f && _shotgunClearFrame == Time.frameCount)
            {
                _shotgunRespawnTimer = -1f;
                _flow.RecordShotgunWaveClear(_hookedInShotgun);
                SyncWeaponGates();
                CompletePrompt(ShotgunTitle);
            }
        }

        private void OnImpalerDetonated(bool superDetonate)
        {
            if (!superDetonate || (!_arbalestStarted && room2ArbalestExitGate != null)) return;
            _superDetonatedInArbalest = true;
            TryCompleteStep(TutorialStep.ArbalestSuperDetonate, ArbalestTitle);
            // Weapon damage can kill the final target before its technique event fires.
            if (_arbalestRespawnTimer >= 0f && _arbalestClearFrame == Time.frameCount)
            {
                _arbalestRespawnTimer = -1f;
                _flow.RecordArbalestWaveClear(_superDetonatedInArbalest);
                SyncWeaponGates();
                CompletePrompt(ArbalestTitle);
            }
        }

        private void OnLunge()
        {
            if (_bladeStage == 0) return;
            TryCompleteStep(TutorialStep.BladeLunge, "hud.tutorial.blade_lunge.title");
            CheckBladeProgress();
        }

        private void OnSlam(bool hitEnemy)
        {
            if (_bladeStage == 0) return;
            TryCompleteStep(TutorialStep.BladeMeteorSlam, "hud.tutorial.blade_slam.title");
            CheckBladeProgress();
        }

        private void ShowBlade()
        {
            if (_flow.CurrentRoom != TutorialRoom.Blade || _flow.IsStepDone(TutorialStep.BladeBreakSeal)) return;
            if (_bladeStage == 1 && !_flow.IsStepDone(TutorialStep.BladeLunge))
                TutorialEvents.SetStationPrompt(true, "hud.tutorial.blade_lunge.title", "hud.tutorial.blade_lunge.body");
            if (_bladeStage == 2 && !_flow.IsStepDone(TutorialStep.BladeMeteorSlam))
                TutorialEvents.SetStationPrompt(true, "hud.tutorial.blade_slam.title", "hud.tutorial.blade_slam.body");
            if (_bladeStage == 3)
                TutorialEvents.SetStationPrompt(true, "hud.tutorial.blade.title", "hud.tutorial.blade.body");
        }

        private void CheckBladeProgress()
        {
            if (_bladeCount != 0 || _flow.IsStepDone(TutorialStep.BladeBreakSeal)) return;
            if (_bladeStage == 1)
            {
                if (!_flow.IsStepDone(TutorialStep.BladeLunge))
                {
                    if (_bladeAdvanceTimer < 0f) _bladeAdvanceTimer = 1f;
                    return;
                }
                StartSlamWave();
            }
            if (_bladeStage == 2 && _bladeCount == 0 && _flow.IsStepDone(TutorialStep.BladeMeteorSlam))
            {
                _bladeStage = 3;
                ShowBlade();
            }
        }

        private void StartSlamWave()
        {
            _bladeAdvanceTimer = -1f;
            _bladeStage = 2;
            ShowBlade();
            SpawnGhouls(room3BladeSlamSpawns, _bladeEnemies, ref _bladeCount);
        }

        private void TryCompleteStep(TutorialStep step, string titleKey)
        {
            if (_flow.MarkStep(step)) CompletePrompt(titleKey);
        }

        private static void CompletePrompt(string titleKey)
        {
            if (TutorialEvents.ActiveStationTitleKey == titleKey)
                TutorialEvents.SetStationPrompt(false, null, null);
            TutorialEvents.RaiseStationCompleted(titleKey);
        }

        private void SpawnArbalest()
        {
            _superDetonatedInArbalest = false;
            SpawnGhouls(room2ArbalestSpawns, _arbalestEnemies, ref _arbalestCount);
        }

        private void SpawnShotgun()
        {
            _hookedInShotgun = false;
            SpawnTutorialEnemy(ghoulPrefab, room4ShotgunGhoulSpawn, _shotgunEnemies, ref _shotgunCount);
            SpawnTutorialEnemy(flyingEyePrefab, room4ShotgunEyeSpawn, _shotgunEnemies, ref _shotgunCount);
        }

        private void SpawnGhouls(Transform[] points, IEncounterEnemy[] enemies, ref int count)
        {
            if (points == null) return;
            for (int i = 0; i < points.Length; i++)
                SpawnTutorialEnemy(ghoulPrefab, points[i], enemies, ref count);
        }

        private void SpawnTutorialEnemy(GameObject prefab, Transform point, IEncounterEnemy[] slotArray, ref int count)
        {
            if (prefab == null || point == null || count >= slotArray.Length) return;
            var instance = Instantiate(prefab, point.position, point.rotation);
            if (instance.TryGetComponent<BasicEnemyAI>(out var ghoul))
            {
                ghoul.AutoRespawn = false;
                ghoul.BeginHunt(PlayerTransform, null);
            }
            if (instance.TryGetComponent<FlyingEyeAI>(out var eye))
            {
                eye.AutoRespawn = false;
                eye.BeginHunt(PlayerTransform, null);
            }
            if (!instance.TryGetComponent<IEncounterEnemy>(out var enemy)) return;
            enemy.OnEnemyDeath += _roomEnemyDeath;
            slotArray[count++] = enemy;
        }

        private void BindEnemies(bool subscribe)
        {
            BindEnemies(_arbalestEnemies, _arbalestCount, subscribe);
            BindEnemies(_bladeEnemies, _bladeCount, subscribe);
            BindEnemies(_shotgunEnemies, _shotgunCount, subscribe);
        }

        private void BindEnemies(IEncounterEnemy[] enemies, int count, bool subscribe)
        {
            for (int i = 0; i < count; i++)
            {
                var enemy = enemies[i];
                if ((Object)enemy == null) continue;
                if (subscribe) enemy.OnEnemyDeath += _roomEnemyDeath;
                else enemy.OnEnemyDeath -= _roomEnemyDeath;
            }
        }

        private bool RemoveEnemy(IEncounterEnemy dead, IEncounterEnemy[] enemies, ref int count)
        {
            for (int i = 0; i < count; i++)
            {
                if (!ReferenceEquals(dead, enemies[i])) continue;
                dead.OnEnemyDeath -= _roomEnemyDeath;
                enemies[i] = enemies[--count];
                enemies[count] = null;
                return true;
            }
            return false;
        }

        private void HandleRoomEnemyDeath(IEncounterEnemy dead)
        {
            if (RemoveEnemy(dead, _bladeEnemies, ref _bladeCount))
            {
                CheckBladeProgress();
                return;
            }
            if (RemoveEnemy(dead, _arbalestEnemies, ref _arbalestCount))
            {
                if (_arbalestCount != 0) return;
                if (_flow.RecordArbalestWaveClear(_superDetonatedInArbalest))
                {
                    SyncWeaponGates();
                    CompletePrompt(ArbalestTitle);
                }
                else
                {
                    _arbalestClearFrame = Time.frameCount;
                    _arbalestRespawnTimer = 1.4f;
                    ShowArbalest();
                }
                return;
            }
            if (!RemoveEnemy(dead, _shotgunEnemies, ref _shotgunCount) || _shotgunCount != 0) return;
            if (_flow.RecordShotgunWaveClear(_hookedInShotgun))
            {
                SyncWeaponGates();
                CompletePrompt(ShotgunTitle);
            }
            else
            {
                _shotgunClearFrame = Time.frameCount;
                _shotgunRespawnTimer = 1.4f;
                ShowShotgun();
            }
        }

        private void SetGates(bool entryClosed, bool exitClosed)
        {
            if (room3EntryGate != null) room3EntryGate.SetActive(entryClosed);
            if (room3ExitGate != null) room3ExitGate.SetActive(exitClosed);
        }

        private void StartParryEncounter()
        {
            if (_parryEncounterStarted || _flow.IsParryRoomCleared) return;
            _parryEncounterStarted = true;
            SetGates(true, true);
            if (playerHealth != null && playerHealth.CurrentHealth > parryRoomEntryHealth)
                playerHealth.ConsumeHealthOrOverheal(playerHealth.CurrentHealth - parryRoomEntryHealth, parryRoomEntryHealth);
            SpawnPracticeEye();
        }

        private void SpawnPracticeEye()
        {
            _parriedCurrentEye = false;
            if (flyingEyePrefab == null || parryEnemySpawnPoint == null) return;
            var eye = Instantiate(flyingEyePrefab, parryEnemySpawnPoint.position, parryEnemySpawnPoint.rotation);
            if (!eye.TryGetComponent(out _activePracticeEye)) return;
            _activePracticeEye.AutoRespawn = false;
            _activePracticeEye.OnEnemyDeath += _eyeDeath;
            _activePracticeEye.BeginHunt(PlayerTransform, null);
        }

        private void OnParrySuccess(bool isProjectile)
        {
            _flow.RecordParrySuccess();
            _parriedCurrentEye = true;
        }

        private void HandlePracticeEyeDeath(IEncounterEnemy dead)
        {
            if (_activePracticeEye == null || !ReferenceEquals(dead, _activePracticeEye)) return;
            dead.OnEnemyDeath -= _eyeDeath;
            _activePracticeEye = null;
            if (Application.isPlaying)
            {
                var manager = HealthOrbManager.Instance;
                if (manager != null)
                {
                    Vector3 center = dead.EnemyTransform.position + Vector3.up * 0.3f;
                    manager.SpawnOrb(center + Vector3.left * 0.35f, manager.StandardOrbHeal);
                    manager.SpawnOrb(center + Vector3.right * 0.35f, manager.StandardOrbHeal);
                }
            }

            if (_flow.RecordParryRoomKill(_parriedCurrentEye))
            {
                SetGates(false, false);
                CompletePrompt(ParryTitle);
            }
            else
            {
                _parryRespawnTimer = parryRespawnDelay;
                ShowParry();
            }
        }

        private void Update()
        {
            if (GamePause.IsSimulationBlocked) return;
            float dt = Time.deltaTime;
            if (room2SealWall != null && !_flow.IsStepDone(TutorialStep.BladeBreakSeal) && !room2SealWall.gameObject.activeSelf)
            {
                _bladeAdvanceTimer = -1f;
                _bladeStage = 3;
                string title = TutorialEvents.ActiveStationTitleKey;
                if (title == "hud.tutorial.blade_lunge.title" || title == "hud.tutorial.blade_slam.title")
                    TutorialEvents.SetStationPrompt(false, null, null);
                TryCompleteStep(TutorialStep.BladeBreakSeal, "hud.tutorial.blade.title");
            }

            if (_bladeAdvanceTimer >= 0f && (_bladeAdvanceTimer -= dt) <= 0f) StartSlamWave();
            if (_arbalestRespawnTimer >= 0f && (_arbalestRespawnTimer -= dt) <= 0f)
            {
                _arbalestRespawnTimer = -1f;
                SpawnArbalest();
            }
            if (_shotgunRespawnTimer >= 0f && (_shotgunRespawnTimer -= dt) <= 0f)
            {
                _shotgunRespawnTimer = -1f;
                SpawnShotgun();
            }

            if (_parryRespawnTimer >= 0f && (_parryRespawnTimer -= dt) <= 0f)
            {
                _parryRespawnTimer = -1f;
                SpawnPracticeEye();
            }

            _timeSinceDamage += dt;
            if (playerHealth != null && !playerHealth.IsDead && _timeSinceDamage >= safeRegenDelay &&
                playerHealth.CurrentHealth < safeRegenFloor)
                playerHealth.Heal(Mathf.Min(safeRegenRate * dt, safeRegenFloor - playerHealth.CurrentHealth), false);

            _ammoTimer -= dt;
            if (_ammoTimer > 0f || ammoInventory == null) return;
            _ammoTimer = ammoSafetyCheckInterval;
            if (ammoInventory.CurrentBolts < minBoltsSafety)
                ammoInventory.AddAmmo(AmmoType.Bolts, minBoltsSafety - ammoInventory.CurrentBolts);
            if (ammoInventory.CurrentShells < minShellsSafety)
                ammoInventory.AddAmmo(AmmoType.Shells, minShellsSafety - ammoInventory.CurrentShells);
        }

        /// <summary>Saves completion and prefers the procedural tower before trying fallback scenes.</summary>
        public void CompleteTutorialAndEnterTower()
        {
            if (_isLoadingNextScene) return;
            if (_flow.MarkStep(TutorialStep.EnterTowerPortal))
            {
                MetaRuntime.LoadIfNeeded();
                MetaRuntime.Profile.MarkTutorialCompleted();
                MetaRuntime.Save();
                TutorialEvents.RaiseTutorialCompleted();
            }

            string target = TutorialEvents.FallbackTowerSceneName;
            if (!Application.CanStreamedLevelBeLoaded(target)) target = TutorialEvents.ResolveNextGameplayScene();
            if (!Application.CanStreamedLevelBeLoaded(target)) target = "TestLevel_Gauntlet";
            if (!Application.CanStreamedLevelBeLoaded(target)) return;
            _isLoadingNextScene = true;
            TutorialEvents.ExitTutorial();
            SceneManager.LoadSceneAsync(target, LoadSceneMode.Single);
        }
    }
}
