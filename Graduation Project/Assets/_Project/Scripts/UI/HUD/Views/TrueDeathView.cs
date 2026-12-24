using System.Globalization;
using RetroFPS.Meta;
using RetroFPS.Pause;
using RetroFPS.Presentation;
using RetroFPS.Run;
using RetroFPS.Settings;
using RetroFPS.UI.Menu;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using TMPro;

namespace RetroFPS.UI.HUD
{
    /// <summary>Owns only death presentation, focus and the single delayed Core restart request.</summary>
    public sealed class TrueDeathView : MonoBehaviour
    {
        [SerializeField] private HudConfig config;
        [SerializeField] private HudTheme theme;
        [SerializeField] private StringTable strings;
        [SerializeField] private GameObject deathLayer;
        [SerializeField] private CanvasGroup cardGroup, gameplayGroup;
        [SerializeField] private TMP_Text statsText;
        [SerializeField] private UnityEngine.UI.Button restartButton;
        [SerializeField] private TMP_Text buttonLabel;
        [SerializeField] private UnityEngine.UI.Image focusSeal, focusUnderline;
        [SerializeField] private HudEventSystemGuard eventSystemGuard;
        [SerializeField] private TMP_Text shardsText;
        [SerializeField] private UnityEngine.UI.Button altarButton;
        [SerializeField] private TMP_Text altarLabel;
        [SerializeField] private UnityEngine.UI.Image altarFocusSeal, altarFocusUnderline;
        [SerializeField] private AltarPanelView altarPanel;
        private readonly TrueDeathGate gate = new TrueDeathGate();
        private readonly MenuTween fade = new MenuTween();
        private BaseEventData focusEvent;
        private Vector2 labelPosition;
        private RunSummary summary;
        private int lastEarnedShards;
        private bool reduceMotion, needsFocus, initialized, hasSummary, altarBound, metaSubscribed;
        /// <summary>Gets whether this view has received a true-death event.</summary>
        public bool IsOpen => gate.Visible;

        private void Awake()
        {
            // Serialized references can be absent while the editor constructs this component.
            if (buttonLabel != null) labelPosition = buttonLabel.rectTransform.anchoredPosition;
            if (restartButton != null) restartButton.onClick.AddListener(Confirm);
            BindAltar();
        }
        private void OnDestroy()
        {
            if (restartButton != null) restartButton.onClick.RemoveListener(Confirm);
            UnbindAltar();
            UnsubscribeMeta();
        }
        private void OnEnable()
        {
            BindAltar();
            SubscribeMeta();
            if (initialized && gate.Visible) Restore();
        }
        private void OnDisable()
        {
            UnsubscribeMeta();
            if (altarPanel != null && altarPanel.IsOpen) altarPanel.Close();
        }

        private void BindAltar()
        {
            if (altarBound) return;
            altarBound = true;
            if (altarButton != null) altarButton.onClick.AddListener(OpenAltar);
            if (altarPanel != null) altarPanel.OnBackRequested += CloseAltar;
        }

        private void UnbindAltar()
        {
            if (!altarBound) return;
            altarBound = false;
            if (altarButton != null) altarButton.onClick.RemoveListener(OpenAltar);
            if (altarPanel != null) altarPanel.OnBackRequested -= CloseAltar;
        }

        private void SubscribeMeta()
        {
            if (metaSubscribed) return;
            metaSubscribed = true;
            MetaRuntime.OnProfileChanged += HandleMetaProfileChanged;
        }

        private void UnsubscribeMeta()
        {
            if (!metaSubscribed) return;
            metaSubscribed = false;
            MetaRuntime.OnProfileChanged -= HandleMetaProfileChanged;
        }

        private void HandleMetaProfileChanged()
        {
            if (gate.Visible) RefreshShardsText(GameSettings.Current.Language);
        }

        /// <summary>Initializes presentation without inferring death from health or run phase.</summary>
        public void Initialize()
        {
            if (initialized) return;
            initialized = true;
            BindAltar();
            focusEvent = new BaseEventData(eventSystemGuard != null ? eventSystemGuard.BundledSystem : EventSystem.current);
            if (buttonLabel != null) labelPosition = buttonLabel.rectTransform.anchoredPosition;
            // Warm inactive TMP/Selectable components before true death can enable the layer.
            if (deathLayer != null) deathLayer.SetActive(true);
            if (deathLayer != null) deathLayer.SetActive(gate.Visible);
            if (gameplayGroup != null) { gameplayGroup.interactable = false; gameplayGroup.blocksRaycasts = false; }
            if (gate.Visible) Restore();
        }

