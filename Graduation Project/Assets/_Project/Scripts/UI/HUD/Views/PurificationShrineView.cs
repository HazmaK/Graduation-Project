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
        private const int MaxCardSlots = 9;
        private const float FlipFrameDuration = 0.055f;
        private const float SacrificeHealAmount = 50f;
        private const float SacrificeOverhealCap = 175f;
        private const int SacrificeShardReward = 25;

        private static readonly Color SelectedBorderColor = new Color(1f, 0.84f, 0.34f, 1f);
        private static readonly Color UnselectedBorderColor = new Color(0.35f, 0.32f, 0.30f, 0.9f);
        private static readonly int[] ForwardFlipOrder = { 1, 2, 3, 0 };
        private static readonly int[] BackwardFlipOrder = { 3, 2, 1, 0 };

        [SerializeField] private GameObject modalLayer;
        [SerializeField] private GameObject promptRoot;
        [SerializeField] private TMP_Text promptLabel;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text subtitleText;
        [SerializeField] private Image bookImage;
        [SerializeField] private CanvasGroup pagesContentGroup;
        [SerializeField] private GameObject[] cardRowRoots;
        [SerializeField] private Button[] cardSelectButtons;
        [SerializeField] private Image[] cardRowBorders;
        [SerializeField] private Image[] cardRowIcons;
        [SerializeField] private Image[] cardFaceImages;
        [SerializeField] private Image[] cardArtImages;
        [SerializeField] private TMP_Text[] cardNameTexts;
        [SerializeField] private TMP_Text[] cardStatusTexts;
        [SerializeField] private Image detailCardBody;
        [SerializeField] private Image detailCardArt;
        [SerializeField] private TMP_Text detailCardArchetypeText;
        [SerializeField] private TMP_Text detailNameText;
        [SerializeField] private TMP_Text detailStatusText;
        [SerializeField] private TMP_Text detailBoonText;
        [SerializeField] private TMP_Text detailCurseText;
        [SerializeField] private Button prevPageButton;
        [SerializeField] private Button nextPageButton;
        [SerializeField] private Button closeButton;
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
        private int _currentPage;
        private bool _flipping;
        private bool _flipForward;
        private float _flipElapsed;
        private int _pendingPage;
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
                for (int i = 0; i < cardSelectButtons.Length; i++)
                {
                    int slotIdx = i;
                    if (cardSelectButtons[i] != null)
                        cardSelectButtons[i].onClick.AddListener(() => SelectSlot(slotIdx));
                }
            }
            if (prevPageButton != null) prevPageButton.onClick.AddListener(PreviousPage);
            if (nextPageButton != null) nextPageButton.onClick.AddListener(NextPage);
            if (closeButton != null) closeButton.onClick.AddListener(Close);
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
                for (int i = 0; i < cardSelectButtons.Length; i++)
                    if (cardSelectButtons[i] != null) cardSelectButtons[i].onClick.RemoveAllListeners();
            }
            if (prevPageButton != null) prevPageButton.onClick.RemoveListener(PreviousPage);
            if (nextPageButton != null) nextPageButton.onClick.RemoveListener(NextPage);
            if (closeButton != null) closeButton.onClick.RemoveListener(Close);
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
            _currentPage = 0;
            if (promptRoot != null) promptRoot.SetActive(false);
            modalLayer.SetActive(true);
            Refresh();
            StartPageFlip(0, forward: true);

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
            _flipping = false;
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

            int totalCount = cards != null ? cards.Count : 0;
            int totalPages = Mathf.Max(1, Mathf.CeilToInt(totalCount / (float)MaxCardSlots));
            _currentPage = Mathf.Clamp(_currentPage, 0, totalPages - 1);
            if (_selectedIndex >= totalCount) _selectedIndex = Mathf.Max(0, totalCount - 1);
            if (prevPageButton != null) prevPageButton.gameObject.SetActive(totalPages > 1);
            if (nextPageButton != null) nextPageButton.gameObject.SetActive(totalPages > 1);

            UiSkinCatalog skin = theme != null ? theme.Skin : null;
            if (bookImage != null && !_flipping && skin != null && skin.BookPages != null && skin.BookPages.Length > 0)
                bookImage.sprite = skin.BookPages[0];

            string tagPurified = strings != null ? strings.Get("shrine.purify.tag.purified", language) : "PURIFIED";
            string tagEmpowered = strings != null ? strings.Get("shrine.purify.tag.empowered", language) : "EMPOWERED";
            string tagCursed = strings != null ? strings.Get("shrine.purify.tag.cursed", language) : "CURSED";

            int pageStart = _currentPage * MaxCardSlots;
            if (cardRowRoots != null)
            {
                for (int i = 0; i < cardRowRoots.Length; i++)
                {
                    int cardIdx = pageStart + i;
                    bool active = cardIdx < totalCount;
                    if (cardRowRoots[i] != null) cardRowRoots[i].SetActive(active);
                    if (!active || cards == null) continue;

                    CurseBlessingDefinition card = cards.Get(cardIdx);
                    bool purified = cards.IsPurified(cardIdx);
                    bool empowered = cards.IsEmpowered(cardIdx);

                    if (cardNameTexts != null && i < cardNameTexts.Length && cardNameTexts[i] != null)
                        cardNameTexts[i].text = strings != null && !string.IsNullOrEmpty(card.NameKey)
                            ? strings.Get(card.NameKey, language)
                            : card.Id;

                    string statusStr = FormatStatusTag(purified, empowered, tagPurified, tagEmpowered, tagCursed);
                    if (cardStatusTexts != null && i < cardStatusTexts.Length && cardStatusTexts[i] != null)
                        cardStatusTexts[i].text = statusStr;

                    if (cardRowBorders != null && i < cardRowBorders.Length && cardRowBorders[i] != null)
                    {
                        bool isSelected = cardIdx == _selectedIndex;
                        if (cardFaceImages != null && cardFaceImages.Length > i && cardFaceImages[i] != null)
                            cardRowBorders[i].enabled = isSelected;
                        else
                            cardRowBorders[i].color = isSelected ? SelectedBorderColor : UnselectedBorderColor;
                    }

                    if (cardRowIcons != null && i < cardRowIcons.Length && cardRowIcons[i] != null && skin != null)
                    {
                        Sprite gem = skin.GetArchetypeGem((int)card.Archetype);
                        cardRowIcons[i].sprite = gem;
                        cardRowIcons[i].enabled = gem != null;
                        cardRowIcons[i].color = Color.white;
                    }

                    if (cardFaceImages != null && i < cardFaceImages.Length && cardFaceImages[i] != null && skin != null)
                    {
                        Sprite face = skin.GetCardFace((int)card.Archetype);
                        cardFaceImages[i].sprite = face;
                        cardFaceImages[i].enabled = face != null;
                    }

                    if (cardArtImages != null && i < cardArtImages.Length && cardArtImages[i] != null && skin != null)
                    {
                        int artIndex = card.ArtIndex >= 0 ? card.ArtIndex : ComputeFallbackArtIndex(card.Id);
                        Sprite art = skin.GetCardIllustration(artIndex);
                        cardArtImages[i].sprite = art;
                        cardArtImages[i].enabled = art != null;
                    }
                }
            }

            bool hasSelection = cards != null && totalCount > 0 && _selectedIndex >= 0 && _selectedIndex < totalCount;
            RefreshDetailPage(hasSelection ? cards.Get(_selectedIndex) : null, hasSelection && cards.IsPurified(_selectedIndex),
                hasSelection && cards.IsEmpowered(_selectedIndex), language, skin, tagPurified, tagEmpowered, tagCursed);

            if (purifyButton != null)
                purifyButton.interactable = hasSelection && !cards.IsPurified(_selectedIndex);
            if (empowerButton != null)
                empowerButton.interactable = hasSelection && cards.CanEmpower(_selectedIndex);
            if (sacrificeButton != null)
                sacrificeButton.interactable = hasSelection;
        }

        private void RefreshDetailPage(CurseBlessingDefinition card, bool purified, bool empowered, LanguageSetting language,
            UiSkinCatalog skin, string tagPurified, string tagEmpowered, string tagCursed)
        {
            if (card == null) return;
            if (detailCardBody != null && skin != null)
            {
                Sprite face = skin.GetCardFace((int)card.Archetype);
                detailCardBody.sprite = face;
                detailCardBody.enabled = face != null;
            }
            if (detailCardArt != null && skin != null)
            {
                int artIndex = card.ArtIndex >= 0 ? card.ArtIndex : ComputeFallbackArtIndex(card.Id);
                Sprite art = skin.GetCardIllustration(artIndex);
                detailCardArt.sprite = art;
                detailCardArt.enabled = art != null;
            }
            if (detailCardArchetypeText != null && strings != null)
                detailCardArchetypeText.text = strings.Get(CardSetBonusCatalog.GetNameKey(card.Archetype), language);
            if (detailNameText != null && strings != null)
                detailNameText.text = !string.IsNullOrEmpty(card.NameKey) ? strings.Get(card.NameKey, language) : card.Id;
            if (detailStatusText != null)
            {
                detailStatusText.text = FormatStatusTag(purified, empowered, tagPurified, tagEmpowered, tagCursed);
                detailStatusText.color = purified && empowered ? new Color(0.58f, 0.34f, 0.05f, 1f)
                    : purified ? new Color(0.11f, 0.34f, 0.56f, 1f)
                    : empowered ? new Color(0.62f, 0.38f, 0.05f, 1f)
                    : new Color(0.52f, 0.10f, 0.13f, 1f);
            }
            if (detailBoonText != null && strings != null)
                detailBoonText.text = strings.Get(card.BoonKey, language);
            if (detailCurseText != null && strings != null)
            {
                detailCurseText.text = strings.Get(card.CurseKey, language);
                detailCurseText.fontStyle = purified ? FontStyles.Strikethrough : FontStyles.Normal;
                detailCurseText.color = purified ? new Color(0.45f, 0.38f, 0.32f, 0.65f) : new Color(0.48f, 0.08f, 0.11f, 1f);
            }
        }

        private static string FormatStatusTag(bool purified, bool empowered, string tagPurified, string tagEmpowered, string tagCursed)
        {
            if (purified && empowered) return tagPurified + " / " + tagEmpowered;
            if (purified) return tagPurified;
            if (empowered) return tagEmpowered;
            return tagCursed;
        }

        private static int ComputeFallbackArtIndex(string cardId)
        {
            if (string.IsNullOrEmpty(cardId)) return 0;
            uint hash = 2166136261u;
            for (int i = 0; i < cardId.Length; i++) { hash ^= cardId[i]; hash *= 16777619u; }
            return (int)(hash & 0x7FFFFFFFu);
        }

        private void SelectSlot(int slotIndex)
        {
            if (_flipping) return;
            int cardIdx = _currentPage * MaxCardSlots + slotIndex;
            CardInventory cards = RunEvents.CurrentRun?.Cards;
            if (cards == null || cardIdx < 0 || cardIdx >= cards.Count) return;
            _selectedIndex = cardIdx;
            MenuEvents.RaiseUiAudio(UiAudioEventType.Focus);
            Refresh();
        }

        private void PreviousPage()
        {
            CardInventory cards = RunEvents.CurrentRun?.Cards;
            int totalPages = cards != null ? Mathf.Max(1, Mathf.CeilToInt(cards.Count / (float)MaxCardSlots)) : 1;
            if (totalPages <= 1) return;
            StartPageFlip((_currentPage + totalPages - 1) % totalPages, forward: false);
        }

        private void NextPage()
        {
            CardInventory cards = RunEvents.CurrentRun?.Cards;
            int totalPages = cards != null ? Mathf.Max(1, Mathf.CeilToInt(cards.Count / (float)MaxCardSlots)) : 1;
            if (totalPages <= 1) return;
            StartPageFlip((_currentPage + 1) % totalPages, forward: true);
        }

        private void StartPageFlip(int targetPage, bool forward)
        {
            UiSkinCatalog skin = theme != null ? theme.Skin : null;
            Sprite[] pages = skin != null ? skin.BookPages : null;
            if (bookImage == null || pages == null || pages.Length < 4 || !Application.isPlaying)
            {
                _currentPage = targetPage;
                _flipping = false;
                if (pagesContentGroup != null) pagesContentGroup.alpha = 1f;
                Refresh();
                return;
            }
            _pendingPage = targetPage;
            _flipForward = forward;
            _flipping = true;
            _flipElapsed = 0f;
            if (pagesContentGroup != null) pagesContentGroup.alpha = 0f;
            bookImage.sprite = pages[forward ? ForwardFlipOrder[0] : BackwardFlipOrder[0]];
            MenuEvents.RaiseUiAudio(UiAudioEventType.Focus);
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
            if (Cursor.lockState != CursorLockMode.None) Cursor.lockState = CursorLockMode.None;
            if (!Cursor.visible) Cursor.visible = true;

            if (_flipping)
            {
                float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                _flipElapsed += dt;
                int step = Mathf.FloorToInt(_flipElapsed / FlipFrameDuration);
                int[] order = _flipForward ? ForwardFlipOrder : BackwardFlipOrder;
                Sprite[] pages = theme != null && theme.Skin != null ? theme.Skin.BookPages : null;
                if (pages != null && step < order.Length - 1)
                {
                    int frame = Mathf.Clamp(order[step], 0, pages.Length - 1);
                    if (bookImage != null && pages[frame] != null) bookImage.sprite = pages[frame];
                    if (pagesContentGroup != null) pagesContentGroup.alpha = 0f;
                }
                else
                {
                    if (bookImage != null && pages != null && pages.Length > 0 && pages[0] != null) bookImage.sprite = pages[0];
                    _currentPage = _pendingPage;
                    _selectedIndex = _currentPage * MaxCardSlots;
                    _flipping = false;
                    if (pagesContentGroup != null) pagesContentGroup.alpha = 1f;
                    Refresh();
                }
                return;
            }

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
