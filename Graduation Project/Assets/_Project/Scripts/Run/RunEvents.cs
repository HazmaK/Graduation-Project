using System;
using RetroFPS.Meta;
using RetroFPS.Relics;
using UnityEngine;
using RetroFPS.Combat;
using RetroFPS.Run.Cards;

namespace RetroFPS.Run
{
    /// <summary>
    /// Koşu (Run) ve Araf (Purgatory) yaşam döngüsü için merkezi, sıfır bağımlılıklı olay ve aktif karşılaşma kaydı.
    /// </summary>
    public static class RunEvents
    {
        private static IRetryableEncounter _activeEncounter;
        private static RunState _currentRun;
        private static RunRandom[] _fallbackStreams;
        private static int _fallbackSeed;
        private static bool _isCardOfferOpen;
        private static CardOffer _currentCardOffer;
        private static CardOfferRerollHandler _activeOfferReroller;
        private static bool _isFloorSummaryOpen;
        private static RunSummary _lastFloorSummary;

        /// <summary>Whether the current floor summary is awaiting continuation.</summary>
        public static bool IsFloorSummaryOpen => _isFloorSummaryOpen;

        /// <summary>Most recently captured floor summary, or an empty summary for a new run.</summary>
        public static RunSummary LastFloorSummary => _lastFloorSummary;

        /// <summary>Raised once when a floor summary opens.</summary>
        public static event Action<RunSummary> OnFloorCleared;

        /// <summary>Raised after an open floor summary closes and the floor advances.</summary>
        public static event Action OnFloorContinued;

        /// <summary>Requests a floor or encounter announcement.</summary>
        public static event Action<string, string> OnTowerBannerRequested;
        public static event Action<string, string> OnTowerChoiceChanged;
        public static void ShowTowerChoice(string left, string right) => OnTowerChoiceChanged?.Invoke(left, right);

        /// <summary>Publishes the Tower title and supporting text to HUD listeners.</summary>
        public static void RaiseTowerBanner(string title, string subtitle) =>
            OnTowerBannerRequested?.Invoke(title, subtitle);

        /// <summary>Captures a Tower floor unless there is no run or a summary is already open.</summary>
        public static void RaiseFloorCleared()
        {
            if (_currentRun == null || _currentRun.Phase != RunPhase.Tower || _isFloorSummaryOpen) return;
            _lastFloorSummary = _currentRun.CreateSummary();
            _isFloorSummaryOpen = true;
            OnFloorCleared?.Invoke(_lastFloorSummary);
        }

        /// <summary>Clears summary ownership without advancing the floor or notifying continuation listeners.</summary>
        public static void CloseFloorSummary() => _isFloorSummaryOpen = false;

        /// <summary>Closes an open summary, advances the current floor, and notifies listeners.</summary>
        public static void ContinueAfterFloorClear()
        {
            if (!_isFloorSummaryOpen) return;
            _isFloorSummaryOpen = false;
            _currentRun?.AdvanceFloor();
            OnFloorContinued?.Invoke();
        }

        /// <summary>Whether an offer is waiting for a choice or refusal.</summary>
        public static bool IsCardOfferOpen => _isCardOfferOpen;

        /// <summary>The currently open offer, or an empty offer when closed.</summary>
        public static CardOffer CurrentCardOffer => _currentCardOffer;

        /// <summary>Whether the currently open offer has a reroll provider and at least one reroll charge remaining.</summary>
        public static bool CanRerollCurrentOffer =>
            _isCardOfferOpen && _currentRun != null && _activeOfferReroller != null && _currentRun.RerollsRemaining > 0;

        /// <summary>Raised when the arena reward slowdown begins.</summary>
        public static event Action OnArenaClearSlowMoStarted;

        /// <summary>Raised when the arena reward reaches its freeze beat.</summary>
        public static event Action OnArenaClearFreezeBeat;

        /// <summary>Raised when gameplay starts easing back after a reward.</summary>
        public static event Action OnArenaClearResumeStarted;

        /// <summary>Signals the start of the arena reward slowdown.</summary>
        public static void RaiseArenaClearSlowMoStarted() => OnArenaClearSlowMoStarted?.Invoke();

        /// <summary>Signals the frozen interval before the offer opens.</summary>
        public static void RaiseArenaClearFreezeBeat() => OnArenaClearFreezeBeat?.Invoke();

        /// <summary>Signals the start of the post-offer resume ramp.</summary>
        public static void RaiseArenaClearResumeStarted() => OnArenaClearResumeStarted?.Invoke();

