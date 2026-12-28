using System;
using System.Threading;
using UnityEngine;
using UnityEngine.SceneManagement;
using RetroFPS.Combat;
using RetroFPS.Pause;
using RetroFPS.Stats;
using RetroFPS.Run.Araf;
using RetroFPS.Meta;
using RetroFPS.Run.Cards;
using RetroFPS.Run.Tower;
using RetroFPS.Player;
using RetroFPS.Weapons;
using RetroFPS.Save;
using RetroFPS.Tutorial;
using RetroFPS.Run.Tutorial;

namespace RetroFPS.Run
{
    /// <summary>
    /// Koşu (Run) durum makinesini, ölüm sahipliğini ve Kule ↔ Araf (Purgatory) sahne geçişlerini
    /// yöneten ana orkestratör bileşen.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-500)]
    public class RunDirector : MonoBehaviour
    {
        [Header("Referanslar")]
        [Tooltip("Oyuncu can bileşeni. Boş bırakılırsa Awake'te otomatik bulunur.")]
        [SerializeField] private PlayerHealth player;

        [Tooltip("Ekran kararma ve mesaj geçiş sunumu. Boşsa aynı objeden alınır veya eklenir.")]
        [SerializeField] private ArafTransition transition;

        [Header("Sahne ve Doğuş Ayarları")]
        [Tooltip("Başlangıçta additive olarak yüklenecek Araf sahnesinin adı")]
        [SerializeField] private string arafSceneName = "Araf";

        [Tooltip("Gerçek ölüm sonrası yeniden yüklenecek kule sahnesinin adı (boşsa başlangıçtaki aktif sahne)")]
        [SerializeField] private string towerSceneName;

        [Tooltip("Oyuncu aktif bir karşılaşma (oda savaşı) dışında öldüğünde Araf'tan dönüşte doğacağı yedek nokta")]
        [SerializeField] private Transform towerFallbackRespawn;

        [Header("Koşu Tohumu ve Tanılama")]
        [Tooltip("0 ise çalışma zamanında rastgele tohum üretilir; sıfır dışı ise sabit tohum kullanılır")]
        [SerializeField] private int fixedSeed = 0;

        [Tooltip("Evre geçişlerini konsola yazdır")]
        [SerializeField] private bool logTransitions = true;

        [SerializeField] private CardCatalog cardCatalog;
        private TowerDirector _tower;
        private PlayerAmmoInventory _ammo;
        private PlayerEnergy _energy;
        private WeaponController _weapons;
        private RunSaveData _pendingPlayerSnapshot;
        private RunState _state;
        private Scene _towerScene;
        private Scene _arafScene;
        private ArafLevel _arafLevel;
        private IRetryableEncounter _pendingEncounter;
        private Vector3 _deathPosition;
        private Quaternion _deathRotation = Quaternion.identity;
        private bool _isTransitioning;
        private bool _restartRequested;
        private bool _preloadingAraf;
        private bool _sceneDeparture;
        private AsyncOperation _arafLoad;
        private CancellationTokenSource _flowCancellation;
        private float _normalFixedDeltaTime;

        /// <summary>Raised synchronously when loading or transition ownership changes.</summary>
        public event Action PauseEligibilityChanged;

        /// <summary>Actual additive loading, restart or pending Single scene departure.</summary>
        public bool IsSceneLoadInProgress => _preloadingAraf || _restartRequested || _sceneDeparture;

        /// <summary>Whether Araf currently owns the player's transition presentation.</summary>
        public bool IsTransitioning => _isTransitioning;
        /// <summary>Saved tower destination, independent of the active additive Araf scene.</summary>
        public string TowerSceneName => towerSceneName;
        /// <summary>Live phases may restart through pause, including a settled Araf visit.</summary>
        public bool CanRestartRunFromPause => _state != null
            && (_state.Phase == RunPhase.Tower || _state.Phase == RunPhase.InAraf)
            && !_isTransitioning && !_preloadingAraf && !_restartRequested && !_sceneDeparture
            && !string.IsNullOrEmpty(towerSceneName);

        /// <summary>
        /// Mevcut koşunun saf durum verisi.
        /// </summary>
        public RunState State => _state;

