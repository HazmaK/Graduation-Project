using System.Text;
using RetroFPS.Meta;
using RetroFPS.Pause;
using RetroFPS.Run;
using RetroFPS.Run.Cards;
using RetroFPS.Settings;
using RetroFPS.Stats;
using RetroFPS.Tutorial;
using RetroFPS.UI.Menu;
using TMPro;
using UnityEngine;

namespace RetroFPS.UI.HUD
{
    /// <summary>
    /// Event-driven, zero-GC right-hand live stats and archetype set sidebar shown while
    /// Card Offer, Kefaret Altar, or Purification Shrine modals are open.
    /// </summary>
    public sealed class RunStatsSidebarView : MonoBehaviour
    {
        /// <summary>Number of displayed live stat rows.</summary>
        public const int StatRowCount = 12;

        private static readonly Color NeutralColor = new Color(0.98f, 0.94f, 0.85f, 1f);
        private static readonly Color BuffColor = new Color(0.42f, 0.94f, 0.58f, 1f);
        private static readonly Color CurseColor = new Color(1.00f, 0.44f, 0.47f, 1f);
        private static readonly Color IconBuffColor = new Color(0.70f, 0.98f, 0.78f, 1f);
        private static readonly Color IconCurseColor = new Color(1.00f, 0.62f, 0.64f, 1f);
        private static readonly Color SetInactiveColor = new Color(0.78f, 0.74f, 0.67f, 1f);
        private static readonly Color SetTier2Color = new Color(0.55f, 0.90f, 1.00f, 1f);
        private static readonly Color SetTier3Color = new Color(1.00f, 0.84f, 0.34f, 1f);

        private readonly struct StatRowSpec
        {
            public readonly StatId Stat;
            public readonly string Key;
            public readonly float Baseline;
            public readonly bool IsPercent;
            public readonly bool LowerIsBetter;

            public StatRowSpec(StatId stat, string key, float baseline, bool isPercent, bool lowerIsBetter)
            {
                Stat = stat;
                Key = key;
                Baseline = baseline;
                IsPercent = isPercent;
                LowerIsBetter = lowerIsBetter;
            }
        }

        private static readonly StatRowSpec[] Specs =
        {
            new StatRowSpec(StatId.MaxHealth, "hud.stats.max_health", 100f, false, false),
            new StatRowSpec(StatId.OverhealCap, "hud.stats.overheal", 125f, false, false),
            new StatRowSpec(StatId.MaxEnergy, "hud.stats.max_will", 3f, false, false),
            new StatRowSpec(StatId.DamageDealt, "hud.stats.damage", 100f, true, false),
            new StatRowSpec(StatId.MeleeDamage, "hud.stats.melee", 100f, true, false),
            new StatRowSpec(StatId.FireRate, "hud.stats.fire_rate", 100f, true, false),
            new StatRowSpec(StatId.MoveSpeed, "hud.stats.move_speed", 100f, true, false),
            new StatRowSpec(StatId.DashRechargeTime, "hud.stats.will_recharge", 100f, true, true),
            new StatRowSpec(StatId.DamageTaken, "hud.stats.damage_taken", 100f, true, true),
            new StatRowSpec(StatId.HealReceived, "hud.stats.healing", 100f, true, false),
            new StatRowSpec(StatId.AmmoPickupAmount, "hud.stats.ammo_drop", 100f, true, false),
            new StatRowSpec(StatId.OrbDropChance, "hud.stats.orb_drop", 100f, true, false)
        };

        [SerializeField] private GameObject panelRoot;
        [SerializeField] private TMP_Text headerText;
        [SerializeField] private TMP_Text setsHeaderText;
        [SerializeField] private TMP_Text[] statNameTexts;
        [SerializeField] private TMP_Text[] statValueTexts;
        [SerializeField] private TMP_Text[] setNameTexts;
        [SerializeField] private TMP_Text[] setCountTexts;
        [SerializeField] private StringTable strings;
        [SerializeField] private HudTheme theme;
        [SerializeField] private UnityEngine.UI.Image[] statIcons;
        [SerializeField] private UnityEngine.UI.Image[] setGems;

        private const int PreviewCardSourceId = 9999;
        private const string BuffArrowRichTag = " <color=#5CE68A>\u2192 ";
        private const string CurseArrowRichTag = " <color=#FF6B78>\u2192 ";
        private const string RichCloseTag = "</color>";

