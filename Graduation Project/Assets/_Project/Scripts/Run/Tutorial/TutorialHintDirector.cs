using System;
using RetroFPS.Meta;
using RetroFPS.Relics;
using RetroFPS.Run.Cards;
using RetroFPS.Settings;
using RetroFPS.Tutorial;
using UnityEngine;

namespace RetroFPS.Run.Tutorial
{
    /// <summary>Publishes each Tower and Araf discovery once per profile and guides the post-tutorial Altar lesson.</summary>
    public sealed class TutorialHintDirector : MonoBehaviour
    {
        private static TutorialHintDirector _instance;
        private Tower.TowerDirector _tower;
        private bool _altarPinned;
        private bool _entranceGateLocked;
        private bool _isAltarOpen;
        private bool _altarVisitedAfterTutorial;
        private bool _subscribed;
        private bool _awaitingCardCodexOpen;

        /// <summary>Seals the Floor 1 Entrance Hall exit after Tutorial and pins the Kefaret Altar lesson.</summary>
        internal static void BeginEntranceLesson(PlayerHealth player, Tower.TowerDirector tower)
        {
            if (player == null) return;
            Bootstrap();
            _instance._tower = tower;
            _instance._entranceGateLocked = tower != null && tower.LockEntranceExitForTutorial();
            _instance._altarVisitedAfterTutorial = false;
            if (!GameSettings.Current.ShowTutorialHints) return;
            _instance._altarPinned = true;
            TutorialEvents.SetStationPrompt(true, TutorialHintCatalog.GetTitleKey(TutorialHintId.KefaretAltar),
                TutorialHintCatalog.GetBodyKey(TutorialHintId.KefaretAltar));
        }

        private void ClearAltarPrompt()
        {
            string active = TutorialEvents.ActiveStationTitleKey;
            if (IsAltarPromptKey(active))
                TutorialEvents.SetStationPrompt(false, null, null);
        }

        private static bool IsAltarPromptKey(string key) =>
            string.Equals(key, TutorialHintCatalog.GetTitleKey(TutorialHintId.KefaretAltar), StringComparison.Ordinal) ||
            string.Equals(key, "hud.hint.altar_tab.0.title", StringComparison.Ordinal) ||
            string.Equals(key, "hud.hint.altar_tab.1.title", StringComparison.Ordinal) ||
            string.Equals(key, "hud.hint.altar_tab.2.title", StringComparison.Ordinal) ||
            string.Equals(key, "hud.hint.altar_tab.3.title", StringComparison.Ordinal);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetInstance() => _instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (_instance != null) return;
            var host = new GameObject(nameof(TutorialHintDirector)) { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(host);
            host.AddComponent<TutorialHintDirector>();
        }

        /// <summary>Persists and publishes a new discovery when hints are allowed.</summary>
        public bool TryTriggerHint(TutorialHintId id)
        {
            if (!TutorialHintCatalog.IsValid(id) || TutorialEvents.IsInTutorial ||
                !GameSettings.Current.ShowTutorialHints) return false;

            MetaRuntime.LoadIfNeeded();
            var profile = MetaRuntime.Profile;
            if (profile.HasSeenTutorialHint(id) || !profile.TryMarkTutorialHintSeen(id)) return false;
            MetaRuntime.Save();
            TutorialEvents.RaiseDiscoveryHint(id);
            return true;
        }

        private void OnEnable()
        {
            if (_subscribed || (_instance != null && _instance != this)) return;
            _instance = this;
            _subscribed = true;
            RunEvents.OnAltarModalOpened += HandleAltarOpened;
            RunEvents.OnAltarModalClosed += HandleAltarClosed;
            RunEvents.OnAltarPromptChanged += Altar;
            RunEvents.OnCardOfferOpened += Cards;
            RunEvents.OnCardAcquired += CardAcquired;
            RunEvents.OnTowerChoiceChanged += Fork;
            RunEvents.OnActiveRelicChanged += Relic;
            RunEvents.OnBoneKeysChanged += Keys;
            RunEvents.OnWorldPromptChanged += Prompt;
            RunEvents.OnPurifyPromptChanged += Shrine;
            RunEvents.OnEnteredAraf += Araf;
            TutorialEvents.OnCardCodexOpened += CardCodexOpened;
            TutorialEvents.OnAltarTabChanged += HandleAltarTabChanged;
            GameSettings.Changed += SettingsChanged;
        }

