using System;
using System.Reflection;
using NUnit.Framework;
using RetroFPS.Settings;
using RetroFPS.Tutorial;
using RetroFPS.UI.HUD;
using RetroFPS.UI.Menu;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using RetroFPS.Run.Tutorial;
using RetroFPS.Run.Tower;
using RetroFPS.Combat.Navigation;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using SettingsService = RetroFPS.Settings.SettingsService;

namespace RetroFPS.Tests.EditMode
{
    /// <summary>EditMode tests for TutorialHintToastView behavior and TR/EN StringTable completeness.</summary>
    public sealed class TutorialUiAndSceneTests
    {
        private sealed class MemoryStore : ISettingsStore
        {
            public GameSettingsData Load(GameSettingsData defaults) => defaults;
            public void Write(GameSettingsData data) { }
            public void Save() { }
        }
        private sealed class DisplayStub : IDisplayApplier { public void Apply(WindowModeSetting mode, int width, int height) { } }
        private sealed class AudioStub : IAudioVolumeApplier { public void Apply(GameSettingsData data) { } }

        private ISettingsService _previousService;
        private SettingsService _service;
        private StringTable _combatTable;
        private StringTable _menuTable;
        private HudTheme _hudTheme;
        private MenuTheme _menuTheme;
        private TMP_FontAsset _font;
        private GameObject _root;
        private TutorialHintToastView _view;
        private CanvasGroup _cg;
        private Image _plate;
        private Image _accent;
        private TMP_Text _title;
        private TMP_Text _body;

        [SetUp]
        public void SetUp()
        {
            TutorialEvents.ResetForTesting();
            _previousService = (ISettingsService)typeof(GameSettings)
                .GetField("service", BindingFlags.NonPublic | BindingFlags.Static)?.GetValue(null);
            _service = new SettingsService(new MemoryStore(), new DisplayStub(), new AudioStub(),
                GameSettingsData.Defaults(1920, 1080, LanguageSetting.Turkish));
            GameSettings.SetServiceForTests(null);
            GameSettings.SetServiceForTests(_service);

            _combatTable = CreateCombatTable();
            _menuTable = ScriptableObject.CreateInstance<StringTable>();
            _menuTable.PopulateBilingualDefaults();
            Type mainMenuBuilder = Type.GetType("RetroFPS.Editor.MainMenuBuilder, RetroFPS.Editor", true);
            mainMenuBuilder.GetMethod("UpsertTutorialMenuStrings", BindingFlags.Public | BindingFlags.Static)
                ?.Invoke(null, new object[] { _menuTable });

            _menuTheme = ScriptableObject.CreateInstance<MenuTheme>();
            _hudTheme = ScriptableObject.CreateInstance<HudTheme>();
            var hudThemeSo = new SerializedObject(_hudTheme);
            hudThemeSo.FindProperty("menuTheme").objectReferenceValue = _menuTheme;
            hudThemeSo.ApplyModifiedPropertiesWithoutUndo();

            Font source = AssetDatabase.LoadAssetAtPath<Font>("Assets/TextMesh Pro/Fonts/LiberationSans.ttf");
            Assert.That(source, Is.Not.Null);
            _font = TMP_FontAsset.CreateFontAsset(source);

            _root = new GameObject("TutorialToastTest", typeof(RectTransform));
            _root.SetActive(false);
            _cg = _root.AddComponent<CanvasGroup>();
            _plate = _root.AddComponent<Image>();

            var accentGo = new GameObject("Accent", typeof(RectTransform));
            accentGo.transform.SetParent(_root.transform, false);
            _accent = accentGo.AddComponent<Image>();

            _title = CreateText("Title");
            _body = CreateText("Body");

            _view = _root.AddComponent<TutorialHintToastView>();
            _view.Configure(_cg, _plate, _accent, _title, _body, _combatTable, _hudTheme);

            CallPrivate(_view, "Awake");
            _root.SetActive(true);
            CallPrivate(_view, "OnEnable");
        }

