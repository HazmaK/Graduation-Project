using System;
using RetroFPS.UI.Menu;
using RetroFPS.Settings;
using TMPro;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using static RetroFPS.Editor.MainMenuBuilder;

namespace RetroFPS.Editor
{
    /// <summary>Single settings authoring path; extracts existing authored rows without writing any scene.</summary>
    public static class SharedSettingsPanelBuilder
    {
        /// <summary>The nested settings asset used by both menu hosts.</summary>
        public const string PrefabPath = "Assets/_Project/Prefabs/UI/Shared/SettingsPanel.prefab";
        private const string CanvasPath = "Assets/_Project/Prefabs/UI/MainMenu/MainMenuCanvas.prefab";
        private static MenuTheme theme;
        private static StringTable strings;

        private static UiSkinCatalog Skin => theme != null ? theme.Skin : null;

        /// <summary>Creates or validates the asset, preserving existing GUIDs, copy, styling and row values.</summary>
        public static GameObject Build()
        {
            theme = AssetDatabase.LoadAssetAtPath<MenuTheme>("Assets/_Project/Data/UI/MenuTheme_KanVeKemik.asset");
            strings = AssetDatabase.LoadAssetAtPath<StringTable>("Assets/_Project/Data/UI/StringTable_MainMenu_tr.asset");
            if (theme == null || strings == null) throw new InvalidOperationException("Main-menu theme and strings must exist before settings extraction.");
            UiPixelQuestImporter.EnsureSkinCatalog(false);
            if (strings.PopulateBilingualDefaults())
            {
                EditorUtility.SetDirty(strings);
                AssetDatabase.SaveAssetIfDirty(strings);
            }
            UpsertTutorialMenuStrings(strings);
            AssetDatabase.SaveAssetIfDirty(strings);
            UseSharedPresentation(theme, strings);
            if (!AssetDatabase.IsValidFolder("Assets/_Project/Prefabs/UI/Shared"))
                AssetDatabase.CreateFolder("Assets/_Project/Prefabs/UI", "Shared");
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            GameObject root = null;
            bool loaded = existing != null;
            try
            {
                if (loaded) root = PrefabUtility.LoadPrefabContents(PrefabPath);
                else
                {
                    GameObject canvas = AssetDatabase.LoadAssetAtPath<GameObject>(CanvasPath);
                    Transform inline = canvas != null ? canvas.transform.Find("SafeArea/SettingsPanel") : null;
                    root = inline != null ? Object.Instantiate(inline.gameObject) : AuthorPanel();
                    root.name = "SettingsPanel";
                }
                root.SetActive(false);
                SettingsPanelView view = root.GetComponent<SettingsPanelView>();
                UpgradePostFxRows(root);
                UiFontBuilder.SyncStaleFonts(root, theme.UiFont, forceAllToUiFont: true);
                Set(view, "group", root.GetComponent<CanvasGroup>());
                var order = Ordered(root.transform);
                Wrap(order);
                SetArray(view, "orderedSelectables", order);
                ValidateSettingsLayout((RectTransform)root.transform);
                root.SetActive(true);
                Save(root, PrefabPath);
            }
            finally
            {
                if (root != null) { if (loaded) PrefabUtility.UnloadPrefabContents(root); else Object.DestroyImmediate(root); }
            }
            return AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        }

