using System;
using RetroFPS.Combat;
using RetroFPS.Settings;
using RetroFPS.Tutorial;
using RetroFPS.UI.Menu;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RetroFPS.UI.HUD
{
    /// <summary>Zero-GC gothic HUD plate presenting discovery hint toasts and active tutorial station prompts.</summary>
    [DisallowMultipleComponent]
    public sealed class TutorialHintToastView : MonoBehaviour
    {
        private const int QueueCapacity = 8;
        private const float ToastFadeIn = 0.22f;
        private const float ToastHold = 4.40f;
        private const float ToastFadeOut = 0.38f;
        private const float StationFadeIn = 0.18f;
        private const float StationFadeOut = 0.28f;
        private const float CompletionFlashDuration = 0.65f;

        private static readonly Color DefaultGoldColor = new Color(1f, 0.80f, 0.30f, 1f);
        private static readonly Color CompletedEmeraldGoldColor = new Color(0.36f, 0.96f, 0.58f, 1f);

        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private Image plateImage;
        [SerializeField] private Image accentImage;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text bodyText;
        [SerializeField] private StringTable strings;
        [SerializeField] private HudTheme theme;

        private readonly TutorialHintId[] _queue = new TutorialHintId[QueueCapacity];
        private int _queueHead;
        private int _queueCount;

        private bool _showingToast;
        private TutorialHintId _activeToastId;
        private float _toastTimer;

        private bool _stationActive;
        private string _stationTitleKey = string.Empty;
        private string _stationBodyKey = string.Empty;
        private bool _completingStation;
        private float _completionTimer;
        private bool _stationFadingOut;
        private float _stationAlpha;

        private LanguageSetting _cachedLanguage;
        private bool _hasLanguage;
        private bool _subscribed;

        /// <summary>Whether a discovery hint toast is currently displayed.</summary>
        public bool IsShowingToast => _showingToast;
        /// <summary>Whether a tutorial station prompt is currently active or flashing completion.</summary>
        public bool IsShowingStation => _stationActive || _completingStation;
        /// <summary>Current number of queued discovery hints waiting behind the active toast.</summary>
        public int QueuedToastCount => _queueCount;

        /// <summary>Wires serialized UI references from editor builders or tests.</summary>
        public void Configure(CanvasGroup cg, Image plate, Image accent, TMP_Text title, TMP_Text body,
            StringTable table, HudTheme hudTheme)
        {
            canvasGroup = cg;
            plateImage = plate;
            accentImage = accent;
            titleText = title;
            bodyText = body;
            strings = table;
            theme = hudTheme;
        }

        private void Awake()
        {
            SetAlpha(0f);
            if (canvasGroup != null)
            {
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = false;
            }
        }

        private void OnEnable()
        {
            Subscribe();
            _hasLanguage = true;
            _cachedLanguage = GameSettings.Current.Language;
            if (TutorialEvents.IsStationPromptVisible)
            {
                HandleStationPromptChanged(true, TutorialEvents.ActiveStationTitleKey, TutorialEvents.ActiveStationBodyKey);
            }
            else if (!_showingToast && !_completingStation)
            {
                SetAlpha(0f);
            }
        }

        private void OnDisable()
        {
            Unsubscribe();
            ClearAll();
        }

        private void OnDestroy()
        {
            Unsubscribe();
            ClearAll();
        }

        private void Subscribe()
        {
            if (_subscribed) return;
            _subscribed = true;
            TutorialEvents.OnDiscoveryHintRequested += HandleDiscoveryHintRequested;
            TutorialEvents.OnStationPromptChanged += HandleStationPromptChanged;
            TutorialEvents.OnStationCompleted += HandleStationCompleted;
            GameSettings.Changed += HandleSettingsChanged;
        }

        private void Unsubscribe()
        {
            if (!_subscribed) return;
            _subscribed = false;
            TutorialEvents.OnDiscoveryHintRequested -= HandleDiscoveryHintRequested;
            TutorialEvents.OnStationPromptChanged -= HandleStationPromptChanged;
            TutorialEvents.OnStationCompleted -= HandleStationCompleted;
            GameSettings.Changed -= HandleSettingsChanged;
        }

        private void ClearAll()
        {
            _queueHead = 0;
            _queueCount = 0;
            _showingToast = false;
            _toastTimer = 0f;
            _stationActive = false;
            _stationTitleKey = string.Empty;
            _stationBodyKey = string.Empty;
            _completingStation = false;
            _completionTimer = 0f;
            _stationFadingOut = false;
            _stationAlpha = 0f;
            SetAlpha(0f);
        }

        private void HandleDiscoveryHintRequested(TutorialHintId id)
        {
            if (!TutorialHintCatalog.IsValid(id)) return;
            if (_showingToast && _activeToastId == id) return;
            for (int i = 0; i < _queueCount; i++)
            {
                if (_queue[(_queueHead + i) % QueueCapacity] == id) return;
            }
            if (_queueCount >= QueueCapacity) return;

            int tail = (_queueHead + _queueCount) % QueueCapacity;
            _queue[tail] = id;
            _queueCount++;

            if (!_showingToast)
                ShowNextToast();
        }

        private void HandleStationPromptChanged(bool visible, string titleKey, string bodyKey)
        {
            string nextTitle = visible ? (titleKey ?? string.Empty) : string.Empty;
            string nextBody = visible ? (bodyKey ?? string.Empty) : string.Empty;

            if (visible)
            {
                _stationActive = true;
                _stationTitleKey = nextTitle;
                _stationBodyKey = nextBody;
                if (_completingStation) return;
                _completionTimer = 0f;
                _stationFadingOut = false;

                if (!_showingToast)
                {
                    ApplyNormalColors();
                    ApplyLocalizedTexts(_stationTitleKey, _stationBodyKey);
                    if (GameSettings.Current.ReduceMotion)
                    {
                        _stationAlpha = 1f;
                        SetAlpha(1f);
                    }
                }
                return;
            }

            _stationActive = false;
            if (_showingToast || _completingStation) return;

            if (GameSettings.Current.ReduceMotion)
            {
                _stationFadingOut = false;
                _stationAlpha = 0f;
                SetAlpha(0f);
            }
            else if (_stationAlpha > 0f)
            {
                _stationFadingOut = true;
            }
        }

        private void HandleStationCompleted(string titleKey)
        {
            if (string.IsNullOrEmpty(titleKey)) return;
            if (!_stationActive && !string.Equals(titleKey, _stationTitleKey, StringComparison.Ordinal)) return;
            if (!string.Equals(titleKey, _stationTitleKey, StringComparison.Ordinal)) return;

            _completingStation = true;
            _completionTimer = 0f;
            _stationFadingOut = false;
            _stationActive = false;

            if (!_showingToast)
            {
                ApplyCompletedColors();
                _stationAlpha = 1f;
                SetAlpha(1f);
                if (Application.isPlaying && CombatAudio.Instance != null)
                    CombatAudio.Instance.PlayAmmoPickup();
            }
        }

        private void HandleSettingsChanged(GameSettingsData data)
        {
            bool langChanged = !_hasLanguage || _cachedLanguage != data.Language;
            _cachedLanguage = data.Language;
            _hasLanguage = true;

            if (langChanged) RefreshVisibleCopy();

            if (data.ReduceMotion)
            {
                if (_showingToast) SetAlpha(1f);
                else if (_completingStation || _stationActive)
                {
                    _stationAlpha = 1f;
                    SetAlpha(1f);
                }
                else if (_stationFadingOut)
                {
                    _stationFadingOut = false;
                    _stationAlpha = 0f;
                    SetAlpha(0f);
                }
            }
        }

        private void RefreshVisibleCopy()
        {
            if (_showingToast)
            {
                ApplyLocalizedTexts(TutorialHintCatalog.GetTitleKey(_activeToastId),
                    TutorialHintCatalog.GetBodyKey(_activeToastId));
            }
            else if (_stationActive || _completingStation || _stationFadingOut)
            {
                ApplyLocalizedTexts(_stationTitleKey, _stationBodyKey);
            }
        }

        private void ShowNextToast()
        {
            if (_queueCount <= 0)
            {
                _showingToast = false;
                _toastTimer = 0f;
                if (_stationActive)
                {
                    ApplyNormalColors();
                    ApplyLocalizedTexts(_stationTitleKey, _stationBodyKey);
                    _stationFadingOut = false;
                    if (GameSettings.Current.ReduceMotion)
                    {
                        _stationAlpha = 1f;
                        SetAlpha(1f);
                    }
                }
                else if (_completingStation)
                {
                    ApplyCompletedColors();
                    ApplyLocalizedTexts(_stationTitleKey, _stationBodyKey);
                    _stationAlpha = 1f;
                    SetAlpha(1f);
                }
                else
                {
                    _stationAlpha = 0f;
                    _stationFadingOut = false;
                    SetAlpha(0f);
                }
                return;
            }

            _activeToastId = _queue[_queueHead];
            _queueHead = (_queueHead + 1) % QueueCapacity;
            _queueCount--;

            _showingToast = true;
            _toastTimer = 0f;
            ApplyNormalColors();
            ApplyLocalizedTexts(TutorialHintCatalog.GetTitleKey(_activeToastId),
                TutorialHintCatalog.GetBodyKey(_activeToastId));

            SetAlpha(GameSettings.Current.ReduceMotion ? 1f : 0f);
            if (Application.isPlaying && CombatAudio.Instance != null)
                CombatAudio.Instance.PlayAmmoPickup();
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            bool reduceMotion = GameSettings.Current.ReduceMotion;

            if (_showingToast)
            {
                _toastTimer += dt;
                float total = ToastFadeIn + ToastHold + ToastFadeOut;
                if (reduceMotion)
                {
                    SetAlpha(1f);
                }
                else if (_toastTimer < ToastFadeIn)
                {
                    SetAlpha(Mathf.Clamp01(_toastTimer / ToastFadeIn));
                }
                else if (_toastTimer < ToastFadeIn + ToastHold)
                {
                    SetAlpha(1f);
                }
                else
                {
                    SetAlpha(Mathf.Clamp01((total - _toastTimer) / ToastFadeOut));
                }

                if (_toastTimer >= total)
                    ShowNextToast();
                return;
            }

            if (_completingStation)
            {
                _completionTimer += dt;
                if (_completionTimer >= CompletionFlashDuration)
                {
                    _completingStation = false;
                    _completionTimer = 0f;
                    if (_stationActive)
                    {
                        ApplyNormalColors();
                        ApplyLocalizedTexts(_stationTitleKey, _stationBodyKey);
                    }
                    else if (reduceMotion)
                    {
                        _stationAlpha = 0f;
                        SetAlpha(0f);
                    }
                    else
                    {
                        _stationFadingOut = true;
                    }
                }
                return;
            }

            if (_stationActive)
            {
                if (reduceMotion)
                {
                    _stationAlpha = 1f;
                }
                else if (_stationAlpha < 1f)
                {
                    _stationAlpha = Mathf.MoveTowards(_stationAlpha, 1f, dt / StationFadeIn);
                }
                SetAlpha(_stationAlpha);
                return;
            }

            if (_stationFadingOut)
            {
                if (reduceMotion)
                {
                    _stationAlpha = 0f;
                    _stationFadingOut = false;
                }
                else
                {
                    _stationAlpha = Mathf.MoveTowards(_stationAlpha, 0f, dt / StationFadeOut);
                    if (_stationAlpha <= 0f) _stationFadingOut = false;
                }
                SetAlpha(_stationAlpha);
            }
        }

        private void ApplyLocalizedTexts(string titleKey, string bodyKey)
        {
            LanguageSetting language = GameSettings.Current.Language;
            if (titleText != null)
                titleText.text = ResolveText(titleKey, language);
            if (bodyText != null)
                bodyText.text = ResolveText(bodyKey, language);
        }

        private string ResolveText(string key, LanguageSetting language)
        {
            if (string.IsNullOrEmpty(key)) return string.Empty;
            if (strings != null && strings.ContainsKey(key)) return strings.Get(key, language);
            bool tr = language == LanguageSetting.Turkish;
            return key switch
            {
                "hud.hint.altar_tab.0.title" => tr ? "RUH CEVHERİ & YÜKSELTMELER" : "SOUL SHARDS & UPGRADES",
                "hud.hint.altar_tab.0.body" => tr
                    ? "Koşularda düşman ve boss keserek kalıcı Ruh Cevheri kazanırsın (ölsen de silinmez). Burada kalıcı Can, İrade ve Parry güçlendirmeleri aç!"
                    : "Earn permanent Soul Shards from runs & bosses (kept on death). Spend them here for permanent Health, Will & Parry upgrades!",
                "hud.hint.altar_tab.1.title" => tr ? "SUNAK • KADİM KARTLAR" : "ALTAR • UNLOCKABLE CARDS",
                "hud.hint.altar_tab.1.body" => tr
                    ? "Ruh Cevheri ile açtığın bu özel mekanik kartlar, kuledeki kart seçim havuzuna kalıcı olarak eklenir."
                    : "Spend Soul Shards to permanently add these special mechanical cards to your Tower card offer pool.",
                "hud.hint.altar_tab.2.title" => tr ? "SUNAK • SİLAH RÜNLERİ" : "ALTAR • WEAPON RUNES",
                "hud.hint.altar_tab.2.body" => tr
                    ? "Arbalet, Kılıç ve Pompalı'nın yeteneklerini değiştiren rünleri Ruh Cevheri ile aç; her silaha 1 rün kuşanabilirsin."
                    : "Unlock runes with Soul Shards to modify Arbalest, Blade & Shotgun abilities; equip 1 rune per weapon.",
                "hud.hint.altar_tab.3.title" => tr ? "SUNAK • GÖREVLER & RUH KAZANCI" : "ALTAR • BOUNTIES & SHARDS",
                "hud.hint.altar_tab.3.body" => tr
                    ? "Savaş hedeflerini tamamlayarak ekstra Ruh Cevheri kazan; kazandığın cevherleri diğer sekmelerde kalıcı güçlere harca!"
                    : "Complete combat bounties for bonus Soul Shards, then spend them on permanent upgrades in the other tabs!",
                "hud.hint.card_codex.title" => tr ? "KARTLAR & KART DEFTERİ [ESC]" : "CARDS & CARD CODEX [ESC]",
                "hud.hint.card_codex.body" => tr
                    ? "Kartların pasif güç ve 3'lü set bonusu verir. [ESC] → Kart Defteri'ni açıp keşfettiğin kartları incele!"
                    : "Cards grant passive power and 3-card set bonuses. Press [ESC] → Card Codex to inspect your cards!",
                "hud.hint.kefaret_altar.title" => tr ? "KEFARET SUNAĞI [E]" : "PENANCE ALTAR [E]",
                "hud.hint.kefaret_altar.body" => tr
                    ? "Önce önündeki Kefaret Sunağı'na [E] ile bak! Ruh Cevheri ile kalıcı güç açarsın; kapı sunağı inceleyince açılır."
                    : "Inspect the Penance Altar [E] ahead first! Spend Soul Shards for permanent power; the exit opens after checking it.",
                _ => strings != null ? strings.Get(key, language) : key
            };
        }

        private void ApplyNormalColors()
        {
            Color titleColor = theme != null && theme.MenuTheme != null ? theme.MenuTheme.GoldAccent : DefaultGoldColor;
            if (titleText != null) titleText.color = titleColor;
            if (accentImage != null) accentImage.color = titleColor;
        }

        private void ApplyCompletedColors()
        {
            if (titleText != null) titleText.color = CompletedEmeraldGoldColor;
            if (accentImage != null) accentImage.color = CompletedEmeraldGoldColor;
        }

        private void SetAlpha(float alpha)
        {
            if (canvasGroup != null) canvasGroup.alpha = alpha;
        }
    }
}
