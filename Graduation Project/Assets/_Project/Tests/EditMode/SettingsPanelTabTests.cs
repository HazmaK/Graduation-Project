using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using RetroFPS.UI.Menu;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace RetroFPS.Tests
{
    /// <summary>EditMode tests for tabbed SettingsPanelView navigation, framed button visuals, and cycle switches.</summary>
    public sealed class SettingsPanelTabTests
    {
        private readonly List<Object> _cleanup = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            for (int i = _cleanup.Count - 1; i >= 0; i--)
            {
                if (_cleanup[i] != null) Object.DestroyImmediate(_cleanup[i]);
            }
            _cleanup.Clear();
        }

        [Test]
        public void SelectTabTogglesExactRowsKeepsBackActiveAndWrapsNavigation()
        {
            SettingsPanelView view = CreateTabbedSettingsPanel(out Selectable[] selectables);

            view.SelectTab(0, moveFocus: false);
            AssertTabState(view, selectables, 0, new[] { 0, 1, 6, 13 });

            view.SelectTab(1, moveFocus: false);
            AssertTabState(view, selectables, 1, new[] { 2, 3, 4, 5, 13 });

            view.SelectTab(2, moveFocus: false);
            AssertTabState(view, selectables, 2, new[] { 7, 8, 9, 10, 11, 12, 13 });
        }

        [Test]
        public void SelectTabForActivatesOwningTab()
        {
            SettingsPanelView view = CreateTabbedSettingsPanel(out Selectable[] selectables);

            view.SelectTab(0, moveFocus: false);
            Assert.That(view.ActiveTab, Is.EqualTo(0));

            view.SelectTabFor(view.WindowModeRow);
            Assert.That(view.ActiveTab, Is.EqualTo(2));

            view.SelectTab(0, moveFocus: false);
            view.SelectTabFor(view.ResolutionRow);
            Assert.That(view.ActiveTab, Is.EqualTo(2));

            view.SelectTabFor(view.MasterVolumeRow);
            Assert.That(view.ActiveTab, Is.EqualTo(1));

            view.SelectTabFor(selectables[0]); // Language
            Assert.That(view.ActiveTab, Is.EqualTo(0));

            view.SelectTabFor(selectables[13]); // Back has no owning tab
            Assert.That(view.ActiveTab, Is.EqualTo(0));
        }

        [Test]
        public void MenuFocusVisualSwapsFramedButtonSpritesAcrossIdleHoverPressedHover()
        {
            MenuTheme theme = ScriptableObject.CreateInstance<MenuTheme>();
            _cleanup.Add(theme);
            Sprite idle = CreateDummySprite("BtnIdle");
            Sprite hover = CreateDummySprite("BtnHover");
            Sprite pressed = CreateDummySprite("BtnPressed");

            GameObject go = new GameObject("FramedButton", typeof(RectTransform), typeof(Image), typeof(Button));
            _cleanup.Add(go);
            go.SetActive(false);

            GameObject frameGo = new GameObject("ButtonFrame", typeof(RectTransform), typeof(Image));
            frameGo.transform.SetParent(go.transform, false);
            Image buttonFrame = frameGo.GetComponent<Image>();

            GameObject labelGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            labelGo.transform.SetParent(go.transform, false);
            TMP_Text label = labelGo.GetComponent<TextMeshProUGUI>();

            MenuFocusVisual visual = go.AddComponent<MenuFocusVisual>();
            var so = new SerializedObject(visual);
            so.FindProperty("theme").objectReferenceValue = theme;
            so.FindProperty("selectable").objectReferenceValue = go.GetComponent<Button>();
            so.FindProperty("label").objectReferenceValue = label;
            so.FindProperty("buttonFrame").objectReferenceValue = buttonFrame;
            so.FindProperty("idleSprite").objectReferenceValue = idle;
            so.FindProperty("hoverSprite").objectReferenceValue = hover;
            so.FindProperty("pressedSprite").objectReferenceValue = pressed;
            so.FindProperty("hideSigilWhenFramed").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();

            MethodInfo awake = typeof(MenuFocusVisual).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic);
            MethodInfo resetPress = typeof(MenuFocusVisual).GetMethod("ResetPress", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(awake, Is.Not.Null);
            Assert.That(resetPress, Is.Not.Null);

            awake.Invoke(visual, null);
            Assert.That(buttonFrame.sprite, Is.EqualTo(idle));

            visual.OnSelect(null);
            Assert.That(buttonFrame.sprite, Is.EqualTo(hover));

            visual.Press();
            Assert.That(buttonFrame.sprite, Is.EqualTo(pressed));

            resetPress.Invoke(visual, null);
            Assert.That(buttonFrame.sprite, Is.EqualTo(hover));
        }

        [Test]
        public void MenuCycleRowShowsSwitchVisualOnlyForTwoOptionRows()
        {
            Sprite offSprite = CreateDummySprite("SwitchOff");
            Sprite onSprite = CreateDummySprite("SwitchOn");

            GameObject go = new GameObject("CycleRow", typeof(RectTransform), typeof(Image));
            _cleanup.Add(go);
            go.SetActive(false);

            GameObject valueGo = new GameObject("Value", typeof(RectTransform), typeof(TextMeshProUGUI));
            valueGo.transform.SetParent(go.transform, false);
            TMP_Text valueLabel = valueGo.GetComponent<TextMeshProUGUI>();

            GameObject switchGo = new GameObject("SwitchVisual", typeof(RectTransform), typeof(Image));
            switchGo.transform.SetParent(go.transform, false);
            Image toggleVisual = switchGo.GetComponent<Image>();
            toggleVisual.enabled = false;

            MenuCycleRow row = go.AddComponent<MenuCycleRow>();
            var so = new SerializedObject(row);
            so.FindProperty("valueLabel").objectReferenceValue = valueLabel;
            so.FindProperty("toggleVisual").objectReferenceValue = toggleVisual;
            so.FindProperty("switchOffSprite").objectReferenceValue = offSprite;
            so.FindProperty("switchOnSprite").objectReferenceValue = onSprite;
            so.ApplyModifiedPropertiesWithoutUndo();

            row.SetOptions(new[] { "OFF", "ON" });
            row.SetIndex(0);
            Assert.That(toggleVisual.enabled, Is.True);
            Assert.That(toggleVisual.sprite, Is.EqualTo(offSprite));

            row.SetIndex(1);
            Assert.That(toggleVisual.enabled, Is.True);
            Assert.That(toggleVisual.sprite, Is.EqualTo(onSprite));

            row.SetOptions(new[] { "Fullscreen", "Borderless", "Windowed" });
            row.SetIndex(0);
            Assert.That(toggleVisual.enabled, Is.False);
        }

        private SettingsPanelView CreateTabbedSettingsPanel(out Selectable[] selectables)
        {
            MenuTheme theme = ScriptableObject.CreateInstance<MenuTheme>();
            _cleanup.Add(theme);

            GameObject panelGo = new GameObject("SettingsPanel", typeof(RectTransform), typeof(CanvasGroup));
            _cleanup.Add(panelGo);
            panelGo.SetActive(false);
            SettingsPanelView view = panelGo.AddComponent<SettingsPanelView>();

            string[] names =
            {
                "Language", "Difficulty",
                "Slider0", "Slider1", "Slider2", "Slider3", "Slider4",
                "Cycle0", "Cycle1", "Cycle2", "Cycle3",
                "Slider5", "Slider6", "Back"
            };
            selectables = new Selectable[names.Length];
            var sliders = new MenuSlider[5];
            MenuCycleRow language = null, difficulty = null, windowMode = null, resolution = null, reduceMotion = null, postProcessing = null;
            MenuSlider brightness = null, screenEffects = null;

            for (int i = 0; i < names.Length; i++)
            {
                GameObject rowGo = new GameObject(names[i], typeof(RectTransform), typeof(Image));
                rowGo.transform.SetParent(panelGo.transform, false);
                if (names[i].StartsWith("Slider"))
                {
                    MenuSlider slider = rowGo.AddComponent<MenuSlider>();
                    selectables[i] = slider;
                    int idx = int.Parse(names[i].Substring("Slider".Length));
                    if (idx < 5) sliders[idx] = slider;
                    else if (idx == 5) brightness = slider;
                    else screenEffects = slider;
                }
                else if (names[i] == "Back")
                {
                    selectables[i] = rowGo.AddComponent<Button>();
                }
                else
                {
                    MenuCycleRow cycle = rowGo.AddComponent<MenuCycleRow>();
                    selectables[i] = cycle;
                    if (names[i] == "Language") language = cycle;
                    else if (names[i] == "Difficulty") difficulty = cycle;
                    else if (names[i] == "Cycle0") windowMode = cycle;
                    else if (names[i] == "Cycle1") resolution = cycle;
                    else if (names[i] == "Cycle2") reduceMotion = cycle;
                    else if (names[i] == "Cycle3") postProcessing = cycle;
                }
            }

            var tabButtons = new Button[3];
            var tabBackgrounds = new Image[3];
            var tabLabels = new TMP_Text[3];
            for (int t = 0; t < 3; t++)
            {
                GameObject tabGo = new GameObject("Tab" + t, typeof(RectTransform), typeof(Image), typeof(Button));
                tabGo.transform.SetParent(panelGo.transform, false);
                tabButtons[t] = tabGo.GetComponent<Button>();
                tabBackgrounds[t] = tabGo.GetComponent<Image>();
                GameObject lblGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
                lblGo.transform.SetParent(tabGo.transform, false);
                tabLabels[t] = lblGo.GetComponent<TextMeshProUGUI>();
            }

            int[] rowTabs = { 0, 0, 1, 1, 1, 1, 0, 2, 2, 2, 2, 2, 2 };
            var so = new SerializedObject(view);
            so.FindProperty("theme").objectReferenceValue = theme;
            so.FindProperty("group").objectReferenceValue = panelGo.GetComponent<CanvasGroup>();
            so.FindProperty("language").objectReferenceValue = language;
            so.FindProperty("difficulty").objectReferenceValue = difficulty;
            so.FindProperty("windowMode").objectReferenceValue = windowMode;
            so.FindProperty("resolution").objectReferenceValue = resolution;
            so.FindProperty("reduceMotion").objectReferenceValue = reduceMotion;
            SerializedProperty showReduceProp = so.FindProperty("showReduceMotionRow");
            if (showReduceProp != null) showReduceProp.boolValue = true;
            so.FindProperty("postProcessing").objectReferenceValue = postProcessing;
            so.FindProperty("brightness").objectReferenceValue = brightness;
            so.FindProperty("screenEffects").objectReferenceValue = screenEffects;

            SetObjectArray(so.FindProperty("sliders"), sliders);
            SetObjectArray(so.FindProperty("orderedSelectables"), selectables);
            SetObjectArray(so.FindProperty("tabButtons"), tabButtons);
            SetObjectArray(so.FindProperty("tabBackgrounds"), tabBackgrounds);
            SetObjectArray(so.FindProperty("tabLabels"), tabLabels);

            SerializedProperty rowTabsProp = so.FindProperty("rowTabs");
            rowTabsProp.arraySize = rowTabs.Length;
            for (int i = 0; i < rowTabs.Length; i++) rowTabsProp.GetArrayElementAtIndex(i).intValue = rowTabs[i];
            so.ApplyModifiedPropertiesWithoutUndo();

            return view;
        }

        private static void AssertTabState(SettingsPanelView view, Selectable[] selectables, int expectedTab, int[] expectedActiveIndices)
        {
            Assert.That(view.ActiveTab, Is.EqualTo(expectedTab));
            var expectedSet = new HashSet<int>(expectedActiveIndices);
            for (int i = 0; i < selectables.Length; i++)
            {
                Assert.That(selectables[i].gameObject.activeSelf, Is.EqualTo(expectedSet.Contains(i)), selectables[i].name);
            }

            int count = expectedActiveIndices.Length;
            for (int i = 0; i < count; i++)
            {
                Selectable current = selectables[expectedActiveIndices[i]];
                Selectable prev = selectables[expectedActiveIndices[(i + count - 1) % count]];
                Selectable next = selectables[expectedActiveIndices[(i + 1) % count]];
                Assert.That(current.navigation.mode, Is.EqualTo(Navigation.Mode.Explicit), current.name);
                Assert.That(current.navigation.selectOnUp, Is.EqualTo(prev), current.name);
                Assert.That(current.navigation.selectOnDown, Is.EqualTo(next), current.name);
            }
        }

        private Sprite CreateDummySprite(string name)
        {
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false) { name = name };
            var sprite = Sprite.Create(tex, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f), 100f);
            sprite.name = name;
            _cleanup.Add(sprite);
            _cleanup.Add(tex);
            return sprite;
        }

        private static void SetObjectArray<T>(SerializedProperty arrayProp, T[] items) where T : Object
        {
            arrayProp.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++) arrayProp.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        }
    }
}
