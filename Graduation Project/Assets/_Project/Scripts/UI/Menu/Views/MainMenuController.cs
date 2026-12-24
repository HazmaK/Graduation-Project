using System.Globalization;
using RetroFPS.Settings;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace RetroFPS.UI.Menu
{
    /// <summary>Adapts the menu state machine to its four prefab instances and input contexts.</summary>
    public sealed class MainMenuController : MonoBehaviour, IMenuInputContext, ISettingsPanelHost
    {
        [SerializeField] private MenuTheme theme;
        [SerializeField] private StringTable strings;
        [SerializeField] private EventSystem eventSystem;
        [SerializeField] private CanvasGroup rootGroup;
        [SerializeField] private CanvasGroup settingsGroup;
        [SerializeField] private CanvasGroup altarGroup;
        [SerializeField] private CanvasGroup dimGroup;
        [SerializeField] private UnityEngine.UI.Selectable[] rootItems;
        [SerializeField] private UnityEngine.UI.Selectable[] settingsItems;
        [SerializeField] private ConfirmDialogView quitDialog;
        [SerializeField] private ConfirmDialogView revertDialog;
        [SerializeField] private SettingsPanelView settingsPanel;
        [SerializeField] private AltarPanelView altarPanel;
        [SerializeField] private ScreenFader fader;
        [SerializeField] private TMP_Text versionLabel;
        [SerializeField] private TMP_Text loadError;
        [Tooltip("Scene loaded by the Start button. Must be enabled in Build Profiles / Build Settings.")]
        [SerializeField] private string gameplaySceneName = "TestLevel_Gauntlet";
        private MainMenuStateMachine machine;
        private MainMenuState shownState = (MainMenuState)(-1);
        private MenuFocusVisual[] visuals;
        private readonly MenuTween panelTween = new MenuTween();
        private CanvasGroup[] groups;
        private float[] alphaFrom;
        private float[] alphaTo;
        private bool hasStarted;
        private LanguageSetting cachedLanguage;
        private bool hasLanguage;
        private string turkishVersion, englishVersion;

        /// <summary>All activation, pointer and navigation input must respect this gate.</summary>
        public bool InputLocked => machine == null || machine.InputLocked || fader.IsFading;
        /// <summary>Whether live settings requests may be accepted.</summary>
        public bool CanEditSettings => !InputLocked && machine.State == MainMenuState.Settings;
        /// <summary>Display confirmation may supersede a pending Settings press, but never a fade.</summary>
        public bool CanPreviewDisplay => machine != null && machine.State == MainMenuState.Settings && !fader.IsFading;
        /// <summary>Safe focus destination in the active context.</summary>
        public UnityEngine.UI.Selectable DefaultFocus
        {
            get
            {
                if (machine == null) return null;
                switch (machine.FocusTarget)
                {
                    case MenuFocusTarget.Start: return rootItems != null && rootItems.Length > 0 ? rootItems[0] : null;
                    case MenuFocusTarget.Settings: return rootItems != null && rootItems.Length > 1 ? rootItems[1] : null;
                    case MenuFocusTarget.Quit: return rootItems != null && rootItems.Length > 2 ? rootItems[2] : null;
                    case MenuFocusTarget.Altar: return rootItems != null && rootItems.Length > 3 ? rootItems[3] : null;
                    case MenuFocusTarget.AltarFirstUpgrade: return altarPanel != null ? altarPanel.DefaultFocus : null;
                    case MenuFocusTarget.Language: return settingsItems[0];
                    case MenuFocusTarget.MasterVolume: return settingsPanel.MasterVolumeRow;
                    case MenuFocusTarget.WindowMode: return settingsPanel.WindowModeRow;
                    case MenuFocusTarget.Resolution: return settingsPanel.ResolutionRow;
                    case MenuFocusTarget.No: return quitDialog.Negative;
                    case MenuFocusTarget.Revert: return revertDialog.Negative;
                    default: return null;
                }
            }
        }

        private void Awake()
        {
            // The canvas owns the nested shared asset. Old scene overrides may point at removed inline rows.
            if (rootGroup != null)
            {
                SettingsPanelView shared = rootGroup.transform.parent.GetComponentInChildren<SettingsPanelView>(true);
                if (shared != null && shared.Group != null && shared.OrderedSelectables != null && shared.OrderedSelectables.Length >= 10)
                {
                    settingsPanel = shared;
                    settingsGroup = shared.Group;
                    settingsItems = shared.OrderedSelectables;
                }
            }
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Time.timeScale = 1f;
            GameSettings.EnsureInitialized();
            machine = new MainMenuStateMachine(GameSettings.Current.ReduceMotion, theme.FirstLoadSeconds, theme.PressSeconds,
                string.IsNullOrEmpty(gameplaySceneName) ? "TestLevel_Gauntlet" : gameplaySceneName);
            groups = new[] { rootGroup, settingsGroup, quitDialog.Group, revertDialog.Group, dimGroup, altarGroup };
            alphaFrom = new float[groups.Length];
            alphaTo = new float[groups.Length];
            visuals = rootGroup.transform.root.GetComponentsInChildren<MenuFocusVisual>(true);
            for (int i = 0; i < visuals.Length; i++) visuals[i].Bind(this);
            settingsPanel.Bind(this);
            rootItems[0].GetComponent<UnityEngine.UI.Button>().onClick.AddListener(StartRun);
            rootItems[1].GetComponent<UnityEngine.UI.Button>().onClick.AddListener(OpenSettings);
            rootItems[2].GetComponent<UnityEngine.UI.Button>().onClick.AddListener(OpenQuit);
            if (rootItems.Length > 3 && rootItems[3] != null)
                rootItems[3].GetComponent<UnityEngine.UI.Button>().onClick.AddListener(OpenAltar);
            if (altarPanel != null) altarPanel.OnBackRequested += Back;
            settingsItems[settingsItems.Length - 1].GetComponent<UnityEngine.UI.Button>().onClick.AddListener(Back);
            quitDialog.Affirmative.onClick.AddListener(ConfirmQuit);
            quitDialog.Negative.onClick.AddListener(Back);
            revertDialog.Affirmative.onClick.AddListener(KeepDisplay);
            revertDialog.Negative.onClick.AddListener(RevertDisplay);
            machine.DisplayResolved += settingsPanel.ResolveDisplay;
            loadError.color = theme.Danger;
            PrewarmLabels();
            RefreshLanguage(GameSettings.Current);
        }

        private void OnEnable()
        {
            MenuEvents.PanelChanged += OnPanelChanged;
            MenuEvents.LoadFailed += OnLoadFailed;
            GameSettings.Changed += RefreshLanguage;
            RefreshLanguage(GameSettings.Current);
        }
        private void OnDisable()
        {
            MenuEvents.PanelChanged -= OnPanelChanged;
            MenuEvents.LoadFailed -= OnLoadFailed;
            GameSettings.Changed -= RefreshLanguage;
            if (hasStarted && GameSettings.Service.HasPendingDisplay) GameSettings.Service.RevertDisplay();
        }
        private void OnDestroy()
        {
            if (altarPanel != null) altarPanel.OnBackRequested -= Back;
        }
        private void Start()
        {
            hasStarted = true;
            fader.Fade(false, theme.FirstLoadSeconds);
            RenderState();
        }
        private void RefreshLanguage(GameSettingsData data)
        {
            if (hasLanguage && cachedLanguage == data.Language) return;
            cachedLanguage = data.Language;
            hasLanguage = true;
            loadError.text = strings.Get("menu.load_error", data.Language);
            versionLabel.text = data.Language == LanguageSetting.Turkish ? turkishVersion : englishVersion;
        }
        private void PrewarmLabels()
        {
            string version = Application.version;
            turkishVersion = string.IsNullOrEmpty(version) ? string.Empty
                : string.Format(CultureInfo.InvariantCulture, strings.Get("menu.version_format", LanguageSetting.Turkish), version);
            englishVersion = string.IsNullOrEmpty(version) ? string.Empty
                : string.Format(CultureInfo.InvariantCulture, strings.Get("menu.version_format", LanguageSetting.English), version);
            Warm(versionLabel, turkishVersion, englishVersion);
            Warm(loadError, strings.Get("menu.load_error", LanguageSetting.Turkish), strings.Get("menu.load_error", LanguageSetting.English));
        }
        private static void Warm(TMP_Text label, string tr, string en)
        {
            label.vertexBufferAutoSizeReduction = false;
            label.text = tr; label.ForceMeshUpdate(true);
            label.text = en; label.ForceMeshUpdate(true);
        }
        private void Update()
        {
            machine.Tick(Time.unscaledDeltaTime);
            if (shownState != machine.State) RenderState();
            if (GameSettings.Current.ReduceMotion && !panelTween.Complete) panelTween.Tick(float.MaxValue);
            panelTween.Tick(Time.unscaledDeltaTime);
            for (int i = 0; i < groups.Length; i++)
                if (groups[i] != null) groups[i].alpha = Mathf.LerpUnclamped(alphaFrom[i], alphaTo[i], panelTween.Value);
            if (altarPanel != null && altarPanel.IsOpen && shownState != MainMenuState.Altar && panelTween.Complete)
                altarPanel.Close();
            ApplyInputGate();
            if (machine.State == MainMenuState.RevertPrompt) revertDialog.ShowCountdown(machine.Countdown);
        }

        private void OnPanelChanged(MainMenuState state)
        {
            if (state == MainMenuState.Loading)
            {
                fader.Fade(true, theme.StartFadeSeconds, true);
                MenuEvents.RaiseUiAudio(UiAudioEventType.StartRun);
            }
            // Render after Tick returns: display resolution callbacks must finish first.
        }

        private void RenderState()
        {
            MainMenuState previous = shownState;
            shownState = machine.State;
            if (shownState == MainMenuState.Settings && previous != MainMenuState.RevertPrompt) settingsPanel.Open();
            if (shownState == MainMenuState.Altar && altarPanel != null) altarPanel.Open();
            if (previous == MainMenuState.Settings && shownState == MainMenuState.Root) GameSettings.Save();
            bool root = shownState == MainMenuState.Root || shownState == MainMenuState.FirstLoad
                || shownState == MainMenuState.Loading || shownState == MainMenuState.QuitConfirm;
            alphaTo[0] = root ? 1f : 0f;
            alphaTo[1] = shownState == MainMenuState.Settings || shownState == MainMenuState.RevertPrompt ? 1f : 0f;
            alphaTo[2] = shownState == MainMenuState.QuitConfirm ? 1f : 0f;
            alphaTo[3] = shownState == MainMenuState.RevertPrompt ? 1f : 0f;
            alphaTo[4] = alphaTo[2] + alphaTo[3];
            alphaTo[5] = shownState == MainMenuState.Altar ? 1f : 0f;
            for (int i = 0; i < groups.Length; i++) if (groups[i] != null) alphaFrom[i] = groups[i].alpha;
            panelTween.Start(MenuTween.ResolveDuration(
                shownState == MainMenuState.QuitConfirm || shownState == MainMenuState.RevertPrompt
                    ? theme.DialogSeconds : theme.PanelSeconds, GameSettings.Current.ReduceMotion, false), MenuEase.EaseInOut);
            loadError.gameObject.SetActive(machine.HasLoadError);
            ApplyInputGate();
            eventSystem.SetSelectedGameObject(null);
            UnityEngine.UI.Selectable target = DefaultFocus;
            if (target != null) eventSystem.SetSelectedGameObject(target.gameObject);
            if (shownState == MainMenuState.QuitConfirm || shownState == MainMenuState.RevertPrompt)
                MenuEvents.RaiseUiAudio(UiAudioEventType.DialogOpen);
        }

        private void ApplyInputGate()
        {
            bool open = !InputLocked;
            SetInput(rootGroup, open && machine.State == MainMenuState.Root);
            SetInput(settingsGroup, open && machine.State == MainMenuState.Settings);
            if (altarGroup != null) SetInput(altarGroup, open && machine.State == MainMenuState.Altar);
            SetInput(quitDialog.Group, open && machine.State == MainMenuState.QuitConfirm);
            SetInput(revertDialog.Group, open && machine.State == MainMenuState.RevertPrompt);
            dimGroup.blocksRaycasts = machine.State == MainMenuState.QuitConfirm || machine.State == MainMenuState.RevertPrompt;
            eventSystem.sendNavigationEvents = open;
            fader.BlockInput(!open);
        }
        private static void SetInput(CanvasGroup group, bool enabled)
        {
            group.interactable = enabled;
            group.blocksRaycasts = enabled;
        }
        private void PressSelected(bool accepted)
        {
            if (!accepted) return;
            GameObject selected = eventSystem.currentSelectedGameObject;
            for (int i = 0; i < visuals.Length; i++)
                if (visuals[i].gameObject == selected) { visuals[i].Press(); break; }
            ApplyInputGate();
        }
        private void StartRun() { if (!InputLocked) PressSelected(machine.Start()); }
        private void OpenAltar() { if (!InputLocked) PressSelected(machine.OpenAltar()); }
        private void OpenSettings() { if (!InputLocked) PressSelected(machine.OpenSettings()); }
        private void OpenQuit() { if (!InputLocked) PressSelected(machine.OpenQuitConfirm()); }
        private void ConfirmQuit() { if (!InputLocked) PressSelected(machine.ConfirmQuit()); }
        private void KeepDisplay() { if (!InputLocked) PressSelected(machine.KeepDisplay()); }
        private void RevertDisplay() { if (!InputLocked) PressSelected(machine.RevertDisplay()); }

        /// <summary>Routes Back through the active context; root and locked states are inert.</summary>
        public void Back() { if (!InputLocked) PressSelected(machine.Back()); }
        /// <summary>Starts the ten-second safe-default display confirmation context.</summary>
        public bool OpenDisplayPrompt(MenuFocusTarget opener)
        {
            if (!CanPreviewDisplay || !machine.OpenRevertPrompt(opener, theme.RevertSeconds)) return false;
            RenderState();
            return true;
        }
        /// <summary>Looks up a cached selectable only inside the current focus trap.</summary>
        public UnityEngine.UI.Selectable FindActive(GameObject candidate)
        {
            if (candidate == null) return null;
            if (machine.State == MainMenuState.QuitConfirm)
                return MatchDialog(quitDialog, candidate);
            if (machine.State == MainMenuState.RevertPrompt)
                return MatchDialog(revertDialog, candidate);
            if (machine.State == MainMenuState.Altar)
                return altarPanel != null ? altarPanel.FindActive(candidate) : null;
            UnityEngine.UI.Selectable[] items = machine.State == MainMenuState.Settings ? settingsItems : rootItems;
            for (int i = 0; i < items.Length; i++)
                if (items[i].gameObject == candidate && items[i].IsInteractable()) return items[i];
            return null;
        }
        private static UnityEngine.UI.Selectable MatchDialog(ConfirmDialogView dialog, GameObject candidate)
        {
            if (dialog.Negative.gameObject == candidate) return dialog.Negative;
            return dialog.Affirmative.gameObject == candidate ? dialog.Affirmative : null;
        }
        private void OnLoadFailed()
        {
            if (machine.State != MainMenuState.Loading) return;
            machine.LoadFailed();
            fader.Fade(false, theme.FirstLoadSeconds);
            RenderState();
        }
    }
}
