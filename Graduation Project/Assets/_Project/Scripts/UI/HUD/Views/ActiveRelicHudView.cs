using System.Text;
using RetroFPS.Pause;
using RetroFPS.Presentation;
using RetroFPS.Relics;
using RetroFPS.Run;
using RetroFPS.Settings;
using RetroFPS.UI.Menu;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RetroFPS.UI.HUD
{
    /// <summary>
    /// Zero-GC HUD view for the equipped Active Relic, Bone Key count badge, and world interaction prompt.
    /// </summary>
    public sealed class ActiveRelicHudView : MonoBehaviour
    {
        private const int PrewarmedKeyCount = 17;
        private const float UseFlashDurationSeconds = 0.22f;

        [SerializeField] private HudConfig config;
        [SerializeField] private HudTheme theme;
        [SerializeField] private StringTable strings;
        [SerializeField] private GameObject relicPlateRoot;
        [SerializeField] private Image accentStrip;
        [SerializeField] private TMP_Text relicNameText;
        [SerializeField] private Image chargeFill;
        [SerializeField] private TMP_Text chargeText;
        [SerializeField] private GameObject keyBadgeRoot;
        [SerializeField] private Image keyIcon;
        [SerializeField] private TMP_Text keyLabelText;
        [SerializeField] private GameObject worldPromptRoot;
        [SerializeField] private TMP_Text worldPromptLabel;

        private readonly char[] _charBuffer = new char[64];
        private readonly StringBuilder _promptBuilder = new StringBuilder(128);
        private readonly string[] _keyStrings = new string[PrewarmedKeyCount];

        private ActiveRelicId _relicId = ActiveRelicId.None;
        private int _charge;
        private int _maxCharge;
        private int _boneKeys;
        private bool _promptVisible;
        private string _promptKey;
        private string _subjectKey;

        private string _readyText;
        private string _keyPrefix;
        private LanguageSetting _language;
        private bool _languageInitialized;
        private bool _subscribed;
        private bool _reduceMotion;
        private float _useFlashUntil;

        /// <summary>Initializes cached localized strings and establishes default hidden state.</summary>
        public void Initialize()
        {
            RefreshLanguage(GameSettings.Current.Language);
            HudText.Prewarm(relicNameText);
            HudText.Prewarm(chargeText, _readyText);
            HudText.Prewarm(keyLabelText);
            HudText.Prewarm(worldPromptLabel);
            ApplyRelicState();
            ApplyKeyState();
            ApplyPromptState();
        }

        private void Awake() => Initialize();

        private void OnEnable()
        {
            Subscribe();
            RunState run = RunEvents.CurrentRun;
            if (run != null)
            {
                _relicId = run.ActiveRelic.Equipped;
                _charge = run.ActiveRelic.Charge;
                _maxCharge = run.ActiveRelic.MaxCharge;
                _boneKeys = run.BoneKeys;
            }
            RefreshLanguage(GameSettings.Current.Language);
            ApplyRelicState();
            ApplyKeyState();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void OnDestroy()
        {
            Unsubscribe();
        }

        /// <summary>Refreshes cached localized strings and updates visible labels without restarting animations.</summary>
        public void RefreshLanguage(LanguageSetting language)
        {
            if (_languageInitialized && _language == language) return;
            _language = language;
            _languageInitialized = true;

            if (strings != null)
            {
                _readyText = strings.Get("hud.relic.ready", language);
                _keyPrefix = strings.Get("hud.relic.key_label", language);
            }
            else
            {
                _readyText = "[F] READY";
                _keyPrefix = "KEYS";
            }

            for (int i = 0; i < PrewarmedKeyCount; i++)
                _keyStrings[i] = _keyPrefix + ": " + HudNumberCache.GetInteger(i);

            ApplyRelicState();
            ApplyKeyState();
            ApplyPromptState();
        }

        /// <summary>Applies the reduced-motion accessibility setting.</summary>
        public void SetReduceMotion(bool value)
        {
            _reduceMotion = value;
            if (value && _useFlashUntil > 0f)
            {
                _useFlashUntil = 0f;
                ApplyChargeFillColor();
            }
        }

        private void Update()
        {
            if (_useFlashUntil > 0f && GamePause.UnscaledTime >= _useFlashUntil)
            {
                _useFlashUntil = 0f;
                ApplyChargeFillColor();
            }
        }

        private void Subscribe()
        {
            if (_subscribed) return;
            _subscribed = true;
            RunEvents.OnActiveRelicChanged += HandleActiveRelicChanged;
            RunEvents.OnActiveRelicUsed += HandleActiveRelicUsed;
            RunEvents.OnBoneKeysChanged += HandleBoneKeysChanged;
            RunEvents.OnWorldPromptChanged += HandleWorldPromptChanged;
            RunEvents.OnRunChanged += HandleRunChanged;
            GameSettings.Changed += HandleSettingsChanged;
        }

        private void Unsubscribe()
        {
            if (!_subscribed) return;
            _subscribed = false;
            RunEvents.OnActiveRelicChanged -= HandleActiveRelicChanged;
            RunEvents.OnActiveRelicUsed -= HandleActiveRelicUsed;
            RunEvents.OnBoneKeysChanged -= HandleBoneKeysChanged;
            RunEvents.OnWorldPromptChanged -= HandleWorldPromptChanged;
            RunEvents.OnRunChanged -= HandleRunChanged;
            GameSettings.Changed -= HandleSettingsChanged;
        }

        private void HandleRunChanged(RunState run)
        {
            _relicId = ActiveRelicId.None;
            _charge = 0;
            _maxCharge = 0;
            _boneKeys = 0;
            _promptVisible = false;
            _promptKey = null;
            _subjectKey = null;
            _useFlashUntil = 0f;
            ApplyRelicState();
            ApplyKeyState();
            ApplyPromptState();
        }

        private void HandleSettingsChanged(GameSettingsData settings)
        {
            RefreshLanguage(settings.Language);
            if (settings.ReduceMotion != _reduceMotion)
                SetReduceMotion(settings.ReduceMotion);
        }

        private void HandleActiveRelicChanged(ActiveRelicId id, int currentCharge, int maxCharge)
        {
            _relicId = id;
            _charge = currentCharge;
            _maxCharge = maxCharge;
            ApplyRelicState();
        }

        private void HandleActiveRelicUsed(ActiveRelicId id)
        {
            if (_reduceMotion || _relicId == ActiveRelicId.None || id != _relicId) return;
            _useFlashUntil = GamePause.UnscaledTime + UseFlashDurationSeconds;
            ApplyChargeFillColor();
        }

        private void HandleBoneKeysChanged(int count)
        {
            _boneKeys = count;
            ApplyKeyState();
        }

        private void HandleWorldPromptChanged(bool visible, string promptKey, string subjectKeyOrEmpty)
        {
            _promptVisible = visible;
            _promptKey = promptKey;
            _subjectKey = subjectKeyOrEmpty;
            ApplyPromptState();
        }

        private void ApplyRelicState()
        {
            bool hasRelic = _relicId != ActiveRelicId.None;
            if (relicPlateRoot != null && relicPlateRoot.activeSelf != hasRelic)
                relicPlateRoot.SetActive(hasRelic);
            if (!hasRelic) return;

            ActiveRelicSpec spec = ActiveRelicCatalog.Get(_relicId);
            int max = _maxCharge > 0 ? _maxCharge : spec.MaxCharge;
            int clamped = max > 0 ? Mathf.Clamp(_charge, 0, max) : 0;

            if (accentStrip != null)
                accentStrip.color = spec.AccentColor;

            if (relicNameText != null)
                relicNameText.text = strings != null && !string.IsNullOrEmpty(spec.NameKey)
                    ? strings.Get(spec.NameKey, _language)
                    : string.Empty;

            if (chargeFill != null)
            {
                chargeFill.fillAmount = max > 0 ? (float)clamped / max : 0f;
                ApplyChargeFillColor();
            }

            if (chargeText != null)
            {
                if (max > 0 && clamped >= max)
                {
                    chargeText.text = _readyText;
                    if (theme != null && theme.MenuTheme != null)
                        chargeText.color = theme.MenuTheme.Focus;
                }
                else
                {
                    HudText.Template(chargeText, "{0}/{1}", clamped, max, _charBuffer);
                    if (theme != null && theme.MenuTheme != null)
                        chargeText.color = theme.MenuTheme.Text;
                }
            }
        }

        private void ApplyChargeFillColor()
        {
            if (chargeFill == null) return;
            if (_useFlashUntil > GamePause.UnscaledTime && theme != null && theme.MenuTheme != null)
            {
                chargeFill.color = theme.MenuTheme.Focus;
                return;
            }
            if (_relicId != ActiveRelicId.None)
            {
                ActiveRelicSpec spec = ActiveRelicCatalog.Get(_relicId);
                int max = _maxCharge > 0 ? _maxCharge : spec.MaxCharge;
                if (max > 0 && _charge >= max && theme != null && theme.MenuTheme != null)
                    chargeFill.color = theme.MenuTheme.Focus;
                else
                    chargeFill.color = spec.AccentColor;
            }
        }

        private void ApplyKeyState()
        {
            bool show = _boneKeys > 0;
            if (keyBadgeRoot != null && keyBadgeRoot.activeSelf != show)
                keyBadgeRoot.SetActive(show);
            if (!show || keyLabelText == null) return;

            if ((uint)_boneKeys < PrewarmedKeyCount)
            {
                keyLabelText.text = _keyStrings[_boneKeys];
                return;
            }

            int pos = 0;
            if (!string.IsNullOrEmpty(_keyPrefix))
            {
                int copyLen = Mathf.Min(_keyPrefix.Length, _charBuffer.Length - 16);
                for (int i = 0; i < copyLen; i++)
                    _charBuffer[pos++] = _keyPrefix[i];
            }
            if (pos + 2 < _charBuffer.Length)
            {
                _charBuffer[pos++] = ':';
                _charBuffer[pos++] = ' ';
            }
            pos += HudNumberCache.WriteInteger(_boneKeys, _charBuffer, pos);
            keyLabelText.SetCharArray(_charBuffer, 0, pos);
        }

        private void ApplyPromptState()
        {
            bool show = _promptVisible && !string.IsNullOrEmpty(_promptKey);
            if (worldPromptRoot != null && worldPromptRoot.activeSelf != show)
                worldPromptRoot.SetActive(show);
            if (!show || worldPromptLabel == null) return;

            if (strings == null)
            {
                worldPromptLabel.text = _promptKey;
                return;
            }

            string template = strings.Get(_promptKey, _language);
            if (string.IsNullOrEmpty(_subjectKey))
            {
                worldPromptLabel.text = template;
                return;
            }

            string subject = strings.Get(_subjectKey, _language);
            _promptBuilder.Clear();
            int tokenIndex = template.IndexOf("{0}", System.StringComparison.Ordinal);
            if (tokenIndex < 0)
            {
                _promptBuilder.Append(template);
            }
            else
            {
                _promptBuilder.Append(template, 0, tokenIndex);
                _promptBuilder.Append(subject);
                int tailStart = tokenIndex + 3;
                if (tailStart < template.Length)
                    _promptBuilder.Append(template, tailStart, template.Length - tailStart);
            }
            worldPromptLabel.SetText(_promptBuilder);
        }
    }
}
