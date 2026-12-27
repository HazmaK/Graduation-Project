using System;
using RetroFPS.Meta;
using RetroFPS.Relics;
using RetroFPS.Run.Cards;
using RetroFPS.Settings;
using RetroFPS.Tutorial;
using UnityEngine;

namespace RetroFPS.Run.Tutorial
{
    /// <summary>Publishes each Tower and Araf discovery once per profile.</summary>
    public sealed class TutorialHintDirector : MonoBehaviour
    {
        private static TutorialHintDirector _instance;
        private bool _subscribed;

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
            RunEvents.OnAltarPromptChanged += Altar;
            RunEvents.OnCardOfferOpened += Cards;
            RunEvents.OnTowerChoiceChanged += Fork;
            RunEvents.OnActiveRelicChanged += Relic;
            RunEvents.OnBoneKeysChanged += Keys;
            RunEvents.OnWorldPromptChanged += Prompt;
            RunEvents.OnPurifyPromptChanged += Shrine;
            RunEvents.OnEnteredAraf += Araf;
        }

        private void OnDestroy() => OnDisable();

        private void OnDisable()
        {
            if (!_subscribed) return;
            _subscribed = false;
            _instance = null;
            RunEvents.OnAltarPromptChanged -= Altar;
            RunEvents.OnCardOfferOpened -= Cards;
            RunEvents.OnTowerChoiceChanged -= Fork;
            RunEvents.OnActiveRelicChanged -= Relic;
            RunEvents.OnBoneKeysChanged -= Keys;
            RunEvents.OnWorldPromptChanged -= Prompt;
            RunEvents.OnPurifyPromptChanged -= Shrine;
            RunEvents.OnEnteredAraf -= Araf;
        }

        private void Altar(bool visible)
        {
            if (visible) TryTriggerHint(TutorialHintId.KefaretAltar);
        }

        private void Cards(CardOffer _) => TryTriggerHint(TutorialHintId.CurseBlessingCards);

        private void Fork(string left, string _)
        {
            if (!string.IsNullOrEmpty(left)) TryTriggerHint(TutorialHintId.OathFork);
        }

        private void Relic(ActiveRelicId id, int _, int __)
        {
            if (id != ActiveRelicId.None) TryTriggerHint(TutorialHintId.ActiveRelic);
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