        /// <summary>Opens once, exclusively from RunEvents.OnTrueDeath.</summary>
        public void Show()
        {
            if (!gate.OnTrueDeath(Time.unscaledTimeAsDouble, config != null ? config.DeathArmSeconds : 0.6d)) return;
            GamePause.Service?.CancelForExclusiveFlow();
            RunState run = RunEvents.CurrentRun;
            hasSummary = run != null;
            if (hasSummary) summary = run.CreateSummary();
            lastEarnedShards = hasSummary ? run.Record.LastShardsAwarded : 0;
            LanguageSetting language = GameSettings.Current.Language;
            RefreshStatsText(language);
            RefreshShardsText(language);
            if (altarButton != null)
            {
                altarButton.gameObject.SetActive(true);
                altarButton.interactable = false;
            }
            fade.Start(reduceMotion || config == null ? 0f : config.DeathFadeMs * 0.001f);
            Restore();
            if (cardGroup != null) cardGroup.alpha = fade.Value;
        }

        /// <summary>Refreshes the optional death-card run summary when the active language changes.</summary>
        public void RefreshLanguage(LanguageSetting language)
        {
            if (gate.Visible)
            {
                RefreshStatsText(language);
                RefreshShardsText(language);
            }
        }

        private void RefreshStatsText(LanguageSetting language)
        {
            if (statsText == null) return;
            if (!hasSummary) { statsText.text = string.Empty; return; }
            statsText.text = RunSummaryModel.FormatBlock(in summary, strings, language);
        }

        private void RefreshShardsText(LanguageSetting language)
        {
            if (shardsText == null) return;
            if (strings == null) { shardsText.text = string.Empty; return; }
            int total = MetaRuntime.Profile.SoulShards;
            string format = strings.Get("hud.truedeath.shards", language);
            shardsText.text = string.Format(CultureInfo.InvariantCulture, format, lastEarnedShards, total);
        }

        private void OpenAltar()
        {
            if (!gate.Visible || gate.Confirmed || altarPanel == null) return;
            altarPanel.Open();
            EventSystem system = eventSystemGuard != null ? eventSystemGuard.ActiveSystem : EventSystem.current;
            if (system != null && altarPanel.DefaultFocus != null)
                system.SetSelectedGameObject(altarPanel.DefaultFocus.gameObject, focusEvent);
        }

        private void CloseAltar()
        {
            if (altarPanel != null) altarPanel.Close();
            needsFocus = true;
            Focus();
        }

        private void Restore()
        {
            if (deathLayer == null || restartButton == null) return;
            if (gameplayGroup != null) gameplayGroup.alpha = 0f;
            deathLayer.SetActive(true); restartButton.interactable = gate.CanConfirm(Time.unscaledTimeAsDouble);
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            needsFocus = !gate.Confirmed;
            if (buttonLabel != null && theme != null) buttonLabel.color = theme.MenuTheme.Focus;
            if (focusSeal != null && theme != null) focusSeal.sprite = gate.Confirmed ? theme.DeathSealPressed : theme.DeathSeal;
            if (focusUnderline != null) focusUnderline.enabled = true;
            UpdateFocusVisuals(false);
            Focus();
        }

        /// <summary>Accepts UI submit/click and the explicit keyboard/gamepad fallback through the same latch.</summary>
        public void Confirm()
        {
            if ((altarPanel != null && altarPanel.IsOpen) || !fade.Complete || !gate.TryConfirm(Time.unscaledTimeAsDouble)) return;
            // Button.OnSubmit checks this immediately after onClick and skips its built-in coroutine.
            restartButton.interactable = false;
            if (altarButton != null) altarButton.interactable = false;
            if (focusSeal != null && theme != null) focusSeal.sprite = theme.DeathSealPressed;
            if (!reduceMotion && buttonLabel != null && theme != null)
            {
                Vector2 position = labelPosition; position.y -= theme.MenuTheme.PressedOffset;
                buttonLabel.rectTransform.anchoredPosition = position;
            }
        }

