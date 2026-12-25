using NUnit.Framework;
using RetroFPS.UI.HUD;
using RetroFPS.UI.Menu;
using UnityEditor;
using UnityEngine;

namespace RetroFPS.Tests
{
    public sealed class UiSkinCatalogTests
    {
        private UiSkinCatalog _catalog;
        private MenuTheme _menuTheme;
        private HudTheme _hudTheme;
        private Texture2D _idleTex;
        private Texture2D _pressedTex;

        [SetUp]
        public void SetUp()
        {
            _catalog = ScriptableObject.CreateInstance<UiSkinCatalog>();
            _menuTheme = ScriptableObject.CreateInstance<MenuTheme>();
            _hudTheme = ScriptableObject.CreateInstance<HudTheme>();
            _idleTex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            _pressedTex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        }

        [TearDown]
        public void TearDown()
        {
            if (_catalog != null) Object.DestroyImmediate(_catalog);
            if (_menuTheme != null) Object.DestroyImmediate(_menuTheme);
            if (_hudTheme != null) Object.DestroyImmediate(_hudTheme);
            if (_idleTex != null) Object.DestroyImmediate(_idleTex);
            if (_pressedTex != null) Object.DestroyImmediate(_pressedTex);
        }

        [Test]
        public void EmptyCatalogHelpersAreNullSafeAndReportIncompleteCoreSprites()
        {
            Assert.That(_catalog.HasCoreSprites(), Is.False);
            Assert.That(_catalog.GetCardFace(0), Is.Null);
            Assert.That(_catalog.GetCardFace(-1), Is.Null);
            Assert.That(_catalog.GetCardFace(99), Is.Null);
            Assert.That(_catalog.GetCardFlipFrames(0), Is.Null);
            Assert.That(_catalog.GetCardFlipFrames(99), Is.Null);
            Assert.That(_catalog.GetCardIllustration(0), Is.Null);
            Assert.That(_catalog.GetCardIllustration(-5), Is.Null);
            Assert.That(_catalog.GetArchetypeGem(0), Is.Null);
            Assert.That(_catalog.GetArchetypeGem(4), Is.Null);
            Assert.That(_catalog.GetSkillIcon(0, 0), Is.Null);
            Assert.That(_catalog.GetSkillIcon(1, -3), Is.Null);
            Assert.That(_catalog.GetSkillIcon(9, 0), Is.Null);
        }