        /// <summary>Registers the current Tower entrance for fallback respawns.</summary>
        public void SetTowerFallbackRespawn(Transform respawnTransform)
        {
            towerFallbackRespawn = respawnTransform;
        }

        /// <summary>
        /// Mevcut koşu evresi.
        /// </summary>
        public RunPhase Phase => _state != null ? _state.Phase : RunPhase.Tower;

        private bool _shardsAwarded;
        private int _carriedCards;
        private bool _fromTutorial;

        private static int ImportTutorialCards(RunState run, CardCatalog catalog, string[] ids)
        {
            if (ids == null || catalog == null) return 0;
            int acquired = 0;
            foreach (string id in ids)
            {
                if (string.IsNullOrEmpty(id)) continue;
                for (int i = 0; i < catalog.Count; i++)
                {
                    var card = catalog.Get(i);
                    if (card == null || card.Id != id) continue;
                    if (run.Cards.TryAcquire(card)) acquired++;
                    break;
                }
            }
            return acquired;
        }

        private void Awake()
        {
            _shardsAwarded = false;
            MetaRuntime.LoadIfNeeded();
            _normalFixedDeltaTime = HitstopManager.Instance != null
                ? HitstopManager.Instance.NormalFixedDeltaTime : Time.fixedDeltaTime;
            _flowCancellation = CancellationTokenSource.CreateLinkedTokenSource(destroyCancellationToken);
            _tower = FindAnyObjectByType<TowerDirector>();
            MetaProfileData profile = MetaRuntime.Profile;
            _pendingPlayerSnapshot = RunSaveRuntime.ConsumePendingResume();
            var rewards = TutorialEvents.ConsumeCarryOverCardIds();
            _fromTutorial = TutorialEvents.ConsumeArrivedFromTutorial() && _pendingPlayerSnapshot == null && _tower != null;
            if (_pendingPlayerSnapshot != null)
            {
                if (cardCatalog == null) cardCatalog = RunSaveMapper.ResolveCardCatalog(_tower);
                _state = RunSaveMapper.RestoreRunState(_pendingPlayerSnapshot, cardCatalog, profile);
                _shardsAwarded = _state.Record.LastShardsAwarded > 0;
            }
            else
            {
                int seed = fixedSeed != 0 ? fixedSeed : Environment.TickCount;
                int rotation = _tower != null ? profile.TakeTowerOath(TowerOathFork.PairCount) : 0;
                _state = new RunState(seed, rotation);
                if (_tower != null) MetaRuntime.Save();
                profile.ApplyStatModifiers(_state.Stats);
                _state.ConfigureMeta(profile.RerollsPerRun, profile.CardChoiceCount);
                if (_tower != null && rewards != null)
                {
                    if (cardCatalog == null) cardCatalog = RunSaveMapper.ResolveCardCatalog(_tower);
                    _carriedCards = ImportTutorialCards(_state, cardCatalog, rewards);
                }
            }
            RunEvents.SetCurrentRun(_state);
            PlayerStats.SetCurrent(_state.Stats);
            if (logTransitions)
            {
                Debug.Log($"<color=crimson><b>[RUN DIRECTOR]</b></color> Koşu başladı (Seed: {_state.Seed}).");
            }

            _towerScene = SceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(towerSceneName))
            {
                towerSceneName = _towerScene.name;
            }

            if (player == null)
            {
                player = FindAnyObjectByType<PlayerHealth>();
            }

            if (player != null)
            {
                player.ExternalDeathControl = true;
                _ammo = player.GetComponent<PlayerAmmoInventory>();
                if (_ammo == null) _ammo = FindAnyObjectByType<PlayerAmmoInventory>();
                _energy = player.GetComponent<PlayerEnergy>();
                _weapons = player.GetComponent<WeaponController>();
            }

            if (transition == null && !TryGetComponent(out transition))
            {
                transition = gameObject.AddComponent<ArafTransition>();
            }
        }