        private void OnDestroy() => OnDisable();

        private void OnDisable()
        {
            if (!_subscribed) return;
            _subscribed = false;
            _instance = null;
            _awaitingCardCodexOpen = false;
            _isAltarOpen = false;
            _altarPinned = false;
            _entranceGateLocked = false;
            _altarVisitedAfterTutorial = false;
            _tower = null;
            ClearAltarPrompt();
            RunEvents.OnAltarModalOpened -= HandleAltarOpened;
            RunEvents.OnAltarModalClosed -= HandleAltarClosed;
            RunEvents.OnAltarPromptChanged -= Altar;
            RunEvents.OnCardOfferOpened -= Cards;
            RunEvents.OnCardAcquired -= CardAcquired;
            RunEvents.OnTowerChoiceChanged -= Fork;
            RunEvents.OnActiveRelicChanged -= Relic;
            RunEvents.OnBoneKeysChanged -= Keys;
            RunEvents.OnWorldPromptChanged -= Prompt;
            RunEvents.OnPurifyPromptChanged -= Shrine;
            RunEvents.OnEnteredAraf -= Araf;
            TutorialEvents.OnCardCodexOpened -= CardCodexOpened;
            TutorialEvents.OnAltarTabChanged -= HandleAltarTabChanged;
            GameSettings.Changed -= SettingsChanged;
        }

        private void HandleAltarOpened()
        {
            _isAltarOpen = true;
            if (_entranceGateLocked)
            {
                _entranceGateLocked = false;
                _altarVisitedAfterTutorial = true;
                if (_tower != null) _tower.UnlockEntranceExit();
            }
            if (_altarPinned)
            {
                _altarVisitedAfterTutorial = true;
                MetaRuntime.LoadIfNeeded();
                if (MetaRuntime.Profile.TryMarkTutorialHintSeen(TutorialHintId.KefaretAltar))
                    MetaRuntime.Save();
            }
            ShowAltarTabPrompt(0);
        }

        private void HandleAltarTabChanged(int tabIndex)
        {
            if (!_isAltarOpen) return;
            ShowAltarTabPrompt(tabIndex);
        }

        private void HandleAltarClosed()
        {
            if (!_isAltarOpen) return;
            _isAltarOpen = false;
            string active = TutorialEvents.ActiveStationTitleKey;
            ClearAltarPrompt();
            if (_altarVisitedAfterTutorial)
            {
                _altarVisitedAfterTutorial = false;
                _altarPinned = false;
                _tower = null;
                if (!string.IsNullOrEmpty(active))
                    TutorialEvents.RaiseStationCompleted(active);
            }
        }

        private static void ShowAltarTabPrompt(int tabIndex)
        {
            if (!GameSettings.Current.ShowTutorialHints) return;
            string titleKey;
            string bodyKey;
            switch (tabIndex)
            {
                case 1:
                    titleKey = "hud.hint.altar_tab.1.title";
                    bodyKey = "hud.hint.altar_tab.1.body";
                    break;
                case 2:
                    titleKey = "hud.hint.altar_tab.2.title";
                    bodyKey = "hud.hint.altar_tab.2.body";
                    break;
                case 3:
                    titleKey = "hud.hint.altar_tab.3.title";
                    bodyKey = "hud.hint.altar_tab.3.body";
                    break;
                default:
                    titleKey = "hud.hint.altar_tab.0.title";
                    bodyKey = "hud.hint.altar_tab.0.body";
                    break;
            }
            TutorialEvents.SetStationPrompt(true, titleKey, bodyKey);
        }

