using System.Globalization;
using RetroFPS.Pause;
using RetroFPS.Run;
using RetroFPS.Run.Cards;
using RetroFPS.Settings;
using RetroFPS.UI.Menu;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RetroFPS.UI.HUD
{
    /// <summary>Exclusive localized offer modal with unscaled arming and explicit refusal.</summary>
    public sealed class CardOfferView : MonoBehaviour, IPauseEnvironment
    {
        [SerializeField] private StringTable strings;
        [SerializeField] private GameObject offerLayer;
        [SerializeField] private CardOfferChoiceView first, second, third, refuse;
        [SerializeField] private UnityEngine.UI.Button rerollButton;
        [SerializeField] private TMPro.TMP_Text rerollLabel;
        private readonly CardOfferGate gate = new CardOfferGate();
        private CardOffer offer;
        private IPauseService previous;
        private CardOfferPauseService exclusive;
        private PauseSnapshot restoration;
        private bool stickHeld, ownsEnvironment, inputReady, rerollBound;
        private double openedAt;
        private bool hasRerollCache;
        private LanguageSetting cachedRerollLanguage;
        private int cachedRerollCount;
        private string cachedRerollText;
        private bool hasRefuseCache;
        private LanguageSetting cachedRefuseLanguage;
        private int cachedRefuseCount;
        private string cachedRefuseText;
        /// <summary>Whether this modal owns the offer.</summary>
        public bool IsOpen => gate.State != CardOfferGate.GateState.Closed;
        private void Awake() => BindRerollButton();
        private void OnDestroy()
        {
            if (rerollBound && rerollButton != null) rerollButton.onClick.RemoveListener(RequestReroll);
            rerollBound = false;
        }
        private void BindRerollButton()
        {
            if (rerollBound || rerollButton == null) return;
            rerollButton.onClick.AddListener(RequestReroll);
            rerollBound = true;
        }
        /// <summary>Restores authored visibility after the HUD's inactive-text warmup.</summary>
        public void Initialize()
        {
            BindRerollButton();
            if (!IsOpen && RunEvents.IsCardOfferOpen) Open(RunEvents.CurrentCardOffer);
            if (offerLayer != null) offerLayer.SetActive(IsOpen);
            if (!IsOpen) return;
            if (first != null) first.gameObject.SetActive(offer.Count > 0);
            if (second != null) second.gameObject.SetActive(offer.Count > 1);
            if (third != null) third.gameObject.SetActive(offer.Count > 2);
            RefreshText(); Highlight(); RefreshReroll(); LayoutCards();
        }
        private void OnEnable()
        {
            BindRerollButton();
            RunEvents.OnCardOfferOpened += Open;
            RunEvents.OnCardOfferRerolled += HandleOfferRerolled;
            RunEvents.OnCardOfferResolved += Resolved;
            RunEvents.OnRunChanged += RunChanged;
            RunEvents.OnTrueDeath += TrueDeath;
            GameSettings.Changed += SettingsChanged;
            if (RunEvents.IsCardOfferOpen) Open(RunEvents.CurrentCardOffer);
        }
        private void OnDisable()
        {
            RunEvents.OnCardOfferOpened -= Open;
            RunEvents.OnCardOfferRerolled -= HandleOfferRerolled;
            RunEvents.OnCardOfferResolved -= Resolved;
            RunEvents.OnRunChanged -= RunChanged;
            RunEvents.OnTrueDeath -= TrueDeath;
            GameSettings.Changed -= SettingsChanged;
            // Handlers are already detached, so the cancel below cannot re-enter this view or burn a refuse.
            if (IsOpen && RunEvents.IsCardOfferOpen) RunEvents.CancelCardOffer();
            Close();
        }
        private void Open(CardOffer value)
        {
            if (IsOpen || offerLayer == null || RunEvents.CurrentRun?.Phase == RunPhase.TrueDeath) return;
            BindRerollButton();
            GamePause.Service?.CancelForExclusiveFlow();
            previous = GamePause.Service;
            restoration = Capture();
            exclusive = new CardOfferPauseService(previous);
            ownsEnvironment = true;
            GamePause.SetService(exclusive);
            Apply(new PauseSnapshot(0f, restoration.FixedDeltaTime, true, 0, true));
            bool canRefuse = CanRefuseOffer();
            offer = value; gate.Open(value, canRefuse); openedAt = Time.unscaledTimeAsDouble;
            // A stick already deflected at open must return to centre before it can move the selection.
            Gamepad pad = Gamepad.current;
            stickHeld = pad != null && Mathf.Abs(pad.leftStick.x.ReadValue()) > 0.5f;
            if (first != null) { first.Bind(this, 0); first.gameObject.SetActive(value.Count > 0); }
            if (second != null) { second.Bind(this, 1); second.gameObject.SetActive(value.Count > 1); }
            if (third != null) { third.Bind(this, 2); third.gameObject.SetActive(value.Count > 2); }
            if (refuse != null)
            {
                refuse.Bind(this, value.Count);
                refuse.ClearRarity();
                refuse.ClearArchetype();
                refuse.gameObject.SetActive(canRefuse);
            }
            SetInputReady(false);
            offerLayer.SetActive(true);
            RefreshText(); Highlight(); RefreshReroll(); LayoutCards();
        }
        private void HandleOfferRerolled(CardOffer next)
        {
            if (!IsOpen || offerLayer == null) return;
            bool canRefuse = CanRefuseOffer();
            offer = next;
            gate.Open(next, canRefuse);
            openedAt = Time.unscaledTimeAsDouble;
            if (first != null) { first.Bind(this, 0); first.gameObject.SetActive(next.Count > 0); }
            if (second != null) { second.Bind(this, 1); second.gameObject.SetActive(next.Count > 1); }
            if (third != null) { third.Bind(this, 2); third.gameObject.SetActive(next.Count > 2); }
            if (refuse != null)
            {
                refuse.Bind(this, next.Count);
                refuse.ClearRarity();
                refuse.ClearArchetype();
                refuse.gameObject.SetActive(canRefuse);
            }
            SetInputReady(false);
            RefreshText(); Highlight(); RefreshReroll(); LayoutCards();
        }
        /// <summary>Requests a reroll of the currently open card offer after the arming guard.</summary>
        public void RequestReroll()
        {
            if (!IsOpen || gate.State != CardOfferGate.GateState.Ready) return;
            ClearRerollButtonFocus();
            RunEvents.TryRerollCurrentOffer();
        }
        private void ClearRerollButtonFocus()
        {
            if (rerollButton == null) return;
            UnityEngine.EventSystems.EventSystem system = UnityEngine.EventSystems.EventSystem.current;
            if (system != null && system.currentSelectedGameObject == rerollButton.gameObject)
                system.SetSelectedGameObject(null);
        }
        private void Resolved(CurseBlessingDefinition card) => Close();
        private void RunChanged(RunState run) => ReleaseOffer();
        // Treats an interrupted offer as cancelled without burning a run refusal.
        private void ReleaseOffer()
        {
            if (RunEvents.IsCardOfferOpen) RunEvents.CancelCardOffer();
            Close();
        }
        private void TrueDeath()
        {
            ReleaseOffer();
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        }
        private void SettingsChanged(GameSettingsData settings) { if (IsOpen) { RefreshText(); RefreshReroll(); } }
        private static bool CanRefuseOffer() => RunEvents.CurrentRun == null || RunEvents.CurrentRun.CanRefuseCardOffer;
        private void RefreshText()
        {
            if (strings == null) return;
            LanguageSetting language = GameSettings.Current.Language;
            CardInventory inventory = RunEvents.CurrentRun?.Cards;
            for (int i = 0; i < offer.Count; i++)
            {
                CurseBlessingDefinition card = offer.Get(i);
                CardOfferChoiceView choice = i == 0 ? first : (i == 1 ? second : third);
                if (choice == null) continue;
                choice.NameText.text = strings.Get(card.NameKey, language);
                choice.NameText.color = card.AccentColor;
                choice.BoonText.text = strings.Get(card.BoonKey, language);
                choice.CurseText.text = strings.Get(card.CurseKey, language);
                choice.FlavorText.text = strings.Get(card.FlavorKey, language);
                choice.SetRarity(card.Rarity, strings.Get(RarityKey(card.Rarity), language));
                int owned = inventory != null ? inventory.GetArchetypeCount(card.Archetype) : 0;
                string setPreview;
                if (owned == 1) setPreview = strings.Get("hud.card.set.unlock2", language);
                else if (owned == 2) setPreview = strings.Get("hud.card.set.unlock3", language);
                else if (owned >= 3) setPreview = "(3/3)";
                else setPreview = string.Empty;
                string archetypeLabel = strings.Get(CardSetBonusCatalog.GetNameKey(card.Archetype), language);
                choice.SetArchetype(archetypeLabel, CardSetBonusCatalog.GetColor(card.Archetype), setPreview);
            }
            if (refuse != null)
            {
                refuse.ClearRarity();
                refuse.ClearArchetype();
                bool canRefuse = CanRefuseOffer();
                refuse.gameObject.SetActive(canRefuse);
                if (canRefuse && refuse.NameText != null)
                {
                    int refusesRemaining = RunEvents.CurrentRun != null ? RunEvents.CurrentRun.RefusesRemaining : 1;
                    if (!hasRefuseCache || cachedRefuseLanguage != language || cachedRefuseCount != refusesRemaining)
                    {
                        cachedRefuseLanguage = language;
                        cachedRefuseCount = refusesRemaining;
                        hasRefuseCache = true;
                        string format = strings.Get("hud.card.refuse_count", language);
                        cachedRefuseText = string.Format(CultureInfo.InvariantCulture, format, refusesRemaining);
                    }
                    refuse.NameText.text = cachedRefuseText;
                }
            }
        }
        private void RefreshReroll()
        {
            int remaining = RunEvents.CurrentRun != null ? RunEvents.CurrentRun.RerollsRemaining : 0;
            bool showReroll = remaining > 0;
            bool showRefuse = CanRefuseOffer();
            if (refuse != null) refuse.gameObject.SetActive(showRefuse);
            if (rerollButton != null)
            {
                rerollButton.gameObject.SetActive(showReroll);
                rerollButton.interactable = inputReady && showReroll;
            }
            LayoutActions(showRefuse, showReroll);
            if (rerollLabel != null && strings != null)
            {
                LanguageSetting language = GameSettings.Current.Language;
                if (!hasRerollCache || cachedRerollLanguage != language || cachedRerollCount != remaining)
                {
                    cachedRerollLanguage = language;
                    cachedRerollCount = remaining;
                    hasRerollCache = true;
                    string format = strings.Get("hud.card.reroll", language);
                    cachedRerollText = string.Format(CultureInfo.InvariantCulture, format, remaining);
                }
                rerollLabel.text = cachedRerollText;
            }
        }
        private void LayoutCards()
        {
            RectTransform firstRect = first != null ? first.transform as RectTransform : null;
            if (firstRect == null) return;
            RectTransform parent = firstRect.parent as RectTransform;
            float contentWidth = parent != null && parent.sizeDelta.x > 0f ? parent.sizeDelta.x : 1580f;
            float cardWidth = firstRect.sizeDelta.x > 0f ? firstRect.sizeDelta.x : 490f;
            float y = firstRect.anchoredPosition.y;
            const float gap = 30f;
            int count = Mathf.Clamp(offer.Count, 1, 3);
            float totalWidth = count * cardWidth + (count - 1) * gap;
            float startX = (contentWidth - totalWidth) * 0.5f;
            firstRect.anchoredPosition = new Vector2(startX, y);
            if (second != null && second.transform is RectTransform secondRect)
                secondRect.anchoredPosition = new Vector2(startX + (cardWidth + gap), y);
            if (third != null && third.transform is RectTransform thirdRect)
                thirdRect.anchoredPosition = new Vector2(startX + 2f * (cardWidth + gap), y);
        }
        private void LayoutActions(bool showRefuse, bool showReroll)
        {
            RectTransform refuseRect = refuse != null ? refuse.transform as RectTransform : null;
            RectTransform rerollRect = rerollButton != null ? rerollButton.transform as RectTransform : null;
            RectTransform parent = refuseRect != null ? refuseRect.parent as RectTransform : (rerollRect != null ? rerollRect.parent as RectTransform : null);
            if (parent == null) return;
            float contentWidth = parent.sizeDelta.x > 0f ? parent.sizeDelta.x : 1580f;
            if (showRefuse && showReroll && refuseRect != null && rerollRect != null)
            {
                float refuseW = refuseRect.sizeDelta.x > 0f ? refuseRect.sizeDelta.x : 360f;
                float rerollW = rerollRect.sizeDelta.x > 0f ? rerollRect.sizeDelta.x : 380f;
                const float gap = 36f;
                float startX = (contentWidth - (refuseW + gap + rerollW)) * 0.5f;
                refuseRect.anchoredPosition = new Vector2(startX, refuseRect.anchoredPosition.y);
                rerollRect.anchoredPosition = new Vector2(startX + refuseW + gap, rerollRect.anchoredPosition.y);
                return;
            }
            if (showRefuse && refuseRect != null)
            {
                float refuseW = refuseRect.sizeDelta.x > 0f ? refuseRect.sizeDelta.x : 360f;
                refuseRect.anchoredPosition = new Vector2((contentWidth - refuseW) * 0.5f, refuseRect.anchoredPosition.y);
            }
            if (showReroll && rerollRect != null)
            {
                float rerollW = rerollRect.sizeDelta.x > 0f ? rerollRect.sizeDelta.x : 380f;
                rerollRect.anchoredPosition = new Vector2((contentWidth - rerollW) * 0.5f, rerollRect.anchoredPosition.y);
            }
        }
        private static string RarityKey(CardRarity rarity) => rarity switch
        {
            CardRarity.Rare => "hud.card.rarity.rare",
            CardRarity.Relic => "hud.card.rarity.relic",
            _ => "hud.card.rarity.common",
        };
        /// <summary>Changes focus from a pointer hover without confirming.</summary>
        public void Select(int index) { if (!IsOpen) return; gate.Select(index); Highlight(); }
        private void Highlight()
        {
            bool canRefuse = CanRefuseOffer();
            if (first != null) first.SetSelected(gate.Selection == 0 && gate.CardCount > 0);
            if (second != null) second.SetSelected(gate.Selection == 1 && gate.CardCount > 1);
            if (third != null) third.SetSelected(gate.Selection == 2 && gate.CardCount > 2);
            if (refuse != null) refuse.SetSelected(canRefuse && gate.Selection == gate.CardCount);
        }
        /// <summary>Resolves once after the arm delay, including mouse confirmation.</summary>
        public void Confirm()
        {
            if (!gate.TryConfirm(out CurseBlessingDefinition chosen)) return;
            RunEvents.ResolveCardOffer(chosen);
            Close();
        }
        private void Close()
        {
            gate.Close(); offer = default;
            SetInputReady(false);
            if (offerLayer != null) offerLayer.SetActive(false);
            if (!ownsEnvironment) return;
            ownsEnvironment = false;
            // Environment is always restored; the service is handed back only while still ours and the owner lives.
            if (ReferenceEquals(GamePause.Service, exclusive))
                GamePause.SetService(previous is UnityEngine.Object owner && owner == null ? null : previous);
            Apply(restoration);
            previous = null; exclusive = null;
        }
        private void SetInputReady(bool ready)
        {
            inputReady = ready;
            bool canRefuse = CanRefuseOffer();
            if (first != null) first.SetInputReady(ready);
            if (second != null) second.SetInputReady(ready);
            if (third != null) third.SetInputReady(ready);
            if (refuse != null) refuse.SetInputReady(ready && canRefuse);
            if (rerollButton != null)
            {
                int remaining = RunEvents.CurrentRun != null ? RunEvents.CurrentRun.RerollsRemaining : 0;
                rerollButton.interactable = ready && remaining > 0;
            }
        }
        private void Update()
        {
            if (!IsOpen) return;
            // Absolute elapsed time avoids accepting the opening frame's already elapsed delta.
            gate.Tick(Time.unscaledTimeAsDouble - openedAt); openedAt = Time.unscaledTimeAsDouble;
            if (!inputReady && gate.State == CardOfferGate.GateState.Ready) SetInputReady(true);
            Keyboard keyboard = Keyboard.current; Gamepad gamepad = Gamepad.current;
            int direction = 0;
            if (keyboard != null)
            {
                if (keyboard.aKey.wasPressedThisFrame || keyboard.leftArrowKey.wasPressedThisFrame) direction = -1;
                if (keyboard.dKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame) direction = 1;
            }
            float axis = gamepad != null ? gamepad.leftStick.x.ReadValue() : 0f;
            bool held = Mathf.Abs(axis) > 0.5f;
            if (gamepad != null)
            {
                if (gamepad.dpad.left.wasPressedThisFrame || (held && !stickHeld && axis < 0f)) direction = -1;
                if (gamepad.dpad.right.wasPressedThisFrame || (held && !stickHeld && axis > 0f)) direction = 1;
            }
            stickHeld = held;
            if (gate.State == CardOfferGate.GateState.Ready && keyboard != null && keyboard.rKey.wasPressedThisFrame)
                RequestReroll();
            if (direction != 0) { gate.Move(direction); Highlight(); }
            if ((keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame)) ||
                (gamepad != null && gamepad.buttonSouth.wasPressedThisFrame)) Confirm();
        }
        /// <inheritdoc/>
        public PauseSnapshot Capture() => new PauseSnapshot(Time.timeScale, Time.fixedDeltaTime, AudioListener.pause, (int)Cursor.lockState, Cursor.visible);
        /// <inheritdoc/>
        public void Apply(PauseSnapshot snapshot)
        {
            Time.timeScale = snapshot.TimeScale; Time.fixedDeltaTime = snapshot.FixedDeltaTime;
            AudioListener.pause = snapshot.AudioPaused; Cursor.lockState = (CursorLockMode)snapshot.CursorLockMode; Cursor.visible = snapshot.CursorVisible;
        }
    }
}