        private void OnEnable()
        {
            if (player != null)
            {
                player.OnDied += HandlePlayerDied;
            }
            RunEvents.OnEscapePortalReached += HandleEscapePortal;
            RunEvents.OnFloorCleared += HandleFloorCleared;
            RunEvents.OnCardOfferResolved += HandleCardResolved;
            RunEvents.OnEnteredAraf += HandleCheckpoint;
            RunEvents.OnEscapedAraf += HandleCheckpoint;
            if (_tower != null) _tower.OnFloorBuilt += HandleFloorBuilt;
        }

        private void OnDisable()
        {
            if (player != null)
            {
                player.OnDied -= HandlePlayerDied;
            }
            RunEvents.OnEscapePortalReached -= HandleEscapePortal;
            RunEvents.OnFloorCleared -= HandleFloorCleared;
            RunEvents.OnCardOfferResolved -= HandleCardResolved;
            RunEvents.OnEnteredAraf -= HandleCheckpoint;
            RunEvents.OnEscapedAraf -= HandleCheckpoint;
            if (_tower != null) _tower.OnFloorBuilt -= HandleFloorBuilt;
        }

        private void OnDestroy()
        {
            if (_state != null && ReferenceEquals(PlayerStats.Current, _state.Stats))
            {
                PlayerStats.SetCurrent(null);
            }
            _flowCancellation?.Cancel();
            _flowCancellation?.Dispose();
            if (RunEvents.CurrentRun == _state)
            {
                RunEvents.SetCurrentRun(null);
            }
            if (player != null)
            {
                player.ExternalDeathControl = false;
            }
        }

        private async void Start()
        {
            // Awake installs modifiers before player initialization. Replay only after HUD subscription.
            if (_fromTutorial) TutorialHintDirector.BeginEntranceLesson(player, _tower);
            for (int i = 0; i < _carriedCards; i++)
            {
                var card = _state.Cards.Get(i);
                MetaRuntime.TryDiscoverCard(card.Id);
                RunEvents.NotifyCarriedCard(card);
            }

            // The recorder subscribes after this early director and credits the escape bounty first.
            RunEvents.OnEscapedAraf -= HandleCheckpoint;
            RunEvents.OnEscapedAraf += HandleCheckpoint;
            _preloadingAraf = true;
            PauseEligibilityChanged?.Invoke();
            try
            {
                var token = _flowCancellation.Token;
                await PreloadArafSceneAsync(token);
                if (_pendingPlayerSnapshot != null)
                {
                    // This director starts before player components and additive scene Start methods.
                    await Awaitable.NextFrameAsync(token);
                    RestorePlayer();
                }
            }
            catch (OperationCanceledException)
            {
                // Sahne/nesne yok edildiğinde iptal normaldir.
            }
            finally
            {
                _preloadingAraf = false;
                PauseEligibilityChanged?.Invoke();
            }
        }

        private void Update()
        {
            AdvanceElapsedTime(Time.unscaledDeltaTime);
        }

        /// <summary>Accumulates real run time outside pause; hitstop and Araf keep their existing timing.</summary>
        public void AdvanceElapsedTime(float unscaledDeltaTime)
        {
            if (_pendingPlayerSnapshot == null && !GamePause.IsSimulationBlocked) _state?.AdvanceElapsedTime(unscaledDeltaTime);
        }

        /// <summary>Cancels Araf continuations and drains any activation-enabled additive load before unloading.</summary>
        public async Awaitable PrepareForSceneLeaveAsync()
        {
            _sceneDeparture = true;
            PauseEligibilityChanged?.Invoke();
            _flowCancellation?.Cancel();
            if (_arafLoad != null && !_arafLoad.isDone) await _arafLoad;
            _pendingEncounter = null;
        }

        /// <summary>Restores run eligibility and the token for future transitions after a failed Single load.</summary>
        public void RecoverSceneLeave()
        {
            _sceneDeparture = false;
            _restartRequested = false;
            _flowCancellation?.Dispose();
            _flowCancellation = CancellationTokenSource.CreateLinkedTokenSource(destroyCancellationToken);
            PauseEligibilityChanged?.Invoke();
        }