        [Test]
        public void CatalogHelpersReturnExpectedArchetypesAndWrapModulo()
        {
            Sprite redFirst = CreateDummySprite("RedFirst");
            Sprite redLast = CreateDummySprite("RedLast");
            Sprite blueLast = CreateDummySprite("BlueLast");
            Sprite yellowLast = CreateDummySprite("YellowLast");
            Sprite purpleLast = CreateDummySprite("PurpleLast");
            Sprite illus0 = CreateDummySprite("Illus0");
            Sprite illus1 = CreateDummySprite("Illus1");
            Sprite gemRed = CreateDummySprite("GemRed");
            Sprite gemBlue = CreateDummySprite("GemBlue");
            Sprite gemGold = CreateDummySprite("GemGold");
            Sprite gemPurple = CreateDummySprite("GemPurple");
            Sprite skillGold0 = CreateDummySprite("SkillGold0");
            Sprite skillGold1 = CreateDummySprite("SkillGold1");
            Sprite skillRed0 = CreateDummySprite("SkillRed0");
            Sprite skillSilver0 = CreateDummySprite("SkillSilver0");
            Sprite panelGold = CreateDummySprite("PanelGold");
            Sprite panelHud = CreateDummySprite("PanelHud");
            Sprite btnIdle = CreateDummySprite("BtnIdle");
            Sprite barRed = CreateDummySprite("BarRed");

            try
            {
                var so = new SerializedObject(_catalog);
                SetArray(so, "cardBlankRed", new[] { redFirst, redLast });
                SetArray(so, "cardBlankBlue", new[] { blueLast });
                SetArray(so, "cardBlankYellow", new[] { yellowLast });
                SetArray(so, "cardBlankPurple", new[] { purpleLast });
                SetArray(so, "cardIllustrations", new[] { illus0, illus1 });
                SetArray(so, "skillIconsGold", new[] { skillGold0, skillGold1 });
                SetArray(so, "skillIconsRed", new[] { skillRed0 });
                SetArray(so, "skillIconsSilver", new[] { skillSilver0 });

                so.FindProperty("gemDiamondRed").objectReferenceValue = gemRed;
                so.FindProperty("gemDiamondBlue").objectReferenceValue = gemBlue;
                so.FindProperty("gemDiamondGold").objectReferenceValue = gemGold;
                so.FindProperty("gemDiamondPurple").objectReferenceValue = gemPurple;
                so.FindProperty("panelOrnateGold").objectReferenceValue = panelGold;
                so.FindProperty("panelHudPlate").objectReferenceValue = panelHud;
                so.FindProperty("buttonPrimaryIdle").objectReferenceValue = btnIdle;
                so.FindProperty("barFillRed").objectReferenceValue = barRed;
                so.ApplyModifiedPropertiesWithoutUndo();

                Assert.That(_catalog.HasCoreSprites(), Is.True);
                Assert.That(_catalog.GetCardFace(0), Is.EqualTo(redLast));
                Assert.That(_catalog.GetCardFace(1), Is.EqualTo(blueLast));
                Assert.That(_catalog.GetCardFace(2), Is.EqualTo(yellowLast));
                Assert.That(_catalog.GetCardFace(3), Is.EqualTo(purpleLast));
                Assert.That(_catalog.GetCardFlipFrames(0).Length, Is.EqualTo(2));

                Assert.That(_catalog.GetCardIllustration(0), Is.EqualTo(illus0));
                Assert.That(_catalog.GetCardIllustration(2), Is.EqualTo(illus0));
                Assert.That(_catalog.GetCardIllustration(3), Is.EqualTo(illus1));
                Assert.That(_catalog.GetCardIllustration(-1), Is.EqualTo(illus1));

                Assert.That(_catalog.GetArchetypeGem(0), Is.EqualTo(gemRed));
                Assert.That(_catalog.GetArchetypeGem(1), Is.EqualTo(gemBlue));
                Assert.That(_catalog.GetArchetypeGem(2), Is.EqualTo(gemGold));
                Assert.That(_catalog.GetArchetypeGem(3), Is.EqualTo(gemPurple));

                Assert.That(_catalog.GetSkillIcon(0, 0), Is.EqualTo(skillGold0));
                Assert.That(_catalog.GetSkillIcon(0, 3), Is.EqualTo(skillGold1));
                Assert.That(_catalog.GetSkillIcon(0, -1), Is.EqualTo(skillGold1));
                Assert.That(_catalog.GetSkillIcon(1, 5), Is.EqualTo(skillRed0));
                Assert.That(_catalog.GetSkillIcon(2, 5), Is.EqualTo(skillSilver0));
                Assert.That(_catalog.GetSkillIcon(3, 0), Is.Null);
            }
            finally
            {
                DestroySpriteAndTexture(redFirst);
                DestroySpriteAndTexture(redLast);
                DestroySpriteAndTexture(blueLast);
                DestroySpriteAndTexture(yellowLast);
                DestroySpriteAndTexture(purpleLast);
                DestroySpriteAndTexture(illus0);
                DestroySpriteAndTexture(illus1);
                DestroySpriteAndTexture(gemRed);
                DestroySpriteAndTexture(gemBlue);
                DestroySpriteAndTexture(gemGold);
                DestroySpriteAndTexture(gemPurple);
                DestroySpriteAndTexture(skillGold0);
                DestroySpriteAndTexture(skillGold1);
                DestroySpriteAndTexture(skillRed0);
                DestroySpriteAndTexture(skillSilver0);
                DestroySpriteAndTexture(panelGold);
                DestroySpriteAndTexture(panelHud);
                DestroySpriteAndTexture(btnIdle);
                DestroySpriteAndTexture(barRed);
            }
        }