        /// <summary>Raised when a new card offer opens.</summary>
        public static event Action<CardOffer> OnCardOfferOpened;

        /// <summary>Requests a replacement from the altar that owns the open offer.</summary>
        public delegate bool CardOfferRerollHandler(out CardOffer offer);

        /// <summary>Raised after both the offer and the remaining reroll count have changed.</summary>
        public static event Action<CardOffer> OnCardOfferRerolled;

        /// <summary>Raised when an offer closes; null means refused or acquisition failed.</summary>
        public static event Action<CurseBlessingDefinition> OnCardOfferResolved;

        /// <summary>Raised after the current run successfully acquires an offered card.</summary>
        public static event Action<CurseBlessingDefinition> OnCardAcquired;

        internal static void NotifyCarriedCard(CurseBlessingDefinition card) => OnCardAcquired?.Invoke(card);

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>Raised when the developer panel removes or clears cards from the active run.</summary>
        public static event Action OnDevCardsReset;

        /// <summary>Dev-only helper that acquires a card directly and notifies HUD listeners.</summary>
        public static bool DevAcquireCard(CurseBlessingDefinition card)
        {
            if (card == null || _currentRun == null) return false;
            if (!_currentRun.Cards.TryAcquire(card)) return false;
            MetaRuntime.TryDiscoverCard(card.Id);
            OnCardAcquired?.Invoke(card);
            return true;
        }

        /// <summary>Dev-only helper that notifies HUD views after cards were removed or cleared.</summary>
        public static void DevNotifyCardsReset()
        {
            OnDevCardsReset?.Invoke();
        }
#endif

        /// <summary>Sahnedeki etkin koşu; yönetici bulunmadığında null döndürür.</summary>
        public static RunState CurrentRun => _currentRun;

        /// <summary>Raised when the current run is assigned or cleared.</summary>
        public static event Action<RunState> OnRunChanged;

        /// <summary>Forwards charge changes and the charge snapshot of a newly assigned run.</summary>
        public static event Action<bool> OnArafChargeChanged;

        /// <summary>Reports the current slot and charge.</summary>
        public static event Action<ActiveRelicId, int, int> OnActiveRelicChanged;
        /// <summary>Reports successful activations.</summary>
        public static event Action<ActiveRelicId> OnActiveRelicUsed;
        /// <summary>Reports the run key balance.</summary>
        public static event Action<int> OnBoneKeysChanged;
        /// <summary>Reports prompt visibility and localization keys.</summary>
        public static event Action<bool, string, string> OnWorldPromptChanged;

        /// <summary>Publishes a slot snapshot.</summary>
        public static void RaiseActiveRelicChanged(ActiveRelicId id, int charge, int maxCharge)
            => OnActiveRelicChanged?.Invoke(id, charge, maxCharge);
        /// <summary>Publishes an activation.</summary>
        public static void RaiseActiveRelicUsed(ActiveRelicId id) => OnActiveRelicUsed?.Invoke(id);
        /// <summary>Publishes a key balance.</summary>
        public static void RaiseBoneKeysChanged(int count) => OnBoneKeysChanged?.Invoke(count);
        /// <summary>Shows or hides the current world prompt.</summary>
        public static void RaiseWorldPromptChanged(bool visible, string promptKey, string subjectKey = "")
            => OnWorldPromptChanged?.Invoke(visible, promptKey, subjectKey);

        private static void DetachRun()
        {
            if (_currentRun == null) return;
            _currentRun.OnArafChargeChanged -= ForwardArafChargeChanged;
            _currentRun.ActiveRelic.OnChanged -= RaiseActiveRelicChanged;
            _currentRun.OnBoneKeysChanged -= RaiseBoneKeysChanged;
        }

        /// <summary>Etkin koşuyu kaydeder veya null ile temizler.</summary>
        public static void SetCurrentRun(RunState state)
        {
            DetachRun();
            _currentRun = state;
            _activeOfferReroller = null;
            _isCardOfferOpen = false;
            _currentCardOffer = default;
            _isFloorSummaryOpen = false;
            _lastFloorSummary = default;
            _isPurifyShrineOpen = false;
            _purifyShrineConsumedCallback = null;
            if (state != null)
            {
                state.OnArafChargeChanged += ForwardArafChargeChanged;
                state.ActiveRelic.OnChanged += RaiseActiveRelicChanged;
                state.OnBoneKeysChanged += RaiseBoneKeysChanged;
            }
            RaiseWorldPromptChanged(false, "");
            OnRunChanged?.Invoke(state);
            ActiveRelicState slot = state?.ActiveRelic;
            RaiseActiveRelicChanged(slot?.Equipped ?? ActiveRelicId.None, slot?.Charge ?? 0, slot?.MaxCharge ?? 0);
            RaiseBoneKeysChanged(state?.BoneKeys ?? 0);
            OnArafChargeChanged?.Invoke(state != null && state.ArafChargeUsed);
        }