        [TearDown]
        public void TearDown()
        {
            if (_view != null && _view.isActiveAndEnabled) CallPrivate(_view, "OnDisable");
            if (_root != null) Object.DestroyImmediate(_root);
            TutorialEvents.ResetForTesting();
            GameSettings.SetServiceForTests(null);
            if (_previousService != null) GameSettings.SetServiceForTests(_previousService);
            if (_combatTable != null) Object.DestroyImmediate(_combatTable);
            if (_menuTable != null) Object.DestroyImmediate(_menuTable);
            if (_hudTheme != null) Object.DestroyImmediate(_hudTheme);
            if (_menuTheme != null) Object.DestroyImmediate(_menuTheme);
            if (_font != null)
            {
                Texture2D[] atlases = _font.atlasTextures;
                Material mat = _font.material;
                Object.DestroyImmediate(_font);
                if (mat != null) Object.DestroyImmediate(mat);
                for (int i = 0; i < atlases.Length; i++)
                    if (atlases[i] != null) Object.DestroyImmediate(atlases[i]);
            }
        }

        [Test]
        public void DiscoveryHintsQueueDeduplicateAndAdvanceAfterFiveSeconds()
        {
            TutorialEvents.RaiseDiscoveryHint(TutorialHintId.KefaretAltar);
            TutorialEvents.RaiseDiscoveryHint(TutorialHintId.KefaretAltar);
            TutorialEvents.RaiseDiscoveryHint(TutorialHintId.CurseBlessingCards);

            Assert.That(_view.IsShowingToast, Is.True);
            Assert.That(_view.QueuedToastCount, Is.EqualTo(1));
            Assert.That(_title.text, Is.EqualTo(_combatTable.Get("hud.hint.kefaret_altar.title", LanguageSetting.Turkish)));
            Assert.That(_body.text, Is.EqualTo(_combatTable.Get("hud.hint.kefaret_altar.body", LanguageSetting.Turkish)));

            // Simulate toast expiry (5.0s total) via private timer advance to avoid engine Time.unscaledDeltaTime dependency.
            SetPrivate(_view, "_toastTimer", 5.05f);
            CallPrivate(_view, "Update");

            Assert.That(_view.IsShowingToast, Is.True);
            Assert.That(_view.QueuedToastCount, Is.Zero);
            Assert.That(_title.text, Is.EqualTo(_combatTable.Get("hud.hint.curse_cards.title", LanguageSetting.Turkish)));

            SetPrivate(_view, "_toastTimer", 5.05f);
            CallPrivate(_view, "Update");

            Assert.That(_view.IsShowingToast, Is.False);
            Assert.That(_cg.alpha, Is.EqualTo(0f));
        }

        [Test]
        public void StationPromptShowsCompletesWithFlashAndRespectsReduceMotionAndLanguage()
        {
            _service.SetReduceMotion(true);
            TutorialEvents.SetStationPrompt(true, "hud.tutorial.slide.title", "hud.tutorial.slide.body");

            Assert.That(_view.IsShowingStation, Is.True);
            Assert.That(_cg.alpha, Is.EqualTo(1f));
            Assert.That(_title.text, Is.EqualTo(_combatTable.Get("hud.tutorial.slide.title", LanguageSetting.Turkish)));
            Assert.That(_body.text, Is.EqualTo(_combatTable.Get("hud.tutorial.slide.body", LanguageSetting.Turkish)));

            _service.SetLanguage(LanguageSetting.English);
            Assert.That(_title.text, Is.EqualTo(_combatTable.Get("hud.tutorial.slide.title", LanguageSetting.English)));
            Assert.That(_body.text, Is.EqualTo(_combatTable.Get("hud.tutorial.slide.body", LanguageSetting.English)));

            TutorialEvents.RaiseStationCompleted("hud.tutorial.slide.title");
            Assert.That(_view.IsShowingStation, Is.True);
            Assert.That(_title.color.g, Is.GreaterThan(0.8f));

            SetPrivate(_view, "_completionTimer", 0.7f);
            CallPrivate(_view, "Update");

            Assert.That(_view.IsShowingStation, Is.False);
            Assert.That(_cg.alpha, Is.EqualTo(0f));
        }

