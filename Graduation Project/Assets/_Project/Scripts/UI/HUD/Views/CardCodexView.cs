using System;
using System.Globalization;
using RetroFPS.Meta;
using RetroFPS.Run;
using RetroFPS.Run.Cards;
using RetroFPS.Settings;
using RetroFPS.UI.Menu;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace RetroFPS.UI.HUD
{
    /// <summary>Animated 4-chapter parchment codex book displaying discovered and face-down undiscovered cards.</summary>
    public sealed class CardCodexView : MonoBehaviour
    {
        private const int ChapterCount = 4;
        private const int SlotsPerPage = 9;
        private const float FlipFrameDuration = 0.055f;

        [SerializeField] private CardCatalog cardCatalog;
        [SerializeField] private StringTable strings;
        [SerializeField] private HudTheme theme;
        [SerializeField] private GameObject codexLayer;
        [SerializeField] private CanvasGroup pagesContentGroup;
        [SerializeField] private Image bookImage;
        [SerializeField] private Button backdropButton;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button prevPageButton;
        [SerializeField] private Button nextPageButton;
        [SerializeField] private Button[] chapterButtons;
        [SerializeField] private Image[] chapterTabImages;
        [SerializeField] private CardCodexSlotView[] slots;

        [Header("Left Page Header")]
        [SerializeField] private TMP_Text chapterTitleText;
        [SerializeField] private TMP_Text chapterCountText;

        [Header("Right Page Detail")]
        [SerializeField] private TMP_Text totalDiscoveredText;
        [SerializeField] private Image detailCardBody;
        [SerializeField] private Image detailCardArt;
        [SerializeField] private TMP_Text detailCardArchetypeText;
        [SerializeField] private TMP_Text detailNameText;
        [SerializeField] private TMP_Text detailRarityText;
        [SerializeField] private GameObject detailEffectGroup;
        [SerializeField] private TMP_Text detailBoonText;
        [SerializeField] private TMP_Text detailCurseText;
        [SerializeField] private TMP_Text detailFlavorText;
        [SerializeField] private TMP_Text detailLockedHintText;
        [SerializeField] private TMP_Text pageHintText;

        private static CardCodexView activeInstance;
        private readonly CurseBlessingDefinition[][] chapterCards = new CurseBlessingDefinition[ChapterCount][];
        private readonly int[] chapterCardCounts = new int[ChapterCount];
        private readonly int[] forwardOrder = { 1, 2, 3, 0 };
        private readonly int[] backwardOrder = { 3, 2, 1, 0 };

        private bool initialized;
        private bool isOpen;
        private int currentChapter;
        private int selectedSlot;
        private bool flipping;
        private bool flipForward;
        private int pendingChapter;
        private float flipElapsed;
        private Action onClosedCallback;

        /// <summary>Shared active codex instance on the CombatHud canvas, if present.</summary>
        public static CardCodexView ActiveInstance => activeInstance;

        /// <summary>True whenever any codex book modal is currently open.</summary>
        public static bool IsAnyOpen => activeInstance != null && activeInstance.isOpen;

        /// <summary>Whether this codex book modal is currently open.</summary>
        public bool IsOpen => isOpen;

        /// <summary>Current 0..3 archetype chapter index.</summary>
        public int CurrentChapter => currentChapter;

        /// <summary>Current 0..8 selected card slot index on the active page.</summary>
        public int SelectedSlot => selectedSlot;

        private void Awake()
        {
            activeInstance = this;
            EnsureInitialized();
        }

        private void OnEnable()
        {
            activeInstance = this;
            GameSettings.Changed += HandleSettingsChanged;
            MetaRuntime.OnProfileChanged += HandleProfileChanged;
        }

        private void OnDisable()
        {
            GameSettings.Changed -= HandleSettingsChanged;
            MetaRuntime.OnProfileChanged -= HandleProfileChanged;
            if (isOpen) Close();
        }

        private void OnDestroy()
        {
            if (activeInstance == this) activeInstance = null;
            UnbindButtons();
        }

        private void EnsureInitialized()
        {
            if (initialized) return;
            initialized = true;
            BuildChapterCache();
            BindButtons();
            if (slots != null)
            {
                for (int i = 0; i < slots.Length; i++)
                    slots[i]?.Bind(this, i);
            }
            if (codexLayer != null && !isOpen) codexLayer.SetActive(false);
        }

        private void BindButtons()
        {
            if (backdropButton != null) backdropButton.onClick.AddListener(Close);
            if (closeButton != null) closeButton.onClick.AddListener(Close);
            if (prevPageButton != null) prevPageButton.onClick.AddListener(PreviousChapter);
            if (nextPageButton != null) nextPageButton.onClick.AddListener(NextChapter);
            if (chapterButtons != null)
            {
                for (int i = 0; i < chapterButtons.Length; i++)
                {
                    int chapterIndex = i;
                    if (chapterButtons[i] != null)
                        chapterButtons[i].onClick.AddListener(() => SelectChapter(chapterIndex));
                }
            }
        }

        private void UnbindButtons()
        {
            if (backdropButton != null) backdropButton.onClick.RemoveListener(Close);
            if (closeButton != null) closeButton.onClick.RemoveListener(Close);
            if (prevPageButton != null) prevPageButton.onClick.RemoveListener(PreviousChapter);
            if (nextPageButton != null) nextPageButton.onClick.RemoveListener(NextChapter);
            if (chapterButtons != null)
            {
                for (int i = 0; i < chapterButtons.Length; i++)
                    if (chapterButtons[i] != null) chapterButtons[i].onClick.RemoveAllListeners();
            }
        }

        private void BuildChapterCache()
        {
            for (int c = 0; c < ChapterCount; c++)
            {
                chapterCards[c] = new CurseBlessingDefinition[SlotsPerPage];
                chapterCardCounts[c] = 0;
            }
            if (cardCatalog == null) return;
            int total = cardCatalog.Count;
            for (int i = 0; i < total; i++)
            {
                CurseBlessingDefinition card = cardCatalog.Get(i);
                if (card == null) continue;
                int arch = (int)card.Archetype;
                if ((uint)arch >= ChapterCount) continue;
                int slot = chapterCardCounts[arch];
                if (slot < SlotsPerPage)
                {
                    chapterCards[arch][slot] = card;
                    chapterCardCounts[arch] = slot + 1;
                }
            }
        }

        /// <summary>Opens the animated codex book at the specified archetype chapter.</summary>
        public void Open(int chapter = 0, Action onClosed = null)
        {
            EnsureInitialized();
            if (codexLayer == null) return;
            onClosedCallback = onClosed;
            currentChapter = Mathf.Clamp(chapter, 0, ChapterCount - 1);
            selectedSlot = FindFirstDiscoveredSlot(currentChapter);
            isOpen = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            codexLayer.SetActive(true);
            RetroFPS.Tutorial.TutorialEvents.RaiseCardCodexOpened();
            RefreshAll();
            StartPageFlip(currentChapter, forward: true);
        }

        /// <summary>Closes the codex book and notifies the opener callback if any.</summary>
        public void Close()
        {
            if (!isOpen) return;
            isOpen = false;
            flipping = false;
            if (codexLayer != null) codexLayer.SetActive(false);
            Action cb = onClosedCallback;
            onClosedCallback = null;
            cb?.Invoke();
        }

        /// <summary>Turns to the previous archetype chapter with a reverse page-flip animation.</summary>
        public void PreviousChapter()
        {
            if (!isOpen) return;
            int target = (currentChapter + ChapterCount - 1) % ChapterCount;
            StartPageFlip(target, forward: false);
        }

        /// <summary>Turns to the next archetype chapter with a forward page-flip animation.</summary>
        public void NextChapter()
        {
            if (!isOpen) return;
            int target = (currentChapter + 1) % ChapterCount;
            StartPageFlip(target, forward: true);
        }

        /// <summary>Turns directly to a specific 0..3 archetype chapter.</summary>
        public void SelectChapter(int chapterIndex)
        {
            if (!isOpen) return;
            int clamped = Mathf.Clamp(chapterIndex, 0, ChapterCount - 1);
            if (clamped == currentChapter && !flipping) return;
            StartPageFlip(clamped, forward: clamped >= currentChapter);
        }

        /// <summary>Selects a 0..8 card slot on the left page to inspect on the right page.</summary>
        public void SelectSlot(int slotIndex)
        {
            if (!isOpen || flipping) return;
            if (slotIndex < 0 || slotIndex >= chapterCardCounts[currentChapter]) return;
            if (selectedSlot == slotIndex) return;
            selectedSlot = slotIndex;
            RefreshSlotSelection();
            RefreshDetailPage();
        }

        private void StartPageFlip(int targetChapter, bool forward)
        {
            UiSkinCatalog skin = theme != null ? theme.Skin : null;
            Sprite[] pages = skin != null ? skin.BookPages : null;
            if (pages == null || pages.Length < 4 || !Application.isPlaying)
            {
                currentChapter = targetChapter;
                selectedSlot = FindFirstDiscoveredSlot(currentChapter);
                flipping = false;
                if (bookImage != null && pages != null && pages.Length > 0) bookImage.sprite = pages[0];
                if (pagesContentGroup != null) pagesContentGroup.alpha = 1f;
                RefreshAll();
                return;
            }
            pendingChapter = targetChapter;
            flipForward = forward;
            flipping = true;
            flipElapsed = 0f;
            if (pagesContentGroup != null) pagesContentGroup.alpha = 0f;
            ApplyBookFrame(forward ? forwardOrder[0] : backwardOrder[0]);
            MenuEvents.RaiseUiAudio(UiAudioEventType.Focus);
        }

        private void Update()
        {
            if (!isOpen) return;
            if (flipping)
            {
                float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                flipElapsed += dt;
                int step = Mathf.FloorToInt(flipElapsed / FlipFrameDuration);
                int[] order = flipForward ? forwardOrder : backwardOrder;
                if (step < order.Length - 1)
                {
                    ApplyBookFrame(order[step]);
                    if (pagesContentGroup != null) pagesContentGroup.alpha = 0f;
                }
                else
                {
                    ApplyBookFrame(0);
                    currentChapter = pendingChapter;
                    selectedSlot = FindFirstDiscoveredSlot(currentChapter);
                    flipping = false;
                    if (pagesContentGroup != null) pagesContentGroup.alpha = 1f;
                    RefreshAll();
                }
                return;
            }

            Keyboard kb = Keyboard.current;
            if (kb == null) return;
            if (kb.escapeKey.wasPressedThisFrame)
            {
                Close();
                return;
            }
            if (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame)
                PreviousChapter();
            else if (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame)
                NextChapter();
            else if (kb.digit1Key.wasPressedThisFrame) SelectChapter(0);
            else if (kb.digit2Key.wasPressedThisFrame) SelectChapter(1);
            else if (kb.digit3Key.wasPressedThisFrame) SelectChapter(2);
            else if (kb.digit4Key.wasPressedThisFrame) SelectChapter(3);
        }

        private void LateUpdate()
        {
            if (!isOpen) return;
            if (Cursor.lockState != CursorLockMode.None) Cursor.lockState = CursorLockMode.None;
            if (!Cursor.visible) Cursor.visible = true;
        }

        private void ApplyBookFrame(int frameIndex)
        {
            if (bookImage == null || theme == null || theme.Skin == null) return;
            Sprite[] pages = theme.Skin.BookPages;
            if (pages == null || pages.Length == 0) return;
            int idx = Mathf.Clamp(frameIndex, 0, pages.Length - 1);
            if (pages[idx] != null) bookImage.sprite = pages[idx];
        }

        private void HandleSettingsChanged(GameSettingsData data)
        {
            if (isOpen) RefreshAll();
        }

        private void HandleProfileChanged()
        {
            if (isOpen) RefreshAll();
        }

        private void RefreshAll()
        {
            ApplyBookFrame(0);
            RefreshChapterTabs();
            RefreshLeftPage();
            RefreshSlotSelection();
            RefreshDetailPage();
        }

        private void RefreshChapterTabs()
        {
            UiSkinCatalog skin = theme != null ? theme.Skin : null;
            if (chapterTabImages == null) return;
            for (int i = 0; i < chapterTabImages.Length; i++)
            {
                Image tab = chapterTabImages[i];
                if (tab == null) continue;
                bool active = i == currentChapter;
                if (skin != null && skin.BookChapterOn != null && skin.BookChapterOff != null)
                    tab.sprite = active ? skin.BookChapterOn : skin.BookChapterOff;
                tab.color = active ? Color.white : new Color(0.84f, 0.80f, 0.78f, 1f);
            }
        }

        private void RefreshLeftPage()
        {
            LanguageSetting lang = GameSettings.Current.Language;
            UiSkinCatalog skin = theme != null ? theme.Skin : null;
            Sprite backSprite = skin != null && skin.CardBackFrames != null && skin.CardBackFrames.Length > 0
                ? skin.CardBackFrames[0] : null;
            Sprite faceSprite = skin != null ? skin.GetCardFace(currentChapter) : null;

            int count = chapterCardCounts[currentChapter];
            int chapterDiscovered = 0;
            for (int i = 0; i < SlotsPerPage; i++)
            {
                CurseBlessingDefinition card = i < count ? chapterCards[currentChapter][i] : null;
                bool discovered = card != null && IsDiscovered(card);
                if (discovered) chapterDiscovered++;
                Sprite artSprite = null;
                if (discovered && skin != null)
                {
                    int artIndex = card.ArtIndex >= 0 ? card.ArtIndex : ComputeFallbackArtIndex(card.Id);
                    artSprite = skin.GetCardIllustration(artIndex);
                }
                if (slots != null && i < slots.Length && slots[i] != null)
                    slots[i].Render(card != null, discovered, faceSprite, backSprite, artSprite);
            }

            if (chapterTitleText != null && strings != null)
            {
                chapterTitleText.text = strings.Get(CardSetBonusCatalog.GetNameKey((CardArchetype)currentChapter), lang);
            }
            if (chapterCountText != null)
            {
                chapterCountText.text = string.Format(CultureInfo.InvariantCulture, "{0} / {1}", chapterDiscovered, count);
            }
            if (pageHintText != null && strings != null)
            {
                pageHintText.text = strings.Get("hud.codex.page_hint", lang);
            }
        }

        private void RefreshSlotSelection()
        {
            if (slots == null) return;
            for (int i = 0; i < slots.Length; i++)
                slots[i]?.SetSelected(i == selectedSlot && i < chapterCardCounts[currentChapter]);
        }

        private void RefreshDetailPage()
        {
            LanguageSetting lang = GameSettings.Current.Language;
            UiSkinCatalog skin = theme != null ? theme.Skin : null;

            if (totalDiscoveredText != null && strings != null)
            {
                int totalDiscovered = CountAllDiscovered(out int totalCards);
                string fmt = strings.Get("hud.codex.discovered_count", lang);
                totalDiscoveredText.text = string.Format(CultureInfo.InvariantCulture, fmt, totalDiscovered, totalCards);
            }

            int count = chapterCardCounts[currentChapter];
            CurseBlessingDefinition card = selectedSlot >= 0 && selectedSlot < count
                ? chapterCards[currentChapter][selectedSlot] : null;
            bool discovered = card != null && IsDiscovered(card);

            Sprite backSprite = skin != null && skin.CardBackFrames != null && skin.CardBackFrames.Length > 0
                ? skin.CardBackFrames[0] : null;
            Sprite faceSprite = card != null && skin != null ? skin.GetCardFace((int)card.Archetype) : null;

            if (detailCardBody != null)
            {
                detailCardBody.sprite = discovered ? faceSprite : backSprite;
                detailCardBody.color = discovered ? Color.white : new Color(0.80f, 0.76f, 0.74f, 1f);
                detailCardBody.enabled = detailCardBody.sprite != null;
            }
            if (detailCardArt != null)
            {
                Sprite art = null;
                if (discovered && skin != null)
                {
                    int artIndex = card.ArtIndex >= 0 ? card.ArtIndex : ComputeFallbackArtIndex(card.Id);
                    art = skin.GetCardIllustration(artIndex);
                }
                detailCardArt.sprite = art;
                detailCardArt.enabled = art != null;
            }
            if (detailCardArchetypeText != null && strings != null)
            {
                detailCardArchetypeText.gameObject.SetActive(discovered);
                if (discovered)
                    detailCardArchetypeText.text = strings.Get(CardSetBonusCatalog.GetNameKey(card.Archetype), lang);
            }

            if (discovered && strings != null)
            {
                if (detailNameText != null) detailNameText.text = strings.Get(card.NameKey, lang);
                if (detailRarityText != null)
                {
                    detailRarityText.gameObject.SetActive(true);
                    detailRarityText.text = strings.Get(RarityKey(card.Rarity), lang);
                    detailRarityText.color = ParchmentRarityColor(card.Rarity);
                }
                if (detailEffectGroup != null) detailEffectGroup.SetActive(true);
                if (detailBoonText != null) detailBoonText.text = strings.Get(card.BoonKey, lang);
                if (detailCurseText != null) detailCurseText.text = strings.Get(card.CurseKey, lang);
                if (detailFlavorText != null) detailFlavorText.text = strings.Get(card.FlavorKey, lang);
                if (detailLockedHintText != null) detailLockedHintText.gameObject.SetActive(false);
            }
            else
            {
                if (detailNameText != null && strings != null)
                    detailNameText.text = strings.Get("hud.codex.unknown_name", lang);
                if (detailRarityText != null) detailRarityText.gameObject.SetActive(false);
                if (detailEffectGroup != null) detailEffectGroup.SetActive(false);
                if (detailLockedHintText != null && strings != null)
                {
                    detailLockedHintText.gameObject.SetActive(true);
                    detailLockedHintText.text = strings.Get("hud.codex.unknown_desc", lang);
                }
            }
        }

        private int FindFirstDiscoveredSlot(int chapter)
        {
            int count = chapterCardCounts[chapter];
            for (int i = 0; i < count; i++)
            {
                if (IsDiscovered(chapterCards[chapter][i])) return i;
            }
            return 0;
        }

        private int CountAllDiscovered(out int total)
        {
            total = 0;
            int found = 0;
            for (int c = 0; c < ChapterCount; c++)
            {
                int count = chapterCardCounts[c];
                total += count;
                for (int i = 0; i < count; i++)
                {
                    if (IsDiscovered(chapterCards[c][i])) found++;
                }
            }
            return found;
        }

        private static bool IsDiscovered(CurseBlessingDefinition card)
        {
            if (card == null) return false;
            if (MetaRuntime.Profile.IsCardDiscovered(card.Id)) return true;
            RunState run = RunEvents.CurrentRun;
            return run != null && run.Cards.HasId(card.Id);
        }

        private static int ComputeFallbackArtIndex(string cardId)
        {
            if (string.IsNullOrEmpty(cardId)) return 0;
            uint hash = 2166136261u;
            for (int i = 0; i < cardId.Length; i++)
            {
                hash ^= cardId[i];
                hash *= 16777619u;
            }
            return (int)(hash & 0x7FFFFFFFu);
        }

        private static string RarityKey(CardRarity rarity) => rarity switch
        {
            CardRarity.Rare => "hud.card.rarity.rare",
            CardRarity.Relic => "hud.card.rarity.relic",
            _ => "hud.card.rarity.common",
        };

        private static Color ParchmentRarityColor(CardRarity rarity) => rarity switch
        {
            CardRarity.Rare => new Color(0.11f, 0.30f, 0.56f, 1f),
            CardRarity.Relic => new Color(0.62f, 0.35f, 0.05f, 1f),
            _ => new Color(0.36f, 0.27f, 0.22f, 1f),
        };
    }
}
