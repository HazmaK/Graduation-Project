using System;
using System.Collections.Generic;
using System.IO;
using RetroFPS.UI.Menu;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RetroFPS.Editor
{
    /// <summary>Imports curated Pixel Quest Vol.3 UI assets and populates <see cref="UiSkinCatalog"/>.</summary>
    public static class UiPixelQuestImporter
    {
        private const string SourcePackRoot = @"C:\Users\karac\Desktop\GraduationProject_Creative\2D Pixel Quest Vol3_ The UI-GUI";
        private const string DestRoot = "Assets/_Project/Art/Textures/UI/PixelQuest";
        private const string CatalogPath = "Assets/_Project/Data/UI/UiSkinCatalog_Default.asset";
        private const string MenuThemePath = "Assets/_Project/Data/UI/MenuTheme_KanVeKemik.asset";

        private readonly struct SpriteSpec
        {
            public readonly string FieldName;
            public readonly string SourceRelPath;
            public readonly string DestRelPath;
            public readonly Vector4 Border;

            public SpriteSpec(string fieldName, string sourceRelPath, string destRelPath, Vector4 border)
            {
                FieldName = fieldName;
                SourceRelPath = sourceRelPath;
                DestRelPath = destRelPath;
                Border = border;
            }
        }

        private readonly struct CursorSpec
        {
            public readonly string FieldName;
            public readonly string SourceRelPath;
            public readonly string DestRelPath;

            public CursorSpec(string fieldName, string sourceRelPath, string destRelPath)
            {
                FieldName = fieldName;
                SourceRelPath = sourceRelPath;
                DestRelPath = destRelPath;
            }
        }

        private static readonly SpriteSpec[] SingleSprites =
        {
            // Panels (pixel-measured exact flat-stretch 9-slice borders so corner filigree never stretches)
            new SpriteSpec("panelOrnateGold", @"Panels\Panels\F-UI_Panel_O_1.png", "Panels/F-UI_Panel_O_1.png", new Vector4(41, 41, 41, 41)),
            new SpriteSpec("panelOrnateIron", @"Panels\Panels\F-UI_Panel_P_1.png", "Panels/F-UI_Panel_P_1.png", new Vector4(41, 41, 41, 41)),
            new SpriteSpec("panelOrnateClasp", @"Panels\Panels\F-UI_Panel_Q_1.png", "Panels/F-UI_Panel_Q_1.png", new Vector4(41, 41, 41, 41)),
            new SpriteSpec("panelDialog", @"Panels\Panels\F-UI_Panel_H.png", "Panels/F-UI_Panel_H.png", new Vector4(22, 32, 22, 33)),
            new SpriteSpec("panelCompact", @"Panels\Panels\F-UI_Panel_M.png", "Panels/F-UI_Panel_M.png", new Vector4(26, 26, 26, 26)),
            new SpriteSpec("panelHudPlate", @"Panels\Panels\F-UI_Panel_A.png", "Panels/F-UI_Panel_A.png", new Vector4(12, 10, 12, 10)),
            new SpriteSpec("panelSubCard", @"Panels\Panels\F-UI_Panel_L.png", "Panels/F-UI_Panel_L.png", new Vector4(16, 16, 16, 16)),
            new SpriteSpec("frameCornerAccent", @"Panels\Frames\F-U_Frame0.png", "Panels/F-U_Frame0.png", new Vector4(26, 26, 26, 26)),
            new SpriteSpec("detailOrnament", @"Panels\Frames\F-U_Detail1.png", "Panels/F-U_Detail1.png", Vector4.zero),

            // Buttons (130x28: preserve full stepped shoulders/wings horizontally, match exact height via StripPpm)
            new SpriteSpec("buttonPrimaryIdle", @"Menu Buttons And Switch\Menu Buttons\Buttons A\ButtonA-Idle.png", "Buttons/ButtonA-Idle.png", new Vector4(44, 10, 44, 10)),
            new SpriteSpec("buttonPrimaryHover", @"Menu Buttons And Switch\Menu Buttons\Buttons A\ButtonA2-Hoover.png", "Buttons/ButtonA2-Hoover.png", new Vector4(44, 10, 44, 10)),
            new SpriteSpec("buttonPrimaryPressed", @"Menu Buttons And Switch\Menu Buttons\Buttons A\ButtonA1-Pressed.png", "Buttons/ButtonA1-Pressed.png", new Vector4(44, 10, 44, 10)),
            new SpriteSpec("buttonSecondaryIdle", @"Menu Buttons And Switch\Menu Buttons\Buttons B\ButtonB-Idle.png", "Buttons/ButtonB-Idle.png", new Vector4(46, 10, 46, 10)),
            new SpriteSpec("buttonSecondaryHover", @"Menu Buttons And Switch\Menu Buttons\Buttons B\ButtonB1-Hoover.png", "Buttons/ButtonB1-Hoover.png", new Vector4(46, 10, 46, 10)),
            new SpriteSpec("buttonSecondaryPressed", @"Menu Buttons And Switch\Menu Buttons\Buttons B\ButtonB1-Pressed.png", "Buttons/ButtonB1-Pressed.png", new Vector4(46, 10, 46, 10)),
            new SpriteSpec("buttonTabIdle", @"Menu Buttons And Switch\Menu Buttons\Buttons C\ButtonC-Idle.png", "Buttons/ButtonC-Idle.png", new Vector4(42, 10, 42, 10)),
            new SpriteSpec("buttonTabHover", @"Menu Buttons And Switch\Menu Buttons\Buttons C\ButtonC1-Hoover.png", "Buttons/ButtonC1-Hoover.png", new Vector4(42, 10, 42, 10)),
            new SpriteSpec("buttonTabActive", @"Menu Buttons And Switch\Menu Buttons\Buttons C\ButtonC1-Pressed.png", "Buttons/ButtonC1-Pressed.png", new Vector4(42, 10, 42, 10)),

            // Titles & Banners (78x18: chamfered ends 8px, top/bottom 6px)
            new SpriteSpec("titleBarDark", @"Panels\Titles\F-UI_Title C.png", "Banners/F-UI_Title C.png", new Vector4(8, 6, 8, 6)),
            new SpriteSpec("titleBarCrimson", @"Panels\Titles\F-UI_Title D.png", "Banners/F-UI_Title D.png", new Vector4(8, 6, 8, 6)),
            new SpriteSpec("bannerTapestry", @"Banners\F-UI_RedBannerA.png", "Banners/F-UI_RedBannerA.png", Vector4.zero),
            new SpriteSpec("bannerCrest", @"Panels\Panels\F-UI_Banner_A1.png", "Banners/F-UI_Banner_A1.png", new Vector4(16, 24, 16, 14)),

            // Bars & Controls (SlideBar_A1 86x10, SlideBar_B1 90x14)
            new SpriteSpec("healthBarFrame", @"Dynamic Bars\F-UI_DynamicBar_G3.png", "Bars/F-UI_DynamicBar_G3.png", Vector4.zero),
            new SpriteSpec("bossBarFrame", @"Dynamic Bars\F-UI_DynamicBar_A4.png", "Bars/F-UI_DynamicBar_A4.png", Vector4.zero),
            new SpriteSpec("slideTrack", @"Slide Bar\F-UI_SlideBar_A1.png", "Bars/F-UI_SlideBar_A1.png", new Vector4(5, 3, 5, 3)),
            new SpriteSpec("slideTrackHeavy", @"Slide Bar\F-UI_SlideBar_B1.png", "Bars/F-UI_SlideBar_B1.png", new Vector4(7, 4, 7, 4)),
            new SpriteSpec("barFillRed", @"Slide Bar\F-UI_RedBar.png", "Bars/F-UI_RedBar.png", new Vector4(2, 1, 2, 1)),
            new SpriteSpec("barFillRedBuffer", @"Slide Bar\F-UI_RedBar - Buffer.png", "Bars/F-UI_RedBar - Buffer.png", new Vector4(2, 1, 2, 1)),
            new SpriteSpec("barFillGold", @"Slide Bar\F-UI_GoldBar.png", "Bars/F-UI_GoldBar.png", new Vector4(2, 1, 2, 1)),
            new SpriteSpec("barFillBlue", @"Slide Bar\F-UI_BlueBar.png", "Bars/F-UI_BlueBar.png", new Vector4(2, 1, 2, 1)),
            new SpriteSpec("barFillGreen", @"Slide Bar\F-UI_GreenBar.png", "Bars/F-UI_GreenBar.png", new Vector4(2, 1, 2, 1)),
            new SpriteSpec("barFillSilver", @"Slide Bar\F-UI_SilverBar.png", "Bars/F-UI_SilverBar.png", new Vector4(2, 1, 2, 1)),
            new SpriteSpec("sliderHandle", @"Slide Bar\Handles\F-U_SlidebarHandle_A1.png", "Controls/F-U_SlidebarHandle_A1.png", Vector4.zero),
            new SpriteSpec("switchOff", @"Menu Buttons And Switch\Switch\F-UI_SwitchA_OFF.png", "Controls/F-UI_SwitchA_OFF.png", Vector4.zero),
            new SpriteSpec("switchOn", @"Menu Buttons And Switch\Switch\F-UI_SwitchA_ON.png", "Controls/F-UI_SwitchA_ON.png", Vector4.zero),

            // Gems & Slots
            new SpriteSpec("gemDiamondEmpty", @"Gems\F-UI_Gem_EmptySlot2.png", "Gems/F-UI_Gem_EmptySlot2.png", Vector4.zero),
            new SpriteSpec("gemDiamondRed", @"Gems\F-UI_Gem_B3.png", "Gems/F-UI_Gem_B3.png", Vector4.zero),
            new SpriteSpec("gemDiamondGold", @"Gems\F-UI_Gem_B6.png", "Gems/F-UI_Gem_B6.png", Vector4.zero),
            new SpriteSpec("gemDiamondBlue", @"Gems\F-UI_Gem_B2.png", "Gems/F-UI_Gem_B2.png", Vector4.zero),
            new SpriteSpec("gemDiamondPurple", @"Gems\F-UI_Gem_B4.png", "Gems/F-UI_Gem_B4.png", Vector4.zero),
            new SpriteSpec("gemDiamondGreen", @"Gems\F-UI_Gem_B1.png", "Gems/F-UI_Gem_B1.png", Vector4.zero),
            new SpriteSpec("gemOctagonRed", @"Gems\F-UI_Gem_D3.png", "Gems/F-UI_Gem_D3.png", Vector4.zero),
            new SpriteSpec("gemSquareGold", @"Gems\F-UI_Gem_F6.png", "Gems/F-UI_Gem_F6.png", Vector4.zero),
            new SpriteSpec("slotBronze", @"Panels\Slots\F-U_SlotA2.png", "Slots/F-U_SlotA2.png", new Vector4(8, 8, 8, 8)),
            new SpriteSpec("slotIronRiveted", @"Panels\Slots\F-U_SlotD1.png", "Slots/F-U_SlotD1.png", new Vector4(8, 8, 8, 8)),
            new SpriteSpec("slotCopperAccent", @"Panels\Slots\F-U_SlotC3.png", "Slots/F-U_SlotC3.png", new Vector4(8, 8, 8, 8)),

            // Icons
            new SpriteSpec("iconArrowLeft", @"Menu Icons\F-UI_MenuIcons_A1.png", "Icons/F-UI_MenuIcons_A1.png", Vector4.zero),
            new SpriteSpec("iconArrowRight", @"Menu Icons\F-UI_MenuIcons_A2.png", "Icons/F-UI_MenuIcons_A2.png", Vector4.zero),
            new SpriteSpec("iconClose", @"Menu Icons\F-UI_MenuIcons_A3.png", "Icons/F-UI_MenuIcons_A3.png", Vector4.zero),
            new SpriteSpec("iconCheck", @"Menu Icons\F-UI_MenuIcons_A4.png", "Icons/F-UI_MenuIcons_A4.png", Vector4.zero),
            new SpriteSpec("iconAudioOn", @"Menu Icons\F-UI_MenuIcons_A7.png", "Icons/F-UI_MenuIcons_A7.png", Vector4.zero),
            new SpriteSpec("iconWeaponCrossbow", @"Objects Icons Inventory\Single objects\F-U_ObjectIcon_12.png", "Icons/F-U_ObjectIcon_12.png", Vector4.zero),
            new SpriteSpec("iconWeaponShotgun", @"Objects Icons Inventory\Single objects\F-U_ObjectIcon_100.png", "Icons/F-U_ObjectIcon_100.png", Vector4.zero),
            new SpriteSpec("iconWeaponBlade", @"Objects Icons Inventory\Single objects\F-U_ObjectIcon_113.png", "Icons/F-U_ObjectIcon_113.png", Vector4.zero),
            new SpriteSpec("iconBoneKey", @"Objects Icons Inventory\Single objects\F-U_ObjectIcon_10.png", "Icons/F-U_ObjectIcon_10.png", Vector4.zero),
            new SpriteSpec("iconSkull", @"Objects Icons Inventory\Single objects\F-U_ObjectIcon_198.png", "Icons/F-U_ObjectIcon_198.png", Vector4.zero),
            new SpriteSpec("iconParryShield", @"Objects Icons Inventory\Single objects\F-U_ObjectIcon_148.png", "Icons/F-U_ObjectIcon_148.png", Vector4.zero),
            new SpriteSpec("iconRelicDefault", @"Objects Icons Inventory\Single objects\F-U_ObjectIcon_171.png", "Icons/F-U_ObjectIcon_171.png", Vector4.zero),
            new SpriteSpec("iconHourglass", @"Objects Icons Inventory\Single objects\F-U_ObjectIcon_193.png", "Icons/F-U_ObjectIcon_193.png", Vector4.zero),
            new SpriteSpec("iconCodexBook", @"Objects Icons Inventory\Single objects\F-U_ObjectIcon_164.png", "Icons/F-U_ObjectIcon_164.png", Vector4.zero),
            new SpriteSpec("bookChapterOn", @"Inventory Book\Inventory-Chapter_On.png", "Book/Inventory-Chapter_On.png", Vector4.zero),
            new SpriteSpec("bookChapterOff", @"Inventory Book\Inventory-Chapter_Off.png", "Book/Inventory-Chapter_Off.png", Vector4.zero),
            new SpriteSpec("victoryStar", @"Victory Star\F-UI_VictoryStarAnimation_05.png", "Icons/F-UI_VictoryStarAnimation_05.png", Vector4.zero),
        };

        private static readonly CursorSpec[] Cursors =
        {
            new CursorSpec("cursorIdle", @"Cursors\F-UI_Cursor1.png", "Cursors/Cursor_Idle.png"),
            new CursorSpec("cursorPressed", @"Cursors\F-UI_Cursor2.png", "Cursors/Cursor_Pressed.png"),
        };

        [MenuItem("RetroFPS/Import Pixel Quest UI Skin", false, 19)]
        private static void ImportMenu()
        {
            EnsureSkinCatalog(forceReimport: true);
        }

        /// <summary>
        /// Copies curated Pixel Quest sprites/cursors into the project, configures crisp pixel import settings,
        /// creates or updates <c>UiSkinCatalog_Default.asset</c>, and wires it into <c>MenuTheme_KanVeKemik.asset</c>.
        /// </summary>
        public static UiSkinCatalog EnsureSkinCatalog(bool forceReimport = false)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[UiPixelQuestImporter] Exit Play Mode before importing UI skin.");
                return AssetDatabase.LoadAssetAtPath<UiSkinCatalog>(CatalogPath);
            }

            List<SpriteSpec> allSprites = BuildAllSpriteSpecs();
            bool hasSourcePack = Directory.Exists(SourcePackRoot);
            if (!hasSourcePack)
            {
                Debug.LogWarning($"[UiPixelQuestImporter] Source pack not found at '{SourcePackRoot}'. Using already-copied files under '{DestRoot}'.");
            }

            bool copiedAny = false;
            if (hasSourcePack)
            {
                for (int i = 0; i < allSprites.Count; i++)
                {
                    if (CopySpriteIfNeeded(allSprites[i].SourceRelPath, allSprites[i].DestRelPath, forceReimport))
                    {
                        copiedAny = true;
                    }
                }

                for (int i = 0; i < Cursors.Length; i++)
                {
                    if (CopyCursorUpscaledIfNeeded(Cursors[i].SourceRelPath, Cursors[i].DestRelPath, forceReimport))
                    {
                        copiedAny = true;
                    }
                }
            }

            if (copiedAny)
            {
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            }

            for (int i = 0; i < allSprites.Count; i++)
            {
                ConfigureSpriteImporter(GetDestAssetPath(allSprites[i].DestRelPath), allSprites[i].Border, forceReimport);
            }

            for (int i = 0; i < Cursors.Length; i++)
            {
                ConfigureCursorImporter(GetDestAssetPath(Cursors[i].DestRelPath), forceReimport);
            }

            EnsureAssetFolder(Path.GetDirectoryName(CatalogPath).Replace('\\', '/'));
            UiSkinCatalog catalog = AssetDatabase.LoadAssetAtPath<UiSkinCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<UiSkinCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }

            PopulateCatalog(catalog, allSprites, overwriteAssigned: forceReimport);
            WireMenuTheme(catalog, overwriteAssigned: forceReimport);
            AssetDatabase.SaveAssets();
            return catalog;
        }

        private static List<SpriteSpec> BuildAllSpriteSpecs()
        {
            var specs = new List<SpriteSpec>(SingleSprites.Length + 133);
            specs.AddRange(SingleSprites);

            AddSequenceSpecs(specs, "cardBackFrames", @"Skill Cards- Flip Animations\Back Face Flip\Back Face Flip B\F-U_CardB_BackFlip{0:D2}.png", "Cards/F-U_CardB_BackFlip{0:D2}.png", 1, 4);
            AddSequenceSpecs(specs, "cardBlankRed", @"Skill Cards- Flip Animations\Skills face flip - Blank\F-U_Blank Red CardFlip{0:D2}.png", "Cards/F-U_Blank Red CardFlip{0:D2}.png", 1, 4);
            AddSequenceSpecs(specs, "cardBlankBlue", @"Skill Cards- Flip Animations\Skills face flip - Blank\F-U_Blank Blue CardFlip{0:D2}.png", "Cards/F-U_Blank Blue CardFlip{0:D2}.png", 1, 4);
            AddSequenceSpecs(specs, "cardBlankYellow", @"Skill Cards- Flip Animations\Skills face flip - Blank\F-U_Blank Yellow CardFlip{0:D2}.png", "Cards/F-U_Blank Yellow CardFlip{0:D2}.png", 1, 4);
            AddSequenceSpecs(specs, "cardBlankPurple", @"Skill Cards- Flip Animations\Skills face flip - Blank\F-U_Blank Purple CardFlip{0:D2}.png", "Cards/F-U_Blank Purple CardFlip{0:D2}.png", 1, 4);
            AddSequenceSpecs(specs, "cardIllustrations", @"Skill Cards- Flip Animations\Skills face flip - Solo Images\Single frames\F_U_Card_Ability{0:D2}_Flip04.png", "Cards/F_U_Card_Ability{0:D2}_Flip04.png", 1, 65);
            AddSequenceSpecs(specs, "bookPages", @"Inventory Book\Inventory-Book_{0:D2}.png", "Book/Inventory-Book_{0:D2}.png", 1, 4);

            AddSequenceSpecs(specs, "skillIconsGold", @"Skill Icons\Gold\F_UI_Skill{0:D2}.png", "Icons/SkillGold/F_UI_Skill{0:D2}.png", 1, 16);
            AddSequenceSpecs(specs, "skillIconsRed", @"Skill Icons\Red\F_UI_Skill{0:D2}.png", "Icons/SkillRed/F_UI_Skill{0:D2}.png", 1, 16);
            AddSequenceSpecs(specs, "skillIconsSilver", @"Skill Icons\Silver\F_UI_Skill{0:D2}.png", "Icons/SkillSilver/F_UI_Skill{0:D2}.png", 1, 16);

            return specs;
        }

        private static void AddSequenceSpecs(List<SpriteSpec> specs, string fieldName, string sourceFormat, string destFormat, int startInclusive, int endInclusive)
        {
            for (int i = startInclusive; i <= endInclusive; i++)
            {
                specs.Add(new SpriteSpec(fieldName, string.Format(sourceFormat, i), string.Format(destFormat, i), Vector4.zero));
            }
        }

        private static string GetDestAssetPath(string destRelPath)
        {
            return DestRoot + "/" + destRelPath.Replace('\\', '/');
        }

        private static string GetFullProjectFilePath(string assetPath)
        {
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            return Path.Combine(projectRoot, assetPath.Replace('/', Path.DirectorySeparatorChar));
        }

        private static bool CopySpriteIfNeeded(string sourceRelPath, string destRelPath, bool overwrite)
        {
            string destAssetPath = GetDestAssetPath(destRelPath);
            string destFullPath = GetFullProjectFilePath(destAssetPath);
            if (!overwrite && File.Exists(destFullPath))
            {
                return false;
            }

            string srcFullPath = Path.Combine(SourcePackRoot, sourceRelPath);
            if (!File.Exists(srcFullPath))
            {
                Debug.LogWarning($"[UiPixelQuestImporter] Missing source sprite: {srcFullPath}");
                return false;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(destFullPath));
            File.Copy(srcFullPath, destFullPath, true);
            return true;
        }

        private static bool CopyCursorUpscaledIfNeeded(string sourceRelPath, string destRelPath, bool overwrite)
        {
            string destAssetPath = GetDestAssetPath(destRelPath);
            string destFullPath = GetFullProjectFilePath(destAssetPath);
            if (!overwrite && File.Exists(destFullPath))
            {
                return false;
            }

            string srcFullPath = Path.Combine(SourcePackRoot, sourceRelPath);
            if (!File.Exists(srcFullPath))
            {
                Debug.LogWarning($"[UiPixelQuestImporter] Missing source cursor: {srcFullPath}");
                return false;
            }

            byte[] srcBytes = File.ReadAllBytes(srcFullPath);
            Texture2D srcTex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            Texture2D dstTex = null;
            try
            {
                if (!srcTex.LoadImage(srcBytes, false))
                {
                    Debug.LogWarning($"[UiPixelQuestImporter] Failed to decode cursor PNG: {srcFullPath}");
                    return false;
                }

                int w = srcTex.width;
                int h = srcTex.height;
                int dstW = w * 2;
                int dstH = h * 2;
                Color32[] srcPixels = srcTex.GetPixels32();
                Color32[] dstPixels = new Color32[dstW * dstH];

                for (int y = 0; y < h; y++)
                {
                    int srcRow = y * w;
                    int dstRow0 = (y * 2) * dstW;
                    int dstRow1 = (y * 2 + 1) * dstW;
                    for (int x = 0; x < w; x++)
                    {
                        Color32 c = srcPixels[srcRow + x];
                        int dx = x * 2;
                        dstPixels[dstRow0 + dx] = c;
                        dstPixels[dstRow0 + dx + 1] = c;
                        dstPixels[dstRow1 + dx] = c;
                        dstPixels[dstRow1 + dx + 1] = c;
                    }
                }

                dstTex = new Texture2D(dstW, dstH, TextureFormat.RGBA32, false);
                dstTex.SetPixels32(dstPixels);
                dstTex.Apply(false, false);

                Directory.CreateDirectory(Path.GetDirectoryName(destFullPath));
                File.WriteAllBytes(destFullPath, dstTex.EncodeToPNG());
                return true;
            }
            finally
            {
                Object.DestroyImmediate(srcTex);
                if (dstTex != null) Object.DestroyImmediate(dstTex);
            }
        }

        private static void ConfigureSpriteImporter(string assetPath, Vector4 requestedBorder, bool forceReimport)
        {
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;

            Vector4 clampedBorder = Vector4.zero;
            if (requestedBorder != Vector4.zero)
            {
                importer.GetSourceTextureWidthAndHeight(out int w, out int h);
                int maxX = Mathf.Max(0, (w / 2) - 1);
                int maxY = Mathf.Max(0, (h / 2) - 1);
                clampedBorder = new Vector4(
                    Mathf.Clamp(requestedBorder.x, 0f, maxX),
                    Mathf.Clamp(requestedBorder.y, 0f, maxY),
                    Mathf.Clamp(requestedBorder.z, 0f, maxX),
                    Mathf.Clamp(requestedBorder.w, 0f, maxY));
            }

            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            TextureImporterPlatformSettings platform = importer.GetDefaultPlatformTextureSettings();

            bool needsReimport = forceReimport
                || importer.textureType != TextureImporterType.Sprite
                || importer.spriteImportMode != SpriteImportMode.Single
                || !Mathf.Approximately(importer.spritePixelsPerUnit, 100f)
                || importer.filterMode != FilterMode.Point
                || importer.mipmapEnabled
                || importer.wrapMode != TextureWrapMode.Clamp
                || importer.textureCompression != TextureImporterCompression.Uncompressed
                || importer.npotScale != TextureImporterNPOTScale.None
                || !importer.alphaIsTransparency
                || settings.spriteMeshType != SpriteMeshType.FullRect
                || importer.spriteBorder != clampedBorder
                || platform.format != TextureImporterFormat.RGBA32
                || platform.textureCompression != TextureImporterCompression.Uncompressed;

            if (!needsReimport) return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;

            TextureImporterSettings updatedSettings = new TextureImporterSettings();
            importer.ReadTextureSettings(updatedSettings);
            updatedSettings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(updatedSettings);

            importer.spritePixelsPerUnit = 100f;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.alphaIsTransparency = true;
            importer.spriteBorder = clampedBorder;

            platform.format = TextureImporterFormat.RGBA32;
            platform.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SetPlatformTextureSettings(platform);

            importer.SaveAndReimport();
        }

        private static void ConfigureCursorImporter(string assetPath, bool forceReimport)
        {
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;

            TextureImporterPlatformSettings platform = importer.GetDefaultPlatformTextureSettings();

            bool needsReimport = forceReimport
                || importer.textureType != TextureImporterType.Cursor
                || !importer.isReadable
                || importer.filterMode != FilterMode.Point
                || importer.mipmapEnabled
                || importer.textureCompression != TextureImporterCompression.Uncompressed
                || importer.npotScale != TextureImporterNPOTScale.None
                || !importer.alphaIsTransparency
                || platform.format != TextureImporterFormat.RGBA32
                || platform.textureCompression != TextureImporterCompression.Uncompressed;

            if (!needsReimport) return;

            importer.textureType = TextureImporterType.Cursor;
            importer.isReadable = true;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.alphaIsTransparency = true;

            platform.format = TextureImporterFormat.RGBA32;
            platform.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SetPlatformTextureSettings(platform);

            importer.SaveAndReimport();
        }

        private static void PopulateCatalog(UiSkinCatalog catalog, List<SpriteSpec> allSprites, bool overwriteAssigned)
        {
            var serialized = new SerializedObject(catalog);
            var arrayBuckets = new Dictionary<string, List<Sprite>>(10);
            bool changed = false;

            for (int i = 0; i < allSprites.Count; i++)
            {
                SpriteSpec spec = allSprites[i];
                string assetPath = GetDestAssetPath(spec.DestRelPath);
                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
                SerializedProperty prop = serialized.FindProperty(spec.FieldName);
                if (prop == null)
                {
                    Debug.LogWarning($"[UiPixelQuestImporter] Serialized property '{spec.FieldName}' not found on UiSkinCatalog.");
                    continue;
                }

                if (prop.isArray && prop.propertyType == SerializedPropertyType.Generic)
                {
                    if (!arrayBuckets.TryGetValue(spec.FieldName, out List<Sprite> list))
                    {
                        list = new List<Sprite>(16);
                        arrayBuckets[spec.FieldName] = list;
                    }
                    list.Add(sprite);
                }
                else if (overwriteAssigned || prop.objectReferenceValue == null)
                {
                    if (prop.objectReferenceValue != sprite)
                    {
                        prop.objectReferenceValue = sprite;
                        changed = true;
                    }
                }
            }

            foreach (KeyValuePair<string, List<Sprite>> kvp in arrayBuckets)
            {
                SerializedProperty arrayProp = serialized.FindProperty(kvp.Key);
                if (arrayProp == null) continue;
                List<Sprite> list = kvp.Value;
                if (!overwriteAssigned && arrayProp.arraySize == list.Count)
                {
                    bool allAssigned = true;
                    for (int i = 0; i < arrayProp.arraySize; i++)
                    {
                        if (arrayProp.GetArrayElementAtIndex(i).objectReferenceValue == null)
                        {
                            allAssigned = false;
                            break;
                        }
                    }
                    if (allAssigned) continue;
                }
                arrayProp.arraySize = list.Count;
                for (int i = 0; i < list.Count; i++)
                {
                    arrayProp.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
                }
                changed = true;
            }

            for (int i = 0; i < Cursors.Length; i++)
            {
                CursorSpec cursor = Cursors[i];
                Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(GetDestAssetPath(cursor.DestRelPath));
                SerializedProperty prop = serialized.FindProperty(cursor.FieldName);
                if (prop != null && (overwriteAssigned || prop.objectReferenceValue == null) && prop.objectReferenceValue != tex)
                {
                    prop.objectReferenceValue = tex;
                    changed = true;
                }
            }

            SerializedProperty hotspotProp = serialized.FindProperty("cursorHotspot");
            if (hotspotProp != null && overwriteAssigned)
            {
                hotspotProp.vector2Value = new Vector2(2f, 2f);
                changed = true;
            }

            if (changed)
            {
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(catalog);
            }
        }

        private static void WireMenuTheme(UiSkinCatalog catalog, bool overwriteAssigned)
        {
            MenuTheme theme = AssetDatabase.LoadAssetAtPath<MenuTheme>(MenuThemePath);
            if (theme == null || catalog == null) return;

            var serialized = new SerializedObject(theme);
            SerializedProperty skinProp = serialized.FindProperty("skin");
            if (skinProp != null && (overwriteAssigned || skinProp.objectReferenceValue == null) && skinProp.objectReferenceValue != catalog)
            {
                skinProp.objectReferenceValue = catalog;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(theme);
            }
        }

        private static void EnsureAssetFolder(string folderPath)
        {
            if (string.IsNullOrEmpty(folderPath) || AssetDatabase.IsValidFolder(folderPath)) return;
            int split = folderPath.LastIndexOf('/');
            if (split > 0)
            {
                EnsureAssetFolder(folderPath.Substring(0, split));
                AssetDatabase.CreateFolder(folderPath.Substring(0, split), folderPath.Substring(split + 1));
            }
        }
    }
}