        /// <summary>Starts one fresh run in the saved tower scene after true death.</summary>
        public void RestartRun()
        {
            if (_state == null || _state.Phase != RunPhase.TrueDeath || _isTransitioning || _restartRequested ||
                _sceneDeparture || GamePause.IsGameplayInputBlocked || string.IsNullOrEmpty(towerSceneName)) return;
            RunSaveRuntime.Delete();
            _restartRequested = true;
            PauseEligibilityChanged?.Invoke();
            Time.timeScale = 1f;
            Time.fixedDeltaTime = _normalFixedDeltaTime;
            SceneManager.LoadScene(towerSceneName, LoadSceneMode.Single);
        }

        /// <summary>Loads one fresh tower from pause. The caller recovers scene-leave ownership on failure.</summary>
        public async Awaitable<bool> RestartRunFromPause()
        {
            if (!CanRestartRunFromPause || !Application.CanStreamedLevelBeLoaded(towerSceneName)) return false;
            RunSaveRuntime.Delete();
            _restartRequested = true;
            await PrepareForSceneLeaveAsync();
            if (this == null) return false;
            Time.timeScale = 1f;
            Time.fixedDeltaTime = _normalFixedDeltaTime;
            AsyncOperation operation = SceneManager.LoadSceneAsync(towerSceneName, LoadSceneMode.Single);
            if (operation == null) return false;
            await operation;
            return true;
        }

        private async Awaitable PreloadArafSceneAsync(CancellationToken ct)
        {
            if (string.IsNullOrEmpty(arafSceneName))
            {
                Debug.LogWarning("[RunDirector] Araf sahne adı boş; Araf sistemi devre dışı (ölümler doğrudan Gerçek Ölüm olur).", this);
                return;
            }

            Scene existing = SceneManager.GetSceneByName(arafSceneName);
            if (!existing.IsValid() || !existing.isLoaded)
            {
                if (!Application.CanStreamedLevelBeLoaded(arafSceneName))
                {
                    Debug.LogWarning($"[RunDirector] '{arafSceneName}' sahnesi Build Settings içinde bulunamadı; Araf devre dışı bırakıldı.", this);
                    return;
                }

                _arafLoad = SceneManager.LoadSceneAsync(arafSceneName, LoadSceneMode.Additive);
                if (_arafLoad == null)
                {
                    Debug.LogWarning($"[RunDirector] '{arafSceneName}' sahnesi additive olarak yüklenemedi; Araf devre dışı bırakıldı.", this);
                    return;
                }

                await _arafLoad;
                ct.ThrowIfCancellationRequested();
            }

            _arafScene = SceneManager.GetSceneByName(arafSceneName);
            if (!_arafScene.IsValid() || !_arafScene.isLoaded)
            {
                Debug.LogWarning($"[RunDirector] '{arafSceneName}' sahnesi yüklendikten sonra doğrulanamadı; Araf devre dışı.", this);
                return;
            }

            GameObject[] roots = _arafScene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                _arafLevel = roots[i].GetComponentInChildren<ArafLevel>(true);
                if (_arafLevel != null) break;
            }

            if (_arafLevel == null)
            {
                Debug.LogWarning($"[RunDirector] '{arafSceneName}' sahnesinde ArafLevel bileşeni bulunamadı; Araf devre dışı.", this);
                return;
            }

            _arafLevel.SetContentActive(false);

