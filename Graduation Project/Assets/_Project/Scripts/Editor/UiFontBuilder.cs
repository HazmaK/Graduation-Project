using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using RetroFPS.UI.Menu;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using Object = UnityEngine.Object;

namespace RetroFPS.Editor
{
    /// <summary>Builds and pre-warms Pixelify Sans TMP SDF font assets for PURGATOR UI.</summary>
    public static class UiFontBuilder
    {
        private const string SourceFolder = "Assets/_Project/Art/Fonts/";
        private const string OutputFolder = "Assets/_Project/Data/UI/Fonts/";
        private const string FantasyPixelPath = SourceFolder + "Fantasypixelfont.ttf";
        private const string PixelifyRegularPath = SourceFolder + "PixelifySans-Regular.ttf";
        private const string PixelifySemiBoldPath = SourceFolder + "PixelifySans-SemiBold.ttf";
        private const string PixelifyBoldPath = SourceFolder + "PixelifySans-Bold.ttf";
        private const string FantasyFontOutputPath = OutputFolder + "FantasyPixelFont_SDF.asset";
        private const string UiFontOutputPath = OutputFolder + "PixelifySans_Regular_SDF.asset";
        private const string SemiBoldFontOutputPath = OutputFolder + "PixelifySans_SemiBold_SDF.asset";
        private const string BoldFontOutputPath = OutputFolder + "PixelifySans_Bold_SDF.asset";
        private const string MenuThemePath = "Assets/_Project/Data/UI/MenuTheme_KanVeKemik.asset";
        private const string FallbackFontPath = "Assets/_Project/Data/UI/MainMenu_DynamicFallback.asset";
        private const string MainMenuStringsPath = "Assets/_Project/Data/UI/StringTable_MainMenu_tr.asset";
        private const string CombatHudStringsPath = "Assets/_Project/Data/UI/StringTable_CombatHud_tr.asset";
        private const int PointSize = 64;
        private const int Padding = 5;
        private const int AtlasSize = 1024;
        private const int BoldWeightIndex = 7;

        [MenuItem("RetroFPS/Rebuild All UI (Fonts + Menus + HUD)", false, 20)]
        private static void RebuildAllUiMenu() => RebuildAllUi();

        [MenuItem("RetroFPS/Build UI Fonts", false, 21)]
        private static void BuildMenu() => BuildAll();

        /// <summary>Rebuilds UI fonts, Main Menu, Combat HUD, and Pause Menu in order. Returns 0 on success.</summary>
        public static int RebuildAllUi()
        {
            UiPixelQuestImporter.EnsureSkinCatalog(false);
            int code = BuildAll();
            if (code != 0)
            {
                Debug.LogError($"[UiFontBuilder] Rebuild All UI aborted during Build UI Fonts (code {code}).");
                return code;
            }
            code = MainMenuBuilder.BuildAll();
            if (code != 0)
            {
                Debug.LogError($"[UiFontBuilder] Rebuild All UI aborted during Build Main Menu (code {code}).");
                return code;
            }
            code = CombatHudBuilder.BuildAll();
            if (code != 0)
            {
                Debug.LogError($"[UiFontBuilder] Rebuild All UI aborted during Build Combat HUD (code {code}).");
                return code;
            }
            code = PauseMenuBuilder.BuildAll();
            if (code != 0)
            {
                Debug.LogError($"[UiFontBuilder] Rebuild All UI aborted during Build Pause Menu (code {code}).");
                return code;
            }
            Debug.Log("[UiFontBuilder] Rebuild All UI (Fonts + Menus + HUD) completed successfully.");
            return 0;
        }

