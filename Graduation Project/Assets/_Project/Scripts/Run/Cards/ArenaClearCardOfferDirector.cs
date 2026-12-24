using RetroFPS.Pause;
using RetroFPS.Settings;
using UnityEngine;
using UnityEngine.SceneManagement;
using CardOfferRerollHandler = RetroFPS.Run.RunEvents.CardOfferRerollHandler;

namespace RetroFPS.Run.Cards
{
    /// <summary>Coordinates arena reward timing and hands clock ownership to the card view.</summary>
    [DisallowMultipleComponent]
    public sealed class ArenaClearCardOfferDirector : MonoBehaviour
    {
        private static ArenaClearCardOfferDirector _instance;
        private readonly ArenaClearOfferSequenceState _state = new ArenaClearOfferSequenceState();
        private CardOffer _pendingOffer;
        private CardOfferRerollHandler _pendingReroll;
        private PlayerLook _cachedPlayerLook;

        /// <summary>Current sequence director, if created.</summary>
        public static ArenaClearCardOfferDirector Instance => _instance;

        /// <summary>True while this director owns Time.timeScale (slow-mo, freeze beat, or resume ramp).</summary>
        public static bool IsClockControlled =>
            _instance != null
            && _instance._state.IsActive
            && _instance._state.Phase != ArenaClearSequencePhase.AwaitingOfferClose;

        /// <summary>Returns whether a direct screen offer can be started right now without dropping or burning budget.</summary>
        public static bool CanTriggerDirectOffer()
        {
            if (!Application.isPlaying) return !RunEvents.IsCardOfferOpen;
            if (RunEvents.IsCardOfferOpen || GamePause.IsSimulationBlocked) return false;
            RunState run = RunEvents.CurrentRun;
            if (run == null || run.Phase == RunPhase.TrueDeath) return false;
            if (_instance != null && _instance._state.IsActive
                && _instance._state.Phase != ArenaClearSequencePhase.ResumeRamp)
                return false;
            return true;
        }

        private bool _pendingResumeClockApply;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _instance = null;

        /// <summary>Finds the active director or creates a persistent runtime host.</summary>
        public static ArenaClearCardOfferDirector EnsureInstance()
        {
            if (_instance == null && Application.isPlaying)
            {
                _instance = FindAnyObjectByType<ArenaClearCardOfferDirector>();
                if (_instance == null)
                {
                    var host = new GameObject(nameof(ArenaClearCardOfferDirector));
                    DontDestroyOnLoad(host);
                    _instance = host.AddComponent<ArenaClearCardOfferDirector>();
                }
            }
            return _instance;
        }

        /// <summary>Queues a direct reward in play mode or opens it synchronously in edit mode.</summary>
        public static bool TriggerDirectOffer(CardOffer offer, CardOfferRerollHandler rerollHandler = null)
        {
            if (!Application.isPlaying)
            {
                RunEvents.RaiseCardOfferOpened(offer, rerollHandler);
                return true;
            }
            if (offer.Count == 0 || RunEvents.IsCardOfferOpen) return false;
            return EnsureInstance().BeginOfferSequence(offer, rerollHandler);
        }