            if (logTransitions)
            {
                Debug.Log($"<color=crimson><b>[RUN DIRECTOR]</b></color> Araf sahnesi ('{arafSceneName}') arka planda hazırlandı (Seed: {_state.Seed}).");
            }
        }

        private void ActivateAraf()
        {
            _arafLevel.SetContentActive(true);
            SceneManager.SetActiveScene(_arafScene);
            if (player == null) return;
            Transform entry = _arafLevel.EntryPoint != null ? _arafLevel.EntryPoint : _arafLevel.transform;
            ArafTuning tuning = _arafLevel.Tuning;
            float wound = Mathf.Max(0f, (tuning != null ? tuning.WoundMaxHealth : ArafTuning.DefaultWoundMaxHealth)
                - MetaRuntime.Profile.ArafWoundReduction);
            ArafWound.Apply(_state.Stats, wound);
            player.Revive(entry.position, Quaternion.Euler(0f, entry.eulerAngles.y, 0f));
        }

        private void RestorePlayer()
        {
            if (_state.Phase == RunPhase.TrueDeath) return;
            if (cardCatalog == null && _pendingPlayerSnapshot.CardIds.Length > 0)
            {
                cardCatalog = RunSaveMapper.ResolveCardCatalog(_tower);
                _state.Cards.Restore(_pendingPlayerSnapshot, cardCatalog);
            }
            bool enter = _state.Phase == RunPhase.InAraf && _arafLevel != null &&
                _arafScene.IsValid() && _arafScene.isLoaded;
            if (enter)
            {
                if (player != null)
                {
                    _deathPosition = player.transform.position;
                    _deathRotation = player.transform.rotation;
                }
                ActivateAraf();
                SetPhase(RunPhase.InAraf);
            }
            else if (_state.Phase != RunPhase.Tower) SetPhase(RunPhase.Tower);

            // Additive generation consumes random words and configures the visit a second time on resume.
            _state.RestoreStreams(_pendingPlayerSnapshot.StreamStates);
            _state.CardOffers.ConfigureVisit(_pendingPlayerSnapshot.MaxOffers);
            RunSaveMapper.ApplyPlayerSnapshot(_pendingPlayerSnapshot, player, _ammo, _energy, _weapons);
            _pendingPlayerSnapshot = null;
            if (enter) RunEvents.RaiseEnteredAraf();
            else if (_tower != null && _tower.CurrentLayout != null) SaveCheckpoint();
        }

        private void HandleCardResolved(CurseBlessingDefinition _) => HandleCheckpoint();
        private void HandleFloorBuilt(TowerFloorLayout _) => HandleCheckpoint();
        private void HandleCheckpoint()
        {
            if (RunEvents.CurrentRun == _state) SaveCheckpoint();
        }

        /// <summary>Saves a playable checkpoint, optionally targeting the next floor.</summary>
        public void SaveCheckpoint(int floorIndexOverride = -1)
        {
            if (_state == null || _state.Phase == RunPhase.TrueDeath || _pendingPlayerSnapshot != null ||
                _sceneDeparture || _restartRequested) return;
            if (floorIndexOverride < 0 && RunEvents.IsFloorSummaryOpen) floorIndexOverride = _state.FloorIndex + 1;
            RunSaveRuntime.Save(RunSaveMapper.Capture(_state, towerSceneName, player, _ammo, _energy,
                _weapons, floorIndexOverride));
        }

        private void HandlePlayerDied()
        {
            if (_sceneDeparture || _isTransitioning || _state == null) return;

            bool arafReady = _arafLevel != null && _arafScene.IsValid() && _arafScene.isLoaded;
            if (_state.Phase == RunPhase.Tower && _state.CanEnterAraf && arafReady)
            {
                _ = EnterArafAsync(_flowCancellation.Token);
            }
            else
            {
                TrueDeath();
            }
        }

        private async Awaitable EnterArafAsync(CancellationToken ct)
        {
            _isTransitioning = true;
            PauseEligibilityChanged?.Invoke();
            try
            {
                SetPhase(RunPhase.FallingToAraf);

                if (player != null)
                {
                    _deathPosition = player.transform.position;
                    _deathRotation = Quaternion.Euler(0f, player.transform.eulerAngles.y, 0f);
                }

                IRetryableEncounter activeEncounter = RunEvents.ActiveEncounter;
                _pendingEncounter = (activeEncounter != null && activeEncounter.CanResumeAfterDeath)
                    ? activeEncounter
                    : null;

                _pendingEncounter?.SuspendForPurgatory();
                _state.ConsumeArafCharge();

                if (transition != null)
                {
                    transition.BeginSlowMo();
                    await transition.FadeOut(transition.ArafTint, ArafTransition.MessageKind.Enter, ct);
                }

                ActivateAraf();

                if (transition != null)
                {
                    transition.EndSlowMo();
                    await transition.FadeIn(ct);
                }

                SetPhase(RunPhase.InAraf);
                RunEvents.RaiseEnteredAraf();
            }
            catch (OperationCanceledException)
            {
                if (transition != null) transition.EndSlowMo();
            }
            finally
            {
                _isTransitioning = false;
                PauseEligibilityChanged?.Invoke();
            }
        }

        private void HandleEscapePortal()
        {
            if (_sceneDeparture || _isTransitioning || _state == null || _state.Phase != RunPhase.InAraf) return;
            _ = EscapeArafAsync(_flowCancellation.Token);
        }

        private async Awaitable EscapeArafAsync(CancellationToken ct)
        {
            _isTransitioning = true;
            PauseEligibilityChanged?.Invoke();
            try
            {
                SetPhase(RunPhase.EscapingAraf);

                if (transition != null)
                {
                    await transition.FadeOut(Color.black, ArafTransition.MessageKind.Escape, ct);
                }

                if (_towerScene.IsValid() && _towerScene.isLoaded)
                {
                    SceneManager.SetActiveScene(_towerScene);
                }

                if (_arafLevel != null)
                {
                    _arafLevel.SetContentActive(false);
                }

                ArafWound.Remove(_state.Stats);
                if (_pendingEncounter != null)
                {
                    _pendingEncounter.ResumeAfterPurgatory();
                }
                else if (player != null)
                {
                    Vector3 respawnPos = towerFallbackRespawn != null ? towerFallbackRespawn.position : _deathPosition;
                    Quaternion respawnRot = towerFallbackRespawn != null
                        ? Quaternion.Euler(0f, towerFallbackRespawn.eulerAngles.y, 0f)
                        : _deathRotation;
                    player.Revive(respawnPos, respawnRot);
                }

                _pendingEncounter = null;

                if (transition != null)
                {
                    await transition.FadeIn(ct);
                }

                SetPhase(RunPhase.Tower);
                RunEvents.RaiseEscapedAraf();
            }
            catch (OperationCanceledException)
            {
                ArafWound.Remove(_state.Stats);
                if (transition != null) transition.EndSlowMo();
            }
            finally
            {
                _isTransitioning = false;
                PauseEligibilityChanged?.Invoke();
            }
        }

        private void HandleFloorCleared(RunSummary summary)
        {
            if (RunEvents.CurrentRun != _state) return;
            AwardShardsOnce(true);
            SaveCheckpoint(floorIndexOverride: _state.FloorIndex + 1);
        }

        private void AwardShardsOnce(bool victory)
        {
            if (_shardsAwarded || _state == null) return;
            _shardsAwarded = true;
            RunRecord record = _state.Record;
            int shards = SoulShardCalculator.Calculate(record.RoomsCleared, record.SealsBroken,
                record.BossesDefeated, record.TotalKills).Total;
            record.SetLastShardsAwarded(shards);
            MetaRuntime.AwardRunShards(shards, victory);
        }

        private void TrueDeath()
        {
            _pendingEncounter = null;
            RunSaveRuntime.Delete();
            SetPhase(RunPhase.TrueDeath);

            if (transition != null)
            {
                transition.Hide();
            }

            AwardShardsOnce(false);
            RunEvents.RaiseTrueDeath();
        }

        private void SetPhase(RunPhase newPhase)
        {
            _state.SetPhase(newPhase);
            if (logTransitions)
            {
                Debug.Log($"<color=crimson><b>[RUN PHASE]</b></color> -> <b>{newPhase}</b> (ArafUsed: {_state.ArafChargeUsed})");
            }
            RunEvents.RaisePhaseChanged(newPhase);
        }

        [ContextMenu("Debug: Kill Player")]
        private void DebugKillPlayer()
        {
            if (!Application.isPlaying || player == null) return;
            player.TakeDamage(9999f, player.transform.position, Vector3.up);
        }

        [ContextMenu("Debug: Escape Araf")]
        private void DebugEscapeAraf()
        {
            if (!Application.isPlaying) return;
            HandleEscapePortal();
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>Dev-only helper that immediately transitions the player from Tower into Araf.</summary>
        public bool DevForceEnterAraf()
        {
            if (!Application.isPlaying || _isTransitioning || _state == null || _state.Phase != RunPhase.Tower)
                return false;
            _state.DevResetArafCharge();
            if (player != null)
            {
                _deathPosition = player.transform.position;
                _deathRotation = player.transform.rotation;
            }
            HandlePlayerDied();
            return true;
        }
#endif
    }
}