        private void Altar(bool visible)
        {
            if (_altarPinned || _entranceGateLocked) return;
            if (visible) TryTriggerHint(TutorialHintId.KefaretAltar);
        }

        private void Cards(CardOffer _) => TryTriggerHint(TutorialHintId.CurseBlessingCards);

        private void CardAcquired(CurseBlessingDefinition card)
        {
            if (_altarPinned || _entranceGateLocked || card == null || TutorialEvents.IsInTutorial ||
                !GameSettings.Current.ShowTutorialHints) return;
            MetaRuntime.LoadIfNeeded();
            if (MetaRuntime.Profile.HasSeenTutorialHint(TutorialHintId.CardCodex)) return;
            _awaitingCardCodexOpen = true;
            TutorialEvents.SetStationPrompt(true,
                TutorialHintCatalog.GetTitleKey(TutorialHintId.CardCodex),
                TutorialHintCatalog.GetBodyKey(TutorialHintId.CardCodex));
        }

        private void CardCodexOpened()
        {
            MetaRuntime.LoadIfNeeded();
            if (MetaRuntime.Profile.TryMarkTutorialHintSeen(TutorialHintId.CardCodex))
                MetaRuntime.Save();
            if (!_awaitingCardCodexOpen) return;
            _awaitingCardCodexOpen = false;
            string titleKey = TutorialHintCatalog.GetTitleKey(TutorialHintId.CardCodex);
            if (string.Equals(TutorialEvents.ActiveStationTitleKey, titleKey, StringComparison.Ordinal))
                TutorialEvents.SetStationPrompt(false, null, null);
            TutorialEvents.RaiseStationCompleted(titleKey);
        }

        private void SettingsChanged(GameSettingsData data)
        {
            if (!data.ShowTutorialHints)
            {
                ClearAltarPrompt();
                if (_awaitingCardCodexOpen)
                {
                    _awaitingCardCodexOpen = false;
                    string titleKey = TutorialHintCatalog.GetTitleKey(TutorialHintId.CardCodex);
                    if (string.Equals(TutorialEvents.ActiveStationTitleKey, titleKey, StringComparison.Ordinal))
                        TutorialEvents.SetStationPrompt(false, null, null);
                }
            }
        }

        private void Fork(string left, string _)
        {
            if (!string.IsNullOrEmpty(left)) TryTriggerHint(TutorialHintId.OathFork);
        }

        private void Relic(ActiveRelicId id, int _, int __)
        {
            if (id == ActiveRelicId.None) return;
            if (TutorialHintCatalog.TryGetForRelic(id, out TutorialHintId specificHint))
            {
                TryTriggerHint(specificHint);
                return;
            }
            TryTriggerHint(TutorialHintId.ActiveRelic);
        }

        private void Keys(int count)
        {
            if (count > 0) TryTriggerHint(TutorialHintId.BoneKeyAndReliquary);
        }

        private void Prompt(bool visible, string promptKey, string _)
        {
            if (visible && IsReliquaryPromptKey(promptKey)) TryTriggerHint(TutorialHintId.BoneKeyAndReliquary);
        }

        private static bool IsReliquaryPromptKey(string key) =>
            string.Equals(key, "hud.prompt.locked_open", StringComparison.Ordinal) ||
            string.Equals(key, "hud.prompt.locked_need_key", StringComparison.Ordinal) ||
            string.Equals(key, "hud.prompt.supplies_open", StringComparison.Ordinal) ||
            string.Equals(key, "hud.prompt.supplies_need_key", StringComparison.Ordinal) ||
            string.Equals(key, "hud.prompt.cursed_open", StringComparison.Ordinal);

        private void Shrine(bool visible)
        {
            if (visible) TryTriggerHint(TutorialHintId.PurificationShrine);
        }

        private void Araf() => TryTriggerHint(TutorialHintId.ArafSecondChance);
    }
}