        [Test]
        public void StationCompletionAfterImmediateHideStillFlashesGoldEmeraldBeforeHiding()
        {
            TutorialEvents.SetStationPrompt(true, "hud.tutorial.blade_lunge.title", "hud.tutorial.blade_lunge.body");
            SetPrivate(_view, "_stationAlpha", 1f);
            TutorialEvents.SetStationPrompt(false, null, null);
            TutorialEvents.RaiseStationCompleted("hud.tutorial.blade_lunge.title");

            Assert.That(_view.IsShowingStation, Is.True);
            Assert.That(_cg.alpha, Is.EqualTo(1f));
            Assert.That(_title.color.g, Is.GreaterThan(0.8f));

            _service.SetReduceMotion(true);
            SetPrivate(_view, "_completionTimer", 0.7f);
            CallPrivate(_view, "Update");

            Assert.That(_view.IsShowingStation, Is.False);
            Assert.That(_cg.alpha, Is.EqualTo(0f));
        }

        [Test]
        public void AllTutorialAndDiscoveryKeysExistInTurkishAndEnglish()
        {
            foreach (TutorialHintId id in Enum.GetValues(typeof(TutorialHintId)))
            {
                string titleKey = TutorialHintCatalog.GetTitleKey(id);
                string bodyKey = TutorialHintCatalog.GetBodyKey(id);
                AssertBilingual(_combatTable, titleKey);
                AssertBilingual(_combatTable, bodyKey);
            }

            string[] hudTutorialKeys =
            {
                "hud.tutorial.slide.title",
                "hud.tutorial.slide.body",
                "hud.tutorial.jump.title",
                "hud.tutorial.jump.body",
                "hud.tutorial.blade_lunge.title",
                "hud.tutorial.blade_lunge.body",
                "hud.tutorial.blade_slam.title",
                "hud.tutorial.blade_slam.body",
                "hud.tutorial.arbalest_primary.title",
                "hud.tutorial.arbalest_primary.body",
                "hud.tutorial.arbalest.title",
                "hud.tutorial.arbalest.body",
                "hud.tutorial.arbalest_retry.title",
                "hud.tutorial.arbalest_retry.body",
                "hud.tutorial.shotgun.title",
                "hud.tutorial.shotgun.body",
                "hud.tutorial.blast.title",
                "hud.tutorial.blast.body",
                "hud.tutorial.wave1.title",
                "hud.tutorial.wave1.body",
                "hud.tutorial.wave2.title",
                "hud.tutorial.wave2.body",
                "hud.tutorial.cards.title",
                "hud.tutorial.cards.body",
                "hud.tutorial.sanctum.title",
                "hud.tutorial.sanctum.body",
                "hud.tutorial.parry.title", "hud.tutorial.parry.body", "hud.tutorial.completed"
            };
            foreach (string key in hudTutorialKeys) AssertBilingual(_combatTable, key);

            string[] menuTutorialKeys =
            {
                "menu.tutorial", "menu.tutorial_prompt", "menu.tutorial_yes", "menu.tutorial_no",
                "pause.skip_tutorial", "pause.skip_tutorial_prompt",
                "settings.tutorial_hints", "settings.reset_hints", "settings.reset_hints_done"
            };
            foreach (string key in menuTutorialKeys) AssertBilingual(_menuTable, key);
        }

