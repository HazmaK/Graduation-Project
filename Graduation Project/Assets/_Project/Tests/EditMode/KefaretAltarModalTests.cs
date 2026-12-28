using NUnit.Framework;
using RetroFPS.Meta;
using RetroFPS.Pause;
using RetroFPS.Run;
using RetroFPS.Settings;
using RetroFPS.Stats;
using RetroFPS.UI.HUD;
using RetroFPS.UI.Menu;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RetroFPS.Tests.EditMode
{
    /// <summary>Covers RunEvents altar contracts, InGameAltarModalView pause/prompt lifecycle, and live meta stat syncing.</summary>
    public sealed class KefaretAltarModalTests
    {
        private LocalizationHudTestContext _context;
        private GameObject _root;
        private GameObject _modalLayer;
        private GameObject _panelRoot;
        private GameObject _promptRoot;
        private TMP_Text _promptLabel;
        private Button _backButton;
        private AltarPanelView _altarPanel;
        private InGameAltarModalView _modalView;
        private IPauseService _previousPause;
        private PauseSnapshot _originalSnapshot;

        [SetUp]
        public void SetUp()
        {
            _originalSnapshot = new PauseSnapshot(Time.timeScale, Time.fixedDeltaTime, AudioListener.pause, (int)Cursor.lockState, Cursor.visible);
            _previousPause = GamePause.Service;
            GamePause.SetService(null);
            MetaRuntime.ResetForTesting();
            RunEvents.SetCurrentRun(null);
            RunEvents.RaiseAltarModalClosed();

            _context = new LocalizationHudTestContext();
            _root = new GameObject("KefaretAltarModalTests");
            _root.SetActive(false);

            _modalLayer = new GameObject("AltarModalLayer");
            _modalLayer.transform.SetParent(_root.transform, false);
            _modalLayer.SetActive(false);

            _panelRoot = new GameObject("AltarPanel");
            _panelRoot.transform.SetParent(_modalLayer.transform, false);
            _panelRoot.SetActive(false);

            var backGo = new GameObject("BackButton");
            backGo.transform.SetParent(_panelRoot.transform, false);
            backGo.AddComponent<Image>();
            _backButton = backGo.AddComponent<Button>();

            _altarPanel = _panelRoot.AddComponent<AltarPanelView>();
            LocalizationHudTestContext.Set(_altarPanel, "strings", _context.Table);
            LocalizationHudTestContext.Set(_altarPanel, "panelRoot", _panelRoot);
            LocalizationHudTestContext.Set(_altarPanel, "backButton", _backButton);

            _promptRoot = new GameObject("AltarPrompt");
            _promptRoot.transform.SetParent(_root.transform, false);
            _promptRoot.SetActive(false);
            _promptLabel = _promptRoot.AddComponent<TextMeshProUGUI>();

            _modalView = _root.AddComponent<InGameAltarModalView>();
            LocalizationHudTestContext.Set(_modalView, "modalLayer", _modalLayer);
            LocalizationHudTestContext.Set(_modalView, "altarPanel", _altarPanel);
            LocalizationHudTestContext.Set(_modalView, "promptRoot", _promptRoot);
            LocalizationHudTestContext.Set(_modalView, "promptLabel", _promptLabel);
            LocalizationHudTestContext.Set(_modalView, "strings", _context.Table);

            _root.SetActive(true);
            LocalizationHudTestContext.Call(_altarPanel, "Awake");
            LocalizationHudTestContext.Call(_modalView, "OnEnable");
        }

        [TearDown]
        public void TearDown()
        {
            if (_modalView != null) LocalizationHudTestContext.Call(_modalView, "OnDisable");
            if (_altarPanel != null) LocalizationHudTestContext.Call(_altarPanel, "OnDisable");
            if (_root != null) Object.DestroyImmediate(_root);

            RunEvents.RaiseAltarModalClosed();
            RunEvents.SetCurrentRun(null);
            MetaRuntime.ResetForTesting();
            _context?.Dispose();

            GamePause.SetService(_previousPause);
            Time.timeScale = _originalSnapshot.TimeScale;
            Time.fixedDeltaTime = _originalSnapshot.FixedDeltaTime;
            AudioListener.pause = _originalSnapshot.AudioPaused;
            Cursor.lockState = (CursorLockMode)_originalSnapshot.CursorLockMode;
            Cursor.visible = _originalSnapshot.CursorVisible;
        }

        [Test]
        public void RunEvents_AltarModalAndPromptEvents_DeduplicateAndForwardState()
        {
            int opened = 0;
            int closed = 0;
            int promptEvents = 0;
            bool lastPrompt = false;

            void OnOpened() => opened++;
            void OnClosed() => closed++;
            void OnPrompt(bool visible) { promptEvents++; lastPrompt = visible; }

            RunEvents.OnAltarModalOpened += OnOpened;
            RunEvents.OnAltarModalClosed += OnClosed;
            RunEvents.OnAltarPromptChanged += OnPrompt;
            try
            {
                Assert.That(RunEvents.IsAltarModalOpen, Is.False);
                RunEvents.RaiseAltarModalClosed();
                Assert.That(closed, Is.Zero);

                RunEvents.RaiseAltarModalOpened();
                RunEvents.RaiseAltarModalOpened();
                Assert.That(RunEvents.IsAltarModalOpen, Is.True);
                Assert.That(opened, Is.EqualTo(1));

                RunEvents.RaiseAltarModalClosed();
                RunEvents.RaiseAltarModalClosed();
                Assert.That(RunEvents.IsAltarModalOpen, Is.False);
                Assert.That(closed, Is.EqualTo(1));

                RunEvents.RaiseAltarPromptChanged(true);
                Assert.That(promptEvents, Is.EqualTo(1));
                Assert.That(lastPrompt, Is.True);

                RunEvents.RaiseAltarPromptChanged(false);
                Assert.That(promptEvents, Is.EqualTo(2));
                Assert.That(lastPrompt, Is.False);
            }
            finally
            {
                RunEvents.OnAltarModalOpened -= OnOpened;
                RunEvents.OnAltarModalClosed -= OnClosed;
                RunEvents.OnAltarPromptChanged -= OnPrompt;
            }
        }

        [Test]
        public void Modal_PausesEnvironmentRestoresOnBackAndLocalizesPrompt()
        {
            var priorService = new StubPauseService();
            GamePause.SetService(priorService);
            Time.timeScale = 0.42f;
            AudioListener.pause = false;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;

            RunEvents.RaiseAltarPromptChanged(true);
            Assert.That(_promptRoot.activeSelf, Is.True);
            Assert.That(_promptLabel.text, Is.EqualTo("[E] KEFARET SUNA\u011eI"));

            _context.Service.SetLanguage(LanguageSetting.English);
            Assert.That(_promptLabel.text, Is.EqualTo("[E] PENANCE ALTAR"));

            int closedCount = 0;
            void OnClosed() => closedCount++;
            RunEvents.OnAltarModalClosed += OnClosed;
            try
            {
                RunEvents.RaiseAltarModalOpened();
                Assert.That(_modalView.IsOpen, Is.True);
                Assert.That(_modalLayer.activeSelf, Is.True);
                Assert.That(_altarPanel.IsOpen, Is.True);
                Assert.That(_promptRoot.activeSelf, Is.False);
                Assert.That(Time.timeScale, Is.Zero);
                Assert.That(AudioListener.pause, Is.True);
                Assert.That(Cursor.lockState, Is.EqualTo(CursorLockMode.None));
                Assert.That(Cursor.visible, Is.True);
                Assert.That(GamePause.IsSimulationBlocked, Is.True);
                Assert.That(GamePause.IsGameplayInputBlocked, Is.True);
                Assert.That(priorService.CancelCount, Is.EqualTo(1));

                RunEvents.RaiseAltarPromptChanged(true);
                Assert.That(_promptRoot.activeSelf, Is.False);

                _backButton.onClick.Invoke();

                Assert.That(_modalView.IsOpen, Is.False);
                Assert.That(_modalLayer.activeSelf, Is.False);
                Assert.That(_altarPanel.IsOpen, Is.False);
                Assert.That(RunEvents.IsAltarModalOpen, Is.False);
                Assert.That(closedCount, Is.EqualTo(1));
                Assert.That(Time.timeScale, Is.EqualTo(0.42f));
                Assert.That(AudioListener.pause, Is.False);
                Assert.That(Cursor.lockState, Is.EqualTo(CursorLockMode.Locked));
                Assert.That(Cursor.visible, Is.False);
                Assert.That(GamePause.Service, Is.SameAs(priorService));
            }
            finally
            {
                RunEvents.OnAltarModalClosed -= OnClosed;
            }
        }

        [Test]
        public void Modal_LiveAppliesBloodVeinAndFateDiceToActiveRunWhileOpen()
        {
            var profile = new MetaProfileData();
            profile.AddSoulShards(2000);
            MetaRuntime.SetForTesting(profile);

            var run = new RunState(99);
            RunEvents.SetCurrentRun(run);
            Assert.That(run.Stats.Evaluate(StatId.MaxHealth, 100f), Is.EqualTo(100f));
            Assert.That(run.RerollsRemaining, Is.EqualTo(RunState.DefaultRerollsPerRun));
            Assert.That(run.CardChoiceCount, Is.EqualTo(2));

            RunEvents.RaiseAltarModalOpened();
            Assert.That(_modalView.IsOpen, Is.True);

            Assert.That(MetaRuntime.TryPurchase(MetaUpgradeId.BloodVein), Is.True);
            Assert.That(run.Stats.Evaluate(StatId.MaxHealth, 100f), Is.EqualTo(110f));

            Assert.That(MetaRuntime.TryPurchase(MetaUpgradeId.BloodVein), Is.True);
            Assert.That(MetaRuntime.TryPurchase(MetaUpgradeId.BloodVein), Is.True);
            Assert.That(run.Stats.Evaluate(StatId.MaxHealth, 100f), Is.EqualTo(120f));

            Assert.That(MetaRuntime.TryPurchase(MetaUpgradeId.FateDice), Is.True);
            Assert.That(run.RerollsRemaining, Is.EqualTo(2));
            Assert.That(run.CardChoiceCount, Is.EqualTo(2));

            Assert.That(MetaRuntime.TryPurchase(MetaUpgradeId.FateDice), Is.True);
            Assert.That(run.RerollsRemaining, Is.EqualTo(2));
            Assert.That(run.CardChoiceCount, Is.EqualTo(3));

            Assert.That(MetaRuntime.TryPurchase(MetaUpgradeId.FateDice), Is.True);
            Assert.That(run.RerollsRemaining, Is.EqualTo(3));
            Assert.That(run.CardChoiceCount, Is.EqualTo(3));

            _modalView.Close();
            Assert.That(_modalView.IsOpen, Is.False);

            var nextRun = new RunState(100);
            RunEvents.SetCurrentRun(nextRun);
            Assert.That(MetaRuntime.TryPurchase(MetaUpgradeId.WindStep), Is.True);
            Assert.That(nextRun.Stats.Count, Is.Zero);
        }

        [Test]
        public void Modal_ForceClosesOnTrueDeathAndKeepsCursorFree()
        {
            RunEvents.RaiseAltarModalOpened();
            Assert.That(_modalView.IsOpen, Is.True);

            RunEvents.RaiseTrueDeath();

            Assert.That(_modalView.IsOpen, Is.False);
            Assert.That(_modalLayer.activeSelf, Is.False);
            Assert.That(RunEvents.IsAltarModalOpen, Is.False);
            Assert.That(Cursor.lockState, Is.EqualTo(CursorLockMode.None));
            Assert.That(Cursor.visible, Is.True);
        }

        private sealed class StubPauseService : IPauseService
        {
            public int CancelCount { get; private set; }
            public bool IsPaused => false;
            public bool SimulationBlocked => false;
            public bool GameplayInputBlocked => false;
            public event System.Action Changed { add { } remove { } }
            public bool TryPause(bool gameplayScene, bool playerAlive, bool trueDeathOpen, bool sceneLoadInProgress, bool phaseAllowsPause) => false;
            public void Resume() { }
            public void CancelForExclusiveFlow() => CancelCount++;
            public bool PrepareSceneLeave() => false;
        }
    }
}
