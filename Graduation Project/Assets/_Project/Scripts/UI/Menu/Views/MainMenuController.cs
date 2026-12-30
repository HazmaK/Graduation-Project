using System.Globalization;
using RetroFPS.Meta;
using RetroFPS.Save;
using RetroFPS.Settings;
using RetroFPS.Tutorial;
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
        [SerializeField] private UnityEngine.UI.Selectable continueItem;
        [SerializeField] private UnityEngine.UI.Selectable tutorialItem;
        [SerializeField] private TMP_Text continueSummaryLabel;
        [SerializeField] private UnityEngine.UI.Selectable[] settingsItems;
        [SerializeField] private ConfirmDialogView quitDialog;
        [SerializeField] private ConfirmDialogView newGameDialog;
        [SerializeField] private ConfirmDialogView tutorialDialog;
        [SerializeField] private ConfirmDialogView revertDialog;
        [SerializeField] private SettingsPanelView settingsPanel;
        [SerializeField] private AltarPanelView altarPanel;
        [SerializeField] private ScreenFader fader;
        [SerializeField] private TMP_Text versionLabel;
        [SerializeField] private TMP_Text loadError;
        [Tooltip("Scene loaded by the Start button. Must be enabled in Build Profiles / Build Settings.")]
        [SerializeField] private string gameplaySceneName = "ProceduralTower";
        [Tooltip("Tutorial scene loaded by Tutorial or the first-time tutorial prompt.")]
        [SerializeField] private string tutorialSceneName = "Tutorial";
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
        private string turkishContinueSummary, englishContinueSummary;
        private RunSaveSummary saveSummary;
        private LocalizedText startLocalized;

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
                    case MenuFocusTarget.Continue:
                        if (continueItem != null && continueItem.gameObject.activeSelf) return continueItem;
                        return rootItems != null && rootItems.Length > 0 ? rootItems[0] : null;
                    case MenuFocusTarget.Start: return rootItems != null && rootItems.Length > 0 ? rootItems[0] : null;
                    case MenuFocusTarget.Tutorial:
                        if (tutorialItem != null && tutorialItem.gameObject.activeSelf) return tutorialItem;
                        return rootItems != null && rootItems.Length > 0 ? rootItems[0] : null;
                    case MenuFocusTarget.Settings: return rootItems != null && rootItems.Length > 1 ? rootItems[1] : null;
                    case MenuFocusTarget.Quit: return rootItems != null && rootItems.Length > 2 ? rootItems[2] : null;
                    case MenuFocusTarget.Altar: return rootItems != null && rootItems.Length > 3 ? rootItems[3] : null;
                    case MenuFocusTarget.AltarFirstUpgrade: return altarPanel != null ? altarPanel.DefaultFocus : null;
                    case MenuFocusTarget.Language:
                        return settingsPanel != null && settingsPanel.HasTabs ? settingsPanel.GetFirstActiveRow() : settingsItems[0];
                    case MenuFocusTarget.MasterVolume: return settingsPanel.MasterVolumeRow;
                    case MenuFocusTarget.WindowMode: return settingsPanel.WindowModeRow;
                    case MenuFocusTarget.Resolution: return settingsPanel.ResolutionRow;
                    case MenuFocusTarget.No: return quitDialog.Negative;
                    case MenuFocusTarget.NewGameNo: return newGameDialog != null ? newGameDialog.Negative : null;
                    case MenuFocusTarget.TutorialYes: return tutorialDialog != null ? tutorialDialog.Affirmative : null;
                    case MenuFocusTarget.TutorialNo: return tutorialDialog != null ? tutorialDialog.Negative : null;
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
            MetaRuntime.LoadIfNeeded();
            saveSummary = RunSaveRuntime.PeekSummary();
            bool hasExistingSave = MetaRuntime.HasProfileSave;
            bool tutorialPrompted = tutorialDialog == null || MetaRuntime.Profile.TutorialPrompted;
            string resolvedGameplayScene = string.IsNullOrEmpty(gameplaySceneName)
                ? TutorialEvents.FallbackTowerSceneName : gameplaySceneName;
            string resolvedTutorialScene = string.IsNullOrEmpty(tutorialSceneName)
                ? TutorialEvents.DefaultTutorialSceneName : tutorialSceneName;
            machine = new MainMenuStateMachine(GameSettings.Current.ReduceMotion, theme.FirstLoadSeconds, theme.PressSeconds,
                resolvedGameplayScene, hasExistingSave, resolvedGameplayScene, tutorialPrompted, resolvedTutorialScene);
            groups = new[]
            {
                rootGroup,
                settingsGroup,
                quitDialog.Group,
                revertDialog.Group,
                dimGroup,
                altarGroup,
                newGameDialog != null ? newGameDialog.Group : null,
                tutorialDialog != null ? tutorialDialog.Group : null
            };
            alphaFrom = new float[groups.Length];
            alphaTo = new float[groups.Length];
            visuals = rootGroup.transform.root.GetComponentsInChildren<MenuFocusVisual>(true);
            for (int i = 0; i < visuals.Length; i++) visuals[i].Bind(this);
            settingsPanel.Bind(this);
            if (continueItem != null)
            {
                continueItem.gameObject.SetActive(hasExistingSave);
                UnityEngine.UI.Button continueButton = continueItem.GetComponent<UnityEngine.UI.Button>();
                if (continueButton != null) continueButton.onClick.AddListener(ContinueRun);
            }
            if (tutorialItem != null)
            {
                UnityEngine.UI.Button tutorialButton = tutorialItem.GetComponent<UnityEngine.UI.Button>();
                if (tutorialButton != null) tutorialButton.onClick.AddListener(StartTutorial);
            }
            RefreshRootNavigation(hasExistingSave);
            if (rootItems != null && rootItems.Length > 0 && rootItems[0] != null)
            {
                startLocalized = rootItems[0].GetComponentInChildren<LocalizedText>(true);
                RefreshStartButtonLabel(hasExistingSave);
            }
            rootItems[0].GetComponent<UnityEngine.UI.Button>().onClick.AddListener(StartRun);
            rootItems[1].GetComponent<UnityEngine.UI.Button>().onClick.AddListener(OpenSettings);
            rootItems[2].GetComponent<UnityEngine.UI.Button>().onClick.AddListener(OpenQuit);
            if (rootItems.Length > 3 && rootItems[3] != null)
                rootItems[3].GetComponent<UnityEngine.UI.Button>().onClick.AddListener(OpenAltar);
            if (altarPanel != null) altarPanel.OnBackRequested += Back;
            settingsItems[settingsItems.Length - 1].GetComponent<UnityEngine.UI.Button>().onClick.AddListener(Back);
            quitDialog.Affirmative.onClick.AddListener(ConfirmQuit);
            quitDialog.Negative.onClick.AddListener(Back);
            if (newGameDialog != null)
            {
                newGameDialog.Affirmative.onClick.AddListener(ConfirmNewGame);
                newGameDialog.Negative.onClick.AddListener(Back);
            }
            if (tutorialDialog != null)
            {
                tutorialDialog.Affirmative.onClick.AddListener(AcceptTutorial);
                tutorialDialog.Negative.onClick.AddListener(DeclineTutorial);
            }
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
            if (continueSummaryLabel != null)
            {
                continueSummaryLabel.text = string.Empty;
                continueSummaryLabel.gameObject.SetActive(false);
            }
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
            turkishContinueSummary = string.Empty;
            englishContinueSummary = string.Empty;
            if (continueSummaryLabel != null)
            {
                continueSummaryLabel.text = string.Empty;
                continueSummaryLabel.gameObject.SetActive(false);
            }
        }
        private string FormatContinueSummary(RunSaveSummary summary, LanguageSetting language)
        {
            int totalSeconds = Mathf.Max(0, Mathf.FloorToInt(summary.ElapsedSeconds));
            int minutes = totalSeconds / 60;
            int seconds = totalSeconds % 60;
            string elapsed = string.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00}", minutes, seconds);
            string formatted = string.Format(CultureInfo.InvariantCulture,
                strings.Get("menu.continue_summary_format", language), summary.FloorNumber, summary.CardCount, elapsed);
            return summary.IsInAraf ? formatted + " \u2022 ARAF" : formatted;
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
                || shownState == MainMenuState.Loading || shownState == MainMenuState.QuitConfirm
                || shownState == MainMenuState.NewGameConfirm || shownState == MainMenuState.TutorialPrompt;
            bool isDialog = shownState == MainMenuState.QuitConfirm || shownState == MainMenuState.RevertPrompt
                || shownState == MainMenuState.NewGameConfirm || shownState == MainMenuState.TutorialPrompt;
            alphaTo[0] = root ? 1f : 0f;
            alphaTo[1] = shownState == MainMenuState.Settings || shownState == MainMenuState.RevertPrompt ? 1f : 0f;
            alphaTo[2] = shownState == MainMenuState.QuitConfirm ? 1f : 0f;
            alphaTo[3] = shownState == MainMenuState.RevertPrompt ? 1f : 0f;
            alphaTo[5] = shownState == MainMenuState.Altar ? 1f : 0f;
            alphaTo[6] = shownState == MainMenuState.NewGameConfirm ? 1f : 0f;
            alphaTo[7] = shownState == MainMenuState.TutorialPrompt ? 1f : 0f;
            alphaTo[4] = alphaTo[2] + alphaTo[3] + alphaTo[6] + alphaTo[7];
            for (int i = 0; i < groups.Length; i++) if (groups[i] != null) alphaFrom[i] = groups[i].alpha;
            panelTween.Start(MenuTween.ResolveDuration(
                isDialog ? theme.DialogSeconds : theme.PanelSeconds, GameSettings.Current.ReduceMotion, false), MenuEase.EaseInOut);
            loadError.gameObject.SetActive(machine.HasLoadError);
            ApplyInputGate();
            eventSystem.SetSelectedGameObject(null);
            UnityEngine.UI.Selectable target = DefaultFocus;
            if (target != null)
            {
                if (shownState == MainMenuState.Settings && settingsPanel != null)
                    settingsPanel.SelectTabFor(target);
                eventSystem.SetSelectedGameObject(target.gameObject);
            }
            if (isDialog)
                MenuEvents.RaiseUiAudio(UiAudioEventType.DialogOpen);
        }

        private void ApplyInputGate()
        {
            bool open = !InputLocked;
            SetInput(rootGroup, open && machine.State == MainMenuState.Root);
            SetInput(settingsGroup, open && machine.State == MainMenuState.Settings);
            if (altarGroup != null) SetInput(altarGroup, open && machine.State == MainMenuState.Altar);
            SetInput(quitDialog.Group, open && machine.State == MainMenuState.QuitConfirm);
            if (newGameDialog != null) SetInput(newGameDialog.Group, open && machine.State == MainMenuState.NewGameConfirm);
            if (tutorialDialog != null) SetInput(tutorialDialog.Group, open && machine.State == MainMenuState.TutorialPrompt);
            SetInput(revertDialog.Group, open && machine.State == MainMenuState.RevertPrompt);
            dimGroup.blocksRaycasts = machine.State == MainMenuState.QuitConfirm
                || machine.State == MainMenuState.RevertPrompt
                || machine.State == MainMenuState.NewGameConfirm
                || machine.State == MainMenuState.TutorialPrompt;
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
        private void RefreshRootNavigation(bool includeContinue)
        {
            int count = 0;
            bool hasContinue = includeContinue && continueItem != null && continueItem.gameObject.activeSelf;
            bool hasTutorial = tutorialItem != null && tutorialItem.gameObject.activeSelf;
            if (hasContinue) count++;
            if (hasTutorial) count++;
            if (rootItems != null)
            {
                for (int i = 0; i < rootItems.Length; i++)
                    if (rootItems[i] != null && rootItems[i].gameObject.activeSelf) count++;
            }
            if (count <= 1) return;
            var active = new UnityEngine.UI.Selectable[count];
            int idx = 0;
            if (hasContinue) active[idx++] = continueItem;
            if (rootItems != null)
            {
                for (int i = 0; i < rootItems.Length; i++)
                {
                    if (rootItems[i] != null && rootItems[i].gameObject.activeSelf) active[idx++] = rootItems[i];
                    if (i == 0 && hasTutorial) active[idx++] = tutorialItem;
                }
            }
            for (int i = 0; i < count; i++)
            {
                UnityEngine.UI.Navigation nav = active[i].navigation;
                nav.mode = UnityEngine.UI.Navigation.Mode.Explicit;
                nav.selectOnUp = active[(i + count - 1) % count];
                nav.selectOnDown = active[(i + 1) % count];
                active[i].navigation = nav;
            }
        }
        private void RefreshStartButtonLabel(bool hasSave)
        {
            if (startLocalized == null) return;
            string targetKey = hasSave && strings != null && strings.ContainsKey("menu.start_new_save")
                ? "menu.start_new_save"
                : "menu.start";
            startLocalized.SetKey(targetKey);
        }
        private void ContinueRun()
        {
            if (InputLocked) return;
            // Save-based progression: Continue launches a fresh run using the existing persistent profile.
            RunSaveRuntime.Delete();
            MetaRuntime.MarkSaveStarted();
            PressSelected(machine.Continue());
        }
        private void ConfirmNewGame()
        {
            if (InputLocked) return;
            RunSaveRuntime.Delete();
            MetaRuntime.ResetProfileForNewSave();
            if (tutorialDialog != null) machine.ResetTutorialPromptedForNewSave();
            else MetaRuntime.MarkSaveStarted();
            if (continueItem != null) continueItem.gameObject.SetActive(false);
            RefreshRootNavigation(false);
            RefreshStartButtonLabel(false);
            PressSelected(machine.ConfirmNewGame());
        }
        private void StartRun()
        {
            if (InputLocked) return;
            if (machine.HasActiveSave && newGameDialog == null)
            {
                RunSaveRuntime.Delete();
                MetaRuntime.ResetProfileForNewSave();
                machine.ClearActiveSave();
                if (continueItem != null) continueItem.gameObject.SetActive(false);
                RefreshRootNavigation(false);
                RefreshStartButtonLabel(false);
            }
            if (!machine.HasActiveSave && tutorialDialog == null)
                MetaRuntime.MarkSaveStarted();
            PressSelected(machine.Start());
        }
        private void StartTutorial()
        {
            if (InputLocked) return;
            MetaRuntime.MarkSaveStarted();
            TutorialEvents.SetNextGameplayScene(TutorialEvents.FallbackTowerSceneName);
            PressSelected(machine.OpenTutorial());
        }
        private void AcceptTutorial()
        {
            if (InputLocked) return;
            MetaRuntime.LoadIfNeeded();
            MetaRuntime.Profile.MarkSaveStarted();
            MetaRuntime.Profile.MarkTutorialPrompted();
            MetaRuntime.Save();
            TutorialEvents.SetNextGameplayScene(TutorialEvents.FallbackTowerSceneName);
            PressSelected(machine.AcceptTutorial());
        }
        private void DeclineTutorial()
        {
            if (InputLocked) return;
            MetaRuntime.LoadIfNeeded();
            MetaRuntime.Profile.MarkSaveStarted();
            MetaRuntime.Profile.MarkTutorialPrompted();
            MetaRuntime.Save();
            PressSelected(machine.DeclineTutorial());
        }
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
            if (machine.State == MainMenuState.NewGameConfirm)
                return newGameDialog != null ? MatchDialog(newGameDialog, candidate) : null;
            if (machine.State == MainMenuState.TutorialPrompt)
                return tutorialDialog != null ? MatchDialog(tutorialDialog, candidate) : null;
            if (machine.State == MainMenuState.RevertPrompt)
                return MatchDialog(revertDialog, candidate);
            if (machine.State == MainMenuState.Altar)
                return altarPanel != null ? altarPanel.FindActive(candidate) : null;
            if (machine.State == MainMenuState.Root && continueItem != null
                && continueItem.gameObject == candidate
                && continueItem.gameObject.activeInHierarchy
                && continueItem.IsInteractable())
                return continueItem;
            if (machine.State == MainMenuState.Root && tutorialItem != null
                && tutorialItem.gameObject == candidate
                && tutorialItem.gameObject.activeInHierarchy
                && tutorialItem.IsInteractable())
                return tutorialItem;
            if (machine.State == MainMenuState.Settings && settingsPanel != null)
            {
                UnityEngine.UI.Selectable tab = settingsPanel.FindActiveTab(candidate);
                if (tab != null) return tab;
            }
            UnityEngine.UI.Selectable[] items = machine.State == MainMenuState.Settings ? settingsItems : rootItems;
            for (int i = 0; i < items.Length; i++)
                if (items[i].gameObject == candidate && items[i].gameObject.activeInHierarchy && items[i].IsInteractable()) return items[i];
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
