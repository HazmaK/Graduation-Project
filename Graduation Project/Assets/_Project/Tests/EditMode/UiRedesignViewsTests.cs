using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using RetroFPS.Pause;
using RetroFPS.Presentation;
using RetroFPS.Run;
using RetroFPS.Run.Cards;
using RetroFPS.Settings;
using RetroFPS.Stats;
using RetroFPS.UI.HUD;
using RetroFPS.UI.Menu;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace RetroFPS.Tests
{
    [TestFixture]
    public sealed class UiRedesignViewsTests
    {
        private readonly List<Object> _createdObjects = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            RunEvents.SetCurrentRun(null);
            GameSettings.SetServiceForTests(null);

            for (int i = _createdObjects.Count - 1; i >= 0; i--)
            {
                Object obj = _createdObjects[i];
                if (obj != null)
                    Object.DestroyImmediate(obj);
            }
            _createdObjects.Clear();
        }

        [Test]
        public void HealthHudView_DamageBufferHoldsThenDrainsAndSnapsOnReduceMotion()
        {
            var go = CreateGameObject("HealthHudView");
            var view = go.AddComponent<HealthHudView>();

            var config = CreateScriptableObject<HudConfig>();
            var menuTheme = CreateScriptableObject<MenuTheme>();
            var theme = CreateScriptableObject<HudTheme>();
            SetField(theme, "menuTheme", menuTheme);

            Image fill = CreateImage("Fill", go.transform);
            Image damageBufferFill = CreateImage("DamageBufferFill", go.transform);
            Image overhealFill = CreateImage("OverhealFill", go.transform);
            TMP_Text currentText = CreateTmpText("CurrentText", go.transform);
            TMP_Text overflowText = CreateTmpText("OverflowText", go.transform);

            SetField(view, "config", config);
            SetField(view, "theme", theme);
            SetField(view, "fill", fill);
            SetField(view, "damageBufferFill", damageBufferFill);
            SetField(view, "overhealFill", overhealFill);
            SetField(view, "currentText", currentText);
            SetField(view, "overflowText", overflowText);

            view.Initialize();

            view.Render(100f, 100f);
            Assert.AreEqual(1f, fill.fillAmount, 0.0001f);
            Assert.AreEqual(1f, damageBufferFill.fillAmount, 0.0001f);
            Assert.IsFalse(overhealFill.enabled);

            view.Render(125f, 100f);
            Assert.IsTrue(overhealFill.enabled);
            Assert.AreEqual(0.25f, overhealFill.fillAmount, 0.0001f);

            view.SetReduceMotion(false);
            view.Render(50f, 100f);
            Assert.AreEqual(0.5f, fill.fillAmount, 0.0001f);
            Assert.AreEqual(1f, damageBufferFill.fillAmount, 0.0001f);

            view.SetReduceMotion(true);
            Assert.AreEqual(0.5f, damageBufferFill.fillAmount, 0.0001f);
        }

        [Test]
        public void BossBarView_DamageBufferHoldsOnDamageAndRefillsOnPhaseChange()
        {
            GameSettings.SetServiceForTests(new StubSettingsService(reduceMotion: false));

            var go = CreateGameObject("BossBarView");
            var view = go.AddComponent<BossBarView>();

            GameObject plate = CreateGameObject("Plate", go.transform);
            TMP_Text nameText = CreateTmpText("NameText", plate.transform);
            Image healthFill = CreateImage("HealthFill", plate.transform);
            Image damageBufferFill = CreateImage("DamageBufferFill", plate.transform);
            Image firstPip = CreateImage("FirstPip", plate.transform);
            Image secondPip = CreateImage("SecondPip", plate.transform);

            SetField(view, "plate", plate);
            SetField(view, "nameText", nameText);
            SetField(view, "healthFill", healthFill);
            SetField(view, "damageBufferFill", damageBufferFill);
            SetField(view, "firstPip", firstPip);
            SetField(view, "secondPip", secondPip);

            view.Show("boss.judge.name", 100f);
            Assert.AreEqual(1f, healthFill.fillAmount, 0.0001f);
            Assert.AreEqual(1f, damageBufferFill.fillAmount, 0.0001f);

            view.SetHealth(40f, 100f);
            Assert.AreEqual(0.4f, healthFill.fillAmount, 0.0001f);
            Assert.AreEqual(1f, damageBufferFill.fillAmount, 0.0001f);

            view.SetPhase(2);
            Assert.AreEqual(1f, healthFill.fillAmount, 0.0001f);
            Assert.AreEqual(1f, damageBufferFill.fillAmount, 0.0001f);
            Assert.IsTrue(secondPip.enabled);

            view.Hide();
            Assert.AreEqual(0f, healthFill.fillAmount, 0.0001f);
            Assert.AreEqual(0f, damageBufferFill.fillAmount, 0.0001f);
        }

        [Test]
        public void CardOfferChoiceView_TarotFlipAnimatesBackToFaceAndSkipsUnderReduceMotion()
        {
            var go = CreateGameObject("CardOfferChoiceView");
            var view = go.AddComponent<CardOfferChoiceView>();

            Image cardBodyImage = CreateImage("CardBody", go.transform);
            Image cardArtImage = CreateImage("CardArt", go.transform);
            Image archetypeGemImage = CreateImage("ArchetypeGem", go.transform);
            var faceGo = CreateGameObject("FaceContent", go.transform);
            var faceContentGroup = faceGo.AddComponent<CanvasGroup>();
            var canvasGroup = go.AddComponent<CanvasGroup>();

            SetField(view, "cardBodyImage", cardBodyImage);
            SetField(view, "cardArtImage", cardArtImage);
            SetField(view, "archetypeGemImage", archetypeGemImage);
            SetField(view, "faceContentGroup", faceContentGroup);
            SetField(view, "canvasGroup", canvasGroup);

            Sprite[] backFrames = { CreateSprite("Back0"), CreateSprite("Back1") };
            Sprite[] faceFrames = { CreateSprite("Face0"), CreateSprite("Face1") };
            Sprite illus = CreateSprite("Illustration");
            Sprite gem = CreateSprite("Gem");

            view.SetTarotVisuals(backFrames, faceFrames, illus, gem);
            Assert.AreSame(illus, cardArtImage.sprite);
            Assert.AreSame(gem, archetypeGemImage.sprite);

            view.PrepareEntrance(0f, 36f, reduceMotion: false);
            Assert.AreSame(backFrames[0], cardBodyImage.sprite);
            Assert.AreEqual(0f, faceContentGroup.alpha, 0.0001f);

            view.TickEntrance(0.55f, reduceMotion: false, out _);
            Assert.AreEqual(0f, faceContentGroup.alpha, 0.0001f);

            view.TickEntrance(0.45f, reduceMotion: false, out _);
            Assert.Greater(faceContentGroup.alpha, 0f);

            view.TickEntrance(0.35f, reduceMotion: false, out _);
            Assert.AreSame(faceFrames[1], cardBodyImage.sprite);
            Assert.AreEqual(1f, faceContentGroup.alpha, 0.0001f);
            Assert.AreEqual(Vector3.one, view.transform.localScale);

            view.PrepareEntrance(0f, 36f, reduceMotion: true);
            Assert.AreSame(faceFrames[1], cardBodyImage.sprite);
            Assert.AreEqual(1f, faceContentGroup.alpha, 0.0001f);
        }

        [Test]
        public void AltarPanelView_AppliesTabSpritesAndRowIconsFromSkin()
        {
            var go = CreateGameObject("AltarPanelView");
            var view = go.AddComponent<AltarPanelView>();

            var skin = CreateScriptableObject<UiSkinCatalog>();
            Sprite tabActive = CreateSprite("TabActive");
            Sprite tabIdle = CreateSprite("TabIdle");
            Sprite primaryIdle = CreateSprite("PrimaryIdle");
            Sprite secondaryIdle = CreateSprite("SecondaryIdle");
            Sprite skillGold0 = CreateSprite("SkillGold0");
            SetField(skin, "buttonTabActive", tabActive);
            SetField(skin, "buttonTabIdle", tabIdle);
            SetField(skin, "buttonPrimaryIdle", primaryIdle);
            SetField(skin, "buttonSecondaryIdle", secondaryIdle);
            SetField(skin, "skillIconsGold", new[] { skillGold0 });

            var menuTheme = CreateScriptableObject<MenuTheme>();
            SetField(menuTheme, "skin", skin);

            const int tabCount = 4;
            var tabButtons = new Button[tabCount];
            var tabBackgrounds = new Image[tabCount];
            var tabLabels = new TMP_Text[tabCount];
            for (int i = 0; i < tabCount; i++)
            {
                var tabGo = CreateGameObject("Tab" + i, go.transform);
                tabButtons[i] = tabGo.AddComponent<Button>();
                tabBackgrounds[i] = tabGo.AddComponent<Image>();
                tabLabels[i] = CreateTmpText("TabLabel" + i, tabGo.transform);
            }

            const int rowCount = 6;
            var rowRoots = new GameObject[rowCount];
            var rowIcons = new Image[rowCount];
            var buyButtons = new Button[rowCount];
            var buyBackgrounds = new Image[rowCount];
            var nameTexts = new TMP_Text[rowCount];
            var descTexts = new TMP_Text[rowCount];
            var costTexts = new TMP_Text[rowCount];
            for (int i = 0; i < rowCount; i++)
            {
                var rowGo = CreateGameObject("Row" + i, go.transform);
                rowRoots[i] = rowGo;
                rowIcons[i] = CreateImage("RowIcon" + i, rowGo.transform);
                var buyGo = CreateGameObject("Buy" + i, rowGo.transform);
                buyButtons[i] = buyGo.AddComponent<Button>();
                buyBackgrounds[i] = buyGo.AddComponent<Image>();
                nameTexts[i] = CreateTmpText("Name" + i, rowGo.transform);
                descTexts[i] = CreateTmpText("Desc" + i, rowGo.transform);
                costTexts[i] = CreateTmpText("Cost" + i, rowGo.transform);
            }

            SetField(view, "theme", menuTheme);
            SetField(view, "tabButtons", tabButtons);
            SetField(view, "tabBackgrounds", tabBackgrounds);
            SetField(view, "tabLabels", tabLabels);
            SetField(view, "rowRoots", rowRoots);
            SetField(view, "rowIcons", rowIcons);
            SetField(view, "buyButtons", buyButtons);
            SetField(view, "buyBackgrounds", buyBackgrounds);
            SetField(view, "nameTexts", nameTexts);
            SetField(view, "descTexts", descTexts);
            SetField(view, "costTexts", costTexts);

            view.Open();
            try
            {
                Assert.AreSame(tabActive, tabBackgrounds[0].sprite);
                Assert.AreSame(tabIdle, tabBackgrounds[1].sprite);
                Assert.AreSame(skin.GetSkillIcon(0, 0), rowIcons[0].sprite);
            }
            finally
            {
                view.Close();
            }
        }

        [Test]
        public void PurificationShrineView_AssignsArchetypeGemsToHeldCardRows()
        {
            var go = CreateGameObject("PurificationShrineView");
            var view = go.AddComponent<PurificationShrineView>();

            var skin = CreateScriptableObject<UiSkinCatalog>();
            Sprite bloodOathGem = CreateSprite("GemPurple");
            SetField(skin, "gemDiamondPurple", bloodOathGem);

            var menuTheme = CreateScriptableObject<MenuTheme>();
            SetField(menuTheme, "skin", skin);

            var hudTheme = CreateScriptableObject<HudTheme>();
            SetField(hudTheme, "menuTheme", menuTheme);

            GameObject modalLayer = CreateGameObject("ModalLayer", go.transform);
            GameObject row0 = CreateGameObject("CardRow0", modalLayer.transform);
            Image rowIcon0 = CreateImage("CardIcon0", row0.transform);
            rowIcon0.enabled = false;

            SetField(view, "theme", hudTheme);
            SetField(view, "modalLayer", modalLayer);
            SetField(view, "cardRowRoots", new[] { row0 });
            SetField(view, "cardRowIcons", new[] { rowIcon0 });

            var card = CreateScriptableObject<CurseBlessingDefinition>();
            card.Configure(
                "test.blood_oath",
                "card.blood.name",
                "card.blood.boon",
                "card.blood.curse",
                "card.blood.flavor",
                Color.magenta,
                Array.Empty<StatModifier>(),
                CardRarity.Common,
                requiresUnlock: false,
                archetype: CardArchetype.BloodOath);

            var run = new RunState(42);
            Assert.IsTrue(run.Cards.TryAcquire(card));
            RunEvents.SetCurrentRun(run);

            view.Open();
            try
            {
                Assert.AreSame(skin.GetArchetypeGem(3), rowIcon0.sprite);
                Assert.IsTrue(rowIcon0.enabled);
            }
            finally
            {
                view.Close();
            }
        }

        private GameObject CreateGameObject(string name, Transform parent = null)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            _createdObjects.Add(go);
            return go;
        }

        private T CreateScriptableObject<T>() where T : ScriptableObject
        {
            var so = ScriptableObject.CreateInstance<T>();
            _createdObjects.Add(so);
            return so;
        }

        private Image CreateImage(string name, Transform parent)
        {
            var go = CreateGameObject(name, parent);
            return go.AddComponent<Image>();
        }

        private TMP_Text CreateTmpText(string name, Transform parent)
        {
            var go = CreateGameObject(name, parent);
            return go.AddComponent<TextMeshProUGUI>();
        }

        private Sprite CreateSprite(string name)
        {
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false) { name = name + "_Tex" };
            _createdObjects.Add(tex);
            var sprite = Sprite.Create(tex, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f));
            sprite.name = name;
            _createdObjects.Add(sprite);
            return sprite;
        }

        private static void SetField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(field, $"Missing field '{fieldName}' on {target.GetType().Name}.");
            field.SetValue(target, value);
        }

        private sealed class StubSettingsService : ISettingsService
        {
            public StubSettingsService(bool reduceMotion)
            {
                Current = new GameSettingsData(1f, 1f, 1f, 1f, 0.5f, WindowModeSetting.Fullscreen, 1920, 1080, reduceMotion);
            }

            public GameSettingsData Current { get; }
            public bool HasPendingDisplay => false;
            public event Action<GameSettingsData> Changed { add { } remove { } }
            public void SetVolume(string key, float value) { }
            public void SetSensitivity(float value) { }
            public void SetReduceMotion(bool value) { }
            public void SetPostProcessing(bool value) { }
            public void SetBrightness(float value) { }
            public void SetScreenEffects(float value) { }
            public void SetLanguage(LanguageSetting language) { }
            public void SetShowTutorialHints(bool value) { }
            public void SetDifficulty(DifficultySetting difficulty) { }
            public void RequestDisplay(WindowModeSetting mode, int width, int height) { }
            public void ConfirmDisplay() { }
            public void RevertDisplay() { }
            public void Save() { }
        }
    }
}
