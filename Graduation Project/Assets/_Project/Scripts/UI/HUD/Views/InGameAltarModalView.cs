using RetroFPS.Meta;
using RetroFPS.Pause;
using RetroFPS.Run;
using RetroFPS.Settings;
using RetroFPS.UI.Menu;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace RetroFPS.UI.HUD
{
    /// <summary>Exclusive in-world Kefaret Altar modal and interaction prompt controller.</summary>
    public sealed class InGameAltarModalView : MonoBehaviour, IPauseEnvironment
    {
        [SerializeField] private GameObject modalLayer;
        [SerializeField] private AltarPanelView altarPanel;
        [SerializeField] private GameObject promptRoot;
        [SerializeField] private TMP_Text promptLabel;
        [SerializeField] private StringTable strings;
        [SerializeField] private HudEventSystemGuard eventSystemGuard;

        private IPauseService previous;
        private CardOfferPauseService exclusive;
        private PauseSnapshot restoration;
        private BaseEventData focusEvent;
        private bool isOpen;
        private bool ownsEnvironment;
        private bool subscribed;
        private bool hasCachedPrompt;
        private LanguageSetting cachedLanguage;
        private string cachedPromptText;

        /// <summary>Whether the in-game Kefaret Altar modal is currently open.</summary>
        public bool IsOpen => isOpen;

        /// <summary>Ensures authored hidden state unless an altar modal is already active.</summary>
        public void Initialize()
        {
            Subscribe();
            if (!isOpen && RunEvents.IsAltarModalOpen)
            {
                Open();
                return;
            }
            if (!isOpen && modalLayer != null) modalLayer.SetActive(false);
            if (!isOpen && promptRoot != null) promptRoot.SetActive(false);
        }

        private void OnEnable()
        {
            Subscribe();
            if (RunEvents.IsAltarModalOpen && !isOpen) Open();
        }

        private void OnDisable()
        {
            Unsubscribe();
            if (promptRoot != null) promptRoot.SetActive(false);
            if (isOpen || ownsEnvironment) Close();
        }

        private void OnDestroy()
        {
            Unsubscribe();
            if (isOpen || ownsEnvironment) Close();
        }

        private void Subscribe()
        {
            if (subscribed) return;
            subscribed = true;
            RunEvents.OnAltarModalOpened += Open;
            RunEvents.OnAltarPromptChanged += SetPromptVisible;
            RunEvents.OnTrueDeath += ForceClose;
            RunEvents.OnRunChanged += HandleRunChanged;
            MetaRuntime.OnProfileChanged += HandleProfileChanged;
            GameSettings.Changed += HandleSettingsChanged;
            if (altarPanel != null) altarPanel.OnBackRequested += Close;
        }

        private void Unsubscribe()
        {
            if (!subscribed) return;
            subscribed = false;
            RunEvents.OnAltarModalOpened -= Open;
            RunEvents.OnAltarPromptChanged -= SetPromptVisible;
            RunEvents.OnTrueDeath -= ForceClose;
            RunEvents.OnRunChanged -= HandleRunChanged;
            MetaRuntime.OnProfileChanged -= HandleProfileChanged;
            GameSettings.Changed -= HandleSettingsChanged;
            if (altarPanel != null) altarPanel.OnBackRequested -= Close;
        }

        /// <summary>Opens the altar modal, takes exclusive pause ownership, and focuses the panel.</summary>
        public void Open()
        {
            if (isOpen || modalLayer == null || altarPanel == null) return;
            if (RunEvents.CurrentRun?.Phase == RunPhase.TrueDeath) return;

            GamePause.Service?.CancelForExclusiveFlow();
            previous = GamePause.Service;
            restoration = Capture();
            exclusive = new CardOfferPauseService(previous);
            ownsEnvironment = true;
            GamePause.SetService(exclusive);
            Apply(new PauseSnapshot(0f, restoration.FixedDeltaTime, true, (int)CursorLockMode.None, true));

            isOpen = true;
            if (promptRoot != null) promptRoot.SetActive(false);
            modalLayer.SetActive(true);
            altarPanel.Open();

            EventSystem system = eventSystemGuard != null ? eventSystemGuard.ActiveSystem : EventSystem.current;
            if (system != null && altarPanel.DefaultFocus != null)
            {
                if (focusEvent == null)
                {
                    EventSystem owner = eventSystemGuard != null && eventSystemGuard.BundledSystem != null
                        ? eventSystemGuard.BundledSystem
                        : system;
                    focusEvent = new BaseEventData(owner);
                }
                system.SetSelectedGameObject(altarPanel.DefaultFocus.gameObject, focusEvent);
            }
        }

        /// <summary>Closes the altar modal, restores pause/cursor state, and notifies run events.</summary>
        public void Close()
        {
            bool wasOpen = isOpen;
            isOpen = false;
            if (altarPanel != null && altarPanel.IsOpen) altarPanel.Close();
            if (modalLayer != null && modalLayer.activeSelf) modalLayer.SetActive(false);

            if (ownsEnvironment)
            {
                ownsEnvironment = false;
                if (ReferenceEquals(GamePause.Service, exclusive))
                    GamePause.SetService(previous is Object owner && owner == null ? null : previous);
                Apply(restoration);
                previous = null;
                exclusive = null;
            }

            if (wasOpen || RunEvents.IsAltarModalOpen)
                RunEvents.RaiseAltarModalClosed();
        }

        private void ForceClose()
        {
            if (promptRoot != null) promptRoot.SetActive(false);
            Close();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void HandleRunChanged(RunState run)
        {
            if (promptRoot != null) promptRoot.SetActive(false);
            Close();
        }

        private void HandleProfileChanged()
        {
            if (!isOpen) return;
            RunState run = RunEvents.CurrentRun;
            if (run == null) return;
            MetaProfileData profile = MetaRuntime.Profile;
            if (profile == null) return;
            profile.ApplyStatModifiers(run.Stats);
            run.ConfigureMeta(profile.RerollsPerRun, profile.CardChoiceCount);
        }

        private void HandleSettingsChanged(GameSettingsData settings)
        {
            if (promptRoot != null && promptRoot.activeSelf)
                RefreshPromptLabel();
        }

        private void SetPromptVisible(bool visible)
        {
            bool show = visible && !isOpen;
            if (promptRoot != null && promptRoot.activeSelf != show)
                promptRoot.SetActive(show);
            if (show)
                RefreshPromptLabel();
        }

        private void RefreshPromptLabel()
        {
            if (promptLabel == null || strings == null) return;
            LanguageSetting language = GameSettings.Current.Language;
            if (!hasCachedPrompt || cachedLanguage != language)
            {
                cachedLanguage = language;
                cachedPromptText = strings.Get("hud.altar.prompt", language);
                hasCachedPrompt = true;
            }
            promptLabel.text = cachedPromptText;
        }

        private void Update()
        {
            if (!isOpen) return;
            Keyboard keyboard = Keyboard.current;
            Gamepad gamepad = Gamepad.current;
            if ((keyboard != null && keyboard.escapeKey.wasPressedThisFrame) ||
                (gamepad != null && gamepad.buttonEast.wasPressedThisFrame))
            {
                Close();
            }
        }

        /// <inheritdoc/>
        public PauseSnapshot Capture() => new PauseSnapshot(Time.timeScale, Time.fixedDeltaTime, AudioListener.pause, (int)Cursor.lockState, Cursor.visible);

        /// <inheritdoc/>
        public void Apply(PauseSnapshot snapshot)
        {
            Time.timeScale = snapshot.TimeScale;
            Time.fixedDeltaTime = snapshot.FixedDeltaTime;
            AudioListener.pause = snapshot.AudioPaused;
            Cursor.lockState = (CursorLockMode)snapshot.CursorLockMode;
            Cursor.visible = snapshot.CursorVisible;
        }
    }
}
