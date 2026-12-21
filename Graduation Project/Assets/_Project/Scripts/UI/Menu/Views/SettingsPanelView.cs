using System.Globalization;
using RetroFPS.Settings;
using TMPro;
using UnityEngine;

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
        [SerializeField] private MenuCycleRow windowMode;
        [SerializeField] private MenuCycleRow resolution;
        [SerializeField] private MenuCycleRow reduceMotion;
        [SerializeField] private MenuCycleRow postProcessing;
        [SerializeField] private MenuSlider brightness;
        [SerializeField] private TMP_Text brightnessValue;
        [SerializeField] private MenuSlider screenEffects;
        [SerializeField] private TMP_Text screenEffectsValue;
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
        }

        /// <summary>Injects the controller gate without coupling the settings service to UI.</summary>
        public void Bind(ISettingsPanelHost owner) => controller = owner;

        /// <summary>Reads the current live snapshot using cached display options.</summary>
        public void Open() => Refresh(service.Current);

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
            SetSlider(0, data.MasterVolume);
            SetSlider(1, data.MusicVolume);
            SetSlider(2, data.SfxVolume);
            SetSlider(3, data.UiVolume);
            SetSlider(4, data.MouseSensitivity);
            windowMode.SetIndex((int)data.WindowMode);
            if (resolutions != null)
                resolution.SetIndex(ResolutionOptions.FindNearestIndex(resolutions, data.ResolutionWidth, data.ResolutionHeight));
            reduceMotion.SetIndex(data.ReduceMotion ? 1 : 0);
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