        public static void PublishRun(RunState run) => SetCurrentRun(run);

        private static void ForwardArafChargeChanged(bool used) => OnArafChargeChanged?.Invoke(used);

        /// <summary>Etkin koşunun akışını veya koşu yoksa süreç boyunca paylaşılan yedek akışı döndürür.</summary>
        public static RunRandom GetStream(RunStream stream)
        {
            if (_currentRun != null) return _currentRun.GetStream(stream);
            if (_fallbackStreams == null)
            {
                _fallbackSeed = Environment.TickCount;
                _fallbackStreams = new RunRandom[11];
            }
            int index = (int)stream;
            return _fallbackStreams[index] ??
                (_fallbackStreams[index] = RunRandom.Derive(_fallbackSeed, stream));
        }

        /// <summary>
        /// Koşu evresi değiştiğinde tetiklenir.
        /// </summary>
        public static event Action<RunPhase> OnPhaseChanged;

        /// <summary>
        /// Oyuncu Araf boyutuna tamamen giriş yaptığında tetiklenir.
        /// </summary>
        public static event Action OnEnteredAraf;

        /// <summary>
        /// Oyuncu Araf'tan kaçıp kuleye geri döndüğünde tetiklenir.
        /// </summary>
        public static event Action OnEscapedAraf;

        /// <summary>
        /// Oyuncu gerçek ölüm (True Death) durumuna düştüğünde tetiklenir.
        /// </summary>
        public static event Action OnTrueDeath;

        /// <summary>
        /// Oyuncu Araf içindeki kan/kaçış portalına ulaştığında tetiklenir.
        /// </summary>
        public static event Action OnEscapePortalReached;

        /// <summary>Araf mühür sayıları değiştiğinde yükseltilir.</summary>
        public static event Action<int, int> OnArafSealsChanged;

        /// <summary>Araf uyanış seviyesi değiştiğinde yükseltilir.</summary>
        public static event Action<int> OnArafAwakeningChanged;

        private static bool _isAltarModalOpen;

        /// <summary>True while the in-game Kefaret Altar modal is open.</summary>
        public static bool IsAltarModalOpen => _isAltarModalOpen;

        /// <summary>Raised when the player interacts with a physical Kefaret Altar in the world.</summary>
        public static event Action OnAltarModalOpened;

        /// <summary>Raised when the in-game Kefaret Altar modal closes.</summary>
        public static event Action OnAltarModalClosed;

        /// <summary>Raised when the player enters or leaves a Kefaret Altar interaction radius.</summary>
        public static event Action<bool> OnAltarPromptChanged;

        private static bool _isPurifyShrineOpen;
        private static Action _purifyShrineConsumedCallback;

        /// <summary>True while the in-game Curse Purification Shrine modal is open.</summary>
        public static bool IsPurifyShrineOpen => _isPurifyShrineOpen;

        /// <summary>Raised when the player interacts with a Purification Shrine in the world.</summary>
        public static event Action OnPurifyShrineOpened;

        /// <summary>Raised when the Purification Shrine modal closes.</summary>
        public static event Action OnPurifyShrineClosed;

        /// <summary>Raised when the player enters or leaves a Purification Shrine interaction radius.</summary>
        public static event Action<bool> OnPurifyPromptChanged;

        /// <summary>Son bildirilen toplanmış mühür sayısı.</summary>
        public static int ArafSealsCollected { get; private set; }
        /// <summary>Son bildirilen toplam mühür sayısı.</summary>
        public static int ArafSealsTotal { get; private set; }
        /// <summary>Son bildirilen uyanış seviyesi.</summary>
        public static int ArafAwakeningLevel { get; private set; }

        /// <summary>
        /// Oyuncunun şu anda içinde savaştığı aktif yeniden denenebilir karşılaşma.
        /// </summary>
        public static IRetryableEncounter ActiveEncounter => _activeEncounter;

        /// <summary>
        /// Aktif karşılaşmayı kaydeder.
        /// </summary>
        public static void RegisterActiveEncounter(IRetryableEncounter e)
        {
            _activeEncounter = e;
        }