        [Test]
        public void SavedSceneHasSafeTriggersBakedNavigationAndInactiveWaves()
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/Tutorial.unity");
            try
            {
                TutorialDirector director = null;
                int stations = 0, pads = 0, anchors = 0;
                foreach (var root in scene.GetRootGameObjects())
                {
                    Assert.IsNull(root.GetComponentInChildren<RetroFPS.Run.RunDirector>(true));
                    if (root.TryGetComponent<TutorialDirector>(out var owner)) director = owner;
                    foreach (var station in root.GetComponentsInChildren<TutorialStationTrigger>(true))
                    {
                        stations++;
                        var box = station.GetComponent<BoxCollider>();
                        Assert.IsTrue(box.isTrigger);
                        foreach (float z in new[] { 0f, 32f, 64f, 98f, 134f, 172f })
                            Assert.GreaterOrEqual(Mathf.Abs(station.transform.position.z - z) - box.size.z / 2, 2.6f);
                    }
                    if (root.name == "TutorialLevel")
                    {
                        foreach (string part in new[] { "LowArch", "ArchTrim" })
                        {
                            var beam = root.transform.Find("Geometry/" + part).GetComponent<BoxCollider>();
                            var scale = beam.transform.lossyScale;
                            Assert.That(beam.size.z * scale.z, Is.InRange(1f, 1.4f));
                            Assert.AreEqual(1.45f, beam.transform.position.y - beam.size.y * scale.y / 2 - 4f, 0.001f);
                        }
                    }
                    pads += root.GetComponentsInChildren<TowerJumpPad>(true).Length;
                    foreach (var hook in root.GetComponentsInChildren<TowerHookAnchor>(true))
                    {
                        Assert.IsFalse(hook.ConsumesWill);
                        anchors++;
                    }
                }
                Assert.AreEqual(6, stations);
                Assert.AreEqual(3, pads);
                Assert.AreEqual(2, anchors);
                Assert.IsNotNull(director);
                var bake = new SerializedObject(director.GetComponent<RuntimeNavMeshBaker>());
                Assert.IsTrue(bake.FindProperty("bakeOnStart").boolValue);
                var data = new SerializedObject(director);
                foreach (string key in new[] { "cardCatalog", "playerMovement", "weaponController", "playerHealth", "ammoInventory" })
                    Assert.IsNotNull(data.FindProperty(key).objectReferenceValue, key);
                var portal = (GameObject)data.FindProperty("portal").objectReferenceValue;
                Assert.IsFalse(portal.activeSelf);
                Assert.IsTrue(portal.GetComponent<BoxCollider>().isTrigger);
                Assert.IsNotNull(portal.GetComponent<TutorialPortalInteractable>());
                Assert.IsNull(new SerializedObject(portal.GetComponent<TutorialPortalInteractable>()).FindProperty("promptKey"));
                Assert.AreEqual(3, data.FindProperty("gates").arraySize);
                var encounters = data.FindProperty("waves");
                int[] sizes = { 1, 3, 2, 3, 3, 2, 4, 5, 1, 1 };
                Assert.AreEqual(sizes.Length, encounters.arraySize);
                for (int i = 0; i < sizes.Length; i++)
                {
                    var actors = encounters.GetArrayElementAtIndex(i).FindPropertyRelative("actors");
                    Assert.AreEqual(sizes[i], actors.arraySize);
                    int eyes = 0;
                    for (int j = 0; j < actors.arraySize; j++)
                    {
                        var actor = (GameObject)actors.GetArrayElementAtIndex(j).objectReferenceValue;
                        Assert.IsFalse(actor.activeSelf);
                        if (i >= 8) Assert.IsTrue(new SerializedObject(actor.GetComponent<RetroFPS.Combat.EnemyHealthDropper>())
                            .FindProperty("guaranteedPair").boolValue);
                        if (actor.TryGetComponent<FlyingEyeAI>(out _)) eyes++;
                        else Assert.IsNotNull(actor.GetComponent<BasicEnemyAI>());
                    }
                    Assert.AreEqual(i == 7 ? 2 : i >= 5 ? 1 : 0, eyes);
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        private static void AssertBilingual(StringTable table, string key)
        {
            Assert.That(table.ContainsKey(key), Is.True, key);
            string tr = table.Get(key, LanguageSetting.Turkish);
            string en = table.Get(key, LanguageSetting.English);
            Assert.That(string.IsNullOrWhiteSpace(tr), Is.False, key + " TR");
            Assert.That(string.IsNullOrWhiteSpace(en), Is.False, key + " EN");
            Assert.That(tr, Is.Not.EqualTo(key), key + " TR fallback");
            Assert.That(en, Is.Not.EqualTo(key), key + " EN fallback");
        }

        private static StringTable CreateCombatTable()
        {
            var table = ScriptableObject.CreateInstance<StringTable>();
            Type builder = Type.GetType("RetroFPS.Editor.CombatHudBuilder, RetroFPS.Editor", true);
            FieldInfo field = builder.GetField("strings", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.That(field, Is.Not.Null);
            object previous = field.GetValue(null);
            try
            {
                field.SetValue(null, table);
                MethodInfo populate = builder.GetMethod("PopulateStrings", BindingFlags.NonPublic | BindingFlags.Static);
                Assert.That(populate, Is.Not.Null);
                populate.Invoke(null, null);
            }
            finally
            {
                field.SetValue(null, previous);
            }
            return table;
        }

        private TMP_Text CreateText(string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(_root.transform, false);
            var text = go.AddComponent<TextMeshProUGUI>();
            text.font = _font;
            text.fontSize = 20f;
            return text;
        }

        private static void CallPrivate(object target, string method) =>
            target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(target, null);

        private static void SetPrivate(object target, string field, object value) =>
            target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(target, value);
    }
}