        private readonly StringBuilder _sb = new StringBuilder(48);
        private readonly StatSheet _previewSheet = new StatSheet();
        private readonly int[] _previewArchetypeCounts = new int[CardSetBonusCatalog.Count];
        private StatSheet _boundSheet;
        private CardInventory _boundInventory;
        private CurseBlessingDefinition _previewCard;
        private bool _subscribed;
        private bool _lastPaused;
        private bool _lastGuideOpen;
        private bool _lastCodexOpen;

        /// <summary>Ensures hidden initial state unless a supported modal or pause menu is already open.</summary>
        public void Initialize()
        {
            Subscribe();
            ApplySkinIcons();
            RebindRun(RunEvents.CurrentRun);
            _lastPaused = GamePause.IsPaused;
            _lastGuideOpen = TutorialEvents.IsControlsGuideOpen;
            _lastCodexOpen = CardCodexView.IsAnyOpen;
            UpdateVisibilityAndRefresh();
        }

        private void OnEnable()
        {
            Subscribe();
            ApplySkinIcons();
            RebindRun(RunEvents.CurrentRun);
            _lastPaused = GamePause.IsPaused;
            _lastGuideOpen = TutorialEvents.IsControlsGuideOpen;
            _lastCodexOpen = CardCodexView.IsAnyOpen;
            UpdateVisibilityAndRefresh();
        }

        private void Update()
        {
            bool paused = GamePause.IsPaused;
            bool guideOpen = TutorialEvents.IsControlsGuideOpen;
            bool codexOpen = CardCodexView.IsAnyOpen;
            if (paused == _lastPaused && guideOpen == _lastGuideOpen && codexOpen == _lastCodexOpen) return;
            _lastPaused = paused;
            _lastGuideOpen = guideOpen;
            _lastCodexOpen = codexOpen;
            UpdateVisibilityAndRefresh();
        }

        private void OnDisable()
        {
            Unsubscribe();
            RebindRun(null);
            if (panelRoot != null) panelRoot.SetActive(false);
        }

        private void OnDestroy()
        {
            Unsubscribe();
            RebindRun(null);
        }

        private void Subscribe()
        {
            if (_subscribed) return;
            _subscribed = true;
            RunEvents.OnCardOfferOpened += HandleOfferOpened;
            RunEvents.OnCardOfferResolved += HandleOfferResolved;
            CardOfferView.OnPreviewCardChanged += HandlePreviewCardChanged;
            RunEvents.OnAltarModalOpened += UpdateVisibilityAndRefresh;
            RunEvents.OnAltarModalClosed += UpdateVisibilityAndRefresh;
            RunEvents.OnPurifyShrineOpened += UpdateVisibilityAndRefresh;
            RunEvents.OnPurifyShrineClosed += UpdateVisibilityAndRefresh;
            RunEvents.OnRunChanged += HandleRunChanged;
            RunEvents.OnTrueDeath += UpdateVisibilityAndRefresh;
            MetaRuntime.OnProfileChanged += HandleLiveDataChanged;
            GameSettings.Changed += HandleSettingsChanged;
        }

        private void Unsubscribe()
        {
            if (!_subscribed) return;
            _subscribed = false;
            RunEvents.OnCardOfferOpened -= HandleOfferOpened;
            RunEvents.OnCardOfferResolved -= HandleOfferResolved;
            CardOfferView.OnPreviewCardChanged -= HandlePreviewCardChanged;
            RunEvents.OnAltarModalOpened -= UpdateVisibilityAndRefresh;
            RunEvents.OnAltarModalClosed -= UpdateVisibilityAndRefresh;
            RunEvents.OnPurifyShrineOpened -= UpdateVisibilityAndRefresh;
            RunEvents.OnPurifyShrineClosed -= UpdateVisibilityAndRefresh;
            RunEvents.OnRunChanged -= HandleRunChanged;
            RunEvents.OnTrueDeath -= UpdateVisibilityAndRefresh;
            MetaRuntime.OnProfileChanged -= HandleLiveDataChanged;
            GameSettings.Changed -= HandleSettingsChanged;
        }

        private void HandleOfferOpened(CardOffer _)
        {
            _previewCard = CardOfferView.CurrentPreviewCard;
            UpdateVisibilityAndRefresh();
        }
        private void HandleOfferResolved(CurseBlessingDefinition _)
        {
            _previewCard = null;
            UpdateVisibilityAndRefresh();
        }
        private void HandlePreviewCardChanged(CurseBlessingDefinition card)
        {
            _previewCard = card;
            if (panelRoot != null && panelRoot.activeSelf)
                Refresh();
        }
        private void HandleSettingsChanged(GameSettingsData _) => HandleLiveDataChanged();