        /// <summary>Immediately finishes the fade and resets displacement, retaining the 80 ms gate.</summary>
        public void SetReduceMotion(bool value)
        {
            reduceMotion = value;
            if (!value) return;
            fade.Start(0f);
            if (gate.Visible && cardGroup != null) cardGroup.alpha = 1f;
            if (buttonLabel != null) buttonLabel.rectTransform.anchoredPosition = labelPosition;
        }

        private void Focus()
        {
            if (!needsFocus || restartButton == null || !restartButton.gameObject.activeInHierarchy) return;
            EventSystem system = eventSystemGuard != null ? eventSystemGuard.ActiveSystem : EventSystem.current;
            if (system == null) return;
            system.SetSelectedGameObject(restartButton.gameObject, focusEvent);
            needsFocus = system.currentSelectedGameObject != restartButton.gameObject;
        }

        private void Update()
        {
            if (!gate.Visible) return;
            fade.Tick(Time.unscaledDeltaTime);
            if (cardGroup != null) cardGroup.alpha = reduceMotion ? 1f : fade.Value;
            Keyboard keyboard = Keyboard.current; Gamepad gamepad = Gamepad.current; Mouse mouse = Mouse.current;
            gate.ObserveInputs(keyboard != null && keyboard.enterKey.isPressed,
                keyboard != null && keyboard.spaceKey.isPressed, gamepad != null && gamepad.buttonSouth.isPressed,
                mouse != null && mouse.leftButton.isPressed, fade.Complete);
            bool altarOpen = altarPanel != null && altarPanel.IsOpen;
            if (altarOpen)
            {
                if (restartButton != null) restartButton.interactable = false;
                if (altarButton != null) altarButton.interactable = false;
                if ((keyboard != null && keyboard.escapeKey.wasPressedThisFrame) ||
                    (gamepad != null && gamepad.buttonEast.wasPressedThisFrame))
                {
                    CloseAltar();
                }
            }
            else
            {
                bool canConfirm = gate.CanConfirm(Time.unscaledTimeAsDouble);
                if (restartButton != null) restartButton.interactable = canConfirm;
                if (altarButton != null) altarButton.interactable = canConfirm && altarPanel != null;
                if (!gate.Confirmed)
                {
                    EventSystem system = eventSystemGuard != null ? eventSystemGuard.ActiveSystem : EventSystem.current;
                    GameObject current = system != null ? system.currentSelectedGameObject : null;
                    bool altarSelectableActive = altarButton != null && altarButton.gameObject.activeInHierarchy;
                    GameObject restartObject = restartButton != null ? restartButton.gameObject : null;
                    if (system != null && restartObject != null && current != restartObject && (!altarSelectableActive || current != altarButton.gameObject))
                        needsFocus = true;
                    Focus();
                    bool altarFocused = system != null && altarButton != null && system.currentSelectedGameObject == altarButton.gameObject;
                    UpdateFocusVisuals(altarFocused);
                    if (system != null && restartObject != null && system.currentSelectedGameObject == restartObject)
                    {
                        if ((keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame)) ||
                            (gamepad != null && gamepad.buttonSouth.wasPressedThisFrame)) Confirm();
                    }
                }
            }
            if (gate.TryConsumeRequest(Time.unscaledTimeAsDouble)) HudRequests.RequestNewRun();
        }

        private void UpdateFocusVisuals(bool altarFocused)
        {
            if (focusSeal != null) focusSeal.enabled = !altarFocused;
            if (focusUnderline != null) focusUnderline.enabled = !altarFocused;
            if (altarFocusSeal != null) altarFocusSeal.enabled = altarFocused;
            if (altarFocusUnderline != null) altarFocusUnderline.enabled = altarFocused;
            if (theme != null)
            {
                if (buttonLabel != null) buttonLabel.color = altarFocused ? theme.MenuTheme.Text : theme.MenuTheme.Focus;
                if (altarLabel != null) altarLabel.color = altarFocused ? theme.MenuTheme.Focus : theme.MenuTheme.Text;
            }
        }
    }
}
