using System;
using RetroFPS.Pause;
using RetroFPS.Settings;
using RetroFPS.UI.HUD;
using RetroFPS.UI.Menu;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using static RetroFPS.Editor.MainMenuBuilder;

namespace RetroFPS.Editor
{
    /// <summary>Idempotent, prefab-only pause integration. Never invokes the broad scene-writing builders.</summary>
    public static class PauseMenuBuilder
    {
        /// <summary>Pause canvas nested once in Player.</summary>
        public const string PrefabPath = "Assets/_Project/Prefabs/UI/Pause/PauseMenu.prefab";
        private const string PlayerPath = "Assets/_Project/Prefabs/Player/Player.prefab";
        private const string TablePath = "Assets/_Project/Data/UI/StringTable_MainMenu_tr.asset";
        private static MenuTheme theme;
        private static StringTable strings;

        [MenuItem("RetroFPS/Build Pause Menu", false, 24)]
        private static void BuildMenu() => BuildAll();

        /// <summary>Shared settings → canvas-only patch → pause prefab → Player wiring. Returns zero on success.</summary>
        public static int BuildAll()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return -1;
            Scene previous = SceneManager.GetActiveScene();
            // Additive scratch construction keeps loaded font assets alive and never saves an open scene.
            Scene scratch = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scratch);
                theme = AssetDatabase.LoadAssetAtPath<MenuTheme>("Assets/_Project/Data/UI/MenuTheme_KanVeKemik.asset");
                strings = AssetDatabase.LoadAssetAtPath<StringTable>(TablePath);
                if (theme == null || strings == null || theme.UiFont == null)
                    throw new InvalidOperationException("Existing main-menu theme, strings and leaf prefabs are required.");
                UiPixelQuestImporter.EnsureSkinCatalog(false);
                UpsertStrings(strings);
                WarmPauseGlyphs(strings, theme);
                UseSharedPresentation(theme, strings);
                SharedSettingsPanelBuilder.Build();
                SharedSettingsPanelBuilder.PatchMainMenuCanvas();
                BuildPausePrefab();
                GameObject player = PrefabUtility.LoadPrefabContents(PlayerPath);
                try
                {
                    // Build missing HUD assets only; EnsurePlayerPause always repairs existing Player wiring.
                    if (AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/UI/CombatHud/CombatHud.prefab") == null)
                        CombatHudBuilder.EnsurePlayerHud(player);
                    EnsurePlayerPause(player);
                    Save(player, PlayerPath);
                }
                finally { PrefabUtility.UnloadPrefabContents(player); }
                AssetDatabase.SaveAssets();
                ValidateSavedPlayer();
                Debug.Log("[PauseMenuBuilder] Shared settings, main-menu canvas patch, pause and Player prefabs saved. No scenes written.");
                return 0;
            }
            catch (Exception exception) { Debug.LogException(exception); return -4; }
            finally
            {
                if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
                EditorSceneManager.CloseScene(scratch, true);
            }
        }

        /// <summary>Non-destructive bilingual seeds; authored cells and unrelated settings keys survive reruns.</summary>
        public static void UpsertStrings(StringTable table)
        {
            if (table.UpsertEntries(new[]
            {
                new StringTable.Translation("pause.resume", "DEVAM", "RESUME"),
                new StringTable.Translation("pause.new_run", "YENİ KOŞU", "NEW RUN"),
                new StringTable.Translation("pause.new_run_prompt", "Yeni koşu başlatılsın mı? Bu koşudaki ilerleme kaybolacak.", "Start a new run? This run's progress will be lost."),
                new StringTable.Translation("pause.new_run_load_error", "Yeni koşu başlatılamadı. Tekrar deneyin.", "Could not start a new run. Try again."),
                new StringTable.Translation("pause.skip_tutorial", "EĞİTİMİ GEÇ", "SKIP TUTORIAL"),
                new StringTable.Translation("pause.skip_tutorial_prompt", "Eğitimden çıkıp Kule'ye girmek istiyor musun?", "Skip training and enter the Tower?"),
                new StringTable.Translation("pause.controls", "KONTROLLER", "CONTROLS"),
                new StringTable.Translation("pause.main_menu", "ANA MENÜ", "MAIN MENU"),
                new StringTable.Translation("pause.main_menu_prompt", "Ana menüye dönülsün mü? Bu koşudaki ilerleme kaybolacak.", "Return to the main menu? This run's progress will be lost."),
                new StringTable.Translation("pause.main_menu_load_error", "Ana menü yüklenemedi. Tekrar deneyin.", "Could not load the main menu. Try again.")
            })) EditorUtility.SetDirty(table);
            table.ValidateEntries();
        }
        private static void WarmPauseGlyphs(StringTable table, MenuTheme palette)
        {
            var entries = new SerializedObject(table).FindProperty("entries");
            for (int i = 0; i < entries.arraySize; i++)
            {
                SerializedProperty entry = entries.GetArrayElementAtIndex(i);
                if (!entry.FindPropertyRelative("key").stringValue.StartsWith("pause.", StringComparison.Ordinal)) continue;
                WarmGlyphs(palette.UiFont, entry.FindPropertyRelative("value").stringValue);
                WarmGlyphs(palette.UiFont, entry.FindPropertyRelative("en").stringValue);
            }
            if (palette.FallbackFont != null) EditorUtility.SetDirty(palette.FallbackFont);
        }
        private static void WarmGlyphs(TMP_FontAsset font, string value)
        {
            for (int i = 0; i < value.Length; i++)
                if (!char.IsWhiteSpace(value[i]) && !font.HasCharacter(value[i], true, true))
                    throw new InvalidOperationException("Missing pause glyph: " + value[i]);
            EditorUtility.SetDirty(font);
        }
        private static void BuildPausePrefab()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null)
            {
                GameObject existing = PrefabUtility.LoadPrefabContents(PrefabPath);
                try
                {
                    bool changed = UpgradeNewRunMenu(existing);
                    changed |= UpgradePauseVisuals(existing);
                    changed |= EnsurePauseFonts(existing);
                    if (changed) Save(existing, PrefabPath);
                }
                finally { PrefabUtility.UnloadPrefabContents(existing); }
                ValidatePause(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath));
                return;
            }
            if (!AssetDatabase.IsValidFolder("Assets/_Project/Prefabs/UI/Pause"))
                AssetDatabase.CreateFolder("Assets/_Project/Prefabs/UI", "Pause");
            GameObject root = Rect("PauseMenu", null).gameObject;
            root.SetActive(false);
            try
            {
                var canvas = root.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 200;
                var scaler = root.AddComponent<UnityEngine.UI.CanvasScaler>();
                scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 1f;
                root.AddComponent<UnityEngine.UI.GraphicRaycaster>();
                Color color = theme.Background; color.a = theme.PanelAlpha;
                var scrim = Image(root.transform, "Scrim", null, color, 0, 0, 0, 0); Stretch(scrim.rectTransform); scrim.raycastTarget = true;
                CanvasGroup scrimGroup = Group(scrim.gameObject);
                RectTransform safe = Rect("SafeArea", root.transform); Stretch(safe);
                safe.anchorMin = Vector2.one * 0.05f; safe.anchorMax = Vector2.one * 0.95f;
                RectTransform list = Rect("Root", safe); Stretch(list);
                CanvasGroup rootGroup = Group(list.gameObject);
                RectTransform menu = Rect("MenuList", list);
                menu.anchorMin = menu.anchorMax = menu.pivot = new Vector2(0, 0.5f);
                menu.anchoredPosition = new Vector2(50, -32); menu.sizeDelta = new Vector2(480, 320);
                var layout = menu.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
                layout.spacing = 16; layout.childControlHeight = layout.childControlWidth = false;
                layout.childForceExpandHeight = layout.childForceExpandWidth = false;
                var resume = Button(menu, "Resume", "pause.resume", 0, 0, 480, theme.MenuItemSize);
                var newRun = Button(menu, "NewRun", "pause.new_run", 0, 0, 480, theme.MenuItemSize);
                var settings = Button(menu, "Settings", "menu.settings", 0, 0, 480, theme.MenuItemSize);
                var main = Button(menu, "MainMenu", "pause.main_menu", 0, 0, 480, theme.MenuItemSize);
                var order = new UnityEngine.UI.Selectable[] { resume, newRun, settings, main }; Wrap(order);
                GameObject panel = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(SharedSettingsPanelBuilder.PrefabPath), safe);
                panel.name = "SettingsPanel";
                TMP_Text error = DynamicText("LoadError", safe, 1000, 100);
                error.rectTransform.anchorMin = error.rectTransform.anchorMax = error.rectTransform.pivot = Vector2.zero;
                error.rectTransform.anchoredPosition = new Vector2(0, 90); error.color = theme.Danger;
                error.gameObject.SetActive(false);
                RectTransform dialogs = Rect("DialogLayer", root.transform); Stretch(dialogs);
                var dim = Image(dialogs, "DimOverlay", null, new Color(0, 0, 0, theme.DimAlpha), 0, 0, 0, 0); Stretch(dim.rectTransform); dim.raycastTarget = true;
                CanvasGroup dimGroup = Group(dim.gameObject);
                GameObject confirm = Instantiate("ConfirmDialog", dialogs); confirm.name = "ConfirmMainMenu";
                var confirmRect = (RectTransform)confirm.transform; Centre(confirmRect); Size(confirmRect, 1040, 440);
                TMP_Text prompt = confirm.transform.Find("Prompt").GetComponent<TMP_Text>();
                LocalizedText localizedPrompt = prompt.GetComponent<LocalizedText>();
                if (localizedPrompt != null) Object.DestroyImmediate(localizedPrompt);
                prompt.text = strings.Get("pause.main_menu_prompt", LanguageSetting.Turkish);
                Size(prompt.rectTransform, 960, 170); prompt.rectTransform.anchoredPosition = new Vector2(40, 105);
                prompt.textWrappingMode = TextWrappingModes.Normal;
                prompt.enableAutoSizing = false; prompt.fontSize = Mathf.Max(24f, theme.DialogPromptSize);
                prompt.fontSizeMin = 24f;
                ValidatePrompt(prompt);
                confirm.transform.Find("Affirmative").GetComponent<RectTransform>().anchoredPosition = new Vector2(100, -120);
                confirm.transform.Find("Negative").GetComponent<RectTransform>().anchoredPosition = new Vector2(620, -120);
                GameObject revert = Instantiate("ConfirmDialog", dialogs); revert.name = "RevertPrompt"; Centre((RectTransform)revert.transform);
                Localize(revert.transform.Find("Prompt").GetComponent<TMP_Text>(), "display.revert_title");
                Localize(revert.transform.Find("Affirmative/Label").GetComponent<TMP_Text>(), "display.keep");
                Localize(revert.transform.Find("Negative/Label").GetComponent<TMP_Text>(), "display.revert");
                RectTransform fade = Rect("FadeLayer", root.transform); Stretch(fade);
                var fadeImage = Image(fade, "FadeOverlay", null, Color.black, 0, 0, 0, 0); Stretch(fadeImage.rectTransform); fadeImage.raycastTarget = true;
                CanvasGroup fadeGroup = Group(fadeImage.gameObject);
                var fader = fade.gameObject.AddComponent<ScreenFader>(); Set(fader, "theme", theme); Set(fader, "overlay", fadeGroup);
                var controller = root.AddComponent<PauseMenuController>();
                var router = root.AddComponent<MenuInputRouter>(); Set(router, "controller", controller); SetBool(router, "pauseHost", true); router.enabled = false;
                Set(controller, "theme", theme); Set(controller, "strings", strings); Set(controller, "scrimGroup", scrimGroup);
                Set(controller, "rootGroup", rootGroup); Set(controller, "dimGroup", dimGroup); SetArray(controller, "rootItems", order);
                Set(controller, "settingsPanel", panel.GetComponent<SettingsPanelView>());
                Set(controller, "mainMenuDialog", confirm.GetComponent<ConfirmDialogView>()); Set(controller, "revertDialog", revert.GetComponent<ConfirmDialogView>());
                Set(controller, "sceneLeavePrompt", prompt);
                Set(controller, "fader", fader); Set(controller, "fadeGroup", fadeGroup); Set(controller, "safeArea", safe);
                Set(controller, "loadError", error); Set(controller, "inputRouter", router);
                var source = root.AddComponent<AudioSource>(); source.playOnAwake = false; source.spatialBlend = 0f; source.ignoreListenerPause = true;
                var audio = root.AddComponent<MenuAudioPlayer>(); Set(audio, "source", source); Set(audio, "theme", theme);
                // Preserve authored main-menu clips; unassigned slots remain silent placeholders.
                GameObject systems = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/UI/MainMenu/MainMenuSystems.prefab");
                MenuAudioPlayer authored = systems != null ? systems.GetComponent<MenuAudioPlayer>() : null;
                var clips = new AudioClip[(int)UiAudioEventType.Error + 1];
                if (authored != null)
                {
                    SerializedProperty existing = new SerializedObject(authored).FindProperty("clips");
                    for (int i = 0; i < Math.Min(existing.arraySize, clips.Length); i++) clips[i] = existing.GetArrayElementAtIndex(i).objectReferenceValue as AudioClip;
                }
                SetArray(audio, "clips", clips);
                UpgradePauseVisuals(root);
                EnsurePauseFonts(root);
                root.SetActive(true);
                Save(root, PrefabPath);
            }
            finally { Object.DestroyImmediate(root); }
            ValidatePause(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath));
        }

        // Upgrade in place: retain the existing dialog, three buttons, authored styling and all file IDs.
        internal static bool UpgradeNewRunMenu(GameObject root)
        {
            var controller = root.GetComponent<PauseMenuController>();
            var data = new SerializedObject(controller);
            RectTransform menu = (RectTransform)root.transform.Find("SafeArea/Root/MenuList");
            bool changed = false;
            Transform newRun = menu.Find("NewRun");
            if (newRun == null)
            {
                newRun = Button(menu, "NewRun", "pause.new_run", 0, 0, menu.sizeDelta.x, theme.MenuItemSize).transform;
                changed = true;
                var layout = menu.GetComponent<UnityEngine.UI.VerticalLayoutGroup>();
                float requiredHeight = 0f;
                for (int i = 0; i < menu.childCount; i++) requiredHeight += ((RectTransform)menu.GetChild(i)).sizeDelta.y;
                requiredHeight += layout.spacing * (menu.childCount - 1) + layout.padding.vertical;
                menu.sizeDelta = new Vector2(menu.sizeDelta.x, Mathf.Max(menu.sizeDelta.y, requiredHeight));
            }
            if (newRun.GetSiblingIndex() != 1) { newRun.SetSiblingIndex(1); changed = true; }
            var order = new UnityEngine.UI.Selectable[]
            {
                menu.Find("Resume").GetComponent<UnityEngine.UI.Selectable>(), newRun.GetComponent<UnityEngine.UI.Selectable>(),
                menu.Find("Settings").GetComponent<UnityEngine.UI.Selectable>(), menu.Find("MainMenu").GetComponent<UnityEngine.UI.Selectable>()
            };
            SerializedProperty items = data.FindProperty("rootItems");
            bool orderChanged = items.arraySize != order.Length;
            for (int i = 0; !orderChanged && i < order.Length; i++)
                orderChanged = items.GetArrayElementAtIndex(i).objectReferenceValue != order[i];
            if (orderChanged) { SetArray(controller, "rootItems", order); changed = true; }
            for (int i = 0; i < order.Length; i++)
            {
                var nav = order[i].navigation;
                if (nav.mode != UnityEngine.UI.Navigation.Mode.Explicit || nav.selectOnUp != order[(i + 3) % 4]
                    || nav.selectOnDown != order[(i + 1) % 4])
                { Wrap(order); changed = true; break; }
            }
            var dialog = (ConfirmDialogView)data.FindProperty("mainMenuDialog").objectReferenceValue;
            TMP_Text prompt = dialog.transform.Find("Prompt").GetComponent<TMP_Text>();
            LocalizedText localized = prompt.GetComponent<LocalizedText>();
            if (localized != null) { Object.DestroyImmediate(localized); changed = true; }
            if (data.FindProperty("sceneLeavePrompt").objectReferenceValue != prompt)
            { Set(controller, "sceneLeavePrompt", prompt); changed = true; }
            return changed;
        }

        internal static bool UpgradePauseVisuals(GameObject root)
        {
            UiSkinCatalog skin = theme != null ? theme.Skin : null;

            Transform scrimT = root.transform.Find("Scrim");
            if (scrimT != null && scrimT.TryGetComponent(out UnityEngine.UI.Image scrim))
            {
                Color scrimColor = theme.Background;
                scrimColor.a = theme.PanelAlpha;
                scrim.color = scrimColor;
                scrim.raycastTarget = true;
            }

            Transform rootView = root.transform.Find("SafeArea/Root");
            if (rootView != null)
            {
                Transform pausePanelT = rootView.Find("PausePanel");
                UnityEngine.UI.Image pausePanelImage;
                if (pausePanelT == null)
                {
                    pausePanelImage = Image(rootView, "PausePanel", null, Color.white, 0f, 0f, 580f, 500f);
                    pausePanelT = pausePanelImage.transform;
                    pausePanelT.SetAsFirstSibling();
                }
                else
                {
                    pausePanelImage = pausePanelT.GetComponent<UnityEngine.UI.Image>();
                }
                RectTransform panelRect = (RectTransform)pausePanelT;
                panelRect.anchorMin = panelRect.anchorMax = panelRect.pivot = new Vector2(0f, 0.5f);
                panelRect.anchoredPosition = Vector2.zero;
                Size(panelRect, 580f, 584f);
                Sprite pausePanelSprite = SkinOr(skin != null ? skin.PanelOrnateIron : null, "PanelFrame_A");
                pausePanelImage.sprite = pausePanelSprite;
                pausePanelImage.type = UnityEngine.UI.Image.Type.Sliced;
                pausePanelImage.pixelsPerUnitMultiplier = SafePanelPpm(pausePanelSprite, new Vector2(580f, 584f), 2f);
                pausePanelImage.color = Color.white;
                pausePanelImage.raycastTarget = false;
                pausePanelT.SetAsFirstSibling();

                Transform headerBarT = pausePanelT.Find("HeaderBar");
                UnityEngine.UI.Image headerBarImage;
                if (headerBarT == null)
                {
                    headerBarImage = Image(pausePanelT, "HeaderBar", null, Color.white, 0f, -34f, 420f, 54f);
                    headerBarT = headerBarImage.transform;
                }
                else
                {
                    headerBarImage = headerBarT.GetComponent<UnityEngine.UI.Image>();
                }
                RectTransform headerRect = (RectTransform)headerBarT;
                headerRect.anchorMin = headerRect.anchorMax = new Vector2(0.5f, 1f);
                headerRect.pivot = new Vector2(0.5f, 1f);
                headerRect.anchoredPosition = new Vector2(0f, -34f);
                Size(headerRect, 420f, 54f);
                Sprite headerSprite = skin != null ? (skin.TitleBarCrimson != null ? skin.TitleBarCrimson : skin.TitleBarDark) : null;
                headerBarImage.sprite = headerSprite;
                headerBarImage.type = headerSprite != null ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
                headerBarImage.pixelsPerUnitMultiplier = StripPpm(headerSprite, 54f);
                headerBarImage.color = headerSprite != null ? Color.white : theme.RowBand;
                headerBarImage.raycastTarget = false;

                Transform headerTitleT = headerBarT.Find("Title");
                TMP_Text headerTitle;
                if (headerTitleT == null)
                {
                    RectTransform titleRect = Rect("Title", headerBarT);
                    headerTitle = titleRect.gameObject.AddComponent<TextMeshProUGUI>();
                }
                else
                {
                    headerTitle = headerTitleT.GetComponent<TMP_Text>();
                }
                Stretch(headerTitle.rectTransform);
                headerTitle.rectTransform.offsetMin = new Vector2(10f, 4f);
                headerTitle.rectTransform.offsetMax = new Vector2(-10f, -4f);
                headerTitle.font = theme.TitleFont != null ? theme.TitleFont : theme.UiFont;
                headerTitle.enableAutoSizing = true;
                headerTitle.fontSizeMin = 24f;
                headerTitle.fontSizeMax = 34f;
                headerTitle.fontSize = 34f;
                headerTitle.fontStyle = FontStyles.Bold;
                headerTitle.alignment = TextAlignmentOptions.Center;
                headerTitle.color = theme.Focus;
                headerTitle.textWrappingMode = TextWrappingModes.NoWrap;
                headerTitle.raycastTarget = false;
                Localize(headerTitle, "menu.title");

                RectTransform menu = (RectTransform)rootView.Find("MenuList");
                if (menu != null)
                {
                    menu.anchorMin = menu.anchorMax = menu.pivot = new Vector2(0f, 0.5f);
                    menu.anchoredPosition = new Vector2(50f, 8f);
                    Size(menu, 480f, 304f);
                    if (menu.TryGetComponent(out UnityEngine.UI.VerticalLayoutGroup layout))
                    {
                        layout.spacing = 16f;
                        layout.childControlHeight = layout.childControlWidth = false;
                        layout.childForceExpandHeight = layout.childForceExpandWidth = false;
                    }
                    for (int i = 0; i < menu.childCount; i++)
                    {
                        Transform child = menu.GetChild(i);
                        Size((RectTransform)child, 480f, 64f);
                        SharedSettingsPanelBuilder.RefreshButtonVisuals(child.gameObject, skin, 34f);
                    }
                }

                // Controls & Guide button aligned directly beneath MenuList inside PausePanel.
                Transform guideBtnT = rootView.Find("ControlsGuideButton");
                UnityEngine.UI.Button guideBtn;
                if (guideBtnT == null)
                {
                    guideBtn = Button(rootView, "ControlsGuideButton", "pause.controls", 0f, 0f, 480f, 64f);
                    guideBtnT = guideBtn.transform;
                }
                else
                {
                    guideBtn = guideBtnT.GetComponent<UnityEngine.UI.Button>();
                    TMP_Text lbl = guideBtnT.GetComponentInChildren<TMP_Text>(true);
                    if (lbl != null) Localize(lbl, "pause.controls");
                }
                RectTransform guideBtnRect = (RectTransform)guideBtnT;
                guideBtnRect.anchorMin = guideBtnRect.anchorMax = guideBtnRect.pivot = new Vector2(0f, 0.5f);
                guideBtnRect.anchoredPosition = new Vector2(50f, -196f);
                Size(guideBtnRect, 480f, 64f);
                SharedSettingsPanelBuilder.RefreshButtonVisuals(guideBtnT.gameObject, skin, 34f);

                // Build or rebuild the 3-tab Controls / Weapons / Abilities guide panel on SafeArea.
                Transform safeAreaT = root.transform.Find("SafeArea");
                PauseGuidePanelView guideView = safeAreaT != null ? BuildOrRebuildGuidePanel(safeAreaT, skin) : null;

                // Bronze-framed Card Codex book icon button beside the top-right of PausePanel.
                Transform codexT = rootView.Find("CodexButton");
                RectTransform codexRect = codexT != null ? (RectTransform)codexT : Rect("CodexButton", rootView);
                codexRect.anchorMin = codexRect.anchorMax = codexRect.pivot = new Vector2(0f, 0.5f);
                codexRect.anchoredPosition = new Vector2(600f, 244f);
                Size(codexRect, 92f, 92f);
                UnityEngine.UI.Image codexBg = codexRect.GetComponent<UnityEngine.UI.Image>();
                if (codexBg == null) codexBg = codexRect.gameObject.AddComponent<UnityEngine.UI.Image>();
                Sprite slotSprite = skin != null && skin.SlotBronze != null ? skin.SlotBronze : SkinOr(null, "PanelFrame_A");
                codexBg.sprite = slotSprite;
                codexBg.type = slotSprite != null && slotSprite.border != Vector4.zero ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
                codexBg.color = Color.white;
                codexBg.raycastTarget = true;

                Transform iconT = codexRect.Find("Icon");
                UnityEngine.UI.Image codexIcon;
                if (iconT == null)
                {
                    codexIcon = Image(codexRect, "Icon", null, Color.white, 0f, 0f, 68f, 68f);
                    iconT = codexIcon.transform;
                }
                else
                {
                    codexIcon = iconT.GetComponent<UnityEngine.UI.Image>();
                }
                RectTransform iconRect = (RectTransform)iconT;
                Centre(iconRect);
                Size(iconRect, 68f, 68f);
                codexIcon.sprite = skin != null ? (skin.IconCodexBook != null ? skin.IconCodexBook : skin.IconRelicDefault) : null;
                codexIcon.preserveAspect = true;
                codexIcon.color = Color.white;
                codexIcon.raycastTarget = false;

                UnityEngine.UI.Button codexBtn = codexRect.GetComponent<UnityEngine.UI.Button>();
                if (codexBtn == null) codexBtn = codexRect.gameObject.AddComponent<UnityEngine.UI.Button>();
                codexBtn.targetGraphic = codexBg;
                codexBtn.transition = UnityEngine.UI.Selectable.Transition.ColorTint;
                var codexColors = codexBtn.colors;
                codexColors.normalColor = Color.white;
                codexColors.highlightedColor = new Color(1.15f, 1.08f, 0.92f, 1f);
                codexColors.pressedColor = new Color(0.75f, 0.70f, 0.65f, 1f);
                codexColors.selectedColor = codexColors.highlightedColor;
                codexColors.fadeDuration = 0.06f;
                codexBtn.colors = codexColors;
                codexBtn.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };

                if (root.TryGetComponent(out PauseMenuController pauseController))
                {
                    Set(pauseController, "codexButton", codexBtn);
                    Set(pauseController, "guideButton", guideBtn);
                    Set(pauseController, "guidePanel", guideView);
                }
            }

            foreach (string dialogPath in new[] { "DialogLayer/ConfirmMainMenu", "DialogLayer/RevertPrompt" })
            {
                Transform dialogT = root.transform.Find(dialogPath);
                if (dialogT == null) continue;
                RectTransform dialogRect = (RectTransform)dialogT;
                Centre(dialogRect);
                Vector2 dialogSize = new Vector2(920f, 380f);
                Size(dialogRect, dialogSize.x, dialogSize.y);

                Transform frameT = dialogT.Find("Frame");
                if (frameT != null && frameT.TryGetComponent(out UnityEngine.UI.Image frame))
                {
                    Sprite dialogSprite = SkinOr(skin != null ? skin.PanelDialog : null, "DialogFrame");
                    frame.sprite = dialogSprite;
                    frame.type = UnityEngine.UI.Image.Type.Sliced;
                    frame.pixelsPerUnitMultiplier = SafePanelPpm(dialogSprite, dialogSize, 2f);
                    frame.color = Color.white;
                }

                Transform ruleT = dialogT.Find("HeaderRule");
                if (ruleT != null)
                {
                    RectTransform ruleRect = (RectTransform)ruleT;
                    ruleRect.anchorMin = ruleRect.anchorMax = new Vector2(0.5f, 1f);
                    ruleRect.pivot = new Vector2(0.5f, 0.5f);
                    ruleRect.anchoredPosition = new Vector2(0f, -28f);
                    Size(ruleRect, 680f, 3f);
                }

                Transform promptT = dialogT.Find("Prompt");
                if (promptT != null && promptT.TryGetComponent(out TMP_Text promptLabel))
                {
                    RectTransform promptRect = promptLabel.rectTransform;
                    promptRect.anchorMin = promptRect.anchorMax = new Vector2(0.5f, 1f);
                    promptRect.pivot = new Vector2(0.5f, 1f);
                    promptRect.anchoredPosition = new Vector2(0f, -64f);
                    Size(promptRect, 800f, 140f);
                    promptLabel.alignment = TextAlignmentOptions.Center;
                    promptLabel.textWrappingMode = TextWrappingModes.Normal;
                    promptLabel.fontSizeMin = 24f;
                    promptLabel.fontSize = Mathf.Max(24f, theme.DialogPromptSize);
                }

                Transform countdownT = dialogT.Find("Countdown");
                if (countdownT != null)
                {
                    RectTransform cdRect = (RectTransform)countdownT;
                    cdRect.anchorMin = cdRect.anchorMax = new Vector2(0.5f, 0.5f);
                    cdRect.pivot = new Vector2(0.5f, 0.5f);
                    cdRect.anchoredPosition = new Vector2(0f, -12f);
                    Size(cdRect, 700f, 48f);
                }

                foreach (string buttonName in new[] { "Affirmative", "Negative" })
                {
                    Transform btnT = dialogT.Find(buttonName);
                    if (btnT == null) continue;
                    RectTransform btnRect = (RectTransform)btnT;
                    btnRect.anchorMin = btnRect.anchorMax = new Vector2(0.5f, 0f);
                    btnRect.pivot = new Vector2(0.5f, 0f);
                    btnRect.anchoredPosition = new Vector2(buttonName == "Affirmative" ? -180f : 180f, 52f);
                    Size(btnRect, 320f, 56f);
                    SharedSettingsPanelBuilder.RefreshButtonVisuals(btnT.gameObject, skin, theme.DialogButtonSize, secondary: buttonName == "Negative");
                }
            }

            return true;
        }

        private static bool EnsurePauseFonts(GameObject root)
        {
            bool changed = false;
            TMP_FontAsset expectedTitle = theme.TitleFont != null ? theme.TitleFont : theme.UiFont;
            foreach (string titlePath in new[] { "SafeArea/Root/Title", "SafeArea/Root/PausePanel/HeaderBar/Title" })
            {
                Transform titleTransform = root.transform.Find(titlePath);
                if (titleTransform != null && titleTransform.TryGetComponent(out TMP_Text titleLabel))
                {
                    if (titleLabel.font != expectedTitle) { titleLabel.font = expectedTitle; changed = true; }
                    if (titleLabel.fontSize < 24f) { titleLabel.fontSize = 24f; changed = true; }
                    if (titleLabel.enableAutoSizing && titleLabel.fontSizeMin < 24f) { titleLabel.fontSizeMin = 24f; changed = true; }
                }
            }

            Transform errorTransform = root.transform.Find("SafeArea/LoadError");
            if (errorTransform != null && errorTransform.TryGetComponent(out TMP_Text errorLabel))
            {
                if (errorLabel.font != theme.UiFont) { errorLabel.font = theme.UiFont; changed = true; }
                if (errorLabel.fontSize < 24f) { errorLabel.fontSize = 24f; changed = true; }
                if (errorLabel.enableAutoSizing && errorLabel.fontSizeMin < 24f) { errorLabel.fontSizeMin = 24f; changed = true; }
            }
            changed |= UiFontBuilder.SyncStaleFonts(root, theme.UiFont);
            return changed;
        }

        /// <summary>Wires only the supplied prefab/player; safe for CombatHudBuilder to call after HUD creation.</summary>
        public static void EnsurePlayerPause(GameObject player)
        {
            CombatHudBuilder.EnsurePlayerHudWiring(player);
            EnsurePlayerPauseWiring(player);
        }

        internal static void EnsurePlayerPauseWiring(GameObject player)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null) return; // HUD can be built before pause; the pause build completes this later.
            HudEventSystemGuard guard = player.GetComponentInChildren<HudEventSystemGuard>(true);
            if (guard == null) throw new InvalidOperationException("Player must have its combat HUD before pause wiring.");
            GameObject pause = CombatHudBuilder.SingleNestedPrefab(player, prefab);
            pause.name = "PauseMenu";
            var runtime = CombatHudBuilder.SinglePlayerComponent<PauseRuntime>(player);
            var bindings = CombatHudBuilder.SinglePlayerComponent<PauseBindings>(player);
            Set(runtime, "player", player.GetComponent<PlayerHealth>());
            Set(bindings, "runtime", runtime); Set(bindings, "health", player.GetComponent<PlayerHealth>());
            Set(bindings, "pauseMenu", pause.GetComponent<PauseMenuController>()); Set(bindings, "eventSystemGuard", guard);
            Set(bindings, "trueDeath", player.GetComponentInChildren<TrueDeathView>(true));
            Set(pause.GetComponent<MenuInputRouter>(), "eventSystem", guard.BundledSystem);
        }
        private static CanvasGroup Group(GameObject root)
        {
            CanvasGroup group = root.AddComponent<CanvasGroup>(); group.alpha = 0f;
            group.interactable = group.blocksRaycasts = false; return group;
        }
        private static void Centre(RectTransform rect)
        { rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * 0.5f; rect.anchoredPosition = Vector2.zero; }
        private static TMP_Text DynamicText(string name, Transform parent, float width, float height)
        {
            RectTransform rect = Rect(name, parent); Size(rect, width, height);
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>(); label.font = theme.UiFont;
            label.fontSize = Mathf.Max(24f, theme.SettingsLabelSize); label.fontSizeMin = 24f;
            label.enableAutoSizing = false; label.textWrappingMode = TextWrappingModes.Normal; label.raycastTarget = false;
            label.text = string.Empty; label.vertexBufferAutoSizeReduction = false; return label;
        }
        private static void ValidatePrompt(TMP_Text prompt)
        {
            foreach (string key in new[] { "pause.main_menu_prompt", "pause.new_run_prompt" })
            for (int i = 0; i < 2; i++)
            {
                string copy = strings.Get(key, i == 0 ? LanguageSetting.Turkish : LanguageSetting.English);
                if (prompt.GetPreferredValues(copy, prompt.rectTransform.rect.width, float.PositiveInfinity).y > prompt.rectTransform.rect.height)
                    throw new InvalidOperationException("Pause confirmation copy overflows at the authored font size.");
            }
        }
        private static void ValidatePause(GameObject prefab)
        {
            if (prefab.GetComponent<Canvas>().sortingOrder != 200 || prefab.GetComponentInChildren<MainMenuController>(true) != null
                || prefab.GetComponentsInChildren<UnityEngine.EventSystems.EventSystem>(true).Length != 0
                || prefab.GetComponentsInChildren<AudioSource>(true).Length != 1)
                throw new InvalidOperationException("Pause prefab ownership/order is invalid.");
            foreach (TMP_Text label in prefab.GetComponentsInChildren<TMP_Text>(true))
                if (label.fontSize < 24f || (label.enableAutoSizing && label.fontSizeMin < 24f))
                    throw new InvalidOperationException("Pause text is below 24px: " + label.name);
            AudioSource source = prefab.GetComponent<AudioSource>();
            // AudioSource.ignoreListenerPause is runtime-only (never serialized), so a saved prefab always reads
            // false; MenuAudioPlayer sets it on initialization. Validate the serialized half and that wiring instead.
            MenuAudioPlayer pauseAudio = prefab.GetComponent<MenuAudioPlayer>();
            if (source == null || source.playOnAwake || source.spatialBlend != 0f || pauseAudio == null
                || new SerializedObject(pauseAudio).FindProperty("source").objectReferenceValue != source)
                throw new InvalidOperationException("Pause UI audio must be a 2D, non-autoplay source driven by MenuAudioPlayer.");
            var controller = new SerializedObject(prefab.GetComponent<PauseMenuController>());
            string[] fields = { "theme", "strings", "scrimGroup", "rootGroup", "dimGroup", "settingsPanel", "mainMenuDialog", "sceneLeavePrompt", "revertDialog", "fader", "fadeGroup", "safeArea", "loadError", "inputRouter" };
            for (int i = 0; i < fields.Length; i++)
                if (controller.FindProperty(fields[i]).objectReferenceValue == null)
                    throw new InvalidOperationException("Missing pause reference: " + fields[i]);
            SerializedProperty items = controller.FindProperty("rootItems");
            string[] names = { "Resume", "NewRun", "Settings", "MainMenu" };
            if (items.arraySize != names.Length) throw new InvalidOperationException("Pause needs four root items.");
            for (int i = 0; i < names.Length; i++)
            {
                var item = (UnityEngine.UI.Selectable)items.GetArrayElementAtIndex(i).objectReferenceValue;
                if (item == null || item.name != names[i] || item.transform.GetSiblingIndex() != i
                    || item.navigation.mode != UnityEngine.UI.Navigation.Mode.Explicit
                    || item.navigation.selectOnDown != items.GetArrayElementAtIndex((i + 1) % 4).objectReferenceValue
                    || item.navigation.selectOnUp != items.GetArrayElementAtIndex((i + 3) % 4).objectReferenceValue)
                    throw new InvalidOperationException("Pause root order/navigation is invalid.");
            }
            TMP_Text prompt = (TMP_Text)controller.FindProperty("sceneLeavePrompt").objectReferenceValue;
            if (prompt.GetComponent<LocalizedText>() != null) throw new InvalidOperationException("Pause confirmation is view-owned.");
            ValidatePrompt(prompt);
        }
        private static void ValidateSavedPlayer()
        {
            GameObject player = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPath);
            if (player.GetComponents<PauseRuntime>().Length != 1 || player.GetComponents<PauseBindings>().Length != 1
                || player.GetComponentsInChildren<HudBindings>(true).Length != 1
                || player.GetComponentsInChildren<PauseMenuController>(true).Length != 1
                || player.GetComponentsInChildren<HudEventSystemGuard>(true).Length != 1)
                throw new InvalidOperationException("Player pause/HUD ownership validation failed.");
            var modules = player.GetComponentsInChildren<InputSystemUIInputModule>(true);
            if (modules.Length != 1) throw new InvalidOperationException("Player needs one compatible HUD EventSystem.");
            string[] fields = { "m_MoveAction", "m_SubmitAction", "m_CancelAction", "m_PointAction", "m_LeftClickAction", "m_RightClickAction", "m_ScrollWheelAction" };
            var data = new SerializedObject(modules[0]);
            for (int i = 0; i < fields.Length; i++)
            {
                Object reference = data.FindProperty(fields[i]).objectReferenceValue;
                if (reference == null || !AssetDatabase.Contains(reference)) throw new InvalidOperationException("Nonpersistent input reference: " + fields[i]);
            }
        }
        private static PauseGuidePanelView BuildOrRebuildGuidePanel(Transform safeAreaT, UiSkinCatalog skin)
        {
            Transform existing = safeAreaT.Find("GuidePanel");
            if (existing != null) Object.DestroyImmediate(existing.gameObject);

            const float panelW = 1160f;
            const float panelH = 820f;
            RectTransform root = Rect("GuidePanel", safeAreaT);
            Centre(root);
            Size(root, panelW, panelH);
            CanvasGroup group = Group(root.gameObject);
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;

            Sprite bgSprite = SkinOr(skin != null ? skin.PanelOrnateGold : null, "PanelFrame_A");
            var bg = root.gameObject.AddComponent<UnityEngine.UI.Image>();
            bg.sprite = bgSprite;
            bg.type = UnityEngine.UI.Image.Type.Sliced;
            bg.pixelsPerUnitMultiplier = SafePanelPpm(bgSprite, new Vector2(panelW, panelH), 2f);
            bg.color = Color.white;
            bg.raycastTarget = true;

            // Header bar
            Sprite headerSprite = skin != null ? (skin.TitleBarCrimson != null ? skin.TitleBarCrimson : skin.TitleBarDark) : null;
            var header = Image(root, "HeaderBar", headerSprite, headerSprite != null ? Color.white : theme.RowBand, 0f, 0f, 520f, 52f);
            header.type = headerSprite != null ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            header.pixelsPerUnitMultiplier = StripPpm(headerSprite, 52f);
            header.raycastTarget = false;
            header.rectTransform.anchorMin = header.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            header.rectTransform.pivot = new Vector2(0.5f, 1f);
            header.rectTransform.anchoredPosition = new Vector2(0f, -26f);

            RectTransform titleRect = Rect("Title", header.transform);
            Stretch(titleRect);
            TMP_Text titleText = titleRect.gameObject.AddComponent<TextMeshProUGUI>();
            titleText.font = theme.TitleFont != null ? theme.TitleFont : theme.UiFont;
            titleText.fontSize = 30f;
            titleText.fontStyle = FontStyles.Bold;
            titleText.alignment = TextAlignmentOptions.Center;
            titleText.color = theme.Focus;
            titleText.raycastTarget = false;

            // 3 Tabs: Controls | Weapons | Abilities
            var tabButtons = new UnityEngine.UI.Button[3];
            var tabBgs = new UnityEngine.UI.Image[3];
            var tabLabels = new TMP_Text[3];
            var tabPages = new GameObject[3];
            const float tabW = 280f;
            const float tabH = 48f;
            const float tabGap = 24f;
            float tabsStartX = -(tabW * 3f + tabGap * 2f) * 0.5f + tabW * 0.5f;
            for (int t = 0; t < 3; t++)
            {
                RectTransform tabRect = Rect("Tab" + t, root);
                tabRect.anchorMin = tabRect.anchorMax = new Vector2(0.5f, 1f);
                tabRect.pivot = new Vector2(0.5f, 1f);
                tabRect.anchoredPosition = new Vector2(tabsStartX + t * (tabW + tabGap), -94f);
                Size(tabRect, tabW, tabH);
                var tabImg = tabRect.gameObject.AddComponent<UnityEngine.UI.Image>();
                Sprite tabSprite = skin != null ? (t == 0 ? skin.ButtonTabActive : skin.ButtonTabIdle) : null;
                tabImg.sprite = tabSprite;
                tabImg.type = tabSprite != null ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
                tabImg.pixelsPerUnitMultiplier = StripPpm(tabSprite, tabH);
                tabImg.color = Color.white;
                tabImg.raycastTarget = true;

                RectTransform lblRect = Rect("Label", tabRect);
                Stretch(lblRect);
                TMP_Text lbl = lblRect.gameObject.AddComponent<TextMeshProUGUI>();
                lbl.font = theme.UiFont;
                lbl.fontSize = 22f;
                lbl.fontStyle = FontStyles.Bold;
                lbl.alignment = TextAlignmentOptions.Center;
                lbl.color = t == 0 ? new Color(0.10f, 0.06f, 0.05f, 1f) : theme.Focus;
                lbl.raycastTarget = false;

                var btn = tabRect.gameObject.AddComponent<UnityEngine.UI.Button>();
                btn.targetGraphic = tabImg;
                btn.transition = UnityEngine.UI.Selectable.Transition.ColorTint;
                btn.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };

                tabButtons[t] = btn;
                tabBgs[t] = tabImg;
                tabLabels[t] = lbl;

                RectTransform pageRect = Rect("Page" + t, root);
                pageRect.anchorMin = new Vector2(0f, 0f);
                pageRect.anchorMax = new Vector2(1f, 1f);
                pageRect.offsetMin = new Vector2(56f, 102f);
                pageRect.offsetMax = new Vector2(-56f, -158f);
                tabPages[t] = pageRect.gameObject;
                pageRect.gameObject.SetActive(t == 0);
            }

            // Page 0: Controls (11 rows, clean 2-column zebra-striped table)
            var controlKeys = new TMP_Text[11];
            var controlDescs = new TMP_Text[11];
            Transform page0 = tabPages[0].transform;
            for (int i = 0; i < 11; i++)
            {
                float y = -i * 49f;
                if ((i & 1) == 0)
                {
                    var band = Image(page0, "Row" + i, null, new Color(0f, 0f, 0f, 0.24f), 0f, 0f, 0f, 44f);
                    band.rectTransform.anchorMin = new Vector2(0f, 1f);
                    band.rectTransform.anchorMax = new Vector2(1f, 1f);
                    band.rectTransform.pivot = new Vector2(0.5f, 1f);
                    band.rectTransform.anchoredPosition = new Vector2(0f, y);
                    band.rectTransform.sizeDelta = new Vector2(0f, 44f);
                    band.raycastTarget = false;
                }
                RectTransform keyPill = Rect("KeyPill" + i, page0);
                keyPill.anchorMin = keyPill.anchorMax = new Vector2(0f, 1f);
                keyPill.pivot = new Vector2(0f, 1f);
                keyPill.anchoredPosition = new Vector2(12f, y - 4f);
                Size(keyPill, 240f, 36f);
                var pillImg = keyPill.gameObject.AddComponent<UnityEngine.UI.Image>();
                pillImg.color = new Color(0.18f, 0.13f, 0.14f, 0.92f);
                pillImg.raycastTarget = false;
                TMP_Text keyTxt = CreateGuideText("Key" + i, keyPill, 20f, FontStyles.Bold, theme.GoldAccent, TextAlignmentOptions.Center);
                Stretch(keyTxt.rectTransform);

                RectTransform descRect = Rect("Desc" + i, page0);
                descRect.anchorMin = new Vector2(0f, 1f);
                descRect.anchorMax = new Vector2(1f, 1f);
                descRect.pivot = new Vector2(0f, 1f);
                descRect.anchoredPosition = new Vector2(272f, y - 2f);
                descRect.sizeDelta = new Vector2(-286f, 40f);
                TMP_Text descTxt = descRect.gameObject.AddComponent<TextMeshProUGUI>();
                descTxt.font = theme.UiFont;
                descTxt.fontSize = 20f;
                descTxt.color = theme.Focus;
                descTxt.alignment = TextAlignmentOptions.MidlineLeft;
                descTxt.enableAutoSizing = true;
                descTxt.fontSizeMin = 15f;
                descTxt.fontSizeMax = 20f;
                descTxt.raycastTarget = false;

                controlKeys[i] = keyTxt;
                controlDescs[i] = descTxt;
            }

            // Page 1: Weapons (3 detailed cards with weapon icons)
            var weaponTitles = new TMP_Text[3];
            var weaponDescs = new TMP_Text[3];
            Sprite[] weaponIcons =
            {
                skin != null ? skin.IconWeaponCrossbow : null,
                skin != null ? skin.IconWeaponBlade : null,
                skin != null ? skin.IconWeaponShotgun : null
            };
            Transform page1 = tabPages[1].transform;
            for (int i = 0; i < 3; i++)
            {
                float y = -i * 182f;
                RectTransform card = Rect("WeaponCard" + i, page1);
                card.anchorMin = new Vector2(0f, 1f);
                card.anchorMax = new Vector2(1f, 1f);
                card.pivot = new Vector2(0.5f, 1f);
                card.anchoredPosition = new Vector2(0f, y);
                card.sizeDelta = new Vector2(0f, 166f);
                var cardBg = card.gameObject.AddComponent<UnityEngine.UI.Image>();
                cardBg.color = new Color(0.08f, 0.06f, 0.08f, 0.72f);
                cardBg.raycastTarget = false;

                RectTransform slot = Rect("IconSlot", card);
                slot.anchorMin = slot.anchorMax = new Vector2(0f, 0.5f);
                slot.pivot = new Vector2(0f, 0.5f);
                slot.anchoredPosition = new Vector2(20f, 0f);
                Size(slot, 96f, 96f);
                var slotImg = slot.gameObject.AddComponent<UnityEngine.UI.Image>();
                slotImg.sprite = skin != null ? skin.SlotBronze : null;
                slotImg.type = slotImg.sprite != null && slotImg.sprite.border != Vector4.zero ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
                slotImg.color = Color.white;
                slotImg.raycastTarget = false;

                var icon = Image(slot, "Icon", weaponIcons[i], Color.white, 0f, 0f, 68f, 68f);
                Centre(icon.rectTransform);
                icon.preserveAspect = true;
                icon.raycastTarget = false;

                RectTransform wTitleRect = Rect("Title", card);
                wTitleRect.anchorMin = new Vector2(0f, 1f);
                wTitleRect.anchorMax = new Vector2(1f, 1f);
                wTitleRect.pivot = new Vector2(0f, 1f);
                wTitleRect.anchoredPosition = new Vector2(138f, -14f);
                wTitleRect.sizeDelta = new Vector2(-156f, 34f);
                TMP_Text wTitle = wTitleRect.gameObject.AddComponent<TextMeshProUGUI>();
                wTitle.font = theme.TitleFont != null ? theme.TitleFont : theme.UiFont;
                wTitle.fontSize = 24f;
                wTitle.fontStyle = FontStyles.Bold;
                wTitle.color = theme.GoldAccent;
                wTitle.alignment = TextAlignmentOptions.MidlineLeft;
                wTitle.raycastTarget = false;

                RectTransform wDescRect = Rect("Desc", card);
                wDescRect.anchorMin = new Vector2(0f, 0f);
                wDescRect.anchorMax = new Vector2(1f, 1f);
                wDescRect.pivot = new Vector2(0f, 1f);
                wDescRect.offsetMin = new Vector2(138f, 12f);
                wDescRect.offsetMax = new Vector2(-18f, -52f);
                TMP_Text wDesc = wDescRect.gameObject.AddComponent<TextMeshProUGUI>();
                wDesc.font = theme.UiFont;
                wDesc.fontSize = 18f;
                wDesc.color = theme.Focus;
                wDesc.alignment = TextAlignmentOptions.TopLeft;
                wDesc.textWrappingMode = TextWrappingModes.Normal;
                wDesc.enableAutoSizing = true;
                wDesc.fontSizeMin = 14f;
                wDesc.fontSizeMax = 18f;
                wDesc.raycastTarget = false;

                weaponTitles[i] = wTitle;
                weaponDescs[i] = wDesc;
            }

            // Page 2: Abilities & Core Systems (5 rows with icons)
            var abilityTitles = new TMP_Text[5];
            var abilityDescs = new TMP_Text[5];
            Sprite[] abilityIcons =
            {
                skin != null ? skin.GemDiamondRed : null,
                skin != null ? skin.IconParryShield : null,
                skin != null ? skin.GemDiamondGold : null,
                skin != null ? skin.IconRelicDefault : null,
                skin != null ? skin.IconSkull : null
            };
            Transform page2 = tabPages[2].transform;
            for (int i = 0; i < 5; i++)
            {
                float y = -i * 108f;
                RectTransform card = Rect("AbilityCard" + i, page2);
                card.anchorMin = new Vector2(0f, 1f);
                card.anchorMax = new Vector2(1f, 1f);
                card.pivot = new Vector2(0.5f, 1f);
                card.anchoredPosition = new Vector2(0f, y);
                card.sizeDelta = new Vector2(0f, 96f);
                var cardBg = card.gameObject.AddComponent<UnityEngine.UI.Image>();
                cardBg.color = new Color(0.08f, 0.06f, 0.08f, 0.72f);
                cardBg.raycastTarget = false;

                RectTransform slot = Rect("IconSlot", card);
                slot.anchorMin = slot.anchorMax = new Vector2(0f, 0.5f);
                slot.pivot = new Vector2(0f, 0.5f);
                slot.anchoredPosition = new Vector2(16f, 0f);
                Size(slot, 66f, 66f);
                var slotImg = slot.gameObject.AddComponent<UnityEngine.UI.Image>();
                slotImg.sprite = skin != null ? skin.SlotIronRiveted : null;
                slotImg.type = slotImg.sprite != null && slotImg.sprite.border != Vector4.zero ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
                slotImg.color = Color.white;
                slotImg.raycastTarget = false;

                var icon = Image(slot, "Icon", abilityIcons[i], Color.white, 0f, 0f, 44f, 44f);
                Centre(icon.rectTransform);
                icon.preserveAspect = true;
                icon.raycastTarget = false;

                RectTransform aTitleRect = Rect("Title", card);
                aTitleRect.anchorMin = new Vector2(0f, 1f);
                aTitleRect.anchorMax = new Vector2(1f, 1f);
                aTitleRect.pivot = new Vector2(0f, 1f);
                aTitleRect.anchoredPosition = new Vector2(100f, -10f);
                aTitleRect.sizeDelta = new Vector2(-118f, 28f);
                TMP_Text aTitle = aTitleRect.gameObject.AddComponent<TextMeshProUGUI>();
                aTitle.font = theme.TitleFont != null ? theme.TitleFont : theme.UiFont;
                aTitle.fontSize = 21f;
                aTitle.fontStyle = FontStyles.Bold;
                aTitle.color = theme.GoldAccent;
                aTitle.alignment = TextAlignmentOptions.MidlineLeft;
                aTitle.raycastTarget = false;

                RectTransform aDescRect = Rect("Desc", card);
                aDescRect.anchorMin = new Vector2(0f, 0f);
                aDescRect.anchorMax = new Vector2(1f, 1f);
                aDescRect.pivot = new Vector2(0f, 1f);
                aDescRect.offsetMin = new Vector2(100f, 8f);
                aDescRect.offsetMax = new Vector2(-16f, -38f);
                TMP_Text aDesc = aDescRect.gameObject.AddComponent<TextMeshProUGUI>();
                aDesc.font = theme.UiFont;
                aDesc.fontSize = 17f;
                aDesc.color = theme.Focus;
                aDesc.alignment = TextAlignmentOptions.TopLeft;
                aDesc.textWrappingMode = TextWrappingModes.Normal;
                aDesc.enableAutoSizing = true;
                aDesc.fontSizeMin = 13f;
                aDesc.fontSizeMax = 17f;
                aDesc.raycastTarget = false;

                abilityTitles[i] = aTitle;
                abilityDescs[i] = aDesc;
            }

            // Back button
            RectTransform backRect = Rect("BackButton", root);
            backRect.anchorMin = backRect.anchorMax = new Vector2(0.5f, 0f);
            backRect.pivot = new Vector2(0.5f, 0f);
            backRect.anchoredPosition = new Vector2(0f, 30f);
            Size(backRect, 260f, 54f);
            var backImg = backRect.gameObject.AddComponent<UnityEngine.UI.Image>();
            Sprite backSprite = skin != null ? skin.ButtonSecondaryIdle : null;
            backImg.sprite = backSprite;
            backImg.type = backSprite != null ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            backImg.pixelsPerUnitMultiplier = StripPpm(backSprite, 54f);
            backImg.color = Color.white;
            backImg.raycastTarget = true;
            TMP_Text backLabel = CreateGuideText("Label", backRect, 24f, FontStyles.Bold, theme.Focus, TextAlignmentOptions.Center);
            Stretch(backLabel.rectTransform);
            var backBtn = backRect.gameObject.AddComponent<UnityEngine.UI.Button>();
            backBtn.targetGraphic = backImg;
            backBtn.transition = UnityEngine.UI.Selectable.Transition.ColorTint;
            backBtn.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };

            var view = safeAreaT.gameObject.GetComponent<PauseGuidePanelView>();
            if (view == null) view = safeAreaT.gameObject.AddComponent<PauseGuidePanelView>();
            Set(view, "theme", theme);
            Set(view, "panelRoot", root.gameObject);
            Set(view, "panelGroup", group);
            Set(view, "titleText", titleText);
            Set(view, "backButton", backBtn);
            Set(view, "backLabel", backLabel);
            var so = new SerializedObject(view);
            SetObjectArrayProp(so, "tabButtons", tabButtons);
            SetObjectArrayProp(so, "tabBackgrounds", tabBgs);
            SetObjectArrayProp(so, "tabLabels", tabLabels);
            SetObjectArrayProp(so, "tabPages", tabPages);
            SetObjectArrayProp(so, "controlKeyTexts", controlKeys);
            SetObjectArrayProp(so, "controlDescTexts", controlDescs);
            SetObjectArrayProp(so, "weaponTitleTexts", weaponTitles);
            SetObjectArrayProp(so, "weaponDescTexts", weaponDescs);
            SetObjectArrayProp(so, "abilityTitleTexts", abilityTitles);
            SetObjectArrayProp(so, "abilityDescTexts", abilityDescs);
            so.ApplyModifiedPropertiesWithoutUndo();

            root.gameObject.SetActive(false);
            return view;
        }

        private static TMP_Text CreateGuideText(string name, Transform parent, float size, FontStyles style, Color color, TextAlignmentOptions align)
        {
            RectTransform rect = Rect(name, parent);
            TMP_Text txt = rect.gameObject.AddComponent<TextMeshProUGUI>();
            txt.font = theme.UiFont;
            txt.fontSize = size;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = align;
            txt.raycastTarget = false;
            return txt;
        }

        private static void SetObjectArrayProp(SerializedObject so, string propName, Object[] items)
        {
            SerializedProperty prop = so.FindProperty(propName);
            if (prop == null) return;
            prop.arraySize = items != null ? items.Length : 0;
            for (int i = 0; i < prop.arraySize; i++)
                prop.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        }

        private static void SetBool(Object target, string property, bool value)
        { var so = new SerializedObject(target); so.FindProperty(property).boolValue = value; so.ApplyModifiedPropertiesWithoutUndo(); }
        private static void Save(GameObject root, string path)
        {
            foreach (Component component in root.GetComponentsInChildren<Component>(true))
                if (component != null && PrefabUtility.IsPartOfPrefabInstance(component))
                { PrefabUtility.RecordPrefabInstancePropertyModifications(component); PrefabUtility.RecordPrefabInstancePropertyModifications(component.gameObject); }
            PrefabUtility.SaveAsPrefabAsset(root, path, out bool success);
            if (!success) throw new InvalidOperationException("Cannot save pause integration: " + path);
        }
    }
}