        private void OnEnable()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(this);
                return;
            }
            _instance = this;
            RunEvents.OnCardOfferResolved += HandleCardOfferResolved;
            RunEvents.OnTrueDeath += CancelSequence;
            RunEvents.OnRunChanged += HandleRunChanged;
            SceneManager.sceneUnloaded += HandleSceneUnloaded;
        }

        private void OnDisable()
        {
            RunEvents.OnCardOfferResolved -= HandleCardOfferResolved;
            RunEvents.OnTrueDeath -= CancelSequence;
            RunEvents.OnRunChanged -= HandleRunChanged;
            SceneManager.sceneUnloaded -= HandleSceneUnloaded;
            CancelSequence();
            if (_instance == this) _instance = null;
        }

        private void OnDestroy()
        {
            if (_state.IsActive) CancelSequence();
            if (_instance == this) _instance = null;
        }

        private bool BeginOfferSequence(CardOffer offer, CardOfferRerollHandler rerollHandler)
        {
            if (!isActiveAndEnabled || GamePause.IsSimulationBlocked || RunEvents.CurrentRun?.Phase == RunPhase.TrueDeath)
                return false;
            if (_state.IsActive)
            {
                if (_state.Phase == ArenaClearSequencePhase.ResumeRamp)
                {
                    var cancelResult = _state.Cancel();
                    _pendingResumeClockApply = false;
                    ApplyClock(cancelResult);
                }
                else
                {
                    return false;
                }
            }

            HitstopManager hitstop = HitstopManager.Instance;
            if (hitstop != null) hitstop.CancelHitstop();
            float baselineScale = Time.timeScale;
            float baselineFixed = hitstop != null ? hitstop.NormalFixedDeltaTime : Time.fixedDeltaTime;
            bool reduceMotion = GameSettings.Current.ReduceMotion;
            if (!_state.TryBegin(baselineScale, baselineFixed, reduceMotion)) return false;

            _pendingOffer = offer;
            _pendingReroll = rerollHandler;
            RunEvents.RaiseArenaClearSlowMoStarted();
            if (!reduceMotion)
            {
                if (_cachedPlayerLook == null) _cachedPlayerLook = FindAnyObjectByType<PlayerLook>();
                if (_cachedPlayerLook != null) _cachedPlayerLook.DoFovKick(-5.5f);
            }
            return true;
        }

        private void LateUpdate()
        {
            if (!_pendingResumeClockApply || GamePause.IsSimulationBlocked) return;
            _pendingResumeClockApply = false;
            if (_state.Phase != ArenaClearSequencePhase.ResumeRamp) return;
            float baseline = _state.BaselineTimeScale;
            float scale = _state.CurrentTimeScale;
            Time.timeScale = scale;
            Time.fixedDeltaTime = Mathf.Max(0.000001f, _state.BaselineFixedDeltaTime * (baseline > 0f ? scale / baseline : 1f));
        }

        private void Update()
        {
            if (!_state.IsActive || GamePause.IsSimulationBlocked) return;
            var result = _state.Tick(Time.unscaledDeltaTime);
            ApplyClock(result);
            if (result.EnteredFreezeBeat) RunEvents.RaiseArenaClearFreezeBeat();
            if (!result.ReadyToOpenOffer) return;

            RunEvents.RaiseCardOfferOpened(_pendingOffer, _pendingReroll);
            // A synchronous resolution may already have started the resume ramp.
            if (_state.Phase != ArenaClearSequencePhase.AwaitingOfferClose) return;
            if (!RunEvents.IsCardOfferOpen) CancelSequence();
            else if (!GamePause.IsSimulationBlocked)
            {
                // RunEvents latches the offer even if no view acquired the pause.
                CancelSequence();
                RunEvents.CancelCardOffer();
            }
        }

        private void HandleCardOfferResolved(CurseBlessingDefinition chosen)
        {
            if (_state.Phase != ArenaClearSequencePhase.AwaitingOfferClose) return;
            ClearPending();
            RunState run = RunEvents.CurrentRun;
            var result = _state.NotifyOfferClosed(run != null && run.Phase != RunPhase.TrueDeath);
            if (result.EnteredResumeRamp)
            {
                // Defer initial clock write until LateUpdate so CardOfferView.Close() finishes restoring first.
                _pendingResumeClockApply = true;
                RunEvents.RaiseArenaClearResumeStarted();
            }
            else if (!GamePause.IsSimulationBlocked)
            {
                ApplyClock(result);
            }
        }

        private void HandleRunChanged(RunState run) => CancelSequence();

        private void HandleSceneUnloaded(Scene scene)
        {
            _cachedPlayerLook = null;
            CancelSequence();
        }

        private void CancelSequence()
        {
            ClearPending();
            _pendingResumeClockApply = false;
            var result = _state.Cancel();
            if (!result.ApplyTimeScale) return;
            if (GamePause.IsPaused)
            {
                if (GamePause.Service is PauseService owner)
                    owner.SetRestorationTime(result.TimeScale, result.FixedDeltaTime);
            }
            else if (!GamePause.IsSimulationBlocked)
            {
                ApplyClock(result);
            }
        }

        private void ClearPending()
        {
            _pendingOffer = default;
            _pendingReroll = null;
        }

        private static void ApplyClock(ArenaClearOfferSequenceState.StepResult result)
        {
            if (!result.ApplyTimeScale) return;
            Time.timeScale = result.TimeScale;
            Time.fixedDeltaTime = result.FixedDeltaTime;
        }
    }
}
