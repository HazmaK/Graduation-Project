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

        /// <summary>Clears cached state and subscriptions without sending notifications.</summary>
        public static void ResetForTesting()
        {
            IsInTutorial = false;
            NextGameplaySceneName = string.Empty;
            IsStationPromptVisible = false;
            ActiveStationTitleKey = ActiveStationBodyKey = string.Empty;
            OnDiscoveryHintRequested = null;
            OnStationPromptChanged = null;
            OnStationCompleted = null;
            OnTutorialCompleted = null;
            OnTutorialModeChanged = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => ResetForTesting();
    }
}
