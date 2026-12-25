using RetroFPS.Meta;
using RetroFPS.Pause;
using RetroFPS.Run;
using RetroFPS.Run.Cards;
using RetroFPS.Settings;
using RetroFPS.UI.Menu;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace RetroFPS.UI.HUD
{
    /// <summary>
    /// Exclusive in-world Purification Shrine modal and interaction prompt controller.
    /// Allows the player to purify one card's curse, empower its boon (+50%), or sacrifice it (+50 Overheal & +25 Shards).
    /// </summary>
    public sealed class PurificationShrineView : MonoBehaviour, IPauseEnvironment
    {
        private const int MaxCardSlots = 6;
        private const float SacrificeHealAmount = 50f;
        private const float SacrificeOverhealCap = 175f;
        private const int SacrificeShardReward = 25;

        private static readonly Color SelectedBorderColor = new Color(1f, 0.80f, 0.30f, 1f);
        private static readonly Color UnselectedBorderColor = new Color(0.35f, 0.32f, 0.30f, 0.9f);

        [SerializeField] private GameObject modalLayer;
        [SerializeField] private GameObject promptRoot;
        [SerializeField] private TMP_Text promptLabel;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text subtitleText;
        [SerializeField] private GameObject[] cardRowRoots;
        [SerializeField] private Button[] cardSelectButtons;
        [SerializeField] private Image[] cardRowBorders;
        [SerializeField] private Image[] cardRowIcons;
        [SerializeField] private TMP_Text[] cardNameTexts;
        [SerializeField] private TMP_Text[] cardStatusTexts;
        [SerializeField] private Button purifyButton;
        [SerializeField] private TMP_Text purifyLabel;
        [SerializeField] private Button empowerButton;
        [SerializeField] private TMP_Text empowerLabel;
        [SerializeField] private Button sacrificeButton;
        [SerializeField] private TMP_Text sacrificeLabel;
        [SerializeField] private Button cancelButton;
        [SerializeField] private TMP_Text cancelLabel;
        [SerializeField] private StringTable strings;
        [SerializeField] private HudTheme theme;
        [SerializeField] private HudEventSystemGuard eventSystemGuard;

        private IPauseService _previous;
        private CardOfferPauseService _exclusive;
        private PauseSnapshot _restoration;
        private BaseEventData _focusEvent;
        private PlayerHealth _cachedPlayer;
        private int _selectedIndex;
        private bool _isOpen;
        private bool _ownsEnvironment;
        private bool _subscribed;
        private bool _buttonsBound;
        private bool _hasCachedPrompt;
        private LanguageSetting _cachedLanguage;
        private string _cachedPromptText;

        /// <summary>Whether the Purification Shrine modal is currently open.</summary>
        public bool IsOpen => _isOpen;

        /// <summary>Ensures authored hidden state unless a shrine modal is already active.</summary>
        public void Initialize()
        {
            BindButtons();
            Subscribe();
            if (!_isOpen && RunEvents.IsPurifyShrineOpen)
            {
                Open();
                return;
            }
            if (!_isOpen && modalLayer != null) modalLayer.SetActive(false);
            if (!_isOpen && promptRoot != null) promptRoot.SetActive(false);
        }

        private void Awake() => BindButtons();

        private void OnEnable()
        {
            BindButtons();
            Subscribe();
            if (RunEvents.IsPurifyShrineOpen && !_isOpen) Open();
        }

        private void OnDisable()
        {
            Unsubscribe();
            if (promptRoot != null) promptRoot.SetActive(false);
            if (_isOpen || _ownsEnvironment) Close();
        }

        private void OnDestroy()
        {
            Unsubscribe();
            UnbindButtons();
            if (_isOpen || _ownsEnvironment) Close();
        }

        private void Subscribe()
        {
            if (_subscribed) return;
            _subscribed = true;
            RunEvents.OnPurifyShrineOpened += Open;
            RunEvents.OnPurifyPromptChanged += SetPromptVisible;
            RunEvents.OnTrueDeath += ForceClose;
            RunEvents.OnRunChanged += HandleRunChanged;
            GameSettings.Changed += HandleSettingsChanged;
        }

        private void Unsubscribe()
        {
            if (!_subscribed) return;
            _subscribed = false;
            RunEvents.OnPurifyShrineOpened -= Open;
            RunEvents.OnPurifyPromptChanged -= SetPromptVisible;
            RunEvents.OnTrueDeath -= ForceClose;
            RunEvents.OnRunChanged -= HandleRunChanged;
            GameSettings.Changed -= HandleSettingsChanged;
        }

        private void BindButtons()
        {
            if (_buttonsBound) return;
            _buttonsBound = true;
            if (cardSelectButtons != null)
            {
                if (cardSelectButtons.Length > 0 && cardSelectButtons[0] != null) cardSelectButtons[0].onClick.AddListener(SelectCard0);
                if (cardSelectButtons.Length > 1 && cardSelectButtons[1] != null) cardSelectButtons[1].onClick.AddListener(SelectCard1);
                if (cardSelectButtons.Length > 2 && cardSelectButtons[2] != null) cardSelectButtons[2].onClick.AddListener(SelectCard2);
                if (cardSelectButtons.Length > 3 && cardSelectButtons[3] != null) cardSelectButtons[3].onClick.AddListener(SelectCard3);
                if (cardSelectButtons.Length > 4 && cardSelectButtons[4] != null) cardSelectButtons[4].onClick.AddListener(SelectCard4);
                if (cardSelectButtons.Length > 5 && cardSelectButtons[5] != null) cardSelectButtons[5].onClick.AddListener(SelectCard5);
            }
            if (purifyButton != null) purifyButton.onClick.AddListener(OnPurifyClicked);
            if (empowerButton != null) empowerButton.onClick.AddListener(OnEmpowerClicked);
            if (sacrificeButton != null) sacrificeButton.onClick.AddListener(OnSacrificeClicked);
            if (cancelButton != null) cancelButton.onClick.AddListener(Close);
        }

        private void UnbindButtons()
        {
            if (!_buttonsBound) return;
            _buttonsBound = false;
            if (cardSelectButtons != null)
            {
                if (cardSelectButtons.Length > 0 && cardSelectButtons[0] != null) cardSelectButtons[0].onClick.RemoveListener(SelectCard0);
                if (cardSelectButtons.Length > 1 && cardSelectButtons[1] != null) cardSelectButtons[1].onClick.RemoveListener(SelectCard1);
                if (cardSelectButtons.Length > 2 && cardSelectButtons[2] != null) cardSelectButtons[2].onClick.RemoveListener(SelectCard2);
                if (cardSelectButtons.Length > 3 && cardSelectButtons[3] != null) cardSelectButtons[3].onClick.RemoveListener(SelectCard3);
                if (cardSelectButtons.Length > 4 && cardSelectButtons[4] != null) cardSelectButtons[4].onClick.RemoveListener(SelectCard4);
                if (cardSelectButtons.Length > 5 && cardSelectButtons[5] != null) cardSelectButtons[5].onClick.RemoveListener(SelectCard5);
            }
            if (purifyButton != null) purifyButton.onClick.RemoveListener(OnPurifyClicked);
            if (empowerButton != null) empowerButton.onClick.RemoveListener(OnEmpowerClicked);
            if (sacrificeButton != null) sacrificeButton.onClick.RemoveListener(OnSacrificeClicked);
            if (cancelButton != null) cancelButton.onClick.RemoveListener(Close);
        }

        /// <summary>Opens the Purification Shrine modal, pauses simulation, and refreshes held cards.</summary>
        public void Open()
        {
            if (_isOpen || modalLayer == null) return;
            RunState run = RunEvents.CurrentRun;
            if (run == null || run.Phase == RunPhase.TrueDeath || run.Cards.Count <= 0)
            {
                RunEvents.RaisePurifyShrineClosed();
                return;
            }

            GamePause.Service?.CancelForExclusiveFlow();
            _previous = GamePause.Service;
            _restoration = Capture();
            _exclusive = new CardOfferPauseService(_previous);
            _ownsEnvironment = true;
            GamePause.SetService(_exclusive);
            Apply(new PauseSnapshot(0f, _restoration.FixedDeltaTime, true, (int)CursorLockMode.None, true));

            _isOpen = true;
            _selectedIndex = 0;
            if (promptRoot != null) promptRoot.SetActive(false);
            modalLayer.SetActive(true);
            Refresh();

            EventSystem system = eventSystemGuard != null ? eventSystemGuard.ActiveSystem : EventSystem.current;
            Selectable focusTarget = purifyButton != null && purifyButton.IsInteractable()
                ? purifyButton
                : (cancelButton != null ? cancelButton : null);
            if (system != null && focusTarget != null)
            {
                if (_focusEvent == null)
                {
                    EventSystem owner = eventSystemGuard != null && eventSystemGuard.BundledSystem != null
                        ? eventSystemGuard.BundledSystem
                        : system;
                    _focusEvent = new BaseEventData(owner);
                }
                system.SetSelectedGameObject(focusTarget.gameObject, _focusEvent);
            }
        }

        /// <summary>Closes the shrine modal and restores pause/cursor state.</summary>
        public void Close()
        {
            bool wasOpen = _isOpen;
            _isOpen = false;
            if (modalLayer != null && modalLayer.activeSelf) modalLayer.SetActive(false);

            if (_ownsEnvironment)
            {
                _ownsEnvironment = false;
                if (ReferenceEquals(GamePause.Service, _exclusive))
                    GamePause.SetService(_previous is Object owner && owner == null ? null : _previous);
                Apply(_restoration);
                _previous = null;
                _exclusive = null;
            }

            if (wasOpen || RunEvents.IsPurifyShrineOpen)
                RunEvents.RaisePurifyShrineClosed();
        }

        private void Refresh()
        {
            RunState run = RunEvents.CurrentRun;
            CardInventory cards = run?.Cards;
            LanguageSetting language = GameSettings.Current.Language;

            if (titleText != null && strings != null)
                titleText.text = strings.Get("shrine.purify.title", language);
            if (subtitleText != null && strings != null)
                subtitleText.text = strings.Get("shrine.purify.subtitle", language);
            if (purifyLabel != null && strings != null)
                purifyLabel.text = strings.Get("shrine.purify.action.purify", language);
            if (empowerLabel != null && strings != null)
                empowerLabel.text = strings.Get("shrine.purify.action.empower", language);
            if (sacrificeLabel != null && strings != null)
                sacrificeLabel.text = strings.Get("shrine.purify.action.sacrifice", language);
            if (cancelLabel != null && strings != null)
                cancelLabel.text = strings.Get("shrine.purify.action.cancel", language);

            int count = cards != null ? Mathf.Min(cards.Count, MaxCardSlots) : 0;
            if (_selectedIndex >= count) _selectedIndex = Mathf.Max(0, count - 1);

            string tagPurified = strings != null ? strings.Get("shrine.purify.tag.purified", language) : "PURIFIED";
            string tagEmpowered = strings != null ? strings.Get("shrine.purify.tag.empowered", language) : "EMPOWERED";
            string tagCursed = strings != null ? strings.Get("shrine.purify.tag.cursed", language) : "CURSED";

            if (cardRowRoots != null)
            {
                for (int i = 0; i < cardRowRoots.Length; i++)
                {
                    bool active = i < count;
                    if (cardRowRoots[i] != null) cardRowRoots[i].SetActive(active);
                    if (!active || cards == null) continue;

                    CurseBlessingDefinition card = cards.Get(i);
                    bool purified = cards.IsPurified(i);
                    bool empowered = cards.IsEmpowered(i);

                    if (cardNameTexts != null && i < cardNameTexts.Length && cardNameTexts[i] != null)
                        cardNameTexts[i].text = strings != null && !string.IsNullOrEmpty(card.NameKey)
                            ? strings.Get(card.NameKey, language)
                            : card.Id;

                    if (cardStatusTexts != null && i < cardStatusTexts.Length && cardStatusTexts[i] != null)
                    {
                        if (purified && empowered) cardStatusTexts[i].text = tagPurified + " / " + tagEmpowered;
                        else if (purified) cardStatusTexts[i].text = tagPurified;
                        else if (empowered) cardStatusTexts[i].text = tagEmpowered;
                        else cardStatusTexts[i].text = tagCursed;
                    }

                    if (cardRowBorders != null && i < cardRowBorders.Length && cardRowBorders[i] != null)
                        cardRowBorders[i].color = i == _selectedIndex ? SelectedBorderColor : UnselectedBorderColor;

                    if (cardRowIcons != null && i < cardRowIcons.Length && cardRowIcons[i] != null && theme != null && theme.Skin != null)
                    {
                        Sprite gem = theme.Skin.GetArchetypeGem((int)card.Archetype);
                        cardRowIcons[i].sprite = gem;
                        cardRowIcons[i].enabled = gem != null;
                        cardRowIcons[i].color = Color.white;
                    }
                }
            }

            bool hasSelection = cards != null && count > 0 && _selectedIndex < count;
            if (purifyButton != null)
                purifyButton.interactable = hasSelection && !cards.IsPurified(_selectedIndex);
            if (empowerButton != null)
                empowerButton.interactable = hasSelection && cards.CanEmpower(_selectedIndex);
            if (sacrificeButton != null)
                sacrificeButton.interactable = hasSelection;
        }

        private void SelectCard0() => SelectCard(0);
        private void SelectCard1() => SelectCard(1);
        private void SelectCard2() => SelectCard(2);
        private void SelectCard3() => SelectCard(3);
        private void SelectCard4() => SelectCard(4);
        private void SelectCard5() => SelectCard(5);

        private void SelectCard(int index)
        {
            _selectedIndex = index;
            MenuEvents.RaiseUiAudio(UiAudioEventType.Focus);
            Refresh();
        }

        private void OnPurifyClicked()
        {
            CardInventory cards = RunEvents.CurrentRun?.Cards;
            if (cards == null || !cards.TryPurifyCurse(_selectedIndex))
            {
                MenuEvents.RaiseUiAudio(UiAudioEventType.Error);
                return;
            }
            MenuEvents.RaiseUiAudio(UiAudioEventType.Confirm);
            RunEvents.NotifyPurifyShrineConsumed();
            Close();
        }

        private void OnEmpowerClicked()
        {
            CardInventory cards = RunEvents.CurrentRun?.Cards;
            if (cards == null || !cards.TryEmpowerCard(_selectedIndex))
            {
                MenuEvents.RaiseUiAudio(UiAudioEventType.Error);
                return;
            }
            MenuEvents.RaiseUiAudio(UiAudioEventType.Confirm);
            RunEvents.NotifyPurifyShrineConsumed();
            Close();
        }

        private void OnSacrificeClicked()
        {
            CardInventory cards = RunEvents.CurrentRun?.Cards;
            if (cards == null || !cards.TrySacrificeCard(_selectedIndex, out _))
            {
                MenuEvents.RaiseUiAudio(UiAudioEventType.Error);
                return;
            }
            MenuEvents.RaiseUiAudio(UiAudioEventType.Confirm);
            MetaRuntime.Profile.AddSoulShards(SacrificeShardReward);
            MetaRuntime.Save();
            RunEvents.NotifyPurifyShrineConsumed();
            Close();

            // Heal after Close() so GamePause.IsSimulationBlocked is already restored.
            if (_cachedPlayer == null) _cachedPlayer = FindAnyObjectByType<PlayerHealth>();
            if (_cachedPlayer != null && !_cachedPlayer.IsDead)
                _cachedPlayer.Heal(SacrificeHealAmount, true, SacrificeOverhealCap);
        }

        private void ForceClose()
        {
            if (promptRoot != null) promptRoot.SetActive(false);
            Close();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void HandleRunChanged(RunState _)
        {
            if (promptRoot != null) promptRoot.SetActive(false);
            Close();
        }

        private void HandleSettingsChanged(GameSettingsData _)
        {
            if (_isOpen) Refresh();
            else if (promptRoot != null && promptRoot.activeSelf) RefreshPromptLabel();
        }

        private void SetPromptVisible(bool visible)
        {
            bool show = visible && !_isOpen;
            if (promptRoot != null && promptRoot.activeSelf != show)
                promptRoot.SetActive(show);
            if (show) RefreshPromptLabel();
        }

        private void RefreshPromptLabel()
        {
            if (promptLabel == null || strings == null) return;
            LanguageSetting language = GameSettings.Current.Language;
            if (!_hasCachedPrompt || _cachedLanguage != language)
            {
                _cachedLanguage = language;
                _cachedPromptText = strings.Get("hud.shrine.purify.prompt", language);
                _hasCachedPrompt = true;
            }
            promptLabel.text = _cachedPromptText;
        }

        private void Update()
        {
            if (!_isOpen) return;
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