        private void HandleRunChanged(RunState run)
        {
            RebindRun(run);
            UpdateVisibilityAndRefresh();
        }

        private void RebindRun(RunState run)
        {
            StatSheet nextSheet = run?.Stats;
            if (!ReferenceEquals(_boundSheet, nextSheet))
            {
                if (_boundSheet != null) _boundSheet.OnChanged -= HandleLiveDataChanged;
                _boundSheet = nextSheet;
                if (_boundSheet != null) _boundSheet.OnChanged += HandleLiveDataChanged;
            }

            CardInventory nextInv = run?.Cards;
            if (!ReferenceEquals(_boundInventory, nextInv))
            {
                if (_boundInventory != null) _boundInventory.OnInventoryChanged -= HandleLiveDataChanged;
                _boundInventory = nextInv;
                if (_boundInventory != null) _boundInventory.OnInventoryChanged += HandleLiveDataChanged;
            }
        }

        private void HandleLiveDataChanged()
        {
            if (panelRoot != null && panelRoot.activeSelf)
                Refresh();
        }

        private void UpdateVisibilityAndRefresh()
        {
            RunState run = RunEvents.CurrentRun;
            bool shouldShow = run != null
                && run.Phase != RunPhase.TrueDeath
                && !RunEvents.IsFloorSummaryOpen
                && !TutorialEvents.IsControlsGuideOpen
                && !CardCodexView.IsAnyOpen
                && (RunEvents.IsCardOfferOpen || RunEvents.IsAltarModalOpen || RunEvents.IsPurifyShrineOpen || GamePause.IsPaused);

            if (panelRoot != null && panelRoot.activeSelf != shouldShow)
                panelRoot.SetActive(shouldShow);

            if (shouldShow)
            {
                _previewCard = RunEvents.IsCardOfferOpen ? CardOfferView.CurrentPreviewCard : null;
                Refresh();
            }
        }

        private void ApplySkinIcons()
        {
            UiSkinCatalog skin = theme != null ? theme.Skin : null;
            if (skin == null) return;

            if (setGems != null)
            {
                int gemCount = Mathf.Min(CardSetBonusCatalog.Count, setGems.Length);
                for (int i = 0; i < gemCount; i++)
                {
                    if (setGems[i] == null) continue;
                    Sprite gem = skin.GetArchetypeGem(i);
                    setGems[i].sprite = gem;
                    setGems[i].enabled = gem != null;
                    setGems[i].color = Color.white;
                }
            }

            if (statIcons != null)
            {
                int iconCount = Mathf.Min(StatRowCount, statIcons.Length);
                for (int i = 0; i < iconCount; i++)
                {
                    if (statIcons[i] == null) continue;
                    Sprite icon = skin.GetSkillIcon(0, i);
                    statIcons[i].sprite = icon;
                    statIcons[i].enabled = icon != null;
                    statIcons[i].color = Color.white;
                }
            }
        }