        /// <summary>
        /// Kayıtlı aktif karşılaşma verilen örnek ile aynıysa kaydı temizler.
        /// </summary>
        public static void UnregisterActiveEncounter(IRetryableEncounter e)
        {
            if (ReferenceEquals(_activeEncounter, e))
            {
                _activeEncounter = null;
            }
        }

        /// <summary>
        /// Evre değişimi olayını tetikler.
        /// </summary>
        public static void RaisePhaseChanged(RunPhase phase)
            => OnPhaseChanged?.Invoke(phase);

        /// <summary>
        /// Araf'a giriş olayını tetikler.
        /// </summary>
        public static void RaiseEnteredAraf()
            => OnEnteredAraf?.Invoke();

        /// <summary>
        /// Araf'tan kaçış olayını tetikler.
        /// </summary>
        public static void RaiseEscapedAraf()
            => OnEscapedAraf?.Invoke();

        /// <summary>
        /// Gerçek ölüm olayını tetikler.
        /// </summary>
        public static void RaiseTrueDeath()
        {
            CloseFloorSummary();
            OnTrueDeath?.Invoke();
        }

        /// <summary>
        /// Kaçış portalına ulaşma olayını tetikler.
        /// </summary>
        public static void RaiseEscapePortalReached()
            => OnEscapePortalReached?.Invoke();

        /// <summary>Araf mühür sayılarını kaydeder ve dinleyicilere iletir.</summary>
        public static void RaiseArafSealsChanged(int collected, int total)
        {
            ArafSealsCollected = collected;
            ArafSealsTotal = total;
            OnArafSealsChanged?.Invoke(collected, total);
        }

        /// <summary>Araf uyanış seviyesini kaydeder ve dinleyicilere iletir.</summary>
        public static void RaiseArafAwakeningChanged(int level)
        {
            ArafAwakeningLevel = level;
            OnArafAwakeningChanged?.Invoke(level);
        }

        /// <summary>Opens the in-game Kefaret Altar modal unless it is already open.</summary>
        public static void RaiseAltarModalOpened()
        {
            if (_isAltarModalOpen) return;
            if (OnAltarModalOpened == null)
            {
                UnityEngine.Debug.LogWarning("[RunEvents] No InGameAltarModalView listener found. Run RetroFPS/Build Combat HUD.");
                return;
            }
            _isAltarModalOpen = true;
            OnAltarModalOpened.Invoke();
        }

        /// <summary>Closes the in-game Kefaret Altar modal if open.</summary>
        public static void RaiseAltarModalClosed()
        {
            if (!_isAltarModalOpen) return;
            _isAltarModalOpen = false;
            OnAltarModalClosed?.Invoke();
        }

        /// <summary>Notifies the HUD whether the Kefaret Altar interaction prompt should be visible.</summary>
        public static void RaiseAltarPromptChanged(bool visible)
            => OnAltarPromptChanged?.Invoke(visible);

        /// <summary>Opens the Purification Shrine modal unless it is already open.</summary>
        public static void RaisePurifyShrineOpened(Action onConsumed)
        {
            if (_isPurifyShrineOpen) return;
            if (OnPurifyShrineOpened == null)
            {
                UnityEngine.Debug.LogWarning("[RunEvents] No PurificationShrineView listener found. Run RetroFPS/Build Combat HUD.");
                return;
            }
            _purifyShrineConsumedCallback = onConsumed;
            _isPurifyShrineOpen = true;
            OnPurifyShrineOpened.Invoke();
        }

        /// <summary>Marks the active Purification Shrine as consumed once the player performs an action.</summary>
        public static void NotifyPurifyShrineConsumed()
        {
            Action callback = _purifyShrineConsumedCallback;
            _purifyShrineConsumedCallback = null;
            callback?.Invoke();
        }

        /// <summary>Closes the Purification Shrine modal if open.</summary>
        public static void RaisePurifyShrineClosed()
        {
            if (!_isPurifyShrineOpen) return;
            _isPurifyShrineOpen = false;
            _purifyShrineConsumedCallback = null;
            OnPurifyShrineClosed?.Invoke();
        }

        /// <summary>Notifies the HUD whether the Purification Shrine interaction prompt should be visible.</summary>
        public static void RaisePurifyPromptChanged(bool visible)
            => OnPurifyPromptChanged?.Invoke(visible);

        /// <summary>Opens an offer unless another offer is already open.</summary>
        public static void RaiseCardOfferOpened(CardOffer offer)
            => RaiseCardOfferOpened(offer, null);

