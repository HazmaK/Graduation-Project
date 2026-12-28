using System;
using UnityEngine;

namespace RetroFPS.Tutorial
{
    /// <summary>Shared tutorial routing, prompts and gameplay notifications.</summary>
    public static class TutorialEvents
    {
        /// <summary>Default Proving Grounds scene.</summary>
        public const string DefaultTutorialSceneName = "Tutorial";
        /// <summary>Default destination after training.</summary>
        public const string FallbackTowerSceneName = "ProceduralTower";

        private static string[] _cards;
        private static bool _arrived;

        /// <summary>Whether a fresh Tower run has tutorial rewards waiting.</summary>
        public static bool HasPendingTutorialCarryOver => _cards != null && _cards.Length != 0;

        /// <summary>Transfers ownership of the ordered card IDs until the next run.</summary>
        public static void SetCarryOverCardIds(string[] ids) => _cards = ids;

        /// <summary>Takes the tutorial rewards exactly once.</summary>
        public static string[] ConsumeCarryOverCardIds()
        {
            var ids = _cards;
            _cards = null;
            return ids;
        }

        /// <summary>Requests the entrance altar lesson even after a refused offer.</summary>
        public static void MarkArrivedFromTutorial() => _arrived = true;

        /// <summary>Consumes the entrance lesson request once.</summary>
        public static bool ConsumeArrivedFromTutorial()
        {
            bool arrived = _arrived;
            _arrived = false;
            return arrived;
        }

        /// <summary>Whether tutorial mode is active.</summary>
        public static bool IsInTutorial { get; private set; }
        /// <summary>Optional gameplay destination selected before training.</summary>
        public static string NextGameplaySceneName { get; private set; } = string.Empty;
        /// <summary>Whether a station prompt is active.</summary>
        public static bool IsStationPromptVisible { get; private set; }
        /// <summary>Visible station title localization key.</summary>
        public static string ActiveStationTitleKey { get; private set; } = string.Empty;
        /// <summary>Visible station body localization key.</summary>
        public static string ActiveStationBodyKey { get; private set; } = string.Empty;

        /// <summary>Requests a valid discovery hint.</summary>
        public static event Action<TutorialHintId> OnDiscoveryHintRequested;
        /// <summary>Reports visibility and localization keys after a prompt change.</summary>
        public static event Action<bool, string, string> OnStationPromptChanged;
        /// <summary>Identifies a completed station by title key.</summary>
        public static event Action<string> OnStationCompleted;
        /// <summary>Signals completion of training.</summary>
        public static event Action OnTutorialCompleted;
        /// <summary>Reports entry to or exit from tutorial mode.</summary>
        public static event Action<bool> OnTutorialModeChanged;
        /// <summary>Reports that the player opened the ESC Card Codex book.</summary>
        public static event Action OnCardCodexOpened;
        /// <summary>Whether the Pause Controls &amp; Guide overlay is currently open.</summary>
        public static bool IsControlsGuideOpen { get; private set; }

        /// <summary>Updates whether the Controls &amp; Guide overlay is open so HUD sidebars can hide cleanly.</summary>
        public static void SetControlsGuideOpen(bool open) => IsControlsGuideOpen = open;

        /// <summary>Reports the active Kefaret Altar tab index (0=Upgrades, 1=Cards, 2=Runes, 3=Bounties).</summary>
        public static event Action<int> OnAltarTabChanged;
        /// <summary>Requests opening the Controls &amp; Guide panel (e.g. before the final tutorial wave) with a close callback.</summary>
        public static event Action<Action> OnControlsGuideRequested;

        /// <summary>Requests the Controls &amp; Guide overlay; returns true if a host handled it.</summary>
        public static bool RequestControlsGuide(Action onClosed)
        {
            if (OnControlsGuideRequested == null) return false;
            OnControlsGuideRequested.Invoke(onClosed);
            return true;
        }

        /// <summary>Sets or clears the requested gameplay destination.</summary>
        public static void SetNextGameplayScene(string sceneName) => NextGameplaySceneName = sceneName ?? string.Empty;

        /// <summary>Resolves the requested scene, caller fallback or default Tower.</summary>
        public static string ResolveNextGameplayScene(string fallback = FallbackTowerSceneName)
        {
            if (!string.IsNullOrEmpty(NextGameplaySceneName)) return NextGameplaySceneName;
            return string.IsNullOrEmpty(fallback) ? FallbackTowerSceneName : fallback;
        }

        /// <summary>Begins training with no stale station prompt.</summary>
        public static void EnterTutorial()
        {
            _cards = null;
            _arrived = false;
            IsInTutorial = true;
            SetStationPrompt(false, null, null);
            OnTutorialModeChanged?.Invoke(true);
        }

        /// <summary>Ends training and hides any active prompt.</summary>
        public static void ExitTutorial()
        {
            IsInTutorial = false;
            SetStationPrompt(false, null, null);
            OnTutorialModeChanged?.Invoke(false);
        }

        /// <summary>Publishes a discovery request for a known hint.</summary>
        public static void RaiseDiscoveryHint(TutorialHintId id)
        {
            if (TutorialHintCatalog.IsValid(id)) OnDiscoveryHintRequested?.Invoke(id);
        }

        /// <summary>Publishes only changes to the visible prompt or its keys.</summary>
        public static void SetStationPrompt(bool visible, string titleKey, string bodyKey)
        {
            titleKey = visible ? titleKey ?? string.Empty : string.Empty;
            bodyKey = visible ? bodyKey ?? string.Empty : string.Empty;
            if (visible == IsStationPromptVisible && titleKey == ActiveStationTitleKey &&
                bodyKey == ActiveStationBodyKey) return;

            IsStationPromptVisible = visible;
            ActiveStationTitleKey = titleKey;
            ActiveStationBodyKey = bodyKey;
            OnStationPromptChanged?.Invoke(visible, titleKey, bodyKey);
        }

        /// <summary>Reports a completed station.</summary>
        public static void RaiseStationCompleted(string titleKey) => OnStationCompleted?.Invoke(titleKey);

        /// <summary>Reports completion of the tutorial.</summary>
        public static void RaiseTutorialCompleted() => OnTutorialCompleted?.Invoke();

        /// <summary>Reports that the player opened the Card Codex.</summary>
        public static void RaiseCardCodexOpened() => OnCardCodexOpened?.Invoke();

        /// <summary>Reports the active Kefaret Altar tab index.</summary>
        public static void RaiseAltarTabChanged(int tabIndex) => OnAltarTabChanged?.Invoke(tabIndex);

        /// <summary>Clears cached state and subscriptions without sending notifications.</summary>
        public static void ResetForTesting()
        {
            IsInTutorial = false;
            _cards = null;
            _arrived = false;
            NextGameplaySceneName = string.Empty;
            IsStationPromptVisible = false;
            ActiveStationTitleKey = ActiveStationBodyKey = string.Empty;
            OnDiscoveryHintRequested = null;
            OnStationPromptChanged = null;
            OnStationCompleted = null;
            OnTutorialCompleted = null;
            OnControlsGuideRequested = null;
            OnTutorialModeChanged = null;
            OnCardCodexOpened = null;
            OnAltarTabChanged = null;
            IsControlsGuideOpen = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => ResetForTesting();
    }
}