        /// <summary>Replaces only the obsolete inline subtree, retaining canvas, root list and dialog local IDs.</summary>
        public static void PatchMainMenuCanvas()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(CanvasPath) == null)
                throw new InvalidOperationException("MainMenuCanvas.prefab is missing.");
            GameObject shared = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (shared == null) throw new InvalidOperationException("Build shared settings first.");
            GameObject root = PrefabUtility.LoadPrefabContents(CanvasPath);
            try
            {
                Transform safe = root.transform.Find("SafeArea");
                Transform error = safe.Find("LoadError");
                if (error != null)
                {
                    LocalizedText localized = error.GetComponent<LocalizedText>();
                    if (localized != null) Object.DestroyImmediate(localized);
                }
                Transform old = safe.Find("SettingsPanel");
                if (old != null && PrefabUtility.GetCorrespondingObjectFromSource(old.gameObject) == shared)
                { Save(root, CanvasPath); return; }
                Vector3 position = old != null ? old.localPosition : Vector3.zero;
                int sibling = old != null ? old.GetSiblingIndex() : safe.childCount;
                GameObject panel = (GameObject)PrefabUtility.InstantiatePrefab(shared, safe);
                panel.name = "SettingsPanel";
                panel.transform.localPosition = position;
                panel.transform.SetSiblingIndex(sibling);
                if (old != null) Object.DestroyImmediate(old.gameObject);
                Save(root, CanvasPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        private static UnityEngine.UI.Selectable[] Ordered(Transform panel)
        {
            string[] names = { "Language", "Difficulty", "Slider0", "Slider1", "Slider2", "Slider3", "Slider4", "Cycle0", "Cycle1", "Cycle2", "Cycle3", "Slider5", "Slider6", "TutorialHints", "ResetHints", "Back" };
            var order = new UnityEngine.UI.Selectable[names.Length];
            for (int i = 0; i < order.Length; i++)
                order[i] = panel.Find("Content/" + names[i]).GetComponent<UnityEngine.UI.Selectable>();
            return order;
        }
        private static void Save(GameObject root, string path)
        {
            foreach (Component component in root.GetComponentsInChildren<Component>(true))
                if (component != null && PrefabUtility.IsPartOfPrefabInstance(component))
                    PrefabUtility.RecordPrefabInstancePropertyModifications(component);
            PrefabUtility.SaveAsPrefabAsset(root, path, out bool success);
            if (!success) throw new InvalidOperationException("Cannot save shared settings: " + path);
        }

        private static void UpgradePostFxRows(GameObject root)
        {
            if (theme == null) theme = AssetDatabase.LoadAssetAtPath<MenuTheme>("Assets/_Project/Data/UI/MenuTheme_KanVeKemik.asset");
            if (strings == null) strings = AssetDatabase.LoadAssetAtPath<StringTable>("Assets/_Project/Data/UI/StringTable_MainMenu_tr.asset");
            RectTransform panel = (RectTransform)root.transform;
            panel.anchorMin = panel.anchorMax = Vector2.zero;
            panel.pivot = Vector2.zero;
            panel.anchoredPosition = new Vector2(0f, 62f);
            Size(panel, 1060f, 840f);

            UiSkinCatalog skin = Skin;
            Transform frameT = panel.Find("Frame");
            if (frameT != null && frameT.TryGetComponent(out UnityEngine.UI.Image frame))
            {
                Sprite panelSprite = SkinOr(skin != null ? skin.PanelOrnateGold : null, "PanelFrame_A");
                frame.sprite = panelSprite;
                frame.type = UnityEngine.UI.Image.Type.Sliced;
                frame.pixelsPerUnitMultiplier = SafePanelPpm(panelSprite, new Vector2(1060f, 840f), 2f);
                frame.color = Color.white;
            }
            Transform jewelT = panel.Find("Jewel");
            if (jewelT != null && jewelT.TryGetComponent(out UnityEngine.UI.Image jewel))
            {
                Sprite ornament = skin != null ? skin.DetailOrnament : null;
                jewel.sprite = SkinOr(ornament, "Sigil_A_BoneSeal");
                jewel.color = Color.white;
                jewel.preserveAspect = true;
                jewel.rectTransform.anchorMin = jewel.rectTransform.anchorMax = new Vector2(0.5f, 1f);
                jewel.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                jewel.rectTransform.anchoredPosition = Vector2.zero;
                Size(jewel.rectTransform, ornament != null ? 48f : 45f, ornament != null ? 48f : 21f);
            }

            Transform content = panel.Find("Content");
            RectTransform contentRect = (RectTransform)content;
            Stretch(contentRect);
            contentRect.offsetMin = new Vector2(30f, 24f);
            contentRect.offsetMax = new Vector2(-30f, -24f);

            Transform titleBarT = content.Find("TitleBar");
            if (titleBarT == null)
            {
                var barImage = Image(content, "TitleBar", null, Color.white, 500f, -48f, 480f, 56f);
                titleBarT = barImage.transform;
                titleBarT.SetAsFirstSibling();
            }
            RectTransform titleBarRect = (RectTransform)titleBarT;
            titleBarRect.anchorMin = titleBarRect.anchorMax = new Vector2(0f, 1f);
            titleBarRect.pivot = new Vector2(0.5f, 0.5f);
            titleBarRect.anchoredPosition = new Vector2(500f, -48f);
            Size(titleBarRect, 480f, 54f);
            if (titleBarT.TryGetComponent(out UnityEngine.UI.Image titleBarImage))
            {
                Sprite titleBarSprite = skin != null ? skin.TitleBarDark : null;
                titleBarImage.sprite = titleBarSprite;
                titleBarImage.type = titleBarSprite != null ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
                titleBarImage.pixelsPerUnitMultiplier = StripPpm(titleBarSprite, 54f);
                titleBarImage.color = titleBarSprite != null ? Color.white : theme.RowBand;
                titleBarImage.raycastTarget = false;
            }

            Transform titleT = content.Find("Title");
            if (titleT != null && titleT.TryGetComponent(out TMP_Text titleLabel))
            {
                titleLabel.rectTransform.anchorMin = titleLabel.rectTransform.anchorMax = new Vector2(0f, 1f);
                titleLabel.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                titleLabel.rectTransform.anchoredPosition = new Vector2(500f, -48f);
                Size(titleLabel.rectTransform, 460f, 48f);
                titleLabel.alignment = TextAlignmentOptions.Center;
                titleLabel.fontStyle = FontStyles.Bold;
                titleLabel.color = theme.Focus;
                titleLabel.enableAutoSizing = true;
                titleLabel.fontSizeMin = 24f;
                titleLabel.fontSizeMax = 38f;
                titleLabel.fontSize = 38f;
                Localize(titleLabel, "settings.title");
                titleT.SetSiblingIndex(titleBarT.GetSiblingIndex() + 1);
            }

            foreach (string legacyName in new[] { "GeneralGroup", "GeneralDivider", "AudioGroup", "AudioDivider", "ControlsGroup", "ControlsDivider", "DisplayGroup", "DisplayDivider" })
            {
                Transform legacy = content.Find(legacyName);
                if (legacy != null && legacy.gameObject.activeSelf) legacy.gameObject.SetActive(false);
            }

            string[] tabKeys = { "settings.group.general", "settings.group.audio", "settings.group.display" };
            float[] tabX = { 24f, 348f, 672f };
            var tabButtons = new UnityEngine.UI.Button[3];
            var tabBackgrounds = new UnityEngine.UI.Image[3];
            var tabLabels = new TMP_Text[3];
            Sprite tabIdle = skin != null ? skin.ButtonTabIdle : null;
            Sprite tabActive = skin != null ? skin.ButtonTabActive : null;

            for (int t = 0; t < 3; t++)
            {
                Transform tabT = content.Find("Tab" + t);
                UnityEngine.UI.Image tabImage;
                UnityEngine.UI.Button tabButton;
                TMP_Text tabLabel;
                if (tabT == null)
                {
                    RectTransform tabRect = Rect("Tab" + t, content);
                    tabImage = tabRect.gameObject.AddComponent<UnityEngine.UI.Image>();
                    tabButton = tabRect.gameObject.AddComponent<UnityEngine.UI.Button>();
                    RectTransform labelRect = Rect("Label", tabRect);
                    tabLabel = labelRect.gameObject.AddComponent<TextMeshProUGUI>();
                    tabT = tabRect;
                }
                else
                {
                    tabImage = tabT.GetComponent<UnityEngine.UI.Image>();
                    tabButton = tabT.GetComponent<UnityEngine.UI.Button>();
                    tabLabel = tabT.Find("Label").GetComponent<TMP_Text>();
                }

                RectTransform rect = (RectTransform)tabT;
                rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
                rect.pivot = new Vector2(0f, 0.5f);
                rect.anchoredPosition = new Vector2(tabX[t], -122f);
                Size(rect, 312f, 56f);

                Sprite sprite = t == 0 && tabActive != null ? tabActive : tabIdle;
                tabImage.sprite = sprite;
                tabImage.type = sprite != null ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
                tabImage.pixelsPerUnitMultiplier = StripPpm(sprite, 56f);
                tabImage.color = sprite != null ? Color.white : theme.RowBand;
                tabImage.raycastTarget = true;

                tabButton.transition = UnityEngine.UI.Selectable.Transition.None;
                tabButton.targetGraphic = tabImage;
                tabButton.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };

                RectTransform lblRect = tabLabel.rectTransform;
                lblRect.anchorMin = lblRect.anchorMax = new Vector2(0.5f, 0.5f);
                lblRect.pivot = new Vector2(0.5f, 0.5f);
                lblRect.anchoredPosition = Vector2.zero;
                Size(lblRect, 292f, 46f);
                tabLabel.font = theme.UiFont;
                tabLabel.enableAutoSizing = true;
                tabLabel.fontSizeMin = 24f;
                tabLabel.fontSizeMax = 26f;
                tabLabel.fontSize = 26f;
                tabLabel.alignment = TextAlignmentOptions.Center;
                tabLabel.textWrappingMode = TextWrappingModes.NoWrap;
                tabLabel.overflowMode = TextOverflowModes.Overflow;
                tabLabel.raycastTarget = false;
                Color activeTabLabelColor = tabActive != null ? (Color)new Color32(26, 16, 13, 255) : theme.GoldAccent;
                tabLabel.color = t == 0 ? activeTabLabelColor : theme.Text;
                tabLabel.fontStyle = t == 0 ? FontStyles.Bold : FontStyles.Normal;
                Localize(tabLabel, tabKeys[t]);

                tabButtons[t] = tabButton;
                tabBackgrounds[t] = tabImage;
                tabLabels[t] = tabLabel;
            }

            SettingsPanelView view = root.GetComponent<SettingsPanelView>();
            MenuCycleRow postProcessing = EnsureRow(content, "Cycle3", "MenuCycleRow", "settings.post_processing").GetComponent<MenuCycleRow>();
            MenuSlider brightness = EnsureRow(content, "Slider5", "MenuSliderRow", "settings.brightness").GetComponent<MenuSlider>();
            MenuSlider screenEffects = EnsureRow(content, "Slider6", "MenuSliderRow", "settings.screen_effects").GetComponent<MenuSlider>();
            MenuCycleRow difficulty = EnsureRow(content, "Difficulty", "MenuCycleRow", "settings.difficulty").GetComponent<MenuCycleRow>();
            MenuCycleRow tutorialHints = EnsureRow(content, "TutorialHints", "MenuCycleRow", "settings.tutorial_hints").GetComponent<MenuCycleRow>();
            UnityEngine.UI.Button resetHints = EnsureResetHintsButton(content);
            Set(view, "difficulty", difficulty);
            Set(view, "tutorialHintsRow", tutorialHints);
            Set(view, "resetHintsButton", resetHints);
            Set(view, "resetHintsLabel", resetHints.transform.Find("Label").GetComponent<TMP_Text>());
            brightness.minValue = 0; brightness.maxValue = 20; brightness.wholeNumbers = true;
            screenEffects.minValue = 0; screenEffects.maxValue = 10; screenEffects.wholeNumbers = true;
            Set(view, "postProcessing", postProcessing);
            Set(view, "brightness", brightness); Set(view, "brightnessValue", brightness.transform.Find("Value").GetComponent<TMP_Text>());
            Set(view, "screenEffects", screenEffects); Set(view, "screenEffectsValue", screenEffects.transform.Find("Value").GetComponent<TMP_Text>());

            var order = Ordered(root.transform);
            int[] rowTabs = { 0, 0, 1, 1, 1, 1, 0, 2, 2, 2, 2, 2, 2, 0, 0 };
            // Place Cycle2 (ReduceMotion) at the bottom of Display so hiding it leaves zero vertical gap.
            float[] centers = { 204f, 282f, 204f, 282f, 360f, 438f, 360f, 204f, 282f, 594f, 360f, 438f, 516f, 438f, 516f, 716f };

            for (int i = 0; i < order.Length; i++)
            {
                Transform row = order[i].transform;
                RectTransform rect = (RectTransform)row;
                rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
                rect.pivot = new Vector2(0f, 0.5f);

                if (i < order.Length - 1)
                {
                    if (order[i] == resetHints)
                    {
                        rect.anchoredPosition = new Vector2(240f, -centers[i]);
                        Size(rect, 520f, 56f);
                        RefreshButtonVisuals(row.gameObject, skin, 26f, secondary: true);
                    }
                    else
                    {
                        rect.anchoredPosition = new Vector2(10f, -centers[i]);
                        Size(rect, 980f, 68f);
                        if (order[i] is MenuSlider) RefreshSliderRowVisuals(row.gameObject, skin);
                        else if (order[i] is MenuCycleRow) RefreshCycleRowVisuals(row.gameObject, skin);
                    }
                }
                else
                {
                    rect.anchoredPosition = new Vector2(330f, -716f);
                    Size(rect, 340f, 56f);
                    RefreshButtonVisuals(row.gameObject, skin, 28f, secondary: true);
                }
            }

            difficulty.transform.SetSiblingIndex(content.Find("Language").GetSiblingIndex() + 1);
            int slider4Idx = content.Find("Slider4").GetSiblingIndex();
            tutorialHints.transform.SetSiblingIndex(slider4Idx + 1);
            resetHints.transform.SetSiblingIndex(tutorialHints.transform.GetSiblingIndex() + 1);
            int sibling = content.Find("Cycle2").GetSiblingIndex() + 1;
            postProcessing.transform.SetSiblingIndex(sibling);
            brightness.transform.SetSiblingIndex(sibling + 1);
            screenEffects.transform.SetSiblingIndex(sibling + 2);

            Set(view, "theme", theme);
            SetArray(view, "tabButtons", tabButtons);
            SetArray(view, "tabBackgrounds", tabBackgrounds);
            SetArray(view, "tabLabels", tabLabels);
            SetIntArray(view, "rowTabs", rowTabs);
            Wrap(order);
            SetArray(view, "orderedSelectables", order);
        }

        private static UnityEngine.UI.Button EnsureResetHintsButton(Transform content)
        {
            Transform existing = content.Find("ResetHints");
            GameObject go = existing != null ? existing.gameObject : Instantiate("MenuButton", content);
            go.name = "ResetHints";
            TMP_Text label = go.transform.Find("Label").GetComponent<TMP_Text>();
            LocalizedText stale = label.GetComponent<LocalizedText>();
            if (stale != null) Object.DestroyImmediate(stale, true);
            label.text = strings != null && strings.ContainsKey("settings.reset_hints")
                ? strings.Get("settings.reset_hints", LanguageSetting.Turkish) : "RESET HINTS";
            return go.GetComponent<UnityEngine.UI.Button>();
        }

        private static void RefreshFocusBandAndSigil(GameObject row, UiSkinCatalog skin, out UnityEngine.UI.Image focusBand)
        {
            Transform bandT = row.transform.Find("FocusBand");
            focusBand = bandT != null ? bandT.GetComponent<UnityEngine.UI.Image>() : null;
            if (focusBand != null)
            {
                Sprite bandSprite = skin != null ? skin.PanelHudPlate : null;
                focusBand.sprite = bandSprite;
                focusBand.type = bandSprite != null ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
                focusBand.pixelsPerUnitMultiplier = SafePanelPpm(bandSprite, new Vector2(980f, 68f), 2f);
                focusBand.color = bandSprite != null ? theme.SurfaceElevated : theme.RowBand;
                Stretch(focusBand.rectTransform);
                focusBand.transform.SetAsFirstSibling();
                focusBand.enabled = false;
            }
            Transform sigilT = row.transform.Find("Sigil");
            if (sigilT != null)
            {
                RectTransform sigilRect = (RectTransform)sigilT;
                sigilRect.anchoredPosition = new Vector2(4f, 0f);
                Size(sigilRect, 27f, 33f);
            }
        }

        private static void RefreshSliderRowVisuals(GameObject row, UiSkinCatalog skin)
        {
            RefreshFocusBandAndSigil(row, skin, out UnityEngine.UI.Image focusBand);

            Transform labelT = row.transform.Find("Label");
            if (labelT != null && labelT.TryGetComponent(out TMP_Text label))
            {
                label.rectTransform.anchoredPosition = new Vector2(32f, 0f);
                Size(label.rectTransform, 360f, 54f);
                label.fontSizeMin = 24f;
                label.fontSizeMax = 28f;
                label.fontSize = 28f;
                label.alignment = TextAlignmentOptions.MidlineLeft;
                label.overflowMode = TextOverflowModes.Ellipsis;
            }

            Transform trackT = row.transform.Find("Track");
            UnityEngine.UI.Image fillImage = null;
            if (trackT != null && trackT.TryGetComponent(out UnityEngine.UI.Image track))
            {
                track.rectTransform.anchoredPosition = new Vector2(420f, 0f);
                Size(track.rectTransform, 370f, 20f);
                Sprite trackSprite = skin != null ? skin.SlideTrack : null;
                track.sprite = trackSprite;
                track.type = trackSprite != null ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
                track.pixelsPerUnitMultiplier = StripPpm(trackSprite, 20f);
                track.color = trackSprite != null ? Color.white : theme.SliderTrack;

                Transform fillAreaT = trackT.Find("FillArea");
                if (fillAreaT != null)
                {
                    RectTransform fillArea = (RectTransform)fillAreaT;
                    Stretch(fillArea);
                    fillArea.offsetMin = new Vector2(6f, 4f);
                    fillArea.offsetMax = new Vector2(-6f, -4f);
                    Transform fillT = fillAreaT.Find("Fill");
                    if (fillT != null && fillT.TryGetComponent(out fillImage))
                    {
                        Stretch(fillImage.rectTransform);
                        Sprite fillSprite = skin != null ? skin.BarFillGold : null;
                        fillImage.sprite = fillSprite;
                        fillImage.type = fillSprite != null ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
                        fillImage.pixelsPerUnitMultiplier = StripPpm(fillSprite, 12f);
                        fillImage.color = fillSprite != null ? Color.white : theme.TextDim;
                    }
                }

                Transform handleAreaT = trackT.Find("HandleArea");
                if (handleAreaT != null)
                {
                    RectTransform handleArea = (RectTransform)handleAreaT;
                    Stretch(handleArea);
                    handleArea.offsetMin = new Vector2(10f, 0f);
                    handleArea.offsetMax = new Vector2(-10f, 0f);
                    Transform thumbT = handleAreaT.Find("Thumb");
                    if (thumbT != null && thumbT.TryGetComponent(out UnityEngine.UI.Image thumb))
                    {
                        Size(thumb.rectTransform, 30f, 30f);
                        Sprite handleSprite = skin != null ? skin.SliderHandle : null;
                        thumb.sprite = handleSprite;
                        thumb.color = handleSprite != null ? Color.white : theme.Text;
                        thumb.preserveAspect = true;
                    }
                }
            }

            Transform valueT = row.transform.Find("Value");
            if (valueT != null && valueT.TryGetComponent(out TMP_Text value))
            {
                value.rectTransform.anchoredPosition = new Vector2(810f, 0f);
                Size(value.rectTransform, 140f, 54f);
                value.fontSizeMin = 24f;
                value.fontSizeMax = 28f;
                value.fontSize = 28f;
                value.alignment = TextAlignmentOptions.MidlineRight;
            }

            if (row.TryGetComponent(out MenuFocusVisual visual))
            {
                Set(visual, "buttonFrame", (Object)null);
                Set(visual, "rowBand", focusBand);
                Set(visual, "sliderFill", fillImage);
                SetBool(visual, "hideSigilWhenFramed", false);
            }
        }

        private static void RefreshCycleRowVisuals(GameObject row, UiSkinCatalog skin)
        {
            RefreshFocusBandAndSigil(row, skin, out UnityEngine.UI.Image focusBand);

            Transform labelT = row.transform.Find("Label");
            if (labelT != null && labelT.TryGetComponent(out TMP_Text label))
            {
                label.rectTransform.anchoredPosition = new Vector2(32f, 0f);
                Size(label.rectTransform, 360f, 54f);
                label.fontSizeMin = 24f;
                label.fontSizeMax = 28f;
                label.fontSize = 28f;
                label.alignment = TextAlignmentOptions.MidlineLeft;
                label.overflowMode = TextOverflowModes.Ellipsis;
            }

            RefreshArrowButton(row.transform.Find("Previous"), 420f, skin != null ? skin.IconArrowLeft : null);
            RefreshArrowButton(row.transform.Find("Next"), 906f, skin != null ? skin.IconArrowRight : null);

            Transform valueT = row.transform.Find("Value");
            if (valueT != null && valueT.TryGetComponent(out TMP_Text value))
            {
                value.rectTransform.anchoredPosition = new Vector2(472f, 0f);
                Size(value.rectTransform, 426f, 54f);
                value.fontSizeMin = 24f;
                value.fontSizeMax = 28f;
                value.fontSize = 28f;
                value.alignment = TextAlignmentOptions.Center;
                value.overflowMode = TextOverflowModes.Ellipsis;
            }

            Transform switchT = row.transform.Find("SwitchVisual");
            UnityEngine.UI.Image switchImage;
            if (switchT == null)
            {
                switchImage = Image(row.transform, "SwitchVisual", null, Color.white, 836f, 0f, 56f, 28f);
            }
            else
            {
                switchImage = switchT.GetComponent<UnityEngine.UI.Image>();
            }
            switchImage.rectTransform.anchorMin = switchImage.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            switchImage.rectTransform.pivot = new Vector2(0f, 0.5f);
            switchImage.rectTransform.anchoredPosition = new Vector2(830f, 0f);
            Size(switchImage.rectTransform, 64f, 32f);
            switchImage.sprite = skin != null ? skin.SwitchOff : null;
            switchImage.color = Color.white;
            switchImage.preserveAspect = true;
            switchImage.raycastTarget = false;
            switchImage.enabled = false;

            if (row.TryGetComponent(out MenuCycleRow cycle))
            {
                Set(cycle, "toggleVisual", switchImage);
                Set(cycle, "switchOffSprite", skin != null ? skin.SwitchOff : null);
                Set(cycle, "switchOnSprite", skin != null ? skin.SwitchOn : null);
            }
            if (row.TryGetComponent(out MenuFocusVisual visual))
            {
                Set(visual, "buttonFrame", (Object)null);
                Set(visual, "rowBand", focusBand);
                SetBool(visual, "hideSigilWhenFramed", false);
            }
        }

        private static void RefreshArrowButton(Transform arrowT, float x, Sprite iconSprite)
        {
            if (arrowT == null) return;
            RectTransform rect = (RectTransform)arrowT;
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = new Vector2(x, 0f);
            Size(rect, 44f, 44f);

            Transform glyphT = arrowT.Find("Glyph");
            if (glyphT != null && glyphT.TryGetComponent(out TMP_Text glyph))
            {
                glyph.rectTransform.anchoredPosition = Vector2.zero;
                Size(glyph.rectTransform, 44f, 44f);
                glyph.fontSizeMin = 24f;
                glyph.fontSizeMax = 28f;
                glyph.fontSize = 28f;
                glyph.gameObject.SetActive(iconSprite == null);
            }

            Transform iconT = arrowT.Find("Icon");
            if (iconSprite != null)
            {
                UnityEngine.UI.Image icon = iconT != null
                    ? iconT.GetComponent<UnityEngine.UI.Image>()
                    : Image(arrowT, "Icon", iconSprite, Color.white, 4f, 0f, 36f, 36f);
                icon.sprite = iconSprite;
                icon.color = Color.white;
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                icon.rectTransform.pivot = new Vector2(0f, 0.5f);
                icon.rectTransform.anchoredPosition = new Vector2(4f, 0f);
                Size(icon.rectTransform, 36f, 36f);
                icon.gameObject.SetActive(true);
            }
            else if (iconT != null)
            {
                iconT.gameObject.SetActive(false);
            }
        }

        internal static void RefreshButtonVisuals(GameObject buttonObj, UiSkinCatalog skin, float maxFontSize, bool secondary = false)
        {
            RectTransform rect = (RectTransform)buttonObj.transform;
            float width = rect.sizeDelta.x;
            float height = rect.sizeDelta.y;
            Sprite idle = skin != null
                ? (secondary && skin.ButtonSecondaryIdle != null ? skin.ButtonSecondaryIdle : skin.ButtonPrimaryIdle)
                : null;
            Sprite hover = skin != null
                ? (secondary && skin.ButtonSecondaryHover != null ? skin.ButtonSecondaryHover : skin.ButtonPrimaryHover)
                : null;
            Sprite pressed = skin != null
                ? (secondary && skin.ButtonSecondaryPressed != null ? skin.ButtonSecondaryPressed : skin.ButtonPrimaryPressed)
                : null;
            bool hasFrame = idle != null;

            Transform frameT = buttonObj.transform.Find("ButtonFrame");
            UnityEngine.UI.Image frame = frameT != null ? frameT.GetComponent<UnityEngine.UI.Image>() : null;
            if (frame == null)
            {
                frame = Image(buttonObj.transform, "ButtonFrame", idle, Color.white, 0f, 0f, 0f, 0f);
            }
            Stretch(frame.rectTransform);
            frame.sprite = idle;
            frame.type = UnityEngine.UI.Image.Type.Sliced;
            frame.pixelsPerUnitMultiplier = StripPpm(idle, height > 0.01f ? height : 56f);
            frame.color = Color.white;
            frame.raycastTarget = false;
            frame.transform.SetAsFirstSibling();
            frame.enabled = hasFrame;

            Transform labelT = buttonObj.transform.Find("Label");
            if (labelT != null && labelT.TryGetComponent(out TMP_Text label))
            {
                float pad = width >= 540f ? 76f : Mathf.Clamp(width * 0.135f, 24f, 76f);
                label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                label.rectTransform.pivot = new Vector2(0f, 0.5f);
                label.rectTransform.anchoredPosition = new Vector2(pad, 0f);
                Size(label.rectTransform, Mathf.Max(80f, width - pad * 2f), Mathf.Max(40f, height - 10f));
                label.alignment = TextAlignmentOptions.Center;
                label.fontSizeMin = 24f;
                label.fontSizeMax = Mathf.Max(24f, maxFontSize);
                label.fontSize = label.fontSizeMax;
            }

            if (buttonObj.TryGetComponent(out MenuFocusVisual visual))
            {
                Set(visual, "buttonFrame", hasFrame ? frame : null);
                Set(visual, "idleSprite", idle);
                Set(visual, "hoverSprite", hover);
                Set(visual, "pressedSprite", pressed);
                SetBool(visual, "hideSigilWhenFramed", hasFrame);
            }
        }

        private static GameObject EnsureRow(Transform content, string name, string prefab, string key)
        {
            Transform existing = content.Find(name);
            if (existing != null) return existing.gameObject;
            GameObject row = Instantiate(prefab, content);
            row.name = name;
            Localize(row.transform.Find("Label").GetComponent<TMP_Text>(), key);
            row.transform.Find("Value").GetComponent<TMP_Text>().text = string.Empty;
            return row;
        }

        private static void PositionGroup(Transform content, string name, float center)
        {
            Top((RectTransform)content.Find(name + "Group"), center);
            Top((RectTransform)content.Find(name + "Divider"), center + 20);
        }
        private static GameObject AuthorPanel()
        {
            RectTransform panel = Rect("SettingsPanel", null);
            panel.gameObject.SetActive(false);
            panel.anchorMin = panel.anchorMax = Vector2.zero; panel.pivot = Vector2.zero;
            // At 720p the 1920x1080 canvas scales by 2/3: 36 units retain 24 screen pixels.
            // Safe area is 1728x972 units; this panel ends at y=960, leaving room for Version.
            panel.anchoredPosition = new Vector2(0, 60); Size(panel, 1040, 900);
            var panelGroup = panel.gameObject.AddComponent<CanvasGroup>();
            panelGroup.alpha = 0; panelGroup.interactable = panelGroup.blocksRaycasts = false;
            var frame = Image(panel, "Frame", MainMenuPlaceholderArt.Sprite("PanelFrame_A"), Color.white, 0, 0, 0, 0);
            Stretch(frame.rectTransform); frame.type = UnityEngine.UI.Image.Type.Sliced; frame.pixelsPerUnitMultiplier = 1f / 3f;
            var jewel = Image(panel, "Jewel", MainMenuPlaceholderArt.Sprite("Sigil_A_BoneSeal"), Color.white, 0, 0, 45, 21);
            jewel.rectTransform.anchorMin = jewel.rectTransform.anchorMax = new Vector2(0.5f, 1); jewel.rectTransform.anchoredPosition = Vector2.zero;
            RectTransform content = Rect("Content", panel); Stretch(content); content.offsetMin = new Vector2(30, 24); content.offsetMax = new Vector2(-30, -24);
            LabelTop(content, "Title", "settings.title", theme.SettingsTitleSize, 0, 54);
            Group(content, "General", "settings.group.general", 86);
            GameObject languageObject = Instantiate("MenuCycleRow", content);
            languageObject.name = "Language";
            Top((RectTransform)languageObject.transform, 130);
            Localize(languageObject.transform.Find("Label").GetComponent<TMP_Text>(), "settings.language");
            var language = languageObject.GetComponent<MenuCycleRow>();
            language.SetOptions(new[] { strings.Get("language.tr", LanguageSetting.Turkish),
                strings.Get("language.en", LanguageSetting.English) });
            Group(content, "Audio", "settings.group.audio", 180);
            string[] sliderKeys = { "settings.master_volume", "settings.music_volume", "settings.sfx_volume", "settings.ui_volume", "settings.mouse_sensitivity" };
            var sliders = new MenuSlider[5]; var values = new TMP_Text[5];
            float[] sliderY = { 224, 280, 336, 392, 488 };
            for (int i = 0; i < sliders.Length; i++)
            {
                GameObject row = Instantiate("MenuSliderRow", content);
                row.name = "Slider" + i;
                Top((RectTransform)row.transform, sliderY[i]);
                Localize(row.transform.Find("Label").GetComponent<TMP_Text>(), sliderKeys[i]);
                sliders[i] = row.GetComponent<MenuSlider>();
                values[i] = row.transform.Find("Value").GetComponent<TMP_Text>();
                values[i].text = string.Empty;
            }
            Group(content, "Controls", "settings.group.controls", 444);
            Group(content, "Display", "settings.group.display", 540);
            string[] cycleKeys = { "settings.window_mode", "settings.resolution", "settings.reduce_motion" };
            var cycles = new MenuCycleRow[3];
            for (int i = 0; i < cycles.Length; i++)
            {
                GameObject row = Instantiate("MenuCycleRow", content);
                row.name = "Cycle" + i;
                Top((RectTransform)row.transform, 584 + i * 56);
                Localize(row.transform.Find("Label").GetComponent<TMP_Text>(), cycleKeys[i]);
                cycles[i] = row.GetComponent<MenuCycleRow>();
                TMP_Text value = row.transform.Find("Value").GetComponent<TMP_Text>();
                value.text = string.Empty;
            }
            var back = Button(content, "Back", "settings.back", 0, 0, 980, theme.SettingsLabelSize);
            Top((RectTransform)back.transform, 786);
            var order = new UnityEngine.UI.Selectable[] { language, sliders[0], sliders[1], sliders[2], sliders[3], sliders[4], cycles[0], cycles[1], cycles[2], back };
            Wrap(order);
            var view = panel.gameObject.AddComponent<SettingsPanelView>();
            Set(view, "strings", strings); SetArray(view, "sliders", sliders); SetArray(view, "percentages", values);
            Set(view, "language", language);
            Set(view, "windowMode", cycles[0]); Set(view, "resolution", cycles[1]); Set(view, "reduceMotion", cycles[2]);
            Set(view, "group", panelGroup); SetArray(view, "orderedSelectables", order);
            UpgradePostFxRows(panel.gameObject);
            ValidateSettingsLayout(panel);
            return panel.gameObject;

        }
    }
}
