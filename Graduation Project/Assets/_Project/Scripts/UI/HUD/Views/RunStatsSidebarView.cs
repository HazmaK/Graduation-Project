using System.Text;
using RetroFPS.Meta;
using RetroFPS.Pause;
using RetroFPS.Run;
using RetroFPS.Run.Cards;
using RetroFPS.Settings;
using RetroFPS.Stats;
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

        private static readonly Color NeutralColor = new Color(0.91f, 0.87f, 0.78f, 1f);
        private static readonly Color BuffColor = new Color(0.45f, 0.90f, 0.58f, 1f);
        private static readonly Color CurseColor = new Color(0.96f, 0.36f, 0.36f, 1f);
        private static readonly Color SetInactiveColor = new Color(0.62f, 0.60f, 0.56f, 1f);
        private static readonly Color SetTier2Color = new Color(0.62f, 0.90f, 1f, 1f);
        private static readonly Color SetTier3Color = new Color(1f, 0.82f, 0.30f, 1f);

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

        private readonly StringBuilder _sb = new StringBuilder(24);
        private StatSheet _boundSheet;
        private CardInventory _boundInventory;
        private bool _subscribed;
        private bool _lastPaused;

        /// <summary>Ensures hidden initial state unless a supported modal or pause menu is already open.</summary>
        public void Initialize()
        {
            Subscribe();
            RebindRun(RunEvents.CurrentRun);
            _lastPaused = GamePause.IsPaused;
            UpdateVisibilityAndRefresh();
        }

        private void OnEnable()
        {
            Subscribe();
            RebindRun(RunEvents.CurrentRun);
            _lastPaused = GamePause.IsPaused;
            UpdateVisibilityAndRefresh();
        }

        private void Update()
        {
            bool paused = GamePause.IsPaused;
            if (paused == _lastPaused) return;
            _lastPaused = paused;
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
            RunEvents.OnAltarModalOpened -= UpdateVisibilityAndRefresh;
            RunEvents.OnAltarModalClosed -= UpdateVisibilityAndRefresh;
            RunEvents.OnPurifyShrineOpened -= UpdateVisibilityAndRefresh;
            RunEvents.OnPurifyShrineClosed -= UpdateVisibilityAndRefresh;
            RunEvents.OnRunChanged -= HandleRunChanged;
            RunEvents.OnTrueDeath -= UpdateVisibilityAndRefresh;
            MetaRuntime.OnProfileChanged -= HandleLiveDataChanged;
            GameSettings.Changed -= HandleSettingsChanged;
        }

        private void HandleOfferOpened(CardOffer _) => UpdateVisibilityAndRefresh();
        private void HandleOfferResolved(CurseBlessingDefinition _) => UpdateVisibilityAndRefresh();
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
                && (RunEvents.IsCardOfferOpen || RunEvents.IsAltarModalOpen || RunEvents.IsPurifyShrineOpen || GamePause.IsPaused);

            if (panelRoot != null && panelRoot.activeSelf != shouldShow)
                panelRoot.SetActive(shouldShow);

            if (shouldShow)
                Refresh();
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

                _sb.Clear();
                _sb.Append(rounded);
                if (spec.IsPercent) _sb.Append('%');
                valueText.SetText(_sb);

                if (rounded == baseRounded)
                    valueText.color = NeutralColor;
                else
                {
                    bool improved = spec.LowerIsBetter ? rounded < baseRounded : rounded > baseRounded;
                    valueText.color = improved ? BuffColor : CurseColor;
                }
            }

            int setRows = setCountTexts != null ? Mathf.Min(CardSetBonusCatalog.Count, setCountTexts.Length) : 0;
            for (int i = 0; i < setRows; i++)
            {
                CardArchetype archetype = (CardArchetype)i;
                int count = cards != null ? cards.GetArchetypeCount(archetype) : 0;
                int tier = cards != null ? cards.GetActiveSetTier(archetype) : 0;

                if (setNameTexts != null && i < setNameTexts.Length && setNameTexts[i] != null)
                {
                    if (strings != null) setNameTexts[i].text = strings.Get(CardSetBonusCatalog.GetNameKey(archetype), language);
                    setNameTexts[i].color = count > 0 ? CardSetBonusCatalog.GetColor(archetype) : SetInactiveColor;
                }

                TMP_Text countText = setCountTexts[i];
                if (countText == null) continue;
                _sb.Clear();
                _sb.Append(count > 3 ? 3 : count);
                _sb.Append("/3");
                countText.SetText(_sb);
                countText.color = tier >= 3 ? SetTier3Color : (tier == 2 ? SetTier2Color : SetInactiveColor);
            }
        }
    }
}