        [Test]
        public void CursorResolutionHandlesVisibilityLockAndPressedFallback()
        {
            var so = new SerializedObject(_catalog);
            so.FindProperty("cursorIdle").objectReferenceValue = _idleTex;
            so.FindProperty("cursorPressed").objectReferenceValue = _pressedTex;
            so.ApplyModifiedPropertiesWithoutUndo();

            Assert.That(UiCursorController.ResolveTargetTexture(null, true, CursorLockMode.None, false), Is.Null);
            Assert.That(UiCursorController.ResolveTargetTexture(_catalog, false, CursorLockMode.None, false), Is.Null);
            Assert.That(UiCursorController.ResolveTargetTexture(_catalog, true, CursorLockMode.Locked, false), Is.Null);
            Assert.That(UiCursorController.ResolveTargetTexture(_catalog, true, CursorLockMode.None, false), Is.EqualTo(_idleTex));
            Assert.That(UiCursorController.ResolveTargetTexture(_catalog, true, CursorLockMode.Confined, false), Is.EqualTo(_idleTex));
            Assert.That(UiCursorController.ResolveTargetTexture(_catalog, true, CursorLockMode.None, true), Is.EqualTo(_pressedTex));

            so.FindProperty("cursorPressed").objectReferenceValue = null;
            so.ApplyModifiedPropertiesWithoutUndo();
            Assert.That(UiCursorController.ResolveTargetTexture(_catalog, true, CursorLockMode.None, true), Is.EqualTo(_idleTex));
        }

        [Test]
        public void MenuThemeAndHudThemeTokensHaveOpaqueDefaultsAndDelegateSkin()
        {
            Assert.That(_menuTheme.BrassBorder.a, Is.EqualTo(1f));
            Assert.That(_menuTheme.GoldAccent.a, Is.EqualTo(1f));
            Assert.That(_menuTheme.BoonColor.a, Is.EqualTo(1f));
            Assert.That(_menuTheme.CurseColor.a, Is.EqualTo(1f));
            Assert.That(_menuTheme.SurfaceElevated.a, Is.EqualTo(1f));

            Assert.That(_hudTheme.DamageBuffer.a, Is.EqualTo(1f));
            Assert.That(_hudTheme.OverhealFill.a, Is.EqualTo(1f));
            Assert.That(_hudTheme.RelicReady.a, Is.EqualTo(1f));
            Assert.That(_hudTheme.Skin, Is.Null);

            var menuSo = new SerializedObject(_menuTheme);
            menuSo.FindProperty("skin").objectReferenceValue = _catalog;
            menuSo.ApplyModifiedPropertiesWithoutUndo();

            var hudSo = new SerializedObject(_hudTheme);
            hudSo.FindProperty("menuTheme").objectReferenceValue = _menuTheme;
            hudSo.ApplyModifiedPropertiesWithoutUndo();

            Assert.That(_hudTheme.Skin, Is.EqualTo(_catalog));
        }

        private static Sprite CreateDummySprite(string name)
        {
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false) { name = name };
            var sprite = Sprite.Create(tex, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f), 100f);
            sprite.name = name;
            return sprite;
        }

        private static void DestroySpriteAndTexture(Sprite sprite)
        {
            if (sprite == null) return;
            Texture2D tex = sprite.texture;
            Object.DestroyImmediate(sprite);
            if (tex != null) Object.DestroyImmediate(tex);
        }

        private static void SetArray(SerializedObject so, string propName, Sprite[] sprites)
        {
            SerializedProperty prop = so.FindProperty(propName);
            prop.arraySize = sprites.Length;
            for (int i = 0; i < sprites.Length; i++)
            {
                prop.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
            }
        }
    }
}