        /// <summary>Builds or updates the TMP pixel font assets and wires MenuTheme. Returns 0 on success.</summary>
        public static int BuildAll()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("[UiFontBuilder] Exit Play Mode before building UI fonts.");
                return -1;
            }
            try
            {
                if (!EnsureFonts(out _, out _))
                {
                    Debug.LogError("[UiFontBuilder] UI font generation failed; check missing source TTF files.");
                    return -3;
                }
                AssetDatabase.SaveAssets();
                Debug.Log("[UiFontBuilder] UI font assets generated and wired into MenuTheme_KanVeKemik.");
                return 0;
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                return -4;
            }
        }

        /// <summary>
        /// Creates or updates Pixelify Sans Regular and Bold TMP font assets, pre-warms glyphs,
        /// attaches fallback fonts, and wires MenuTheme_KanVeKemik if present.
        /// </summary>
        public static bool EnsureFonts(out TMP_FontAsset titleFont, out TMP_FontAsset uiFont)
        {
            titleFont = null;
            uiFont = null;

            Font fantasySource = LoadSourceFont(FantasyPixelPath);
            Font pixelifyRegularSource = LoadSourceFont(PixelifyRegularPath);
            Font pixelifySemiBoldSource = LoadSourceFont(PixelifySemiBoldPath);
            Font pixelifyBoldSource = LoadSourceFont(PixelifyBoldPath);
            if (pixelifyRegularSource == null || pixelifyBoldSource == null)
            {
                Debug.LogError("[UiFontBuilder] One or more source TTF files are missing under Assets/_Project/Art/Fonts/.");
                return false;
            }

            EnsureFolder(OutputFolder.TrimEnd('/'));

            TMP_FontAsset pixelFallback = CreateOrUpdateFontAsset(pixelifyRegularSource, UiFontOutputPath);
            TMP_FontAsset boldFont = CreateOrUpdateFontAsset(pixelifyBoldSource, BoldFontOutputPath);
            TMP_FontAsset semiBoldFont = pixelifySemiBoldSource != null
                ? CreateOrUpdateFontAsset(pixelifySemiBoldSource, SemiBoldFontOutputPath)
                : boldFont;
            if (pixelFallback == null || boldFont == null)
                return false;

            // Prevent TMP synthetic bold dilation from closing pixel apertures (e.g. C -> O, 3 -> 8).
            ClearSyntheticBold(pixelFallback);
            ClearSyntheticBold(boldFont);
            if (semiBoldFont != null) ClearSyntheticBold(semiBoldFont);

            TMP_FontAsset fantasyFont = fantasySource != null
                ? CreateOrUpdateFontAsset(fantasySource, FantasyFontOutputPath)
                : null;
            if (fantasyFont != null)
            {
                ClearSyntheticBold(fantasyFont);
                uiFont = fantasyFont;
                titleFont = fantasyFont;
            }
            else
            {
                uiFont = pixelFallback;
                titleFont = semiBoldFont != null ? semiBoldFont : boldFont;
            }

            if (uiFont.fontWeightTable != null && uiFont.fontWeightTable.Length > BoldWeightIndex)
            {
                TMP_FontAsset weightTarget = fantasyFont != null ? fantasyFont : (semiBoldFont != null ? semiBoldFont : boldFont);
                TMP_FontWeightPair boldPair = uiFont.fontWeightTable[BoldWeightIndex];
                if (boldPair.regularTypeface != weightTarget)
                {
                    boldPair.regularTypeface = weightTarget;
                    uiFont.fontWeightTable[BoldWeightIndex] = boldPair;
                    EditorUtility.SetDirty(uiFont);
                }
            }

            string warmChars = BuildPrewarmCharacterSet();
            if (fantasyFont != null) PrewarmFont(fantasyFont, FantasyFontOutputPath, warmChars);
            PrewarmFont(pixelFallback, UiFontOutputPath, warmChars);
            PrewarmFont(boldFont, BoldFontOutputPath, warmChars);
            if (semiBoldFont != null && semiBoldFont != boldFont)
                PrewarmFont(semiBoldFont, SemiBoldFontOutputPath, warmChars);

            TMP_FontAsset fallback = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FallbackFontPath);
            if (fantasyFont != null)
            {
                // Turkish diacritics (ÇçĞğİıÖöŞşÜü) & arrows fall back seamlessly to matching pixel font first, then dynamic fallback.
                EnsureFallback(fantasyFont, pixelFallback);
                if (fallback != null) EnsureFallback(fantasyFont, fallback);
            }
            if (fallback != null)
            {
                EnsureFallback(pixelFallback, fallback);
                EnsureFallback(boldFont, fallback);
                if (semiBoldFont != null && semiBoldFont != boldFont)
                    EnsureFallback(semiBoldFont, fallback);
            }

            WireMenuTheme(titleFont, uiFont);
            return true;
        }

        private static void ClearSyntheticBold(TMP_FontAsset fontAsset)
        {
            if (fontAsset == null) return;
            if (Mathf.Approximately(fontAsset.boldStyle, 0f) && Mathf.Approximately(fontAsset.boldSpacing, 0f)) return;
            fontAsset.boldStyle = 0f;
            fontAsset.boldSpacing = 0f;
            EditorUtility.SetDirty(fontAsset);
        }

        /// <summary>
        /// Replaces any null, legacy LiberationSans, or retired Jacquard12 TMP font references under <paramref name="root"/>
        /// with <paramref name="uiFont"/> (or forces all TMP_Text nodes when <paramref name="forceAllToUiFont"/> is true).
        /// </summary>
        public static bool SyncStaleFonts(GameObject root, TMP_FontAsset uiFont, bool forceAllToUiFont = false)
        {
            if (root == null || uiFont == null) return false;
            bool changed = false;
            TMP_Text[] labels = root.GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < labels.Length; i++)
            {
                TMP_Text label = labels[i];
                if (label == null) continue;
                bool isStale = label.font == null
                    || label.font.name.StartsWith("LiberationSans", StringComparison.OrdinalIgnoreCase)
                    || label.font.name.StartsWith("Jacquard12", StringComparison.OrdinalIgnoreCase)
                    || (label.font != uiFont && label.font.name.StartsWith("PixelifySans", StringComparison.OrdinalIgnoreCase));
                if (!forceAllToUiFont && !isStale) continue;

                bool labelChanged = false;
                if (label.font != uiFont)
                {
                    label.font = uiFont;
                    labelChanged = true;
                }
                if (uiFont.material != null && label.fontSharedMaterial != uiFont.material)
                {
                    label.fontSharedMaterial = uiFont.material;
                    labelChanged = true;
                }
                if (!labelChanged) continue;

                EditorUtility.SetDirty(label);
                if (PrefabUtility.IsPartOfPrefabInstance(label))
                    PrefabUtility.RecordPrefabInstancePropertyModifications(label);
                changed = true;
            }
            return changed;
        }

        private static Font LoadSourceFont(string path)
        {
            Font font = AssetDatabase.LoadAssetAtPath<Font>(path);
            if (font == null && File.Exists(path))
            {
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
                font = AssetDatabase.LoadAssetAtPath<Font>(path);
            }
            return font;
        }

        private static TMP_FontAsset CreateOrUpdateFontAsset(Font sourceFont, string outputPath)
        {
            string assetName = Path.GetFileNameWithoutExtension(outputPath);
            TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(outputPath);
            if (existing != null)
            {
                bool changed = false;
                if (existing.name != assetName)
                {
                    existing.name = assetName;
                    changed = true;
                }
                if (existing.sourceFontFile != sourceFont)
                {
                    var serialized = new SerializedObject(existing);
                    SerializedProperty sourceProp = serialized.FindProperty("m_SourceFontFile");
                    if (sourceProp != null)
                    {
                        sourceProp.objectReferenceValue = sourceFont;
                        serialized.ApplyModifiedPropertiesWithoutUndo();
                        changed = true;
                    }
                }
                if (existing.atlasPopulationMode != AtlasPopulationMode.Dynamic)
                {
                    existing.atlasPopulationMode = AtlasPopulationMode.Dynamic;
                    changed = true;
                }

                bool missingSubAssets = existing.material == null
                    || existing.atlasTextures == null
                    || existing.atlasTextures.Length == 0
                    || existing.atlasTextures[0] == null;
                if (missingSubAssets)
                {
                    TMP_FontAsset fresh = TMP_FontAsset.CreateFontAsset(
                        sourceFont, PointSize, Padding, GlyphRenderMode.SDFAA,
                        AtlasSize, AtlasSize, AtlasPopulationMode.Dynamic);
                    if (fresh == null) return null;

                    TMP_FontWeightPair[] weights = existing.fontWeightTable != null
                        ? (TMP_FontWeightPair[])existing.fontWeightTable.Clone()
                        : null;
                    List<TMP_FontAsset> fallbacks = existing.fallbackFontAssetTable != null
                        ? new List<TMP_FontAsset>(existing.fallbackFontAssetTable)
                        : null;
                    EditorUtility.CopySerialized(fresh, existing);
                    existing.name = assetName;
                    if (weights != null && existing.fontWeightTable != null)
                    {
                        int count = Math.Min(weights.Length, existing.fontWeightTable.Length);
                        for (int i = 0; i < count; i++)
                            existing.fontWeightTable[i] = weights[i];
                    }
                    existing.fallbackFontAssetTable = fallbacks;
                    Object.DestroyImmediate(fresh);
                    changed = true;
                }

                EnsureSubAssets(existing, outputPath);
                if (changed) EditorUtility.SetDirty(existing);
                return existing;
            }

            TMP_FontAsset created = TMP_FontAsset.CreateFontAsset(
                sourceFont, PointSize, Padding, GlyphRenderMode.SDFAA,
                AtlasSize, AtlasSize, AtlasPopulationMode.Dynamic);
            if (created == null) return null;

            created.name = assetName;
            AssetDatabase.CreateAsset(created, outputPath);
            EnsureSubAssets(created, outputPath);
            EditorUtility.SetDirty(created);
            return created;
        }

        private static void EnsureSubAssets(TMP_FontAsset fontAsset, string assetPath)
        {
            if (fontAsset.material != null)
            {
                string materialName = fontAsset.name + " Material";
                if (fontAsset.material.name != materialName) fontAsset.material.name = materialName;
                if (AssetDatabase.GetAssetPath(fontAsset.material) != assetPath)
                {
                    AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
                    EditorUtility.SetDirty(fontAsset.material);
                }
            }

            if (fontAsset.atlasTextures == null) return;
            for (int i = 0; i < fontAsset.atlasTextures.Length; i++)
            {
                Texture2D texture = fontAsset.atlasTextures[i];
                if (texture == null) continue;
                string textureName = fontAsset.name + " Atlas" + (i == 0 ? string.Empty : " " + i);
                if (texture.name != textureName) texture.name = textureName;
                if (AssetDatabase.GetAssetPath(texture) != assetPath)
                {
                    AssetDatabase.AddObjectToAsset(texture, fontAsset);
                    EditorUtility.SetDirty(texture);
                }
            }
        }

        private static void PrewarmFont(TMP_FontAsset fontAsset, string assetPath, string characters)
        {
            int previousGlyphs = fontAsset.glyphTable != null ? fontAsset.glyphTable.Count : 0;
            fontAsset.TryAddCharacters(characters, out string missing);
            EnsureSubAssets(fontAsset, assetPath);
            if (fontAsset.glyphTable != null && fontAsset.glyphTable.Count != previousGlyphs)
                EditorUtility.SetDirty(fontAsset);
            if (!string.IsNullOrEmpty(missing))
                Debug.LogWarning($"[UiFontBuilder] {fontAsset.name} skipped glyphs during pre-warm (covered by fallback if present): {missing}");
        }

        private static void EnsureFallback(TMP_FontAsset fontAsset, TMP_FontAsset fallback)
        {
            if (fontAsset == null || fallback == null || fontAsset == fallback) return;
            if (fontAsset.fallbackFontAssetTable == null)
                fontAsset.fallbackFontAssetTable = new List<TMP_FontAsset>();
            if (!fontAsset.fallbackFontAssetTable.Contains(fallback))
            {
                fontAsset.fallbackFontAssetTable.Add(fallback);
                EditorUtility.SetDirty(fontAsset);
            }
        }

        private static void WireMenuTheme(TMP_FontAsset titleFont, TMP_FontAsset uiFont)
        {
            MenuTheme theme = AssetDatabase.LoadAssetAtPath<MenuTheme>(MenuThemePath);
            if (theme == null) return;

            var serialized = new SerializedObject(theme);
            SerializedProperty titleProp = serialized.FindProperty("titleFont");
            SerializedProperty uiProp = serialized.FindProperty("uiFont");
            bool changed = false;
            if (titleProp != null && titleProp.objectReferenceValue != titleFont)
            {
                titleProp.objectReferenceValue = titleFont;
                changed = true;
            }
            if (uiProp != null && uiProp.objectReferenceValue != uiFont)
            {
                uiProp.objectReferenceValue = uiFont;
                changed = true;
            }
            if (changed)
            {
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(theme);
            }
        }

        private static string BuildPrewarmCharacterSet()
        {
            var seen = new HashSet<char>();
            var builder = new StringBuilder(256);

            void AppendChars(string text)
            {
                if (string.IsNullOrEmpty(text)) return;
                for (int i = 0; i < text.Length; i++)
                {
                    char c = text[i];
                    if (char.IsControl(c) || !seen.Add(c)) continue;
                    builder.Append(c);
                }
            }

            for (int code = 0x20; code <= 0x7E; code++)
            {
                char c = (char)code;
                if (seen.Add(c)) builder.Append(c);
            }

            AppendChars("ÇçĞğİıÖöŞşÜü");
            AppendChars("—–…•·«»°×%/+!'[]→");
            AppendStringTable(MainMenuStringsPath, AppendChars);
            AppendStringTable(CombatHudStringsPath, AppendChars);
            return builder.ToString();
        }

        private static void AppendStringTable(string path, Action<string> append)
        {
            StringTable table = AssetDatabase.LoadAssetAtPath<StringTable>(path);
            if (table == null) return;

            var serialized = new SerializedObject(table);
            SerializedProperty entries = serialized.FindProperty("entries");
            if (entries == null) return;
            for (int i = 0; i < entries.arraySize; i++)
            {
                SerializedProperty entry = entries.GetArrayElementAtIndex(i);
                append(entry.FindPropertyRelative("value")?.stringValue);
                append(entry.FindPropertyRelative("en")?.stringValue);
            }
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int split = path.LastIndexOf('/');
            EnsureFolder(path.Substring(0, split));
            AssetDatabase.CreateFolder(path.Substring(0, split), path.Substring(split + 1));
        }
    }
}