        /// <summary>Rebuilds all displayed stat values and archetype set progress without heap allocations.</summary>
        public void Refresh()
        {
            RunState run = RunEvents.CurrentRun;
            StatSheet stats = run?.Stats;
            CardInventory cards = run?.Cards;
            LanguageSetting language = GameSettings.Current.Language;

            if (headerText != null && strings != null)
                headerText.text = strings.Get("hud.stats.title", language);
            if (setsHeaderText != null && strings != null)
                setsHeaderText.text = strings.Get("hud.stats.sets_title", language);

            CurseBlessingDefinition preview = RunEvents.IsCardOfferOpen ? _previewCard : null;
            bool hasPreview = PreparePreviewSheet(stats, cards, preview);

            int statRows = statValueTexts != null ? Mathf.Min(Specs.Length, statValueTexts.Length) : 0;
            for (int i = 0; i < statRows; i++)
            {
                StatRowSpec spec = Specs[i];
                if (statNameTexts != null && i < statNameTexts.Length && statNameTexts[i] != null && strings != null)
                    statNameTexts[i].text = strings.Get(spec.Key, language);

                TMP_Text valueText = statValueTexts[i];
                if (valueText == null) continue;

                float value = stats != null ? stats.Evaluate(spec.Stat, spec.Baseline) : spec.Baseline;
                int rounded = Mathf.RoundToInt(value);
                int baseRounded = Mathf.RoundToInt(spec.Baseline);

                int projectedRounded = rounded;
                if (hasPreview)
                {
                    float projected = _previewSheet.Evaluate(spec.Stat, spec.Baseline);
                    projectedRounded = Mathf.RoundToInt(projected);
                }

                _sb.Clear();
                _sb.Append(rounded);
                if (spec.IsPercent) _sb.Append('%');

                Color iconColor;
                if (hasPreview && projectedRounded != rounded)
                {
                    bool previewImproved = spec.LowerIsBetter ? projectedRounded < rounded : projectedRounded > rounded;
                    _sb.Append(previewImproved ? BuffArrowRichTag : CurseArrowRichTag);
                    _sb.Append(projectedRounded);
                    if (spec.IsPercent) _sb.Append('%');
                    _sb.Append(RichCloseTag);
                    valueText.color = NeutralColor;
                    iconColor = previewImproved ? IconBuffColor : IconCurseColor;
                }
                else if (rounded == baseRounded)
                {
                    valueText.color = NeutralColor;
                    iconColor = Color.white;
                }
                else
                {
                    bool improved = spec.LowerIsBetter ? rounded < baseRounded : rounded > baseRounded;
                    valueText.color = improved ? BuffColor : CurseColor;
                    iconColor = improved ? IconBuffColor : IconCurseColor;
                }

                valueText.SetText(_sb);
                if (statIcons != null && i < statIcons.Length && statIcons[i] != null)
                    statIcons[i].color = iconColor;
            }

            int setRows = setCountTexts != null ? Mathf.Min(CardSetBonusCatalog.Count, setCountTexts.Length) : 0;
            for (int i = 0; i < setRows; i++)
            {
                CardArchetype archetype = (CardArchetype)i;
                int count = cards != null ? cards.GetArchetypeCount(archetype) : 0;
                int tier = cards != null ? cards.GetActiveSetTier(archetype) : 0;
                bool previewAddsSet = hasPreview && preview.Archetype == archetype && count < 3;

                if (setNameTexts != null && i < setNameTexts.Length && setNameTexts[i] != null)
                {
                    if (strings != null) setNameTexts[i].text = strings.Get(CardSetBonusCatalog.GetNameKey(archetype), language);
                    Color baseColor = CardSetBonusCatalog.GetColor(archetype);
                    Color brightColor = new Color(
                        Mathf.Lerp(baseColor.r, 1f, 0.35f),
                        Mathf.Lerp(baseColor.g, 1f, 0.35f),
                        Mathf.Lerp(baseColor.b, 1f, 0.35f),
                        1f);
                    setNameTexts[i].color = (count > 0 || previewAddsSet) ? brightColor : SetInactiveColor;
                }

                TMP_Text countText = setCountTexts[i];
                if (countText == null) continue;
                _sb.Clear();
                int clampedCount = count > 3 ? 3 : count;
                _sb.Append(clampedCount);
                _sb.Append("/3");
                if (previewAddsSet)
                {
                    _sb.Append(BuffArrowRichTag);
                    _sb.Append(clampedCount + 1);
                    _sb.Append("/3");
                    _sb.Append(RichCloseTag);
                    countText.color = NeutralColor;
                }
                else
                {
                    countText.color = tier >= 3 ? SetTier3Color : (tier == 2 ? SetTier2Color : SetInactiveColor);
                }
                countText.SetText(_sb);
            }
        }

        private bool PreparePreviewSheet(StatSheet liveStats, CardInventory cards, CurseBlessingDefinition preview)
        {
            if (preview == null) return false;
            _previewSheet.Clear();
            if (liveStats != null) liveStats.CopyTo(_previewSheet);

            int modCount = preview.ModifierCount;
            for (int i = 0; i < modCount; i++)
            {
                StatModifier modifier = preview.GetModifier(i);
                _previewSheet.Add(PreviewCardSourceId, in modifier);
            }

            if (cards != null)
            {
                for (int i = 0; i < _previewArchetypeCounts.Length; i++)
                    _previewArchetypeCounts[i] = cards.GetArchetypeCount((CardArchetype)i);
                int arch = (int)preview.Archetype;
                if ((uint)arch < (uint)_previewArchetypeCounts.Length)
                    _previewArchetypeCounts[arch]++;
                CardSetBonusCatalog.ApplySetBonuses(_previewSheet, _previewArchetypeCounts);
            }
            return true;
        }
    }
}
