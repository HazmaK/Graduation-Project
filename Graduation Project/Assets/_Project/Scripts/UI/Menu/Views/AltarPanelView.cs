using System;
using System.Collections.Generic;
using System.Globalization;
using RetroFPS.Meta;
using RetroFPS.Settings;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RetroFPS.UI.Menu
{
    /// <summary>Reusable Penance Altar modal for purchasing permanent upgrades, card unlocks, and weapon runes.</summary>
    public sealed class AltarPanelView : MonoBehaviour
    {
        private const int TabUpgrades = 0;
        private const int TabCards = 1;
        private const int TabRunes = 2;
        private const int TabBounties = 3;
        private const int MaxRows = 6;

        private static readonly string[] TabKeys =
        {
            "meta.tab.upgrades",
            "meta.tab.cards",
            "meta.tab.runes",
            "meta.tab.bounties"
        };

        private static readonly Color ActiveTabColor = new Color(1f, 0.80f, 0.32f, 1f);
        private static readonly Color ActiveTabDarkInkColor = new Color32(26, 16, 13, 255);
        private static readonly Color InactiveTabColor = new Color(0.90f, 0.86f, 0.78f, 1f);
        private static readonly Color MutedButtonColor = new Color(0.62f, 0.58f, 0.56f, 0.85f);
        private readonly MetaBountyId[] _bountyOrder = new MetaBountyId[MetaBountyCatalog.Count];

        private readonly struct CardLocaleKeys
        {
            public readonly string NameKey;
            public readonly string DescKey;

            public CardLocaleKeys(string nameKey, string descKey)
            {
                NameKey = nameKey;
                DescKey = descKey;
            }
        }

        private static readonly Dictionary<string, CardLocaleKeys> CardKeyCache =
            new Dictionary<string, CardLocaleKeys>(StringComparer.Ordinal);

        [SerializeField] private StringTable strings;
        [SerializeField] private MenuTheme theme;
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text shardsBalanceText;
        [SerializeField] private Button[] tabButtons;
        [SerializeField] private Image[] tabBackgrounds;
        [SerializeField] private TMP_Text[] tabLabels;
        [SerializeField] private GameObject[] rowRoots;
        [SerializeField] private Image[] rowIcons;
        [SerializeField] private Button[] buyButtons;
        [SerializeField] private Image[] buyBackgrounds;
        [SerializeField] private TMP_Text[] nameTexts;
        [SerializeField] private TMP_Text[] descTexts;
        [SerializeField] private TMP_Text[] costTexts;
        [SerializeField] private Button backButton;
        [SerializeField] private TMP_Text backLabel;

        private int _activeTab;
        private bool isOpen;
        private bool subscribed;
        private bool buttonsBound;

        /// <summary>Raised when the player requests closing the altar panel.</summary>
        public event Action OnBackRequested;

        /// <summary>Gets whether the altar panel is currently open.</summary>
        public bool IsOpen => isOpen;

        /// <summary>Gets the preferred initial focus target inside the altar panel.</summary>
        public Selectable DefaultFocus
        {
            get
            {
                if (buyButtons != null)
                {
                    for (int i = 0; i < buyButtons.Length; i++)
                    {
                        if (buyButtons[i] != null && IsRowVisible(i) && buyButtons[i].IsInteractable())
                            return buyButtons[i];
                    }
                }
                if (tabButtons != null)
                {
                    for (int i = 0; i < tabButtons.Length; i++)
                    {
                        if (tabButtons[i] != null && tabButtons[i].IsInteractable())
                            return tabButtons[i];
                    }
                }
                if (backButton != null && backButton.IsInteractable())
                    return backButton;
                if (buyButtons != null && buyButtons.Length > 0 && buyButtons[0] != null && IsRowVisible(0))
                    return buyButtons[0];
                return backButton;
            }
        }

        private void Awake() => BindButtons();

        private void OnEnable()
        {
            BindButtons();
            Subscribe();
            if (isOpen) Refresh();
        }

        private void OnDisable() => Unsubscribe();

        private void OnDestroy()
        {
            Unsubscribe();
            UnbindButtons();
        }

        /// <summary>Opens the altar panel, subscribes to live profile/language updates and refreshes copy.</summary>
        public void Open()
        {
            BindButtons();
            Subscribe();
            isOpen = true;
            if (panelRoot != null) panelRoot.SetActive(true);
            Refresh();
            RetroFPS.Tutorial.TutorialEvents.RaiseAltarTabChanged(_activeTab);
        }

        /// <summary>Closes the altar panel and detaches active listeners.</summary>
        public void Close()
        {
            isOpen = false;
            if (panelRoot != null) panelRoot.SetActive(false);
            Unsubscribe();
        }

        /// <summary>Refreshes localized tab labels, active tab rows, and shard balance.</summary>
        public void Refresh()
        {
            MetaProfileData profile = MetaRuntime.Profile;
            LanguageSetting language = GameSettings.Current.Language;

            if (titleText != null && strings != null)
                titleText.text = strings.Get("meta.altar.title", language);

            if (shardsBalanceText != null && strings != null)
            {
                string balanceFmt = strings.Get("meta.shards.balance", language);
                shardsBalanceText.text = string.Format(CultureInfo.InvariantCulture, balanceFmt, profile.SoulShards);
            }

            if (backLabel != null && strings != null)
                backLabel.text = strings.Get("meta.back", language);

            RefreshTabs(profile, language);

            int activeCount;
            switch (_activeTab)
            {
                case TabCards:
                    activeCount = RefreshCards(profile, language);
                    break;
                case TabRunes:
                    activeCount = RefreshRunes(profile, language);
                    break;
                case TabBounties:
                    activeCount = RefreshBounties(profile, language);
                    break;
                default:
                    activeCount = RefreshUpgrades(profile, language);
                    break;
            }

            UpdateRowVisibility(activeCount);
            UpdateVerticalNavigation(activeCount);
        }

        /// <summary>Looks up an interactable button owned by this panel for focus-trap verification.</summary>
        public Selectable FindActive(GameObject candidate)
        {
            if (candidate == null) return null;
            if (backButton != null && backButton.gameObject == candidate && backButton.IsInteractable())
                return backButton;
            if (tabButtons != null)
            {
                for (int i = 0; i < tabButtons.Length; i++)
                {
                    Button tab = tabButtons[i];
                    if (tab != null && tab.gameObject == candidate && tab.IsInteractable())
                        return tab;
                }
            }
            if (buyButtons == null) return null;
            for (int i = 0; i < buyButtons.Length; i++)
            {
                Button btn = buyButtons[i];
                if (btn != null && btn.gameObject == candidate && IsRowVisible(i) && btn.IsInteractable())
                    return btn;
            }
            return null;
        }

        private void RefreshTabs(MetaProfileData profile, LanguageSetting language)
        {
            UiSkinCatalog skin = theme != null ? theme.Skin : null;
            if (tabBackgrounds != null && skin != null)
            {
                Sprite activeSprite = skin.ButtonTabActive != null ? skin.ButtonTabActive : skin.ButtonPrimaryHover;
                Sprite idleSprite = skin.ButtonTabIdle != null ? skin.ButtonTabIdle : skin.ButtonPrimaryIdle;
                int bgCount = Math.Min(TabKeys.Length, tabBackgrounds.Length);
                for (int t = 0; t < bgCount; t++)
                {
                    Image bg = tabBackgrounds[t];
                    if (bg == null) continue;
                    Sprite sprite = t == _activeTab ? activeSprite : idleSprite;
                    if (sprite != null) bg.sprite = sprite;
                    bg.color = Color.white;
                }
            }

            if (tabLabels == null) return;
            int count = Math.Min(TabKeys.Length, tabLabels.Length);
            for (int t = 0; t < count; t++)
            {
                TMP_Text label = tabLabels[t];
                if (label == null) continue;
                if (strings != null)
                {
                    string text = strings.Get(TabKeys[t], language);
                    if (t == TabBounties && profile != null)
                    {
                        int done = CountCompletedBounties(profile);
                        label.text = string.Format(CultureInfo.InvariantCulture, "{0} {1}/{2}", text, done, MetaBountyCatalog.Count);
                    }
                    else
                    {
                        label.text = text;
                    }
                }
                bool hasLightActiveTab = skin != null && skin.ButtonTabActive != null;
                Color activeColor = hasLightActiveTab ? ActiveTabDarkInkColor : ActiveTabColor;
                label.color = t == _activeTab ? activeColor : InactiveTabColor;
            }
        }

        private static int CountCompletedBounties(MetaProfileData profile)
        {
            int done = 0;
            for (int i = 0; i < MetaBountyCatalog.Count; i++)
            {
                if (profile.IsBountyCompleted((MetaBountyId)i)) done++;
            }
            return done;
        }

        private int RefreshUpgrades(MetaProfileData profile, LanguageSetting language)
        {
            string levelFmt = strings != null ? strings.Get("meta.level_format", language) : "{0} Lv {1}/{2}";
            string costFmt = strings != null ? strings.Get("meta.cost_format", language) : "{0}";
            string maxedText = strings != null ? strings.Get("meta.maxed", language) : "MAX";

            int totalCount = MetaUpgradeIds.Count;
            int rowCount = buyButtons != null ? Math.Min(totalCount, buyButtons.Length) : totalCount;
            UiSkinCatalog skin = theme != null ? theme.Skin : null;

            for (int i = 0; i < rowCount; i++)
            {
                MetaUpgradeId id = (MetaUpgradeId)i;
                int level = profile.GetLevel(id);
                int maxLevel = MetaUpgradeCatalog.GetMaxLevel(id);
                bool maxed = level >= maxLevel;
                int targetLevel = maxed ? maxLevel : level + 1;

                if (nameTexts != null && i < nameTexts.Length && nameTexts[i] != null && strings != null)
                {
                    string upgradeName = strings.Get(MetaUpgradeCatalog.GetNameKey(id), language);
                    nameTexts[i].text = string.Format(CultureInfo.InvariantCulture, levelFmt, upgradeName, level, maxLevel);
                }

                if (descTexts != null && i < descTexts.Length && descTexts[i] != null && strings != null)
                    descTexts[i].text = strings.Get(MetaUpgradeCatalog.GetLevelDescKey(id, targetLevel), language);

                if (costTexts != null && i < costTexts.Length && costTexts[i] != null)
                {
                    if (maxed)
                    {
                        costTexts[i].text = maxedText;
                    }
                    else
                    {
                        int cost = MetaUpgradeCatalog.GetNextCost(id, level);
                        costTexts[i].text = string.Format(CultureInfo.InvariantCulture, costFmt, cost);
                    }
                }

                bool canPurchase = profile.CanPurchase(id);
                if (buyButtons != null && i < buyButtons.Length && buyButtons[i] != null)
                    buyButtons[i].interactable = canPurchase;

                ApplyRowSkin(i, skin != null ? skin.GetSkillIcon(0, i) : null, canPurchase);
            }

            return rowCount;
        }

        private int RefreshCards(MetaProfileData profile, LanguageSetting language)
        {
            IReadOnlyList<string> cardIds = UnlockableCardCatalog.AllUnlockableCardIds;
            int totalCount = cardIds != null ? cardIds.Count : 0;
            int rowCount = buyButtons != null ? Math.Min(totalCount, buyButtons.Length) : totalCount;

            string costFmt = strings != null ? strings.Get("meta.cost_format", language) : "{0}";
            string unlockedText = strings != null ? strings.Get("meta.unlocked", language) : "UNLOCKED";
            UiSkinCatalog skin = theme != null ? theme.Skin : null;

            for (int i = 0; i < rowCount; i++)
            {
                string cardId = cardIds[i];
                CardLocaleKeys keys = GetCardKeys(cardId);

                if (nameTexts != null && i < nameTexts.Length && nameTexts[i] != null && strings != null)
                    nameTexts[i].text = strings.Get(keys.NameKey, language);

                if (descTexts != null && i < descTexts.Length && descTexts[i] != null && strings != null)
                    descTexts[i].text = strings.Get(keys.DescKey, language);

                bool unlocked = profile.IsCardUnlocked(cardId);

                if (costTexts != null && i < costTexts.Length && costTexts[i] != null)
                {
                    if (unlocked)
                    {
                        costTexts[i].text = unlockedText;
                    }
                    else
                    {
                        int cost = UnlockableCardCatalog.GetUnlockCost(cardId);
                        costTexts[i].text = string.Format(CultureInfo.InvariantCulture, costFmt, cost);
                    }
                }

                bool canPurchase = !unlocked && profile.CanPurchaseCardUnlock(cardId);
                if (buyButtons != null && i < buyButtons.Length && buyButtons[i] != null)
                    buyButtons[i].interactable = canPurchase;

                ApplyRowSkin(i, skin != null ? skin.GetSkillIcon(1, i) : null, canPurchase);
            }

            return rowCount;
        }

        private int RefreshRunes(MetaProfileData profile, LanguageSetting language)
        {
            IReadOnlyList<WeaponRuneId> runes = WeaponRuneCatalog.AllUnlockableRunes;
            int totalCount = runes != null ? runes.Count : 0;
            int rowCount = buyButtons != null ? Math.Min(totalCount, buyButtons.Length) : totalCount;

            string costFmt = strings != null ? strings.Get("meta.cost_format", language) : "{0}";
            string equippedText = strings != null ? strings.Get("meta.equipped", language) : "EQUIPPED";
            string equipText = strings != null ? strings.Get("meta.equip", language) : "EQUIP";
            UiSkinCatalog skin = theme != null ? theme.Skin : null;

            for (int i = 0; i < rowCount; i++)
            {
                WeaponRuneId rune = runes[i];

                if (nameTexts != null && i < nameTexts.Length && nameTexts[i] != null && strings != null)
                    nameTexts[i].text = strings.Get(WeaponRuneCatalog.GetNameKey(rune), language);

                if (descTexts != null && i < descTexts.Length && descTexts[i] != null && strings != null)
                    descTexts[i].text = strings.Get(WeaponRuneCatalog.GetDescKey(rune), language);

                bool unlocked = profile.IsRuneUnlocked(rune);
                bool equipped = unlocked && profile.IsRuneEquipped(rune);

                if (costTexts != null && i < costTexts.Length && costTexts[i] != null)
                {
                    if (!unlocked)
                    {
                        int cost = WeaponRuneCatalog.GetCost(rune);
                        costTexts[i].text = string.Format(CultureInfo.InvariantCulture, costFmt, cost);
                    }
                    else
                    {
                        costTexts[i].text = equipped ? equippedText : equipText;
                    }
                }

                bool canInteract = unlocked || profile.CanPurchaseRune(rune);
                if (buyButtons != null && i < buyButtons.Length && buyButtons[i] != null)
                    buyButtons[i].interactable = canInteract;

                Sprite icon = null;
                if (skin != null)
                {
                    icon = i < 2
                        ? skin.IconWeaponCrossbow
                        : (i < 4 ? skin.IconWeaponBlade : skin.IconWeaponShotgun);
                    if (icon == null) icon = skin.GetSkillIcon(0, i + 6);
                }

                ApplyRowSkin(i, icon, canInteract);
            }

            return rowCount;
        }

        private int RefreshBounties(MetaProfileData profile, LanguageSetting language)
        {
            // Place incomplete bounties first so players always see their next active targets.
            int write = 0;
            for (int i = 0; i < MetaBountyCatalog.Count; i++)
            {
                MetaBountyId id = (MetaBountyId)i;
                if (!profile.IsBountyCompleted(id)) _bountyOrder[write++] = id;
            }
            for (int i = 0; i < MetaBountyCatalog.Count; i++)
            {
                MetaBountyId id = (MetaBountyId)i;
                if (profile.IsBountyCompleted(id)) _bountyOrder[write++] = id;
            }

            int rowCount = buyButtons != null ? Math.Min(MaxRows, buyButtons.Length) : MaxRows;
            rowCount = Math.Min(rowCount, write);

            string rewardFmt = strings != null ? strings.Get("meta.bounty.reward_format", language) : "+{0}";
            string doneText = strings != null ? strings.Get("meta.bounty.done", language) : "DONE";
            string progFmt = strings != null ? strings.Get("meta.bounty.progress_format", language) : "{0}  ({1}/{2})";
            UiSkinCatalog skin = theme != null ? theme.Skin : null;

            for (int i = 0; i < rowCount; i++)
            {
                MetaBountyId id = _bountyOrder[i];
                bool completed = profile.IsBountyCompleted(id);
                int target = MetaBountyCatalog.GetTargetCount(id);
                int current = completed ? target : Math.Min(target, MetaRuntime.GetBountyProgress(id));

                if (nameTexts != null && i < nameTexts.Length && nameTexts[i] != null && strings != null)
                    nameTexts[i].text = strings.Get(MetaBountyCatalog.GetNameKey(id), language);

                if (descTexts != null && i < descTexts.Length && descTexts[i] != null && strings != null)
                {
                    string desc = strings.Get(MetaBountyCatalog.GetDescKey(id), language);
                    descTexts[i].text = completed
                        ? desc
                        : string.Format(CultureInfo.InvariantCulture, progFmt, desc, current, target);
                }

                if (costTexts != null && i < costTexts.Length && costTexts[i] != null)
                {
                    costTexts[i].text = completed
                        ? doneText
                        : string.Format(CultureInfo.InvariantCulture, rewardFmt, MetaBountyCatalog.GetReward(id));
                }

                if (buyButtons != null && i < buyButtons.Length && buyButtons[i] != null)
                    buyButtons[i].interactable = false;

                Sprite icon = skin != null ? (completed ? skin.VictoryStar : skin.GetSkillIcon(2, i)) : null;
                ApplyRowSkin(i, icon, false);
            }

            return rowCount;
        }

        private void ApplyRowSkin(int index, Sprite icon, bool interactable)
        {
            UiSkinCatalog skin = theme != null ? theme.Skin : null;

            if (rowIcons != null && index < rowIcons.Length && rowIcons[index] != null)
            {
                Image rowIcon = rowIcons[index];
                rowIcon.sprite = icon;
                rowIcon.enabled = icon != null;
                rowIcon.color = Color.white;
            }

            if (buyBackgrounds != null && index < buyBackgrounds.Length && buyBackgrounds[index] != null)
            {
                Image buyBg = buyBackgrounds[index];
                if (skin != null)
                {
                    Sprite bgSprite = interactable ? skin.ButtonPrimaryIdle : skin.ButtonSecondaryIdle;
                    if (bgSprite != null) buyBg.sprite = bgSprite;
                }
                buyBg.color = interactable ? Color.white : MutedButtonColor;
            }
        }

        private void UpdateRowVisibility(int activeCount)
        {
            if (rowRoots == null) return;
            for (int i = 0; i < rowRoots.Length; i++)
            {
                if (rowRoots[i] != null)
                    rowRoots[i].SetActive(i < activeCount);
            }
        }

        private void UpdateVerticalNavigation(int activeCount)
        {
            if (backButton == null) return;
            bool passiveRows = _activeTab == TabBounties || buyButtons == null || activeCount <= 0;

            if (tabButtons != null)
            {
                Selectable downTarget = passiveRows ? (Selectable)backButton : buyButtons[0];
                for (int t = 0; t < tabButtons.Length; t++)
                {
                    Button tab = tabButtons[t];
                    if (tab == null) continue;
                    Navigation nav = tab.navigation;
                    if (nav.mode != Navigation.Mode.Explicit) continue;
                    nav.selectOnDown = downTarget;
                    tab.navigation = nav;
                }
            }

            if (passiveRows)
            {
                Navigation backNav = backButton.navigation;
                if (backNav.mode == Navigation.Mode.Explicit && tabButtons != null && tabButtons.Length > 0)
                {
                    int tabIdx = Math.Min(_activeTab, tabButtons.Length - 1);
                    backNav.selectOnUp = tabButtons[tabIdx];
                    backButton.navigation = backNav;
                }
                return;
            }

            int last = Math.Min(activeCount, buyButtons.Length) - 1;
            if (last < 0) return;

            for (int i = 0; i <= last; i++)
            {
                Button btn = buyButtons[i];
                if (btn == null) continue;
                Navigation nav = btn.navigation;
                if (nav.mode != Navigation.Mode.Explicit) continue;
                nav.selectOnDown = i == last ? (Selectable)backButton : buyButtons[i + 1];
                btn.navigation = nav;
            }

            Navigation bNav = backButton.navigation;
            if (bNav.mode == Navigation.Mode.Explicit && buyButtons[last] != null)
            {
                bNav.selectOnUp = buyButtons[last];
                backButton.navigation = bNav;
            }
        }

        private bool IsRowVisible(int index)
        {
            return rowRoots == null || index >= rowRoots.Length || rowRoots[index] == null || rowRoots[index].activeSelf;
        }

        private static CardLocaleKeys GetCardKeys(string cardId)
        {
            if (string.IsNullOrEmpty(cardId))
                return new CardLocaleKeys(string.Empty, string.Empty);
            if (!CardKeyCache.TryGetValue(cardId, out CardLocaleKeys keys))
            {
                keys = new CardLocaleKeys("meta.card." + cardId + ".name", "meta.card." + cardId + ".desc");
                CardKeyCache.Add(cardId, keys);
            }
            return keys;
        }

        private void Subscribe()
        {
            if (subscribed) return;
            subscribed = true;
            MetaRuntime.OnProfileChanged += HandleProfileChanged;
            GameSettings.Changed += HandleSettingsChanged;
        }

        private void Unsubscribe()
        {
            if (!subscribed) return;
            subscribed = false;
            MetaRuntime.OnProfileChanged -= HandleProfileChanged;
            GameSettings.Changed -= HandleSettingsChanged;
        }

        private void BindButtons()
        {
            if (buttonsBound) return;
            buttonsBound = true;
            if (tabButtons != null)
            {
                if (tabButtons.Length > 0 && tabButtons[0] != null) tabButtons[0].onClick.AddListener(SelectTab0);
                if (tabButtons.Length > 1 && tabButtons[1] != null) tabButtons[1].onClick.AddListener(SelectTab1);
                if (tabButtons.Length > 2 && tabButtons[2] != null) tabButtons[2].onClick.AddListener(SelectTab2);
                if (tabButtons.Length > 3 && tabButtons[3] != null) tabButtons[3].onClick.AddListener(SelectTab3);
            }
            if (buyButtons != null)
            {
                if (buyButtons.Length > 0 && buyButtons[0] != null) buyButtons[0].onClick.AddListener(ClickRow0);
                if (buyButtons.Length > 1 && buyButtons[1] != null) buyButtons[1].onClick.AddListener(ClickRow1);
                if (buyButtons.Length > 2 && buyButtons[2] != null) buyButtons[2].onClick.AddListener(ClickRow2);
                if (buyButtons.Length > 3 && buyButtons[3] != null) buyButtons[3].onClick.AddListener(ClickRow3);
                if (buyButtons.Length > 4 && buyButtons[4] != null) buyButtons[4].onClick.AddListener(ClickRow4);
                if (buyButtons.Length > 5 && buyButtons[5] != null) buyButtons[5].onClick.AddListener(ClickRow5);
            }
            if (backButton != null) backButton.onClick.AddListener(RequestBack);
        }

        private void UnbindButtons()
        {
            if (!buttonsBound) return;
            buttonsBound = false;
            if (tabButtons != null)
            {
                if (tabButtons.Length > 0 && tabButtons[0] != null) tabButtons[0].onClick.RemoveListener(SelectTab0);
                if (tabButtons.Length > 1 && tabButtons[1] != null) tabButtons[1].onClick.RemoveListener(SelectTab1);
                if (tabButtons.Length > 2 && tabButtons[2] != null) tabButtons[2].onClick.RemoveListener(SelectTab2);
                if (tabButtons.Length > 3 && tabButtons[3] != null) tabButtons[3].onClick.RemoveListener(SelectTab3);
            }
            if (buyButtons != null)
            {
                if (buyButtons.Length > 0 && buyButtons[0] != null) buyButtons[0].onClick.RemoveListener(ClickRow0);
                if (buyButtons.Length > 1 && buyButtons[1] != null) buyButtons[1].onClick.RemoveListener(ClickRow1);
                if (buyButtons.Length > 2 && buyButtons[2] != null) buyButtons[2].onClick.RemoveListener(ClickRow2);
                if (buyButtons.Length > 3 && buyButtons[3] != null) buyButtons[3].onClick.RemoveListener(ClickRow3);
                if (buyButtons.Length > 4 && buyButtons[4] != null) buyButtons[4].onClick.RemoveListener(ClickRow4);
                if (buyButtons.Length > 5 && buyButtons[5] != null) buyButtons[5].onClick.RemoveListener(ClickRow5);
            }
            if (backButton != null) backButton.onClick.RemoveListener(RequestBack);
        }

        private void SelectTab0() => SelectTab(TabUpgrades);
        private void SelectTab1() => SelectTab(TabCards);
        private void SelectTab2() => SelectTab(TabRunes);
        private void SelectTab3() => SelectTab(TabBounties);

        private void SelectTab(int tab)
        {
            if (tab < TabUpgrades || tab > TabBounties) return;
            _activeTab = tab;
            MenuEvents.RaiseUiAudio(UiAudioEventType.Focus);
            Refresh();
            RetroFPS.Tutorial.TutorialEvents.RaiseAltarTabChanged(_activeTab);
        }

        private void ClickRow0() => HandleRowClick(0);
        private void ClickRow1() => HandleRowClick(1);
        private void ClickRow2() => HandleRowClick(2);
        private void ClickRow3() => HandleRowClick(3);
        private void ClickRow4() => HandleRowClick(4);
        private void ClickRow5() => HandleRowClick(5);

        private void HandleRowClick(int index)
        {
            if (index < 0 || index >= MaxRows) return;

            bool success = false;
            switch (_activeTab)
            {
                case TabUpgrades:
                    if (index < MetaUpgradeIds.Count)
                        success = MetaRuntime.TryPurchase((MetaUpgradeId)index);
                    break;
                case TabCards:
                    IReadOnlyList<string> cardIds = UnlockableCardCatalog.AllUnlockableCardIds;
                    if (cardIds != null && index < cardIds.Count)
                        success = MetaRuntime.TryPurchaseCardUnlock(cardIds[index]);
                    break;
                case TabRunes:
                    IReadOnlyList<WeaponRuneId> runes = WeaponRuneCatalog.AllUnlockableRunes;
                    if (runes != null && index < runes.Count)
                    {
                        WeaponRuneId rune = runes[index];
                        MetaProfileData profile = MetaRuntime.Profile;
                        if (!profile.IsRuneUnlocked(rune))
                        {
                            success = MetaRuntime.TryPurchaseRune(rune);
                        }
                        else
                        {
                            int slot = WeaponRuneCatalog.GetWeaponSlotIndex(rune);
                            WeaponRuneId target = profile.IsRuneEquipped(rune) ? WeaponRuneId.None : rune;
                            success = MetaRuntime.TryEquipRune(slot, target);
                        }
                    }
                    break;
            }

            if (success)
            {
                MenuEvents.RaiseUiAudio(UiAudioEventType.Confirm);
                Refresh();
            }
            else
            {
                MenuEvents.RaiseUiAudio(UiAudioEventType.Error);
            }
        }

        private void RequestBack() => OnBackRequested?.Invoke();

        private void HandleProfileChanged()
        {
            if (isOpen) Refresh();
        }

        private void HandleSettingsChanged(GameSettingsData data)
        {
            if (isOpen) Refresh();
        }
    }
}