        /// <summary>Opens an offer with an optional replacement provider for its lifetime.</summary>
        public static void RaiseCardOfferOpened(CardOffer offer, CardOfferRerollHandler rerollHandler)
        {
            if (_isCardOfferOpen) return;
            _activeOfferReroller = rerollHandler;
            _currentCardOffer = offer;
            _isCardOfferOpen = true;
            OnCardOfferOpened?.Invoke(offer);
        }

        /// <summary>Replaces an open offer and spends a reroll only if a new choice is available.</summary>
        public static bool TryRerollCurrentOffer()
        {
            RunState run = _currentRun;
            CardOfferRerollHandler reroll = _activeOfferReroller;
            if (!_isCardOfferOpen || run == null || reroll == null || run.RerollsRemaining <= 0)
                return false;
            if (!reroll(out CardOffer next) || next.Count == 0) return false;
            // A callback may close the offer or replace the run before returning.
            if (run != _currentRun || !ReferenceEquals(reroll, _activeOfferReroller) || !run.TryConsumeReroll())
                return false;
            _currentCardOffer = next;
            OnCardOfferRerolled?.Invoke(next);
            return true;
        }

        /// <summary>Closes the open offer and acquires a valid choice, or reports explicit refusal.</summary>
        public static void ResolveCardOffer(CurseBlessingDefinition chosenOrNull)
            => CloseCardOfferInternal(chosenOrNull, consumeRefuseOnNull: true);

        /// <summary>Closes the open offer due to an interrupt (death, scene unload, run change) without consuming a refusal.</summary>
        public static void CancelCardOffer()
            => CloseCardOfferInternal(null, consumeRefuseOnNull: false);

        private static void CloseCardOfferInternal(CurseBlessingDefinition chosenOrNull, bool consumeRefuseOnNull)
        {
            if (!_isCardOfferOpen) return;
            CurseBlessingDefinition chosen = _currentCardOffer.Contains(chosenOrNull) ? chosenOrNull : null;
            RunState run = _currentRun;
            // Close before callbacks so a reentrant resolution cannot acquire twice.
            _activeOfferReroller = null;
            _isCardOfferOpen = false;
            _currentCardOffer = default;
            if (chosenOrNull == null && consumeRefuseOnNull) run?.TryConsumeRefuse();
            if (chosen != null && run != null && run.Cards.TryAcquire(chosen))
            {
                if (!RetroFPS.Tutorial.TutorialEvents.IsInTutorial) MetaRuntime.TryDiscoverCard(chosen.Id);
                OnCardAcquired?.Invoke(chosen);
            }
            else
                chosen = null;
            OnCardOfferResolved?.Invoke(chosen);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            DetachRun();
            OnRunChanged = null;
            OnArafChargeChanged = null;
            OnActiveRelicChanged = null;
            OnActiveRelicUsed = null;
            OnBoneKeysChanged = null;
            OnWorldPromptChanged = null;
            OnPhaseChanged = null;
            OnEnteredAraf = null;
            OnEscapedAraf = null;
            OnTrueDeath = null;
            OnEscapePortalReached = null;
            OnArafSealsChanged = null;
            OnArafAwakeningChanged = null;
            _isAltarModalOpen = false;
            OnAltarModalOpened = null;
            OnAltarModalClosed = null;
            OnAltarPromptChanged = null;
            _isPurifyShrineOpen = false;
            _purifyShrineConsumedCallback = null;
            OnPurifyShrineOpened = null;
            OnPurifyShrineClosed = null;
            OnPurifyPromptChanged = null;
            ArafSealsCollected = 0;
            ArafSealsTotal = 0;
            ArafAwakeningLevel = 0;
            OnArenaClearSlowMoStarted = null;
            OnArenaClearFreezeBeat = null;
            OnArenaClearResumeStarted = null;
            OnCardOfferOpened = null;
            OnCardOfferRerolled = null;
            _activeOfferReroller = null;
            OnCardOfferResolved = null;
            OnCardAcquired = null;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            OnDevCardsReset = null;
#endif
            OnFloorCleared = null;
            OnFloorContinued = null;
            OnTowerBannerRequested = null;
            OnTowerChoiceChanged = null;
            _isFloorSummaryOpen = false;
            _lastFloorSummary = default;
            _isCardOfferOpen = false;
            _currentCardOffer = default;
            _activeEncounter = null;
            _currentRun = null;
            _fallbackStreams = null;
            _fallbackSeed = 0;
        }
    }
}
