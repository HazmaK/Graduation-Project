using System.Globalization;
using RetroFPS.Meta;
using RetroFPS.Settings;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace RetroFPS.UI.Menu
{
    /// <summary>Binds the shared language, audio, display and accessibility rows to live settings.</summary>
    public sealed class SettingsPanelView : MonoBehaviour
    {
        [SerializeField] private StringTable strings;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private UnityEngine.UI.Selectable[] orderedSelectables;
        /// <summary>Shared settings opacity and interaction boundary.</summary>
        public CanvasGroup Group => group;
        /// <summary>Language-first navigation order shared by both hosts.</summary>
        public UnityEngine.UI.Selectable[] OrderedSelectables => orderedSelectables;
        [SerializeField] private MenuSlider[] sliders;
        [SerializeField] private TMP_Text[] percentages;
        [SerializeField] private MenuCycleRow language;
        [SerializeField] private MenuCycleRow difficulty;
        [SerializeField] private MenuCycleRow tutorialHintsRow;
        [SerializeField] private UnityEngine.UI.Button resetHintsButton;
        [SerializeField] private TMP_Text resetHintsLabel;
        [SerializeField] private MenuCycleRow windowMode;
        [SerializeField] private MenuCycleRow resolution;
        [SerializeField] private MenuCycleRow reduceMotion;
        [SerializeField] private MenuCycleRow postProcessing;
        [SerializeField] private MenuSlider brightness;
        [SerializeField] private TMP_Text brightnessValue;
        [SerializeField] private MenuSlider screenEffects;
        [SerializeField] private TMP_Text screenEffectsValue;
        [SerializeField] private MenuTheme theme;
        [SerializeField] private UnityEngine.UI.Button[] tabButtons;
        [SerializeField] private UnityEngine.UI.Image[] tabBackgrounds;
        [SerializeField] private TMP_Text[] tabLabels;
        [SerializeField] private int[] rowTabs;
        [SerializeField] private bool showReduceMotionRow;
        private bool IsReduceMotionVisible => showReduceMotionRow || GameSettings.ReduceMotionFeatureEnabled;
        /// <summary>Currently active settings tab index.</summary>
        public int ActiveTab => activeTab;
        /// <summary>Total number of configured settings tabs.</summary>
        public int TabCount => tabButtons != null ? tabButtons.Length : 0;
        /// <summary>Configured tab buttons array.</summary>
        public UnityEngine.UI.Button[] TabButtons => tabButtons;
        /// <summary>Whether three or more tabs are wired for tabbed settings presentation.</summary>
        public bool HasTabs => tabButtons != null && tabButtons.Length >= 3;
        /// <summary>Master volume row, the audio focus anchor.</summary>
        public UnityEngine.UI.Selectable MasterVolumeRow => sliders[0];
        /// <summary>Window mode row, the display prompt focus anchor.</summary>
        public UnityEngine.UI.Selectable WindowModeRow => windowMode;
        /// <summary>Resolution row, the display prompt focus anchor.</summary>
        public UnityEngine.UI.Selectable ResolutionRow => resolution;
        private ISettingsPanelHost controller;
        private ISettingsService service;
        private ResolutionOption[] resolutions;
        private string[] percentStrings;
        private readonly string[][] localePercent = new string[2][];
        private readonly string[][] localeModes = new string[2][];
        private readonly string[][] localeMotion = new string[2][];
        private readonly string[][] localeBrightness = new string[2][];
        private readonly string[][] localeDifficulty = new string[2][];
        private string[] difficultyStrings;
        private string[] brightnessStrings;
        private string[] resolutionStrings;
        private string[] modeStrings;
        private string[] motionStrings;
        private readonly string[] languageStrings = { "Türkçe", "English" };
        private static readonly int[] DefaultRowTabs = { 0, 0, 1, 1, 1, 1, 0, 2, 2, 2, 2, 2, 2, 0, 0 };
        private static readonly Color DefaultTabActiveColor = new Color32(26, 16, 13, 255);
        private static readonly Color DefaultTabInactiveColor = new Color32(228, 218, 200, 255);
        private readonly UnityEngine.UI.Selectable[] navBuffer = new UnityEngine.UI.Selectable[24];
        private readonly string[] localeResetHints = new string[2];
        private readonly string[] localeResetHintsDone = new string[2];
        private float resetHintsFeedbackRemaining;
        private int activeTab;
        private static readonly DifficultySetting[] DifficultyOrder =
        {
            DifficultySetting.SuperEasy,
            DifficultySetting.Easy,
            DifficultySetting.Normal,
            DifficultySetting.Hard
        };
        private static readonly CultureInfo TurkishCulture = CultureInfo.GetCultureInfo("tr-TR");
        private static readonly CultureInfo EnglishCulture = CultureInfo.GetCultureInfo("en-US");
        private LanguageSetting cachedLanguage;
        private bool hasLanguage;
        private int resolutionCount = -1;

        private void Awake()
        {
            service = GameSettings.Service;
            PrewarmLanguageCaches();
            language.SetOptions(languageStrings);
            RebuildLanguageCache(service.Current.Language);
            RefreshResolutionOptions();
            sliders[0].onValueChanged.AddListener(MasterChanged);
            sliders[1].onValueChanged.AddListener(MusicChanged);
            sliders[2].onValueChanged.AddListener(SfxChanged);
            sliders[3].onValueChanged.AddListener(UiChanged);
            sliders[4].onValueChanged.AddListener(SensitivityChanged);
            language.Changed += LanguageChanged;
            windowMode.Changed += ModeChanged;
            resolution.Changed += ResolutionChanged;
            reduceMotion.Changed += MotionChanged;
            if (postProcessing != null) postProcessing.Changed += PostProcessingChanged;
            if (brightness != null) brightness.onValueChanged.AddListener(BrightnessChanged);
            if (screenEffects != null) screenEffects.onValueChanged.AddListener(ScreenEffectsChanged);
            if (difficulty != null) difficulty.Changed += DifficultyChanged;
            if (tutorialHintsRow != null) tutorialHintsRow.Changed += TutorialHintsChanged;
            if (resetHintsButton != null) resetHintsButton.onClick.AddListener(ResetHintsClicked);
            if (tabButtons != null)
            {
                if (tabButtons.Length > 0 && tabButtons[0] != null) tabButtons[0].onClick.AddListener(SelectTab0);
                if (tabButtons.Length > 1 && tabButtons[1] != null) tabButtons[1].onClick.AddListener(SelectTab1);
                if (tabButtons.Length > 2 && tabButtons[2] != null) tabButtons[2].onClick.AddListener(SelectTab2);
            }
            if (!IsReduceMotionVisible && service.Current.ReduceMotion)
                service.SetReduceMotion(false);
            if (HasTabs) SelectTab(0, moveFocus: false);
            else if (!IsReduceMotionVisible && reduceMotion != null) reduceMotion.gameObject.SetActive(false);
        }

        private void PrewarmLanguageCaches()
        {
            for (int locale = 0; locale < 2; locale++)
            {
                LanguageSetting selected = locale == 0 ? LanguageSetting.Turkish : LanguageSetting.English;
                CultureInfo culture = locale == 0 ? TurkishCulture : EnglishCulture;
                string format = strings.Get("settings.percent_format", selected);
                var percents = new string[21];
                for (int i = 0; i < percents.Length; i++) percents[i] = string.Format(culture, format, i * 5);
                localePercent[locale] = percents;
                localeModes[locale] = new[] { strings.Get("settings.window_mode.fullscreen", selected),
                    strings.Get("settings.window_mode.borderless", selected), strings.Get("settings.window_mode.windowed", selected) };
                localeMotion[locale] = new[] { strings.Get("settings.off", selected), strings.Get("settings.on", selected) };
                localeDifficulty[locale] = new[] { strings.Get("settings.difficulty.super_easy", selected),
                    strings.Get("settings.difficulty.easy", selected),
                    strings.Get("settings.difficulty.normal", selected), strings.Get("settings.difficulty.hard", selected) };
                var adjustments = new string[21];
                for (int i = 0; i < adjustments.Length; i++) adjustments[i] = (i * 5 - 50).ToString("+0;-0;0", culture);
                localeBrightness[locale] = adjustments;
                for (int i = 0; i < percentages.Length; i++) Warm(percentages[i], percents);
                WarmValue(windowMode, localeModes[locale]);
                WarmValue(reduceMotion, localeMotion[locale]);
                if (postProcessing != null) WarmValue(postProcessing, localeMotion[locale]);
                if (difficulty != null) WarmValue(difficulty, localeDifficulty[locale]);
                if (tutorialHintsRow != null) WarmValue(tutorialHintsRow, localeMotion[locale]);
                if (strings != null)
                {
                    localeResetHints[locale] = strings.ContainsKey("settings.reset_hints")
                        ? strings.Get("settings.reset_hints", selected) : "RESET HINTS";
                    localeResetHintsDone[locale] = strings.ContainsKey("settings.reset_hints_done")
                        ? strings.Get("settings.reset_hints_done", selected) : "RESET";
                    if (resetHintsLabel != null)
                    {
                        WarmSingle(resetHintsLabel, localeResetHints[locale]);
                        WarmSingle(resetHintsLabel, localeResetHintsDone[locale]);
                    }
                }
                if (brightnessValue != null) Warm(brightnessValue, adjustments);
                if (screenEffectsValue != null) Warm(screenEffectsValue, percents);
            }
            WarmValue(language, languageStrings);
        }

        private static void WarmValue(MenuCycleRow row, string[] values) => Warm(row.transform.Find("Value").GetComponent<TMP_Text>(), values);

        private static void Warm(TMP_Text label, string[] values)
        {
            label.vertexBufferAutoSizeReduction = false;
            for (int i = 0; i < values.Length; i++) { label.text = values[i]; label.ForceMeshUpdate(true); }
        }
        private static void WarmSingle(TMP_Text label, string value)
        {
            label.vertexBufferAutoSizeReduction = false;
            label.text = value;
            label.ForceMeshUpdate(true);
        }
        private void RebuildLanguageCache(LanguageSetting selected)
        {
            if (hasLanguage && cachedLanguage == selected) return;
            cachedLanguage = selected;
            hasLanguage = true;
            int locale = selected == LanguageSetting.Turkish ? 0 : 1;
            percentStrings = localePercent[locale];
            modeStrings = localeModes[locale];
            motionStrings = localeMotion[locale];
            brightnessStrings = localeBrightness[locale];
            difficultyStrings = localeDifficulty[locale];
            if (difficulty != null) difficulty.SetOptions(difficultyStrings);
            if (tutorialHintsRow != null) tutorialHintsRow.SetOptions(motionStrings);
            windowMode.SetOptions(modeStrings);
            reduceMotion.SetOptions(motionStrings);
            if (postProcessing != null) postProcessing.SetOptions(motionStrings);
        }

        private void OnEnable()
        {
            GameSettings.Changed += Refresh;
            Display.onDisplaysUpdated += RefreshResolutionOptions;
            Refresh(service.Current);
        }
        private void OnDisable()
        {
            GameSettings.Changed -= Refresh;
            Display.onDisplaysUpdated -= RefreshResolutionOptions;
            if (service != null && service.HasPendingDisplay) service.RevertDisplay();
        }
        private void OnDestroy()
        {
            sliders[0].onValueChanged.RemoveListener(MasterChanged);
            sliders[1].onValueChanged.RemoveListener(MusicChanged);
            sliders[2].onValueChanged.RemoveListener(SfxChanged);
            sliders[3].onValueChanged.RemoveListener(UiChanged);
            sliders[4].onValueChanged.RemoveListener(SensitivityChanged);
            language.Changed -= LanguageChanged;
            windowMode.Changed -= ModeChanged;
            resolution.Changed -= ResolutionChanged;
            reduceMotion.Changed -= MotionChanged;
            if (postProcessing != null) postProcessing.Changed -= PostProcessingChanged;
            if (brightness != null) brightness.onValueChanged.RemoveListener(BrightnessChanged);
            if (screenEffects != null) screenEffects.onValueChanged.RemoveListener(ScreenEffectsChanged);
            if (difficulty != null) difficulty.Changed -= DifficultyChanged;
            if (tutorialHintsRow != null) tutorialHintsRow.Changed -= TutorialHintsChanged;
            if (resetHintsButton != null) resetHintsButton.onClick.RemoveListener(ResetHintsClicked);
            if (tabButtons != null)
            {
                if (tabButtons.Length > 0 && tabButtons[0] != null) tabButtons[0].onClick.RemoveListener(SelectTab0);
                if (tabButtons.Length > 1 && tabButtons[1] != null) tabButtons[1].onClick.RemoveListener(SelectTab1);
                if (tabButtons.Length > 2 && tabButtons[2] != null) tabButtons[2].onClick.RemoveListener(SelectTab2);
            }
        }

        /// <summary>Injects the controller gate without coupling the settings service to UI.</summary>
        public void Bind(ISettingsPanelHost owner) => controller = owner;

        /// <summary>Reads the current live snapshot using cached display options.</summary>
        public void Open()
        {
            resetHintsFeedbackRemaining = 0f;
            Refresh(service.Current);
            if (HasTabs) SelectTab(activeTab, moveFocus: false);
        }

        /// <summary>Activates the requested tab, updates tab visuals, and rebuilds Up/Down navigation.</summary>
        public void SelectTab(int tabIndex, bool moveFocus = false)
        {
            if (!HasTabs) return;
            activeTab = Mathf.Clamp(tabIndex, 0, tabButtons.Length - 1);

            int navCount = 0;
            if (orderedSelectables != null && orderedSelectables.Length > 0)
            {
                int backIndex = orderedSelectables.Length - 1;
                for (int i = 0; i < backIndex; i++)
                {
                    UnityEngine.UI.Selectable row = orderedSelectables[i];
                    if (row == null) continue;
                    bool matches = ResolveRowTab(i, row) == activeTab
                        && (IsReduceMotionVisible || row != reduceMotion);
                    if (row.gameObject.activeSelf != matches) row.gameObject.SetActive(matches);
                    if (matches && navCount < navBuffer.Length - 1) navBuffer[navCount++] = row;
                }

                UnityEngine.UI.Selectable back = orderedSelectables[backIndex];
                if (back != null)
                {
                    if (!back.gameObject.activeSelf) back.gameObject.SetActive(true);
                    if (navCount < navBuffer.Length) navBuffer[navCount++] = back;
                }

                for (int i = 0; i < navCount; i++)
                {
                    UnityEngine.UI.Navigation nav = navBuffer[i].navigation;
                    nav.mode = UnityEngine.UI.Navigation.Mode.Explicit;
                    nav.selectOnUp = navBuffer[(i + navCount - 1) % navCount];
                    nav.selectOnDown = navBuffer[(i + 1) % navCount];
                    navBuffer[i].navigation = nav;
                }
            }

            UiSkinCatalog skin = theme != null ? theme.Skin : null;
            bool hasLightActiveTab = skin != null && skin.ButtonTabActive != null;
            Color activeLabelColor = hasLightActiveTab
                ? DefaultTabActiveColor
                : (theme != null ? theme.GoldAccent : DefaultTabActiveColor);
            Color inactiveLabelColor = theme != null ? theme.Text : DefaultTabInactiveColor;
            for (int i = 0; i < tabButtons.Length; i++)
            {
                bool isActive = i == activeTab;
                if (tabBackgrounds != null && i < tabBackgrounds.Length && tabBackgrounds[i] != null)
                {
                    if (skin != null)
                    {
                        Sprite targetSprite = isActive ? skin.ButtonTabActive : skin.ButtonTabIdle;
                        if (targetSprite != null) tabBackgrounds[i].sprite = targetSprite;
                    }
                    tabBackgrounds[i].color = Color.white;
                }
                if (tabLabels != null && i < tabLabels.Length && tabLabels[i] != null)
                {
                    tabLabels[i].color = isActive ? activeLabelColor : inactiveLabelColor;
                    tabLabels[i].fontStyle = isActive ? FontStyles.Bold : FontStyles.Normal;
                }
            }

            if (moveFocus && EventSystem.current != null && navCount > 0 && navBuffer[0] != null)
            {
                EventSystem.current.SetSelectedGameObject(navBuffer[0].gameObject);
                MenuEvents.RaiseUiAudio(UiAudioEventType.Focus);
            }
        }

        /// <summary>Returns the tab index owning <paramref name="target"/>, or -1 for Back or unknown.</summary>
        public int GetTabFor(UnityEngine.UI.Selectable target)
        {
            if (target == null || orderedSelectables == null || orderedSelectables.Length <= 1) return -1;
            int lastIndex = orderedSelectables.Length - 1;
            for (int i = 0; i < lastIndex; i++)
            {
                if (orderedSelectables[i] == target) return ResolveRowTab(i, target);
            }
            return -1;
        }

        /// <summary>Switches to the tab owning <paramref name="target"/> without changing focus.</summary>
        public void SelectTabFor(UnityEngine.UI.Selectable target)
        {
            if (!HasTabs || target == null) return;
            int tab = GetTabFor(target);
            if (tab >= 0 && tab != activeTab) SelectTab(tab, moveFocus: false);
        }

        /// <summary>Returns the first active interactable row on the current tab, falling back to Back.</summary>
        public UnityEngine.UI.Selectable GetFirstActiveRow()
        {
            if (orderedSelectables == null || orderedSelectables.Length == 0) return null;
            for (int i = 0; i < orderedSelectables.Length; i++)
            {
                UnityEngine.UI.Selectable row = orderedSelectables[i];
                if (row != null && row.gameObject.activeSelf && row.IsInteractable()) return row;
            }
            return orderedSelectables[0];
        }

        /// <summary>Matches an active interactable settings tab button so focus traps permit tab clicks.</summary>
        public UnityEngine.UI.Selectable FindActiveTab(GameObject candidate)
        {
            if (candidate == null || tabButtons == null) return null;
            for (int i = 0; i < tabButtons.Length; i++)
            {
                UnityEngine.UI.Button tab = tabButtons[i];
                if (tab != null && tab.gameObject == candidate && tab.gameObject.activeInHierarchy && tab.IsInteractable())
                    return tab;
            }
            return null;
        }

        private void Update()
        {
            if (resetHintsFeedbackRemaining > 0f)
            {
                resetHintsFeedbackRemaining -= Time.unscaledDeltaTime;
                if (resetHintsFeedbackRemaining <= 0f)
                {
                    resetHintsFeedbackRemaining = 0f;
                    UpdateResetHintsLabel(service != null ? service.Current.Language : GameSettings.Current.Language);
                }
            }
            if (!HasTabs || !CanEdit || group == null || !group.interactable) return;
            Keyboard kb = Keyboard.current;
            Gamepad pad = Gamepad.current;
            int delta = 0;
            if ((kb != null && kb.qKey.wasPressedThisFrame) || (pad != null && pad.leftShoulder.wasPressedThisFrame))
                delta = -1;
            else if ((kb != null && kb.eKey.wasPressedThisFrame) || (pad != null && pad.rightShoulder.wasPressedThisFrame))
                delta = 1;
            if (delta == 0) return;
            SelectTab((activeTab + delta + tabButtons.Length) % tabButtons.Length, moveFocus: true);
        }

        private void SelectTab0() => SelectTab(0, moveFocus: true);
        private void SelectTab1() => SelectTab(1, moveFocus: true);
        private void SelectTab2() => SelectTab(2, moveFocus: true);

        private int ResolveRowTab(int rowIndex, UnityEngine.UI.Selectable row)
        {
            if (rowTabs != null && (uint)rowIndex < (uint)rowTabs.Length) return rowTabs[rowIndex];
            if (row == language || row == difficulty || row == tutorialHintsRow || row == resetHintsButton
                || (sliders != null && sliders.Length > 4 && row == sliders[4]))
                return 0;
            if (sliders != null && sliders.Length >= 4 && (row == sliders[0] || row == sliders[1] || row == sliders[2] || row == sliders[3]))
                return 1;
            if (row == windowMode || row == resolution || row == reduceMotion || row == postProcessing
                || row == brightness || row == screenEffects)
                return 2;
            return (uint)rowIndex < (uint)DefaultRowTabs.Length ? DefaultRowTabs[rowIndex] : 0;
        }

        private void RefreshResolutionOptions()
        {
            // Screen.resolutions allocates an array, so query only at startup or a display notification.
            Resolution[] supported = Screen.resolutions;
            if (resolutionCount == supported.Length) return;
            resolutionCount = supported.Length;
            var sizes = new ResolutionOption[supported.Length];
            for (int i = 0; i < supported.Length; i++)
                sizes[i] = new ResolutionOption(supported[i].width, supported[i].height);
            resolutions = ResolutionOptions.Build(sizes, ScreenDisplayApplier.GetDesktopResolution());
            resolutionStrings = new string[resolutions.Length];
            for (int i = 0; i < resolutions.Length; i++)
                resolutionStrings[i] = resolutions[i].Width.ToString(CultureInfo.InvariantCulture) + "x"
                    + resolutions[i].Height.ToString(CultureInfo.InvariantCulture);
            WarmValue(resolution, resolutionStrings);
            resolution.SetOptions(resolutionStrings);
            Refresh(service.Current);
        }

        /// <summary>Commits or restores the pending display snapshot after the state machine decides.</summary>
        public void ResolveDisplay(bool keep)
        {
            if (keep) service.ConfirmDisplay();
            else service.RevertDisplay();
        }

        private void Refresh(GameSettingsData data)
        {
            RebuildLanguageCache(data.Language);
            language.SetIndex(data.Language == LanguageSetting.Turkish ? 0 : 1);
            if (difficulty != null) difficulty.SetIndex(DifficultyToIndex(data.Difficulty));
            if (tutorialHintsRow != null) tutorialHintsRow.SetIndex(data.ShowTutorialHints ? 1 : 0);
            UpdateResetHintsLabel(data.Language);
            SetSlider(0, data.MasterVolume);
            SetSlider(1, data.MusicVolume);
            SetSlider(2, data.SfxVolume);
            SetSlider(3, data.UiVolume);
            SetSlider(4, data.MouseSensitivity);
            windowMode.SetIndex((int)data.WindowMode);
            if (resolutions != null)
                resolution.SetIndex(ResolutionOptions.FindNearestIndex(resolutions, data.ResolutionWidth, data.ResolutionHeight));
            if (reduceMotion != null)
            {
                reduceMotion.SetIndex(data.ReduceMotion ? 1 : 0);
                if (!IsReduceMotionVisible && reduceMotion.gameObject.activeSelf)
                    reduceMotion.gameObject.SetActive(false);
            }
            if (postProcessing != null) postProcessing.SetIndex(data.PostProcessing ? 1 : 0);
            int adjustment = Mathf.Clamp(Mathf.RoundToInt((data.Brightness + 1f) * 10f), 0, 20);
            if (brightness != null) brightness.SetValueWithoutNotify(adjustment);
            if (brightnessValue != null) brightnessValue.text = brightnessStrings[adjustment];
            int intensity = Mathf.Clamp(Mathf.RoundToInt(data.ScreenEffects * 10f), 0, 10);
            if (screenEffects != null) screenEffects.SetValueWithoutNotify(intensity);
            if (screenEffectsValue != null) screenEffectsValue.text = percentStrings[intensity * 2];
        }

        private void SetSlider(int index, float normalized)
        {
            int step = Mathf.Clamp(Mathf.RoundToInt(normalized * 20f), 0, 20);
            sliders[index].SetValueWithoutNotify(step);
            percentages[index].text = percentStrings[step];
        }
        private bool CanEdit => controller != null && controller.CanEditSettings;
        private void LanguageChanged(int index)
        {
            if (CanEdit) service.SetLanguage(index == 0 ? LanguageSetting.Turkish : LanguageSetting.English);
            else Refresh(service.Current);
        }
        private static int DifficultyToIndex(DifficultySetting value)
        {
            for (int i = 0; i < DifficultyOrder.Length; i++)
                if (DifficultyOrder[i] == value) return i;
            return 2;
        }
        private void DifficultyChanged(int index)
        {
            if (CanEdit && (uint)index < (uint)DifficultyOrder.Length) service.SetDifficulty(DifficultyOrder[index]);
            else Refresh(service.Current);
        }
        private void MasterChanged(float value) => Volume("masterVolume", value);
        private void MusicChanged(float value) => Volume("musicVolume", value);
        private void SfxChanged(float value) => Volume("sfxVolume", value);
        private void UiChanged(float value) => Volume("uiVolume", value);
        private void Volume(string key, float value)
        {
            if (!CanEdit) { Refresh(service.Current); return; }
            service.SetVolume(key, value * 0.05f);
            MenuEvents.RaiseUiAudio(UiAudioEventType.SliderStep);
            MenuEvents.RaiseUiAudio(UiAudioEventType.VolumePreview);
        }
        private void SensitivityChanged(float value)
        {
            if (!CanEdit) { Refresh(service.Current); return; }
            service.SetSensitivity(value * 0.05f);
            MenuEvents.RaiseUiAudio(UiAudioEventType.SliderStep);
        }
        private void ModeChanged(int index)
        {
            if (controller == null || !controller.CanPreviewDisplay) { Refresh(service.Current); return; }
            GameSettingsData data = service.Current;
            Preview((WindowModeSetting)index, data.ResolutionWidth, data.ResolutionHeight, MenuFocusTarget.WindowMode);
        }
        private void ResolutionChanged(int index)
        {
            if (controller == null || !controller.CanPreviewDisplay) { Refresh(service.Current); return; }
            ResolutionOption size = resolutions[index];
            Preview(service.Current.WindowMode, size.Width, size.Height, MenuFocusTarget.Resolution);
        }
        private void Preview(WindowModeSetting mode, int width, int height, MenuFocusTarget opener)
        {
            service.RequestDisplay(mode, width, height);
            if (!controller.OpenDisplayPrompt(opener)) service.RevertDisplay();
        }
        private void MotionChanged(int index)
        {
            if (CanEdit) service.SetReduceMotion(index != 0);
            else Refresh(service.Current);
        }

        private void PostProcessingChanged(int index)
        {
            if (CanEdit) service.SetPostProcessing(index != 0);
            else Refresh(service.Current);
        }
        private void TutorialHintsChanged(int index)
        {
            if (CanEdit) service.SetShowTutorialHints(index != 0);
            else Refresh(service.Current);
        }
        private void ResetHintsClicked()
        {
            if (!CanEdit) return;
            MetaRuntime.LoadIfNeeded();
            MetaRuntime.Profile.ResetTutorialHints();
            MetaRuntime.Save();
            MenuEvents.RaiseUiAudio(UiAudioEventType.Confirm);
            resetHintsFeedbackRemaining = 1.8f;
            UpdateResetHintsLabel(service != null ? service.Current.Language : GameSettings.Current.Language);
        }
        private void UpdateResetHintsLabel(LanguageSetting language)
        {
            if (resetHintsLabel == null) return;
            int locale = language == LanguageSetting.Turkish ? 0 : 1;
            string text = resetHintsFeedbackRemaining > 0f ? localeResetHintsDone[locale] : localeResetHints[locale];
            if (!string.IsNullOrEmpty(text)) resetHintsLabel.text = text;
        }
        private void BrightnessChanged(float value)
        {
            if (!CanEdit) { Refresh(service.Current); return; }
            service.SetBrightness(value * 0.1f - 1f);
            MenuEvents.RaiseUiAudio(UiAudioEventType.SliderStep);
        }
        private void ScreenEffectsChanged(float value)
        {
            if (!CanEdit) { Refresh(service.Current); return; }
            service.SetScreenEffects(value * 0.1f);
            MenuEvents.RaiseUiAudio(UiAudioEventType.SliderStep);
        }
    }
}
