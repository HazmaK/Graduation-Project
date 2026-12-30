using System;
using System.Collections.Generic;
using RetroFPS.UI.Menu;
using RetroFPS.Settings;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace RetroFPS.Editor
{
    /// <summary>Builds the complete, replaceable Direction A main menu without editing gameplay assets.</summary>
    public static class MainMenuBuilder
    {
        private const string ScenePath = "Assets/Scenes/MainMenu.unity";
        private const string GameplayPath = "Assets/Scenes/ProceduralTower.unity";
        private const string TutorialPath = "Assets/Scenes/Tutorial.unity";
        private const string Prefabs = "Assets/_Project/Prefabs/UI/MainMenu/";
        private const string Data = "Assets/_Project/Data/UI/";
        private const string Materials = "Assets/_Project/Art/Materials/UI/";
        private const string ActionsPath = "Assets/InputSystem_Actions.inputactions";
        private static MenuTheme theme;
        private static StringTable strings;

        [MenuItem("RetroFPS/Build Main Menu", false, 22)]
        private static void BuildMenu() => BuildAll();

        /// <summary>Returns 0 on success; -1 play mode, -2 dirty scene, -3 dependency/import,
        /// -4 build failure, or -5 previous scene restoration failure. TMP import requires a second run.</summary>
        public static int BuildAll()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Error(-1, "Exit Play Mode before building.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty) return Error(-2, "Save all open scenes before building.");
            if (AssetDatabase.FindAssets("t:TMP_Settings").Length == 0)
            {
                TMP_PackageResourceImporter.ImportResources(true, false, false);
                Debug.Log("[MainMenuBuilder] TMP resources are importing. Run RetroFPS/Build Main Menu again after import/reload.");
                return -3;
            }
            InputActionAsset actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(ActionsPath);
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            if (actions == null || font == null || AssetDatabase.LoadAssetAtPath<SceneAsset>(GameplayPath) == null
                || Shader.Find("Universal Render Pipeline/Particles/Unlit") == null)
                return Error(-3, "Input actions, LiberationSans SDF, gameplay scene or URP particles shader is missing.");
            // Validate persistent importer-owned references before generating any prefabs.
            string[] required = { "Navigate", "Submit", "Cancel", "Point", "Click", "RightClick", "ScrollWheel" };
            for (int i = 0; i < required.Length; i++)
                if (ActionReference(required[i]) == null) return Error(-3, "Missing UI action reference: " + required[i]);

            SceneSetup[] original = EditorSceneManager.GetSceneManagerSetup();
            int result = 0;
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EnsureFolder(Prefabs.TrimEnd('/'));
                EnsureFolder(Data.TrimEnd('/'));
                EnsureFolder(Materials.TrimEnd('/'));
                EnsureFolder("Assets/Scenes");
                BuildData(font);
                MainMenuPlaceholderArt.Generate();
                BuildLeaves();
                BuildCanvas();
                BuildArt(EnsureMenuArtLayer());
                if (actions == null) actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(ActionsPath);
                BuildEventSystem(actions);
                BuildSystems();
                AssetDatabase.SaveAssets();

                Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                Instantiate("MainMenuArt", null);
                GameObject canvas = Instantiate("MainMenuCanvas", null);
                GameObject events = Instantiate("MenuEventSystem", null);
                GameObject systems = Instantiate("MainMenuSystems", null);
                WireScene(canvas, events, systems);
                if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new InvalidOperationException("Cannot save MainMenu scene.");
                UpdateBuildSettings();
                AssetDatabase.SaveAssets();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                result = -4;
            }
            finally
            {
                try
                {
                    // Restore saved multi-scene setups; untitled clean scenes are restored as an empty scene.
                    bool hasSavedScene = false;
                    for (int i = 0; i < original.Length; i++) hasSavedScene |= !string.IsNullOrEmpty(original[i].path);
                    if (hasSavedScene) EditorSceneManager.RestoreSceneManagerSetup(original);
                    else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                }
                catch (Exception exception) { Debug.LogException(exception); result = -5; }
            }
            if (result == 0) Debug.Log("[MainMenuBuilder] MainMenu built with four prefab instances. Open Assets/Scenes/MainMenu.unity to preview.");
            return result;
        }

        private static int Error(int code, string message) { Debug.LogError("[MainMenuBuilder] " + message); return code; }

        private static void BuildData(TMP_FontAsset font)
        {
            theme = Asset<MenuTheme>(Data + "MenuTheme_KanVeKemik.asset", out bool themeCreated);
            UiPixelQuestImporter.EnsureSkinCatalog(false);
            strings = Asset<StringTable>(Data + "StringTable_MainMenu_tr.asset", out _);
            // Keyed upserts fill each missing cell without replacing authored copy or unknown keys.
            if (strings.PopulateBilingualDefaults()) EditorUtility.SetDirty(strings);
            UpsertMetaStrings();
            strings.ValidateEntries();
            // NewScene(Single) unloads unreferenced assets, so the font loaded before it may be destroyed.
            if (font == null)
                font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                    "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            TMP_FontAsset fallback = theme.FallbackFont;
            if (fallback == null)
            {
                fallback = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Data + "MainMenu_DynamicFallback.asset");
                if (fallback == null)
                {
                    Font source = AssetDatabase.LoadAssetAtPath<Font>("Assets/TextMesh Pro/Fonts/LiberationSans.ttf");
                    if (source == null) throw new InvalidOperationException("TMP LiberationSans.ttf is missing.");
                    fallback = TMP_FontAsset.CreateFontAsset(source, 90, 9,
                        UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic);
                    fallback.name = "MainMenu_DynamicFallback";
                    AssetDatabase.CreateAsset(fallback, Data + "MainMenu_DynamicFallback.asset");
                    AssetDatabase.AddObjectToAsset(fallback.material, fallback);
                    for (int i = 0; i < fallback.atlasTextures.Length; i++)
                        AssetDatabase.AddObjectToAsset(fallback.atlasTextures[i], fallback);
                    EditorUtility.SetDirty(fallback);
                }
            }
            bool hasPixelFonts = UiFontBuilder.EnsureFonts(out TMP_FontAsset titleFont, out TMP_FontAsset uiFont);
            if (hasPixelFonts)
            {
                if (themeCreated || theme.TitleFont == null || theme.TitleFont == font
                    || theme.TitleFont.name == "LiberationSans SDF"
                    || theme.TitleFont.name.StartsWith("Jacquard12", StringComparison.OrdinalIgnoreCase)
                    || theme.TitleFont.name.StartsWith("PixelifySans", StringComparison.OrdinalIgnoreCase))
                    Set(theme, "titleFont", titleFont);
                if (themeCreated || theme.UiFont == null || theme.UiFont == font
                    || theme.UiFont.name == "LiberationSans SDF"
                    || theme.UiFont.name.StartsWith("Jacquard12", StringComparison.OrdinalIgnoreCase)
                    || theme.UiFont.name.StartsWith("PixelifySans", StringComparison.OrdinalIgnoreCase))
                    Set(theme, "uiFont", uiFont);
            }
            else
            {
                if (themeCreated || theme.TitleFont == null) Set(theme, "titleFont", font);
                if (themeCreated || theme.UiFont == null) Set(theme, "uiFont", font);
            }
            Set(theme, "fallbackFont", fallback);
            AddFallback(theme.TitleFont != null ? theme.TitleFont : font, fallback);
            AddFallback(theme.UiFont != null ? theme.UiFont : font, fallback);
            ValidateTranslations();
            EditorUtility.SetDirty(theme);
        }
        private static void UpsertMetaStrings()
        {
            StringTable.Translation[] meta =
            {
                new StringTable.Translation("menu.altar", "KEFARET SUNA\u011eI", "PENANCE ALTAR"),
                new StringTable.Translation("menu.continue", "DEVAM ET", "CONTINUE"),
                new StringTable.Translation("menu.start_new_save", "YEN\u0130 KAYIT", "NEW SAVE"),
                new StringTable.Translation("menu.continue_summary_format", "Kat {0} \u2022 {1} Kart \u2022 {2}", "Floor {0} \u2022 {1} Cards \u2022 {2}"),
                new StringTable.Translation("menu.new_game_prompt", "T\u00fcm kay\u0131tl\u0131 ilerlemen (Ruh Cevheri, Sunak, Kart Defteri) silinecek ve s\u0131f\u0131rdan yeni bir kay\u0131t ba\u015flayacak. Emin misin?", "All saved progress (Soul Shards, Altar, Card Codex) will be wiped and a fresh save will begin. Are you sure?"),
                new StringTable.Translation("meta.altar.title", "KEFARET SUNA\u011eI", "PENANCE ALTAR"),
                new StringTable.Translation("meta.shards.balance", "RUH CEVHER\u0130: {0}", "SOUL SHARDS: {0}"),
                new StringTable.Translation("meta.level_format", "{0}  Lv {1}/{2}", "{0}  Lv {1}/{2}"),
                new StringTable.Translation("meta.cost_format", "Y\u00dcKSELT ({0})", "UPGRADE ({0})"),
                new StringTable.Translation("meta.maxed", "MAKS", "MAX"),
                new StringTable.Translation("meta.back", "GER\u0130", "BACK"),
                new StringTable.Translation("meta.upgrade.fate_dice.name", "Kader Zar\u0131", "Fate's Dice"),
                new StringTable.Translation("meta.upgrade.fate_dice.lv1", "Her ko\u015fuda +1 kart yenileme hakk\u0131", "+1 card reroll per run"),
                new StringTable.Translation("meta.upgrade.fate_dice.lv2", "Suna\u011f\u0131n sundu\u011fu kart se\u00e7imi 3'e \u00e7\u0131kar", "Card altars offer 3 choices"),
                new StringTable.Translation("meta.upgrade.fate_dice.lv3", "Her ko\u015fuda toplam 3 kart yenileme hakk\u0131", "Total 3 card rerolls per run"),
                new StringTable.Translation("meta.upgrade.wind_step.name", "R\u00fczgar Ad\u0131m\u0131", "Wind Step"),
                new StringTable.Translation("meta.upgrade.wind_step.lv1", "\u0130rade dolumu -%12", "Will recharge -12%"),
                new StringTable.Translation("meta.upgrade.wind_step.lv2", "Parry +1 \u0130rade iade eder", "Parry restores +1 Will"),
                new StringTable.Translation("meta.upgrade.wind_step.lv3", "+1 Maks. \u0130rade (4 pip)", "+1 Max Will (4 pips)"),
                new StringTable.Translation("meta.upgrade.araf_resilience.name", "Araf Direnci", "Araf Resilience"),
                new StringTable.Translation("meta.upgrade.araf_resilience.lv1", "Araf yaras\u0131 azami can kayb\u0131 -5", "Araf wound max health penalty -5"),
                new StringTable.Translation("meta.upgrade.araf_resilience.lv2", "Araf m\u00fch\u00fcrleri topland\u0131\u011f\u0131nda +15 can verir", "Araf seals heal +15 health on pickup"),
                new StringTable.Translation("meta.upgrade.araf_resilience.lv3", "Araf yaras\u0131 azami can kayb\u0131 toplam -10", "Total Araf wound max health penalty -10"),
                new StringTable.Translation("meta.upgrade.keen_verdict.name", "Keskin H\u00fck\u00fcm", "Keen Verdict"),
                new StringTable.Translation("meta.upgrade.keen_verdict.lv1", "Parry ba\u015far\u0131lar\u0131nda +4 fazla can verir", "Successful parry grants +4 overheal"),
                new StringTable.Translation("meta.upgrade.keen_verdict.lv2", "Parry penceresi +0.02 sn uzar", "Parry active window +0.02s"),
                new StringTable.Translation("meta.upgrade.keen_verdict.lv3", "Yans\u0131t\u0131lan mermiler +%50 fazla hasar verir", "Reflected projectiles deal +50% damage"),
                new StringTable.Translation("meta.upgrade.blood_vein.name", "Kan Damar\u0131", "Blood Vein"),
                new StringTable.Translation("meta.upgrade.blood_vein.lv1", "Azami can +10 artar", "+10 max health"),
                new StringTable.Translation("meta.upgrade.blood_vein.lv2", "Fazla can erime h\u0131z\u0131 %25 yava\u015flar", "Overheal decay rate -25%"),
                new StringTable.Translation("meta.upgrade.blood_vein.lv3", "Azami can toplam +20 artar", "Total +20 max health"),
                new StringTable.Translation("meta.tab.upgrades", "Y\u00dcKSELTMELER", "UPGRADES"),
                new StringTable.Translation("meta.tab.cards", "KAD\u0130M KARTLAR", "RELICS"),
                new StringTable.Translation("meta.tab.runes", "S\u0130LAH R\u00dcNLER\u0130", "RUNES"),
                new StringTable.Translation("meta.tab.bounties", "G\u00d6REVLER", "BOUNTIES"),
                new StringTable.Translation("meta.bounty.reward_format", "+{0}", "+{0}"),
                new StringTable.Translation("meta.bounty.done", "TAMAM", "DONE"),
                new StringTable.Translation("meta.bounty.progress_format", "{0}  ({1}/{2})", "{0}  ({1}/{2})"),
                new StringTable.Translation("meta.bounty.first_blood.name", "K\u0131z\u0131l Hasat", "Crimson Harvest"),
                new StringTable.Translation("meta.bounty.first_blood.desc", "Tek ko\u015fuda 50 d\u00fc\u015fman \u00f6ld\u00fcr", "Kill 50 enemies in one run"),
                new StringTable.Translation("meta.bounty.parry_initiate.name", "H\u00fck\u00fcm \u00c7\u0131ra\u011f\u0131", "Parry Initiate"),
                new StringTable.Translation("meta.bounty.parry_initiate.desc", "Tek ko\u015fuda 8 ba\u015far\u0131l\u0131 parry yap", "Land 8 parries in one run"),
                new StringTable.Translation("meta.bounty.parry_master.name", "H\u00fck\u00fcm Ustas\u0131", "Parry Master"),
                new StringTable.Translation("meta.bounty.parry_master.desc", "Tek ko\u015fuda 25 ba\u015far\u0131l\u0131 parry yap", "Land 25 parries in one run"),
                new StringTable.Translation("meta.bounty.sunder_executioner.name", "Yar\u0131k Cellad\u0131", "Sunder Executioner"),
                new StringTable.Translation("meta.bounty.sunder_executioner.desc", "Yar\u0131kl\u0131 12 d\u00fc\u015fman\u0131 bitir", "Kill 12 Sundered enemies"),
                new StringTable.Translation("meta.bounty.slam_breaker.name", "Meteor K\u0131r\u0131c\u0131", "Slam Breaker"),
                new StringTable.Translation("meta.bounty.slam_breaker.desc", "Meteor Slam ile 5 kalkan k\u0131r", "Break 5 guards with Meteor Slam"),
                new StringTable.Translation("meta.bounty.blade_reaper.name", "K\u0131l\u0131\u00e7 Bi\u00e7icisi", "Blade Reaper"),
                new StringTable.Translation("meta.bounty.blade_reaper.desc", "Yak\u0131n d\u00f6v\u00fc\u015fle 35 d\u00fc\u015fman \u00f6ld\u00fcr", "Kill 35 enemies with melee"),
                new StringTable.Translation("meta.bounty.critical_eye.name", "Keskin G\u00f6z", "Critical Eye"),
                new StringTable.Translation("meta.bounty.critical_eye.desc", "30 kritik \u00f6ld\u00fcrme yap", "Score 30 critical kills"),
                new StringTable.Translation("meta.bounty.room_sweeper.name", "Kule Temizleyici", "Room Sweeper"),
                new StringTable.Translation("meta.bounty.room_sweeper.desc", "Tek ko\u015fuda 6 oda temizle", "Clear 6 tower rooms in one run"),
                new StringTable.Translation("meta.bounty.araf_survivor.name", "Araf Ka\u00e7k\u0131n\u0131", "Araf Survivor"),
                new StringTable.Translation("meta.bounty.araf_survivor.desc", "Araf'tan sa\u011f ka\u00e7", "Escape Purgatory alive"),
                new StringTable.Translation("meta.bounty.seal_breaker.name", "M\u00fch\u00fcr K\u0131r\u0131c\u0131", "Seal Breaker"),
                new StringTable.Translation("meta.bounty.seal_breaker.desc", "3 Araf m\u00fchr\u00fc k\u0131r", "Break 3 Purgatory seals"),
                new StringTable.Translation("meta.bounty.judge_vanquisher.name", "Yarg\u0131\u00e7 Fatihi", "Judge Vanquisher"),
                new StringTable.Translation("meta.bounty.judge_vanquisher.desc", "Yarg\u0131\u00e7'\u0131 alt et", "Defeat The Judge"),
                new StringTable.Translation("meta.bounty.reflect_killer.name", "Ayna H\u00fckm\u00fc", "Reflect Killer"),
                new StringTable.Translation("meta.bounty.reflect_killer.desc", "Yans\u0131t\u0131lan mermiyle 5 d\u00fc\u015fman \u00f6ld\u00fcr", "Kill 5 enemies with reflected shots"),
                new StringTable.Translation("meta.unlocked", "A\u00c7IK", "UNLOCKED"),
                new StringTable.Translation("meta.equipped", "TAKILI", "EQUIPPED"),
                new StringTable.Translation("meta.equip", "TAK", "EQUIP"),
                new StringTable.Translation("meta.card.verdict_echo.name", "H\u00fck\u00fcm Yank\u0131s\u0131", "Verdict's Echo"),
                new StringTable.Translation("meta.card.verdict_echo.desc", "Parry 5 m \u015fok dalgas\u0131 vurur (45 hasar + stun); \u0131ska toparlanma +0.15 sn", "Parry triggers 5m shockwave (45 dmg + stun); whiff recovery +0.15s"),
                new StringTable.Translation("meta.card.broken_seal.name", "K\u0131r\u0131k M\u00fch\u00fcr", "Broken Seal"),
                new StringTable.Translation("meta.card.broken_seal.desc", "Yar\u0131kl\u0131 d\u00fc\u015fman silahla \u00f6l\u00fcnce patlar (60 hasar + Yar\u0131k); Yar\u0131k s\u00fcresi 2.5 sn", "Sundered enemy explodes on gun kill (60 dmg + Sunder); Sunder lasts 2.5s"),
                new StringTable.Translation("meta.card.ash_wake.name", "K\u00fcl G\u00f6\u00e7\u00fc", "Ash Wake"),
                new StringTable.Translation("meta.card.ash_wake.desc", "At\u0131lma arkas\u0131nda 0.6 sn sonra patlayan kor b\u0131rak\u0131r (55 hasar); dash -0.04 sn", "Dash leaves a delayed ember blast (55 dmg); dash duration -0.04s"),
                new StringTable.Translation("meta.card.blood_tempest.name", "Kan F\u0131rt\u0131nas\u0131", "Blood Tempest"),
                new StringTable.Translation("meta.card.blood_tempest.desc", "Meteor Slam isabet ba\u015f\u0131na +12 fazla can ve +2 fi\u015fek; cephane d\u00fc\u015f\u00fc\u015f\u00fc yar\u0131lan\u0131r", "Meteor Slam grants +12 overheal & +2 shells per hit; normal ammo drops halved"),
                new StringTable.Translation("meta.card.brief_ember.name", "K\u0131sa \u00d6m\u00fcrl\u00fc Kor", "Brief Ember"),
                new StringTable.Translation("meta.card.brief_ember.desc", "Silah de\u011fi\u015fiminden 1.5 sn i\u00e7inde +%40 hasar; 3 sn ayn\u0131 silahta -%15 hasar", "+40% damage for 1.5s after swap; -15% damage after 3s on same weapon"),
                new StringTable.Translation("meta.card.death_sentence.name", "\u00d6l\u00fcm Cezas\u0131", "Death Sentence"),
                new StringTable.Translation("meta.card.death_sentence.desc", "Yans\u0131tma \u00f6ld\u00fcrmesi t\u00fcm \u0130rade ve k\u0131l\u0131\u00e7 at\u0131lmas\u0131n\u0131 s\u0131f\u0131rlar; maks can -%15", "Reflect kill restores all Will & blade lunge; max health -15%"),
                new StringTable.Translation("meta.rune.arbalest_piercing.name", "Arbalet: Delici Kaz\u0131k", "Arbalest: Piercing Bolt"),
                new StringTable.Translation("meta.rune.arbalest_piercing.desc", "Oklar 1 d\u00fc\u015fman\u0131 delip arkadakine vurur; at\u0131\u015f h\u0131z\u0131 -%12", "Bolts pierce 1 enemy to hit behind; fire rate -12%"),
                new StringTable.Translation("meta.rune.arbalest_ember_fan.name", "Kor F\u00fcnyesi", "Ember Detonator"),
                new StringTable.Translation("meta.rune.arbalest_ember_fan.desc", "Arbalet sa\u011f t\u0131k\u0131 +1 ok harcar; S\u00fcper Patlama +1.5m geni\u015fler, +35 hasar verir ve Sunder yayar.", "Arbalest alt-fire costs +1 bolt; Super Detonation gains +1.5m radius, +35 damage, and spreads Sunder."),
                new StringTable.Translation("meta.rune.blade_wide_sunder.name", "K\u0131l\u0131\u00e7: Kasap K\u0131v\u0131lc\u0131m\u0131", "Blade: Wide Sunder"),
                new StringTable.Translation("meta.rune.blade_wide_sunder.desc", "Bitirici Yar\u0131k menzili 5.5 m geni\u015fler; bitirici beklemesi +0.10 sn", "Finisher Sunder expands to 5.5m wide cone; finisher cooldown +0.10s"),
                new StringTable.Translation("meta.rune.blade_aerial_harvest.name", "K\u0131l\u0131\u00e7: Y\u0131ld\u0131r\u0131m At\u0131l\u0131\u015f\u0131", "Blade: Aerial Harvest"),
                new StringTable.Translation("meta.rune.blade_aerial_harvest.desc", "K\u0131l\u0131\u00e7 at\u0131lmas\u0131 havadaki hedefte Kan Hasad\u0131 verir; at\u0131lma hasar\u0131 75", "Blade Lunge triggers Blood Harvest on airborne targets; lunge damage 75"),
                new StringTable.Translation("meta.rune.shotgun_sunder_hook.name", "Pompal\u0131: Alevli Kanca", "Shotgun: Sunder Hook"),
                new StringTable.Translation("meta.rune.shotgun_sunder_hook.desc", "Et Kancas\u0131 hedefe 3 sn Yar\u0131k uygular; kanca beklemesi +0.30 sn", "Meat Hook applies 3s Sunder on latch; hook cooldown +0.30s"),
                new StringTable.Translation("meta.rune.shotgun_recoil_boost.name", "Pompal\u0131: Geri Tepme Motoru", "Shotgun: Recoil Boost"),
                new StringTable.Translation("meta.rune.shotgun_recoil_boost.desc", "Havada geri tepme itkisi +%65 artar; sa\u00e7ma da\u011f\u0131l\u0131m\u0131 +%15", "Airborne recoil impulse +65%; pellet spread +15%")
            };
            if (strings.UpsertEntries(meta)) EditorUtility.SetDirty(strings);
            UpsertTutorialMenuStrings(strings);
            ApplyWillEnergyMetaCopy();
        }

        /// <summary>Upserts bilingual TR/EN menu, pause, and settings strings for the tutorial feature.</summary>
        public static void UpsertTutorialMenuStrings(StringTable table)
        {
            if (table == null) return;
            StringTable.Translation[] tutorial =
            {
                new StringTable.Translation("menu.tutorial", "E\u011e\u0130T\u0130M", "TUTORIAL"),
                new StringTable.Translation("menu.tutorial_prompt", "E\u011fitim alan\u0131n\u0131 (S\u0131nav Avlusu) oynamak ister misin?", "Play the Proving Grounds tutorial first?"),
                new StringTable.Translation("menu.tutorial_yes", "E\u011e\u0130T\u0130ME G\u0130R", "PLAY TUTORIAL"),
                new StringTable.Translation("menu.tutorial_no", "KULEYE G\u0130R", "ENTER TOWER"),
                new StringTable.Translation("pause.skip_tutorial", "E\u011e\u0130T\u0130M\u0130 GE\u00c7", "SKIP TUTORIAL"),
                new StringTable.Translation("pause.skip_tutorial_prompt", "E\u011fitimden \u00e7\u0131k\u0131p Kule'ye girmek istiyor musun?", "Skip training and enter the Tower?"),
                new StringTable.Translation("settings.tutorial_hints", "\u0130PU\u00c7LARI", "HINTS"),
                new StringTable.Translation("settings.reset_hints", "\u0130PU\u00c7LARINI SIFIRLA", "RESET HINTS"),
                new StringTable.Translation("settings.reset_hints_done", "SIFIRLANDI", "RESET")
            };
            if (table.UpsertEntries(tutorial)) EditorUtility.SetDirty(table);
        }

        private static void ApplyWillEnergyMetaCopy()
        {
            (string key, string tr, string en)[] updates =
            {
                ("meta.upgrade.fate_dice.lv3", "Her ko\u015fuda toplam 3 kart yenileme hakk\u0131", "Total 3 card rerolls per run"),
                ("meta.upgrade.wind_step.lv1", "\u0130rade dolumu -%12", "Will recharge -12%"),
                ("meta.upgrade.wind_step.lv2", "Parry +1 \u0130rade iade eder", "Parry restores +1 Will"),
                ("meta.upgrade.wind_step.lv3", "+1 Maks. \u0130rade (4 pip)", "+1 Max Will (4 pips)"),
                ("meta.card.death_sentence.desc", "Yans\u0131tma \u00f6ld\u00fcrmesi t\u00fcm \u0130rade ve k\u0131l\u0131\u00e7 at\u0131lmas\u0131n\u0131 s\u0131f\u0131rlar; maks can -%15", "Reflect kill restores all Will & blade lunge; max health -15%"),
                ("menu.start_new_save", "YEN\u0130 KAYIT", "NEW SAVE"),
                ("menu.new_game_prompt", "T\u00fcm kay\u0131tl\u0131 ilerlemen (Ruh Cevheri, Sunak, Kart Defteri) silinecek ve s\u0131f\u0131rdan yeni bir kay\u0131t ba\u015flayacak. Emin misin?", "All saved progress (Soul Shards, Altar, Card Codex) will be wiped and a fresh save will begin. Are you sure?")
            };
            var serialized = new SerializedObject(strings);
            SerializedProperty entries = serialized.FindProperty("entries");
            bool changed = false;
            for (int i = 0; i < entries.arraySize; i++)
            {
                SerializedProperty entry = entries.GetArrayElementAtIndex(i);
                string key = entry.FindPropertyRelative("key").stringValue;
                for (int u = 0; u < updates.Length; u++)
                {
                    if (key != updates[u].key) continue;
                    SerializedProperty turkish = entry.FindPropertyRelative("value");
                    SerializedProperty english = entry.FindPropertyRelative("en");
                    if (turkish.stringValue != updates[u].tr) { turkish.stringValue = updates[u].tr; changed = true; }
                    if (english.stringValue != updates[u].en) { english.stringValue = updates[u].en; changed = true; }
                    break;
                }
            }
            if (!changed) return;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            strings.RebuildCache();
            EditorUtility.SetDirty(strings);
        }

        private static void AddFallback(TMP_FontAsset font, TMP_FontAsset fallback)
        {
            if (font == null || fallback == null)
            {
                Debug.LogWarning("[MainMenuBuilder] Skipping font fallback: " + (font == null ? "font" : "fallback") + " is null.");
                return;
            }
            if (font == fallback) return;
            if (font.fallbackFontAssetTable == null) font.fallbackFontAssetTable = new List<TMP_FontAsset>();
            if (!font.fallbackFontAssetTable.Contains(fallback))
            {
                font.fallbackFontAssetTable.Add(fallback);
                EditorUtility.SetDirty(font);
            }
        }

        private static void ValidateTranslations()
        {
            int uiGlyphs = theme.UiFont.characterTable.Count;
            int titleGlyphs = theme.TitleFont.characterTable.Count;
            int fallbackGlyphs = theme.FallbackFont.characterTable.Count;
            var data = new SerializedObject(strings);
            SerializedProperty entries = data.FindProperty("entries");
            var placeholders = new System.Text.RegularExpressions.Regex(@"(?<!\{)\{\d+(?:,[^}:]+)?(?::[^}]+)?\}(?!\})");
            for (int i = 0; i < entries.arraySize; i++)
            {
                SerializedProperty entry = entries.GetArrayElementAtIndex(i);
                string key = entry.FindPropertyRelative("key").stringValue;
                string tr = entry.FindPropertyRelative("value").stringValue;
                string en = entry.FindPropertyRelative("en").stringValue;
                var trSlots = new List<string>();
                var enSlots = new List<string>();
                foreach (System.Text.RegularExpressions.Match match in placeholders.Matches(tr)) trSlots.Add(match.Value);
                foreach (System.Text.RegularExpressions.Match match in placeholders.Matches(en)) enSlots.Add(match.Value);
                trSlots.Sort(StringComparer.Ordinal); enSlots.Sort(StringComparer.Ordinal);
                if (trSlots.Count != enSlots.Count) throw new InvalidOperationException("Placeholder mismatch: " + key);
                for (int j = 0; j < trSlots.Count; j++)
                    if (trSlots[j] != enSlots[j]) throw new InvalidOperationException("Placeholder mismatch: " + key);
                int limit = CharacterLimit(key);
                if (tr.Length > limit || en.Length > limit) throw new InvalidOperationException("String budget exceeded: " + key);
                ValidateGlyphs(theme.UiFont, tr); ValidateGlyphs(theme.UiFont, en);
            }
            ValidateGlyphs(theme.UiFont, "ÇçĞğİıÖöŞşÜüABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789%<>…");
            ValidateGlyphs(theme.TitleFont, strings.Get("menu.title", LanguageSetting.Turkish));
            ValidateGlyphs(theme.TitleFont, strings.Get("menu.title", LanguageSetting.English));
            if (uiGlyphs != theme.UiFont.characterTable.Count) EditorUtility.SetDirty(theme.UiFont);
            if (titleGlyphs != theme.TitleFont.characterTable.Count) EditorUtility.SetDirty(theme.TitleFont);
            if (fallbackGlyphs != theme.FallbackFont.characterTable.Count) EditorUtility.SetDirty(theme.FallbackFont);
        }

        private static int CharacterLimit(string key)
        {
            if (key == "menu.version_format" || key == "settings.percent_format") return int.MaxValue;
            if (key == "menu.title") return 16;
            if (key == "menu.tutorial_prompt" || key == "pause.skip_tutorial_prompt") return 80;
            if (key == "menu.tutorial_yes" || key == "menu.tutorial_no" || key == "pause.skip_tutorial") return 18;
            if (key == "menu.load_error" || key == "display.revert_title"
                || key == "display.revert_countdown_format" || key == "quit.prompt") return 40;
            if (key == "display.keep" || key == "display.revert" || key == "quit.yes" || key == "quit.no") return 10;
            if (key == "menu.start" || key == "menu.tutorial" || key == "menu.altar" || key == "menu.settings" || key == "menu.quit" || key == "settings.back") return 14;
            if (key.StartsWith("settings.window_mode.", StringComparison.Ordinal)
                || key.StartsWith("language.", StringComparison.Ordinal) || key == "settings.on" || key == "settings.off") return 18;
            return key.StartsWith("settings.", StringComparison.Ordinal) ? 26 : int.MaxValue;
        }

        private static void ValidateGlyphs(TMP_FontAsset font, string text)
        {
            if (font == null) throw new InvalidOperationException("Menu font is missing.");
            for (int i = 0; i < text.Length; i++)
                if (!char.IsWhiteSpace(text[i]) && !font.HasCharacter(text[i], true, true))
                    throw new InvalidOperationException("Missing menu glyph: " + text[i]);
        }

        internal static void ValidateSettingsLayout(RectTransform panel)
        {
            foreach (TMP_Text label in panel.GetComponentsInChildren<TMP_Text>(true))
            {
                LocalizedText localized = label.GetComponent<LocalizedText>();
                if (localized != null)
                {
                    string key = new SerializedObject(localized).FindProperty("key").stringValue;
                    ValidateTextFit(label, strings.Get(key, LanguageSetting.Turkish));
                    ValidateTextFit(label, strings.Get(key, LanguageSetting.English));
                }
                else if (label.name == "Value")
                {
                    string row = label.transform.parent.name;
                    if (row == "Language")
                    {
                        ValidateTextFit(label, "Türkçe"); ValidateTextFit(label, "English");
                    }
                    else if (row.StartsWith("Slider", StringComparison.Ordinal))
                    {
                        ValidateTextFit(label, "%100"); ValidateTextFit(label, "100%");
                    }
                    else if (row == "Cycle0" || row == "Cycle2" || row == "Cycle3" || row == "Difficulty" || row == "TutorialHints")
                    {
                        string[] keys = row == "Difficulty" ? new[] { "settings.difficulty.super_easy",
                            "settings.difficulty.easy", "settings.difficulty.normal", "settings.difficulty.hard" }
                            : row == "Cycle0" ? new[] { "settings.window_mode.fullscreen",
                            "settings.window_mode.borderless", "settings.window_mode.windowed" }
                            : new[] { "settings.off", "settings.on" };
                        for (int i = 0; i < keys.Length; i++)
                        {
                            ValidateTextFit(label, strings.Get(keys[i], LanguageSetting.Turkish));
                            ValidateTextFit(label, strings.Get(keys[i], LanguageSetting.English));
                        }
                    }
                    else ValidateTextFit(label, "16384x16384");
                }
                else if (label.transform.parent != null && label.transform.parent.name == "ResetHints" && label.name == "Label")
                {
                    foreach (string key in new[] { "settings.reset_hints", "settings.reset_hints_done" })
                    {
                        ValidateTextFit(label, strings.Get(key, LanguageSetting.Turkish));
                        ValidateTextFit(label, strings.Get(key, LanguageSetting.English));
                    }
                }
            }
        }

        private static void ValidateTextFit(TMP_Text label, string text)
        {
            float previousSize = label.fontSize;
            bool previousAutoSize = label.enableAutoSizing;
            try
            {
                label.enableAutoSizing = false;
                label.fontSize = label.fontSizeMin;
                Vector2 preferred = label.GetPreferredValues(text, float.PositiveInfinity, float.PositiveInfinity);
                Vector2 available = label.rectTransform.rect.size;
                if (preferred.x > available.x || preferred.y > available.y)
                    throw new InvalidOperationException("Menu text exceeds its 720p minimum-size box: " + text);
            }
            finally { label.enableAutoSizing = previousAutoSize; label.fontSize = previousSize; }
        }

        private static UiSkinCatalog Skin => theme != null ? theme.Skin : null;

        internal static Sprite SkinOr(Sprite primary, string fallbackName) =>
            primary != null ? primary : MainMenuPlaceholderArt.Sprite(fallbackName);

        /// <summary>Computes pixelsPerUnitMultiplier for single-row sliced strips (buttons, title bars, slide tracks) so vertical art is never squashed.</summary>
        internal static float StripPpm(Sprite sprite, float targetHeight)
        {
            if (sprite == null || targetHeight <= 0.01f) return 0.5f;
            float h = sprite.rect.height;
            return h > 0.01f ? h / targetHeight : 0.5f;
        }

        /// <summary>Computes pixelsPerUnitMultiplier for 9-slice panels so corner borders never exceed the rect dimensions.</summary>
        internal static float SafePanelPpm(Sprite sprite, Vector2 rectSize, float desiredScale = 2f)
        {
            if (sprite == null) return 1f / Mathf.Max(0.5f, desiredScale);
            Vector4 b = sprite.border;
            float scale = desiredScale;
            if (b.x + b.z > 0.01f && rectSize.x > 0.01f)
                scale = Mathf.Min(scale, rectSize.x / (b.x + b.z + 8f));
            if (b.y + b.w > 0.01f && rectSize.y > 0.01f)
                scale = Mathf.Min(scale, rectSize.y / (b.y + b.w + 8f));
            scale = Mathf.Clamp(scale, 0.5f, desiredScale);
            return 1f / scale;
        }

        private static void BuildLeaves()
        {
            Sprite buttonIdle = Skin != null ? Skin.ButtonPrimaryIdle : null;
            Sprite buttonHover = Skin != null ? Skin.ButtonPrimaryHover : null;
            Sprite buttonPressed = Skin != null ? Skin.ButtonPrimaryPressed : null;
            bool hasFramedButton = buttonIdle != null;

            GameObject button = Row("MenuButton", 560, 64);
            var buttonComponent = button.AddComponent<UnityEngine.UI.Button>();
            Style(buttonComponent);
            var buttonFrame = Image(button.transform, "ButtonFrame", buttonIdle, Color.white, 0, 0, 0, 0);
            Stretch(buttonFrame.rectTransform);
            buttonFrame.type = UnityEngine.UI.Image.Type.Sliced;
            buttonFrame.pixelsPerUnitMultiplier = StripPpm(buttonIdle, 64f);
            buttonFrame.transform.SetSiblingIndex(0);
            buttonFrame.enabled = hasFramedButton;

            TMP_Text label = Label(button.transform, "Label", "menu.start", 38, 76, 0, 408, 52);
            label.alignment = TextAlignmentOptions.Center;
            label.fontSizeMin = 24f;
            label.fontSizeMax = 38f;
            label.fontSize = 38f;
            Focus(buttonComponent, label, false, null, hasFramedButton ? buttonFrame : null, buttonIdle, buttonHover, buttonPressed);
            SavePrefab(button, "MenuButton");

            GameObject sliderObject = Row("MenuSliderRow", 980, 64);
            var slider = sliderObject.AddComponent<MenuSlider>();
            Style(slider);
            Set(slider, "navigate", ActionReference("Navigate"));
            slider.minValue = 0; slider.maxValue = 20; slider.wholeNumbers = true; slider.value = 20;
            TMP_Text sliderLabel = Label(sliderObject.transform, "Label", "settings.master_volume", 28, 32, 0, 360, 54);
            sliderLabel.fontSizeMin = 24f;
            sliderLabel.fontSizeMax = 28f;
            sliderLabel.fontSize = 28f;
            sliderLabel.overflowMode = TextOverflowModes.Ellipsis;

            Sprite trackSprite = Skin != null ? Skin.SlideTrack : null;
            var track = Image(sliderObject.transform, "Track", trackSprite, trackSprite != null ? Color.white : theme.SliderTrack, 420, 0, 370, 20);
            if (trackSprite != null)
            {
                track.type = UnityEngine.UI.Image.Type.Sliced;
                track.pixelsPerUnitMultiplier = StripPpm(trackSprite, 20f);
            }
            RectTransform fillArea = Rect("FillArea", track.transform);
            Stretch(fillArea);
            fillArea.offsetMin = new Vector2(6f, 4f);
            fillArea.offsetMax = new Vector2(-6f, -4f);
            Sprite fillSprite = Skin != null ? Skin.BarFillGold : null;
            var fill = Image(fillArea, "Fill", fillSprite, fillSprite != null ? Color.white : theme.TextDim, 0, 0, 0, 0);
            Stretch(fill.rectTransform);
            if (fillSprite != null)
            {
                fill.type = UnityEngine.UI.Image.Type.Sliced;
                fill.pixelsPerUnitMultiplier = StripPpm(fillSprite, 12f);
            }
            RectTransform handleArea = Rect("HandleArea", track.transform);
            Stretch(handleArea);
            handleArea.offsetMin = new Vector2(10f, 0f);
            handleArea.offsetMax = new Vector2(-10f, 0f);
            Sprite handleSprite = Skin != null ? Skin.SliderHandle : null;
            var handle = Image(handleArea, "Thumb", handleSprite, handleSprite != null ? Color.white : theme.Text, 0, 0, 30, 30);
            handle.rectTransform.anchorMin = handle.rectTransform.anchorMax = new Vector2(1, 0.5f);
            handle.preserveAspect = true;

            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            TMP_Text sliderValue = Label(sliderObject.transform, "Value", null, 28, 810, 0, 140, 54);
            sliderValue.fontSizeMin = 24f;
            sliderValue.fontSizeMax = 28f;
            sliderValue.fontSize = 28f;
            sliderValue.alignment = TextAlignmentOptions.MidlineRight;
            Focus(slider, sliderLabel, true, fill);
            SavePrefab(sliderObject, "MenuSliderRow");

            GameObject cycleObject = Row("MenuCycleRow", 980, 64);
            var cycle = cycleObject.AddComponent<MenuCycleRow>();
            Style(cycle);
            Set(cycle, "theme", theme);
            // Reserve space for the focused label's 1.06 scale and the arrow's press nudge.
            TMP_Text cycleLabel = Label(cycleObject.transform, "Label", "settings.window_mode", 28, 32, 0, 360, 54);
            cycleLabel.fontSizeMin = 24f;
            cycleLabel.fontSizeMax = 28f;
            cycleLabel.fontSize = 28f;
            cycleLabel.overflowMode = TextOverflowModes.Ellipsis;
            var previous = Arrow(cycleObject.transform, "Previous", "<", 420, Skin != null ? Skin.IconArrowLeft : null);
            var next = Arrow(cycleObject.transform, "Next", ">", 906, Skin != null ? Skin.IconArrowRight : null);
            TMP_Text value = Label(cycleObject.transform, "Value", null, 28, 472, 0, 426, 54);
            value.fontSizeMin = 24f;
            value.fontSizeMax = 28f;
            value.fontSize = 28f;
            value.overflowMode = TextOverflowModes.Ellipsis;
            value.alignment = TextAlignmentOptions.Center;

            var switchVisual = Image(cycleObject.transform, "SwitchVisual", Skin != null ? Skin.SwitchOff : null, Color.white, 830, 0, 64, 32);
            switchVisual.preserveAspect = true;
            switchVisual.enabled = false;
            Set(cycle, "valueLabel", value);
            Set(cycle, "previous", previous);
            Set(cycle, "next", next);
            Set(cycle, "toggleVisual", switchVisual);
            Set(cycle, "switchOffSprite", Skin != null ? Skin.SwitchOff : null);
            Set(cycle, "switchOnSprite", Skin != null ? Skin.SwitchOn : null);
            Focus(cycle, cycleLabel, true, null);
            SavePrefab(cycleObject, "MenuCycleRow");

            GameObject dialogObject = Rect("ConfirmDialog", null).gameObject;
            Size((RectTransform)dialogObject.transform, 820, 340);
            var group = dialogObject.AddComponent<CanvasGroup>();
            group.alpha = 0; group.interactable = false; group.blocksRaycasts = false;
            Sprite dialogSprite = SkinOr(Skin != null ? Skin.PanelDialog : null, "DialogFrame");
            var frame = Image(dialogObject.transform, "Frame", dialogSprite, Color.white, 0, 0, 0, 0);
            Stretch(frame.rectTransform); frame.type = UnityEngine.UI.Image.Type.Sliced;
            frame.pixelsPerUnitMultiplier = SafePanelPpm(dialogSprite, new Vector2(820f, 340f), 2f);
            frame.raycastTarget = true;
            var headerRule = Image(dialogObject.transform, "HeaderRule", null, theme.Accent, 0, -28, 620, 3);
            headerRule.rectTransform.anchorMin = headerRule.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            headerRule.rectTransform.pivot = new Vector2(0.5f, 0.5f);

            TMP_Text prompt = Label(dialogObject.transform, "Prompt", "quit.prompt", theme.DialogPromptSize, 56, 78, 708, 110);
            prompt.alignment = TextAlignmentOptions.Center;
            prompt.textWrappingMode = TextWrappingModes.Normal;
            prompt.fontSizeMin = 24f;
            prompt.fontSizeMax = 32f;
            prompt.fontSize = 32f;

            TMP_Text countdown = Label(dialogObject.transform, "Countdown", null, 36, 56, -6, 708, 52);
            countdown.alignment = TextAlignmentOptions.Center;
            countdown.fontSizeMin = 24f;
            countdown.fontSizeMax = 36f;
            countdown.fontSize = 36f;

            var yes = Button(dialogObject.transform, "Affirmative", "quit.yes", 0, 0, 320, theme.DialogButtonSize);
            RectTransform yesRect = (RectTransform)yes.transform;
            yesRect.anchorMin = yesRect.anchorMax = new Vector2(0.5f, 0f);
            yesRect.pivot = new Vector2(0.5f, 0f);
            yesRect.anchoredPosition = new Vector2(-180f, 44f);
            Size(yesRect, 320, 56);
            ApplyButtonFramePpm(yes, 56f);

            var no = Button(dialogObject.transform, "Negative", "quit.no", 0, 0, 320, theme.DialogButtonSize);
            RectTransform noRect = (RectTransform)no.transform;
            noRect.anchorMin = noRect.anchorMax = new Vector2(0.5f, 0f);
            noRect.pivot = new Vector2(0.5f, 0f);
            noRect.anchoredPosition = new Vector2(180f, 44f);
            Size(noRect, 320, 56);
            ApplySecondaryButtonSkin(no);

            Wrap(new UnityEngine.UI.Selectable[] { no, yes }, true);
            var dialog = dialogObject.AddComponent<ConfirmDialogView>();
            Set(dialog, "group", group); Set(dialog, "affirmative", yes); Set(dialog, "negative", no);
            Set(dialog, "countdownLabel", countdown); Set(dialog, "theme", theme); Set(dialog, "strings", strings);
            SavePrefab(dialogObject, "ConfirmDialog");
        }

        private static void ApplyButtonFramePpm(UnityEngine.UI.Button button, float height)
        {
            if (button == null) return;
            Transform frameT = button.transform.Find("ButtonFrame");
            if (frameT != null && frameT.TryGetComponent(out UnityEngine.UI.Image frame) && frame.sprite != null)
                frame.pixelsPerUnitMultiplier = StripPpm(frame.sprite, height);
        }

        internal static void ApplySecondaryButtonSkin(UnityEngine.UI.Button button)
        {
            if (button == null || Skin == null || Skin.ButtonSecondaryIdle == null) return;
            float height = ((RectTransform)button.transform).sizeDelta.y;
            if (height <= 0.01f) height = 56f;
            Transform frameTransform = button.transform.Find("ButtonFrame");
            if (frameTransform != null && frameTransform.TryGetComponent(out UnityEngine.UI.Image frame))
            {
                frame.sprite = Skin.ButtonSecondaryIdle;
                frame.type = UnityEngine.UI.Image.Type.Sliced;
                frame.pixelsPerUnitMultiplier = StripPpm(Skin.ButtonSecondaryIdle, height);
                frame.color = Color.white;
                frame.enabled = true;
            }
            if (button.TryGetComponent(out MenuFocusVisual visual))
            {
                visual.SetButtonSprites(Skin.ButtonSecondaryIdle, Skin.ButtonSecondaryHover, Skin.ButtonSecondaryPressed);
            }
        }

        /// <summary>Supplies shared authoring helpers without running a scene builder.</summary>
        internal static void UseSharedPresentation(MenuTheme palette, StringTable table) { theme = palette; strings = table; }

        private static void BuildCanvas()
        {
            GameObject root = Rect("MainMenuCanvas", null).gameObject;
            Canvas canvas = Canvas(root, RenderMode.ScreenSpaceOverlay, 10, true);
            RectTransform safe = Rect("SafeArea", root.transform);
            safe.anchorMin = Vector2.one * 0.05f; safe.anchorMax = Vector2.one * 0.95f;
            safe.offsetMin = safe.offsetMax = Vector2.zero;
            RectTransform rootView = Rect("Root", safe); Stretch(rootView);
            rootView.gameObject.AddComponent<CanvasGroup>();
            TMP_Text title = Label(rootView, "Title", "menu.title", 128f, 0, 0, 740, 170);
            title.rectTransform.anchorMin = title.rectTransform.anchorMax = new Vector2(0, 1);
            title.rectTransform.pivot = new Vector2(0, 1); title.rectTransform.anchoredPosition = Vector2.zero;
            title.font = theme.TitleFont; title.fontSizeMin = theme.TitleMinimumFontSize;
            title.fontSizeMax = 128f; title.fontSize = 128f;
            title.characterSpacing = theme.TitleTracking; title.fontStyle = FontStyles.Bold;
            var titleShadow = title.gameObject.AddComponent<UnityEngine.UI.Shadow>();
            titleShadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
            titleShadow.effectDistance = new Vector2(4f, -4f);

            var titleRule = Image(rootView, "TitleRule", null, theme.Accent, 0, -178, 600, 3);
            titleRule.rectTransform.anchorMin = titleRule.rectTransform.anchorMax = new Vector2(0, 1);
            titleRule.rectTransform.pivot = new Vector2(0, 1);
            var brassRule = Image(rootView, "TitleRuleBrass", null, theme.BrassBorder, 0, -184, 520, 2);
            brassRule.rectTransform.anchorMin = brassRule.rectTransform.anchorMax = new Vector2(0, 1);
            brassRule.rectTransform.pivot = new Vector2(0, 1);
            if (Skin != null && Skin.DetailOrnament != null)
            {
                var crest = Image(rootView, "BannerCrest", Skin.DetailOrnament, new Color(theme.BrassBorder.r, theme.BrassBorder.g, theme.BrassBorder.b, 0.75f), 616, -158, 44, 44);
                crest.rectTransform.anchorMin = crest.rectTransform.anchorMax = new Vector2(0, 1);
                crest.rectTransform.pivot = new Vector2(0, 1);
                crest.preserveAspect = true;
            }

            RectTransform menu = Rect("MenuList", rootView);
            menu.anchorMin = menu.anchorMax = Vector2.zero; menu.pivot = Vector2.zero;
            menu.anchoredPosition = new Vector2(0, 76); Size(menu, 560, 412);
            var layout = menu.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            layout.spacing = 12; layout.childControlHeight = false; layout.childControlWidth = false;
            layout.childForceExpandHeight = false; layout.childForceExpandWidth = false;
            var continueButton = EnsureContinueButton(menu);
            var start = Button(menu, "Start", "menu.start", 0, 0, 560);
            Size((RectTransform)start.transform, 560, 64); ApplyButtonFramePpm(start, 64f);
            var tutorial = EnsureTutorialButton(menu);
            var settings = Button(menu, "Settings", "menu.settings", 0, 0, 560);
            Size((RectTransform)settings.transform, 560, 64); ApplyButtonFramePpm(settings, 64f);
            var quit = Button(menu, "Quit", "menu.quit", 0, 0, 560);
            Size((RectTransform)quit.transform, 560, 64); ApplyButtonFramePpm(quit, 64f);
            Wrap(new UnityEngine.UI.Selectable[] { continueButton, start, tutorial, settings, quit });

            GameObject shared = (GameObject)PrefabUtility.InstantiatePrefab(SharedSettingsPanelBuilder.Build(), safe);
            shared.name = "SettingsPanel";

            TMP_Text version = Label(safe, "Version", null, theme.VersionSize, 0, 0, 650, 54);
            version.rectTransform.anchorMin = version.rectTransform.anchorMax = Vector2.zero;
            version.rectTransform.pivot = Vector2.zero; version.rectTransform.anchoredPosition = Vector2.zero;
            version.color = theme.TextDim;
            TMP_Text error = Label(safe, "LoadError", null, theme.SettingsLabelSize, 0, 0, 700, 50);
            error.rectTransform.anchorMin = error.rectTransform.anchorMax = Vector2.zero;
            error.rectTransform.anchoredPosition = new Vector2(0, 490); error.color = theme.Danger;
            error.gameObject.SetActive(false);

            RectTransform dialogs = Rect("DialogLayer", root.transform); Stretch(dialogs);
            Canvas(dialogs.gameObject, RenderMode.ScreenSpaceOverlay, 20, true, true);
            var dim = Image(dialogs, "DimOverlay", null, new Color(0, 0, 0, theme.DimAlpha), 0, 0, 0, 0);
            Stretch(dim.rectTransform); dim.raycastTarget = true;
            var dimGroup = dim.gameObject.AddComponent<CanvasGroup>(); dimGroup.alpha = 0; dimGroup.blocksRaycasts = false;
            GameObject quitDialog = Instantiate("ConfirmDialog", dialogs); quitDialog.name = "QuitConfirm"; Centre((RectTransform)quitDialog.transform);
            EnsureNewGameDialog(dialogs);
            EnsureTutorialDialog(dialogs);
            GameObject revert = Instantiate("ConfirmDialog", dialogs); revert.name = "RevertPrompt"; Centre((RectTransform)revert.transform);
            Localize(revert.transform.Find("Prompt").GetComponent<TMP_Text>(), "display.revert_title");
            Localize(revert.transform.Find("Affirmative/Label").GetComponent<TMP_Text>(), "display.keep");
            Localize(revert.transform.Find("Negative/Label").GetComponent<TMP_Text>(), "display.revert");

            RectTransform fade = Rect("FadeLayer", root.transform); Stretch(fade);
            Canvas(fade.gameObject, RenderMode.ScreenSpaceOverlay, 100, true, true);
            var fadeImage = Image(fade, "FadeOverlay", null, Color.black, 0, 0, 0, 0); Stretch(fadeImage.rectTransform); fadeImage.raycastTarget = true;
            var fadeGroup = fadeImage.gameObject.AddComponent<CanvasGroup>(); fadeGroup.alpha = 1; fadeGroup.blocksRaycasts = true;
            var fader = fade.gameObject.AddComponent<ScreenFader>(); Set(fader, "theme", theme); Set(fader, "overlay", fadeGroup);
            SavePrefab(root, "MainMenuCanvas");
        }

        private static void BuildAltarPanel(Transform safe)
        {
            RectTransform panel = Rect("AltarPanel", safe);
            panel.anchorMin = panel.anchorMax = Vector2.zero; panel.pivot = Vector2.zero;
            panel.anchoredPosition = new Vector2(0, 40); Size(panel, 1140, 920);
            var panelGroup = panel.gameObject.AddComponent<CanvasGroup>();
            panelGroup.alpha = 0; panelGroup.interactable = panelGroup.blocksRaycasts = false;
            Sprite altarFrameSprite = SkinOr(Skin != null ? Skin.PanelOrnateGold : null, "PanelFrame_A");
            var frame = Image(panel, "Frame", altarFrameSprite, Color.white, 0, 0, 0, 0);
            Stretch(frame.rectTransform); frame.type = UnityEngine.UI.Image.Type.Sliced;
            frame.pixelsPerUnitMultiplier = SafePanelPpm(altarFrameSprite, new Vector2(1140f, 920f), 2f);
            var jewel = Image(panel, "Jewel", MainMenuPlaceholderArt.Sprite("Sigil_A_BoneSeal"), Color.white, 0, 0, 45, 21);
            jewel.rectTransform.anchorMin = jewel.rectTransform.anchorMax = new Vector2(0.5f, 1); jewel.rectTransform.anchoredPosition = Vector2.zero;

            RectTransform content = Rect("Content", panel); Stretch(content);
            content.offsetMin = new Vector2(30, 24); content.offsetMax = new Vector2(-30, -24);

            TMP_Text title = Label(content, "Title", null, theme.SettingsTitleSize, 0, 0, 1080, 48);
            Top(title.rectTransform, 24);
            TMP_Text balance = Label(content, "ShardsBalance", null, theme.SettingsLabelSize, 0, 0, 1080, 36);
            Top(balance.rectTransform, 72); balance.color = new Color(1f, 0.80f, 0.32f);
            var divider = Image(content, "Divider", null, new Color(theme.TextDim.r, theme.TextDim.g, theme.TextDim.b, 0.4f), 0, 0, 700, 3);
            Top(divider.rectTransform, 98);

            const int tabCount = 4;
            var tabButtons = new UnityEngine.UI.Button[tabCount];
            var tabLabels = new TMP_Text[tabCount];
            string[] tabKeys = { "meta.tab.upgrades", "meta.tab.cards", "meta.tab.runes", "meta.tab.bounties" };
            for (int t = 0; t < tabCount; t++)
            {
                UnityEngine.UI.Button tabBtn = Button(content, "Tab" + t, tabKeys[t], t * 273f, 0, 261, 18f);
                RectTransform tabRect = (RectTransform)tabBtn.transform;
                Size(tabRect, 261, 52);
                Top(tabRect, 134);
                tabRect.anchoredPosition = new Vector2(t * 273f, tabRect.anchoredPosition.y);
                TMP_Text tabLabel = tabBtn.transform.Find("Label").GetComponent<TMP_Text>();
                LocalizedText stale = tabLabel.GetComponent<LocalizedText>();
                if (stale != null) Object.DestroyImmediate(stale, true);
                Size(tabLabel.rectTransform, 240, 48);
                tabLabel.fontSizeMin = 15f; tabLabel.fontSizeMax = 18f; tabLabel.fontSize = 18f;
                tabLabel.text = string.Empty;
                tabButtons[t] = tabBtn; tabLabels[t] = tabLabel;
            }

            const int count = 6;
            var rowRoots = new GameObject[count];
            var buyButtons = new UnityEngine.UI.Button[count];
            var nameTexts = new TMP_Text[count];
            var descTexts = new TMP_Text[count];
            var costTexts = new TMP_Text[count];

            for (int i = 0; i < count; i++)
            {
                float yTop = 174f + i * 102f;
                RectTransform rowRoot = Rect("Row" + i, content);
                Top(rowRoot, yTop + 47f);
                Size(rowRoot, 1080, 94);
                rowRoots[i] = rowRoot.gameObject;

                Image(rowRoot, "RowBand", null, theme.RowBand, 0, 0, 1080, 94);
                TMP_Text name = Label(rowRoot, "Name", null, 24f, 16, 22f, 690, 36);
                name.fontSizeMin = 20f; name.fontSizeMax = 24f; name.fontSize = 24f;
                name.color = theme.Focus;
                TMP_Text desc = Label(rowRoot, "Desc", null, 19f, 16, -20f, 690, 44);
                desc.textWrappingMode = TextWrappingModes.Normal;
                desc.fontSizeMin = 16f; desc.fontSizeMax = 19f; desc.fontSize = 19f;
                desc.color = theme.TextDim;

                UnityEngine.UI.Button buyBtn = Button(rowRoot, "Buy", "meta.maxed", 720, 0, 340, 22f);
                Size((RectTransform)buyBtn.transform, 340, 60);
                TMP_Text cost = buyBtn.transform.Find("Label").GetComponent<TMP_Text>();
                LocalizedText stale = cost.GetComponent<LocalizedText>();
                if (stale != null) Object.DestroyImmediate(stale, true);
                Size(cost.rectTransform, 270, 52);
                cost.fontSizeMin = 18f; cost.fontSizeMax = 22f; cost.fontSize = 22f;
                cost.text = string.Empty;

                buyButtons[i] = buyBtn; nameTexts[i] = name; descTexts[i] = desc; costTexts[i] = cost;
            }

            UnityEngine.UI.Button backBtn = Button(content, "Back", "meta.back", 0, 0, 1080, theme.SettingsLabelSize);
            Top((RectTransform)backBtn.transform, 828);
            TMP_Text backLabel = backBtn.transform.Find("Label").GetComponent<TMP_Text>();

            for (int t = 0; t < tabCount; t++)
            {
                tabButtons[t].navigation = new UnityEngine.UI.Navigation
                {
                    mode = UnityEngine.UI.Navigation.Mode.Explicit,
                    selectOnLeft = tabButtons[(t + tabCount - 1) % tabCount],
                    selectOnRight = tabButtons[(t + 1) % tabCount],
                    selectOnUp = backBtn,
                    selectOnDown = buyButtons[0]
                };
            }
            for (int i = 0; i < count; i++)
            {
                buyButtons[i].navigation = new UnityEngine.UI.Navigation
                {
                    mode = UnityEngine.UI.Navigation.Mode.Explicit,
                    selectOnUp = i == 0 ? (UnityEngine.UI.Selectable)tabButtons[0] : buyButtons[i - 1],
                    selectOnDown = i == count - 1 ? (UnityEngine.UI.Selectable)backBtn : buyButtons[i + 1]
                };
            }
            backBtn.navigation = new UnityEngine.UI.Navigation
            {
                mode = UnityEngine.UI.Navigation.Mode.Explicit,
                selectOnUp = buyButtons[count - 1],
                selectOnDown = tabButtons[0]
            };

            var view = panel.gameObject.AddComponent<AltarPanelView>();
            Set(view, "strings", strings);
            Set(view, "titleText", title);
            Set(view, "shardsBalanceText", balance);
            Set(view, "backButton", backBtn);
            Set(view, "backLabel", backLabel);
            SetArray(view, "tabButtons", tabButtons);
            SetArray(view, "tabLabels", tabLabels);
            SetArray(view, "rowRoots", rowRoots);
            SetArray(view, "buyButtons", buyButtons);
            SetArray(view, "nameTexts", nameTexts);
            SetArray(view, "descTexts", descTexts);
            SetArray(view, "costTexts", costTexts);
        }

        private static void BuildArt(int layer)
        {
            GameObject root = new GameObject("MainMenuArt");
            GameObject cameraObject = new GameObject("MenuCamera", typeof(Camera), typeof(AudioListener));
            cameraObject.transform.SetParent(root.transform, false); cameraObject.transform.localPosition = new Vector3(0, 0, -100);
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.orthographic = true; camera.orthographicSize = 540; camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = theme.Background; camera.cullingMask = 1 << layer;
            camera.nearClipPlane = 0.1f; camera.farClipPlane = 200; camera.allowHDR = false; camera.allowMSAA = false;
            RectTransform art = Rect("ArtCanvas", root.transform);
            Canvas canvas = Canvas(art.gameObject, RenderMode.ScreenSpaceCamera, 0, false);
            canvas.worldCamera = camera; canvas.planeDistance = 10;
            var sky = Image(art, "ArtSky", MainMenuPlaceholderArt.Sprite("ArtSky"), Color.white, 0, 0, 0, 0); Stretch(sky.rectTransform);
            Sprite backdropSprite = MainMenuPlaceholderArt.Sprite("ArtBackdrop");
            RectTransform fxHost = art;
            UnityEngine.UI.RawImage fog;
            if (backdropSprite != null)
            {
                var backdrop = Image(art, "ArtBackdrop", backdropSprite, Color.white, 0, 0, 1920, 0);
                RectTransform backdropRect = backdrop.rectTransform;
                backdropRect.anchorMin = new Vector2(1f, 0f);
                backdropRect.anchorMax = new Vector2(1f, 1f);
                backdropRect.pivot = new Vector2(1f, 0.5f);
                backdropRect.anchoredPosition = Vector2.zero;
                backdropRect.sizeDelta = new Vector2(1920f, 0f);
                fxHost = backdropRect;

                RectTransform fogRect = Rect("ArtFog", art);
                fogRect.anchorMin = new Vector2(0, 0); fogRect.anchorMax = new Vector2(1, 0.45f); fogRect.offsetMin = fogRect.offsetMax = Vector2.zero;
                fog = fogRect.gameObject.AddComponent<UnityEngine.UI.RawImage>(); fog.texture = MainMenuPlaceholderArt.Texture("ArtFog"); fog.raycastTarget = false;
            }
            else
            {
                var far = Image(art, "ArtTowerFar", MainMenuPlaceholderArt.Sprite("ArtTowerFar"), Color.white, 0, 0, 1920, 1080); Centre(far.rectTransform);
                RectTransform fogRect = Rect("ArtFog", art);
                fogRect.anchorMin = new Vector2(0, 0); fogRect.anchorMax = new Vector2(1, 0.45f); fogRect.offsetMin = fogRect.offsetMax = Vector2.zero;
                fog = fogRect.gameObject.AddComponent<UnityEngine.UI.RawImage>(); fog.texture = MainMenuPlaceholderArt.Texture("ArtFog"); fog.raycastTarget = false;
                var near = Image(art, "ArtTowerNear", MainMenuPlaceholderArt.Sprite("ArtTowerNear"), Color.white, 0, 0, 1920, 1080); Centre(near.rectTransform);
            }
            Material emberMat = ParticleMaterial("MenuEmbers", "Ember", true);
            Material smokeMat = ParticleMaterial("MenuSmoke", "ArtTorchGlow", false);
            Material glowMat = ParticleMaterial("MenuGlow", "ArtTorchGlow", true);
            Vector2[] torchPositions = backdropSprite != null
                ? new[] { new Vector2(205.5f, -271.5f), new Vector2(501.9f, -253.8f) }
                : new[] { new Vector2(450f, -228f), new Vector2(546f, -228f) };
            float glowSize = backdropSprite != null ? 190f : 150f;
            var glows = new UnityEngine.UI.Image[torchPositions.Length];
            for (int i = 0; i < glows.Length; i++)
            {
                glows[i] = Image(fxHost, "ArtTorchGlow" + i, MainMenuPlaceholderArt.Sprite("ArtTorchGlow"), theme.TorchColor, 0, 0, glowSize, glowSize);
                Centre(glows[i].rectTransform); glows[i].rectTransform.anchoredPosition = torchPositions[i];
                glows[i].material = glowMat;
            }
            ParticleSystem embers = Particles(fxHost, "Embers", emberMat, true);
            ParticleSystem smoke = Particles(fxHost, "Smoke", smokeMat, false);
            if (backdropSprite != null)
            {
                ((RectTransform)embers.transform).anchoredPosition = new Vector2(380f, -280f);
                ((RectTransform)smoke.transform).anchoredPosition = new Vector2(360f, -340f);
            }
            RectTransform scrimLayer = Rect("ScrimLayer", art); Stretch(scrimLayer);
            Canvas scrimCanvas = scrimLayer.gameObject.AddComponent<Canvas>(); scrimCanvas.overrideSorting = true; scrimCanvas.sortingOrder = 3;
            var scrim = Image(scrimLayer, "LeftScrim", MainMenuPlaceholderArt.Sprite("LeftScrim"), Color.white, 0, 0, 0, 0); Stretch(scrim.rectTransform);
            var ambient = root.AddComponent<MenuAmbientMotion>();
            Set(ambient, "theme", theme); Set(ambient, "fog", fog); SetArray(ambient, "torchGlows", glows);
            SetArray(ambient, "particles", new[] { embers, smoke });
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = layer;
            SavePrefab(root, "MainMenuArt");
        }

        private static ParticleSystem Particles(Transform parent, string name, Material material, bool ember)
        {
            RectTransform rect = Rect(name, parent); Centre(rect);
            rect.anchoredPosition = new Vector2(480, -250); Size(rect, 400, 100);
            var particles = rect.gameObject.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main; main.loop = true; main.prewarm = true; main.duration = 7;
            main.playOnAwake = true; main.useUnscaledTime = true; main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.maxParticles = ember ? theme.EmberMaxParticles : theme.SmokeMaxParticles;
            main.startLifetime = new ParticleSystem.MinMaxCurve(ember ? theme.EmberLifetimeMin : 5, ember ? theme.EmberLifetimeMax : 7);
            main.startSpeed = new ParticleSystem.MinMaxCurve(ember ? theme.EmberSpeedMin : theme.SmokeSpeedMin, ember ? theme.EmberSpeedMax : theme.SmokeSpeedMax);
            main.startSize = new ParticleSystem.MinMaxCurve(ember ? theme.EmberSizeMin : 90, ember ? theme.EmberSizeMax : 140);
            main.startColor = ember ? theme.TorchColor : new Color(0.4f, 0.34f, 0.33f, theme.SmokeAlphaMax);
            var emission = particles.emission; emission.rateOverTime = new ParticleSystem.MinMaxCurve(
                ember ? theme.EmberRateMin : theme.SmokeRateMin, ember ? theme.EmberRateMax : theme.SmokeRateMax);
            var shape = particles.shape; shape.enabled = true; shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(240, 70, 0); shape.rotation = new Vector3(ember ? -90 : 0, ember ? 0 : 90, 0);
            var color = particles.colorOverLifetime; color.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(ember ? theme.TorchColor : theme.TextDim, 0),
                new GradientColorKey(ember ? theme.EmberEndColor : theme.TextDim, 1) },
                new[] { new GradientAlphaKey(ember ? 1 : theme.SmokeAlphaMin, 0), new GradientAlphaKey(0, 1) });
            color.color = gradient;
            var renderer = rect.GetComponent<ParticleSystemRenderer>(); renderer.sharedMaterial = material;
            renderer.sortingOrder = ember ? 1 : 2;
            return particles;
        }

        private static Material ParticleMaterial(string name, string texture, bool additive)
        {
            string path = Materials + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) { name = name };
            material.SetTexture("_BaseMap", MainMenuPlaceholderArt.Texture(texture));
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Surface", 1); material.SetFloat("_ZWrite", 0); material.SetFloat("_Cull", 0);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); material.renderQueue = (int)RenderQueue.Transparent;
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void BuildEventSystem(InputActionAsset actions)
        {
            GameObject root = new GameObject("MenuEventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var module = root.GetComponent<InputSystemUIInputModule>();
            module.deselectOnBackgroundClick = false; module.moveRepeatDelay = 0.4f; module.moveRepeatRate = 0.1f;
            // The module's property setters swap in runtime-created references that serialize as {fileID: 0},
            // which leaves the saved prefab with no input at all. Write the persistent sub-asset references directly.
            Set(module, "m_ActionsAsset", actions);
            Set(module, "m_MoveAction", ActionReference("Navigate"));
            Set(module, "m_SubmitAction", ActionReference("Submit"));
            Set(module, "m_CancelAction", ActionReference("Cancel"));
            Set(module, "m_PointAction", ActionReference("Point"));
            Set(module, "m_LeftClickAction", ActionReference("Click"));
            Set(module, "m_RightClickAction", ActionReference("RightClick"));
            Set(module, "m_ScrollWheelAction", ActionReference("ScrollWheel"));
            SavePrefab(root, "MenuEventSystem");
        }

        private static void BuildSystems()
        {
            GameObject root = new GameObject("MainMenuSystems");
            var controller = root.AddComponent<MainMenuController>(); Set(controller, "theme", theme); Set(controller, "strings", strings);
            Set(controller, "gameplaySceneName", "ProceduralTower");
            var router = root.AddComponent<MenuInputRouter>(); Set(router, "controller", controller);
            Set(router, "cancel", ActionReference("Cancel")); Set(router, "rightClick", ActionReference("RightClick"));
            root.AddComponent<MenuLifecycle>();
            var cursor = root.AddComponent<UiCursorController>();
            Set(cursor, "theme", theme);
            var source = root.AddComponent<AudioSource>(); source.playOnAwake = false; source.spatialBlend = 0; source.ignoreListenerPause = true;
            var audio = root.AddComponent<MenuAudioPlayer>(); Set(audio, "theme", theme); Set(audio, "source", source);
            SetArray(audio, "clips", new AudioClip[(int)UiAudioEventType.Error + 1]);
            SavePrefab(root, "MainMenuSystems");
        }

        private static void WireScene(GameObject canvas, GameObject events, GameObject systems)
        {
            Transform ui = canvas.transform;
            var controller = systems.GetComponent<MainMenuController>();
            var eventSystem = events.GetComponent<EventSystem>();
            Set(controller, "eventSystem", eventSystem);
            Set(controller, "rootGroup", ui.Find("SafeArea/Root").GetComponent<CanvasGroup>());
            Set(controller, "settingsGroup", ui.Find("SafeArea/SettingsPanel").GetComponent<CanvasGroup>());
            Set(controller, "dimGroup", ui.Find("DialogLayer/DimOverlay").GetComponent<CanvasGroup>());
            Set(controller, "quitDialog", ui.Find("DialogLayer/QuitConfirm").GetComponent<ConfirmDialogView>());
            ConfirmDialogView newGameDialog = EnsureNewGameDialog(ui.Find("DialogLayer"));
            Set(controller, "newGameDialog", newGameDialog);
            ConfirmDialogView tutorialDialog = EnsureTutorialDialog(ui.Find("DialogLayer"));
            Set(controller, "tutorialDialog", tutorialDialog);
            Set(controller, "revertDialog", ui.Find("DialogLayer/RevertPrompt").GetComponent<ConfirmDialogView>());
            Set(controller, "settingsPanel", ui.Find("SafeArea/SettingsPanel").GetComponent<SettingsPanelView>());
            Set(controller, "fader", ui.Find("FadeLayer").GetComponent<ScreenFader>());
            Set(controller, "versionLabel", ui.Find("SafeArea/Version").GetComponent<TMP_Text>());
            Set(controller, "loadError", ui.Find("SafeArea/LoadError").GetComponent<TMP_Text>());
            RectTransform menuList = (RectTransform)ui.Find("SafeArea/Root/MenuList");
            if (menuList.TryGetComponent(out UnityEngine.UI.VerticalLayoutGroup menuLayout))
                menuLayout.spacing = 12f;
            UnityEngine.UI.Button continueButton = EnsureContinueButton(menuList);
            Set(controller, "continueItem", continueButton);
            Set(controller, "continueSummaryLabel", continueButton.transform.Find("Summary").GetComponent<TMP_Text>());
            var roots = new UnityEngine.UI.Selectable[3];
            string[] names = { "Start", "Settings", "Quit" };
            for (int i = 0; i < roots.Length; i++)
            {
                roots[i] = menuList.Find(names[i]).GetComponent<UnityEngine.UI.Button>();
                Size((RectTransform)roots[i].transform, 560, 64);
                ApplyButtonFramePpm((UnityEngine.UI.Button)roots[i], 64f);
            }
            UnityEngine.UI.Button tutorialButton = EnsureTutorialButton(menuList);
            Set(controller, "tutorialItem", tutorialButton);
            Wrap(new UnityEngine.UI.Selectable[] { continueButton, roots[0], tutorialButton, roots[1], roots[2] });
            SetArray(controller, "rootItems", roots);
            SettingsPanelView sharedSettings = ui.Find("SafeArea/SettingsPanel").GetComponent<SettingsPanelView>();
            SetArray(controller, "settingsItems", sharedSettings.OrderedSelectables);
            Set(systems.GetComponent<MenuInputRouter>(), "eventSystem", eventSystem);
            eventSystem.firstSelectedGameObject = roots[0].gameObject;
            PrefabUtility.RecordPrefabInstancePropertyModifications(controller);
            PrefabUtility.RecordPrefabInstancePropertyModifications(eventSystem);
            PrefabUtility.RecordPrefabInstancePropertyModifications(systems.GetComponent<MenuInputRouter>());
        }

        private static UnityEngine.UI.Button EnsureContinueButton(RectTransform menuList)
        {
            Transform existing = menuList.Find("Continue");
            UnityEngine.UI.Button continueButton = existing != null
                ? existing.GetComponent<UnityEngine.UI.Button>()
                : Button(menuList, "Continue", "menu.continue", 0, 0, 560, 38f);
            continueButton.transform.SetAsFirstSibling();
            RectTransform rect = (RectTransform)continueButton.transform;
            Size(rect, 560, 64);
            ApplyButtonFramePpm(continueButton, 64f);
            TMP_Text label = continueButton.transform.Find("Label").GetComponent<TMP_Text>();
            label.rectTransform.anchoredPosition = new Vector2(76, 0);
            Size(label.rectTransform, 408, 52);
            label.alignment = TextAlignmentOptions.Center;
            label.fontStyle = FontStyles.Bold;
            label.fontSizeMin = 24f;
            label.fontSizeMax = 38f;
            label.fontSize = 38f;
            Transform summaryT = continueButton.transform.Find("Summary");
            TMP_Text summary = summaryT != null
                ? summaryT.GetComponent<TMP_Text>()
                : Label(continueButton.transform, "Summary", null, 22, 48, -19, 464, 28);
            summary.text = string.Empty;
            summary.gameObject.SetActive(false);
            menuList.sizeDelta = new Vector2(menuList.sizeDelta.x, Mathf.Max(menuList.sizeDelta.y, 412f));
            return continueButton;
        }

        private static UnityEngine.UI.Button EnsureTutorialButton(RectTransform menuList)
        {
            Transform existing = menuList.Find("Tutorial");
            UnityEngine.UI.Button tutorialButton = existing != null
                ? existing.GetComponent<UnityEngine.UI.Button>()
                : Button(menuList, "Tutorial", "menu.tutorial", 0, 0, 560, 38f);
            Transform startT = menuList.Find("Start");
            int targetIndex = startT != null ? startT.GetSiblingIndex() + 1 : 1;
            tutorialButton.transform.SetSiblingIndex(targetIndex);
            RectTransform rect = (RectTransform)tutorialButton.transform;
            Size(rect, 560, 64);
            ApplyButtonFramePpm(tutorialButton, 64f);
            TMP_Text label = tutorialButton.transform.Find("Label").GetComponent<TMP_Text>();
            label.rectTransform.anchoredPosition = new Vector2(76, 0);
            Size(label.rectTransform, 408, 52);
            label.alignment = TextAlignmentOptions.Center;
            label.fontStyle = FontStyles.Normal;
            label.fontSizeMin = 24f;
            label.fontSizeMax = 38f;
            label.fontSize = 38f;
            Localize(label, "menu.tutorial");
            return tutorialButton;
        }

        private static ConfirmDialogView EnsureTutorialDialog(Transform dialogs)
        {
            Transform existing = dialogs.Find("TutorialPromptDialog");
            GameObject dialog = existing != null ? existing.gameObject : Instantiate("ConfirmDialog", dialogs);
            dialog.name = "TutorialPromptDialog";
            var rect = (RectTransform)dialog.transform;
            Centre(rect);
            Size(rect, 860, 360);
            Transform frameT = dialog.transform.Find("Frame");
            if (frameT != null && frameT.TryGetComponent(out UnityEngine.UI.Image frame) && frame.sprite != null)
                frame.pixelsPerUnitMultiplier = SafePanelPpm(frame.sprite, new Vector2(860f, 360f), 2f);
            TMP_Text prompt = dialog.transform.Find("Prompt").GetComponent<TMP_Text>();
            Localize(prompt, "menu.tutorial_prompt");
            Size(prompt.rectTransform, 748, 130);
            prompt.rectTransform.anchoredPosition = new Vector2(56, 78);
            prompt.alignment = TextAlignmentOptions.Center;
            prompt.textWrappingMode = TextWrappingModes.Normal;
            prompt.enableAutoSizing = false;
            prompt.fontSize = Mathf.Max(24f, theme.DialogPromptSize);
            prompt.fontSizeMin = 24f;
            Transform affirmative = dialog.transform.Find("Affirmative");
            if (affirmative != null)
            {
                Localize(affirmative.Find("Label").GetComponent<TMP_Text>(), "menu.tutorial_yes");
            }
            Transform negative = dialog.transform.Find("Negative");
            if (negative != null)
            {
                Localize(negative.Find("Label").GetComponent<TMP_Text>(), "menu.tutorial_no");
            }
            return dialog.GetComponent<ConfirmDialogView>();
        }

        private static ConfirmDialogView EnsureNewGameDialog(Transform dialogs)
        {
            if (dialogs != null)
            {
                dialogs.SetAsLastSibling();
                if (dialogs.TryGetComponent(out UnityEngine.Canvas dialogCanvas))
                {
                    dialogCanvas.overrideSorting = true;
                    dialogCanvas.sortingOrder = 50;
                }
            }
            Transform existing = dialogs.Find("NewGameConfirm");
            GameObject dialog = existing != null ? existing.gameObject : Instantiate("ConfirmDialog", dialogs);
            dialog.name = "NewGameConfirm";
            var rect = (RectTransform)dialog.transform;
            Centre(rect);
            Size(rect, 920f, 380f);
            Transform frameT = dialog.transform.Find("Frame");
            if (frameT != null && frameT.TryGetComponent(out UnityEngine.UI.Image frame) && frame.sprite != null)
            {
                frame.type = UnityEngine.UI.Image.Type.Sliced;
                frame.pixelsPerUnitMultiplier = SafePanelPpm(frame.sprite, new Vector2(920f, 380f), 2f);
            }
            TMP_Text prompt = dialog.transform.Find("Prompt").GetComponent<TMP_Text>();
            Localize(prompt, "menu.new_game_prompt");
            RectTransform promptRect = prompt.rectTransform;
            promptRect.anchorMin = promptRect.anchorMax = new Vector2(0.5f, 1f);
            promptRect.pivot = new Vector2(0.5f, 1f);
            promptRect.anchoredPosition = new Vector2(0f, -64f);
            Size(promptRect, 800f, 150f);
            prompt.alignment = TextAlignmentOptions.Center;
            prompt.textWrappingMode = TextWrappingModes.Normal;
            prompt.enableAutoSizing = true;
            prompt.fontSizeMin = 20f;
            prompt.fontSizeMax = Mathf.Max(24f, theme.DialogPromptSize);
            prompt.fontSize = Mathf.Max(24f, theme.DialogPromptSize);

            Transform affirmative = dialog.transform.Find("Affirmative");
            if (affirmative != null)
            {
                RectTransform affRect = (RectTransform)affirmative;
                affRect.anchorMin = affRect.anchorMax = new Vector2(0.5f, 0f);
                affRect.pivot = new Vector2(0.5f, 0f);
                affRect.anchoredPosition = new Vector2(-170f, 42f);
                Size(affRect, 280f, 56f);
                SharedSettingsPanelBuilder.RefreshButtonVisuals(affirmative.gameObject, Skin, 28f);
            }
            Transform negative = dialog.transform.Find("Negative");
            if (negative != null)
            {
                RectTransform negRect = (RectTransform)negative;
                negRect.anchorMin = negRect.anchorMax = new Vector2(0.5f, 0f);
                negRect.pivot = new Vector2(0.5f, 0f);
                negRect.anchoredPosition = new Vector2(170f, 42f);
                Size(negRect, 280f, 56f);
                SharedSettingsPanelBuilder.RefreshButtonVisuals(negative.gameObject, Skin, 28f);
            }
            return dialog.GetComponent<ConfirmDialogView>();
        }

        private static void UpdateBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(ScenePath, true) };
            bool hasGameplay = false;
            bool hasTutorial = false;
            bool tutorialExists = AssetDatabase.LoadAssetAtPath<SceneAsset>(TutorialPath) != null;
            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            {
                if (scene.path == ScenePath) continue;
                bool gameplay = scene.path == GameplayPath; hasGameplay |= gameplay;
                bool tutorial = scene.path == TutorialPath; hasTutorial |= tutorial;
                scenes.Add(new EditorBuildSettingsScene(scene.path, gameplay || (tutorial && tutorialExists) || scene.enabled));
            }
            if (!hasGameplay) scenes.Add(new EditorBuildSettingsScene(GameplayPath, true));
            if (!hasTutorial && tutorialExists) scenes.Add(new EditorBuildSettingsScene(TutorialPath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static int EnsureMenuArtLayer()
        {
            int existing = LayerMask.NameToLayer("MenuArt");
            if (existing >= 0) return existing;
            var manager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty layers = manager.FindProperty("layers");
            for (int i = 8; i < layers.arraySize; i++)
            {
                SerializedProperty layer = layers.GetArrayElementAtIndex(i);
                if (!string.IsNullOrEmpty(layer.stringValue)) continue;
                layer.stringValue = "MenuArt"; manager.ApplyModifiedPropertiesWithoutUndo(); return i;
            }
            throw new InvalidOperationException("No free user layer for MenuArt.");
        }

        private static InputActionReference ActionReference(string name)
        {
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(ActionsPath))
                if (asset is InputActionReference reference && reference.action != null
                    && reference.action.actionMap.name == "UI" && reference.action.name == name) return reference;
            return null;
        }
        private static T Asset<T>(string path, out bool created) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path); created = asset == null;
            if (created) { asset = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(asset, path); }
            return asset;
        }
        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int split = path.LastIndexOf('/'); EnsureFolder(path.Substring(0, split));
            AssetDatabase.CreateFolder(path.Substring(0, split), path.Substring(split + 1));
        }
        internal static GameObject Instantiate(string name, Transform parent)
        {
            var result = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + name + ".prefab"));
            if (parent != null) result.transform.SetParent(parent, false);
            return result;
        }
        private static void SavePrefab(GameObject root, string name)
        {
            try
            {
                // Explicitly capture direct UI property setters on nested leaf instances too.
                foreach (Component component in root.GetComponentsInChildren<Component>(true))
                    if (component != null && PrefabUtility.IsPartOfPrefabInstance(component))
                    {
                        PrefabUtility.RecordPrefabInstancePropertyModifications(component);
                        if (component is Transform) PrefabUtility.RecordPrefabInstancePropertyModifications(component.gameObject);
                    }
                PrefabUtility.SaveAsPrefabAsset(root, Prefabs + name + ".prefab", out bool success);
                if (!success) throw new InvalidOperationException("Cannot save prefab " + name);
            }
            finally { Object.DestroyImmediate(root); }
        }
        internal static RectTransform Rect(string name, Transform parent)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            if (parent != null) rect.SetParent(parent, false);
            return rect;
        }
        internal static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
        internal static void Size(RectTransform rect, float width, float height) => rect.sizeDelta = new Vector2(width, height);
        private static void Centre(RectTransform rect)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * 0.5f; rect.anchoredPosition = Vector2.zero;
        }
        internal static void Top(RectTransform rect, float y)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(0, 0.5f);
            rect.anchoredPosition = new Vector2(0, -y);
        }
        private static Canvas Canvas(GameObject root, RenderMode mode, int order, bool raycaster, bool nested = false)
        {
            var canvas = root.AddComponent<Canvas>(); canvas.renderMode = mode; canvas.sortingOrder = order;
            canvas.pixelPerfect = true; canvas.overrideSorting = nested;
            if (!nested)
            {
                var scaler = root.AddComponent<UnityEngine.UI.CanvasScaler>();
                scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 1;
            }
            if (raycaster) root.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            return canvas;
        }
        internal static UnityEngine.UI.Image Image(Transform parent, string name, Sprite sprite, Color color,
            float x, float y, float width, float height)
        {
            RectTransform rect = Rect(name, parent);
            rect.anchorMin = rect.anchorMax = new Vector2(0, 0.5f); rect.pivot = new Vector2(0, 0.5f);
            rect.anchoredPosition = new Vector2(x, y); Size(rect, width, height);
            var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.sprite = sprite; image.color = color; image.raycastTarget = false;
            return image;
        }
        private static GameObject Row(string name, float width, float height)
        {
            RectTransform rect = Rect(name, null); Size(rect, width, height);
            var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>(); image.color = Color.clear; image.raycastTarget = true;
            return rect.gameObject;
        }
        private static void Style(UnityEngine.UI.Selectable selectable)
        {
            selectable.transition = UnityEngine.UI.Selectable.Transition.None;
            selectable.targetGraphic = selectable.GetComponent<UnityEngine.UI.Image>();
            selectable.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.Explicit };
        }
        private static TMP_Text Label(Transform parent, string name, string key, float size,
            float x, float y, float width, float height)
        {
            RectTransform rect = Rect(name, parent);
            rect.anchorMin = rect.anchorMax = new Vector2(0, 0.5f); rect.pivot = new Vector2(0, 0.5f);
            rect.anchoredPosition = new Vector2(x, y); Size(rect, width, height);
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = theme.UiFont; label.fontSize = size; label.color = theme.Text;
            float minimum = Mathf.Max(24f, theme.MinimumFontSize);
            label.enableAutoSizing = true; label.fontSizeMin = minimum; label.fontSizeMax = Mathf.Max(minimum, size);
            label.fontSize = label.fontSizeMax;
            label.textWrappingMode = TextWrappingModes.NoWrap; label.overflowMode = TextOverflowModes.Overflow;
            label.alignment = TextAlignmentOptions.MidlineLeft; label.raycastTarget = false;
            if (key != null) Localize(label, key); else label.text = string.Empty;
            return label;
        }
        internal static void Localize(TMP_Text label, string key)
        {
            LocalizedText localized = label.GetComponent<LocalizedText>();
            if (localized == null) localized = label.gameObject.AddComponent<LocalizedText>();
            Set(localized, "strings", strings); Set(localized, "key", key); Set(localized, "label", label);
            // Editor previews never initialize or override persistent runtime settings.
            label.text = strings.Get(key, LanguageSetting.Turkish);
        }
        internal static void LabelTop(Transform parent, string name, string key, float size, float y, float height)
        {
            TMP_Text label = Label(parent, name, key, size, 0, 0, 980, height); Top(label.rectTransform, y + height / 2);
        }
        internal static void Group(Transform parent, string name, string key, float y)
        {
            TMP_Text label = Label(parent, name + "Group", key, theme.GroupLabelSize, 0, 0, 980, 44);
            Top(label.rectTransform, y); label.color = theme.TextDim; label.fontStyle = FontStyles.Bold; label.characterSpacing = theme.GroupTracking;
            var divider = Image(parent, name + "Divider", null, new Color(theme.TextDim.r, theme.TextDim.g, theme.TextDim.b, 0.4f), 0, 0, 700, 3);
            Top(divider.rectTransform, y + 25);
        }
        internal static UnityEngine.UI.Button Button(Transform parent, string name, string key,
            float x, float y, float width, float size = 40)
        {
            GameObject root = Instantiate("MenuButton", parent); root.name = name;
            RectTransform rect = (RectTransform)root.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0, 0.5f); rect.pivot = new Vector2(0, 0.5f);
            rect.anchoredPosition = new Vector2(x, y); Size(rect, width, 68);
            TMP_Text label = root.transform.Find("Label").GetComponent<TMP_Text>();
            float pad = width >= 540f ? 76f : Mathf.Clamp(width * 0.135f, 24f, 76f);
            label.rectTransform.anchoredPosition = new Vector2(pad, 0f);
            Size(label.rectTransform, Mathf.Max(80f, width - pad * 2f), 56f);
            label.fontSizeMin = Mathf.Max(24f, theme.MinimumFontSize);
            label.fontSizeMax = Mathf.Max(label.fontSizeMin, size);
            label.fontSize = label.fontSizeMax;
            Localize(label, key);
            return root.GetComponent<UnityEngine.UI.Button>();
        }
        private static UnityEngine.UI.Button Arrow(Transform parent, string name, string glyph, float x, Sprite iconSprite)
        {
            GameObject row = Row(name, 44, 44); row.transform.SetParent(parent, false);
            RectTransform rect = (RectTransform)row.transform; rect.anchorMin = rect.anchorMax = new Vector2(0, 0.5f);
            rect.pivot = new Vector2(0, 0.5f); rect.anchoredPosition = new Vector2(x, 0);
            var button = row.AddComponent<UnityEngine.UI.Button>(); Style(button);
            button.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
            TMP_Text label = Label(row.transform, "Glyph", null, 28, 0, 0, 44, 44);
            label.fontSizeMin = 24f; label.fontSizeMax = 28f; label.fontSize = 28f;
            label.text = glyph; label.alignment = TextAlignmentOptions.Center;
            if (iconSprite != null)
            {
                var icon = Image(row.transform, "Icon", iconSprite, Color.white, 4, 0, 36, 36);
                icon.preserveAspect = true;
                label.gameObject.SetActive(false);
            }
            return button;
        }
        private static void Focus(UnityEngine.UI.Selectable selectable, TMP_Text label, bool band, UnityEngine.UI.Image fill,
            UnityEngine.UI.Image buttonFrame = null, Sprite idleSprite = null, Sprite hoverSprite = null, Sprite pressedSprite = null)
        {
            var sigil = Image(selectable.transform, "Sigil", MainMenuPlaceholderArt.Sprite("Sigil_A_BoneSeal"), Color.white, 4, 0, 27, 33);
            var underline = Image(label.transform, "Underline", MainMenuPlaceholderArt.Sprite("FocusUnderline"), Color.white, 0, 0, 180, 6);
            underline.rectTransform.anchorMin = underline.rectTransform.anchorMax = Vector2.zero;
            underline.rectTransform.anchoredPosition = new Vector2(0, -3); underline.type = UnityEngine.UI.Image.Type.Sliced;
            underline.pixelsPerUnitMultiplier = 1f / 3f; sigil.enabled = underline.enabled = false;
            UnityEngine.UI.Image rowBand = null;
            if (band)
            {
                Sprite bandSprite = Skin != null ? Skin.PanelSubCard : null;
                Color bandColor = bandSprite != null ? theme.SurfaceElevated : theme.RowBand;
                rowBand = Image(selectable.transform, "FocusBand", bandSprite, bandColor, 0, 0, 0, 0);
                Stretch(rowBand.rectTransform);
                if (bandSprite != null)
                {
                    rowBand.type = UnityEngine.UI.Image.Type.Sliced;
                    rowBand.pixelsPerUnitMultiplier = 1f / 3f;
                }
                rowBand.transform.SetAsFirstSibling();
                rowBand.enabled = false;
            }
            var visual = selectable.gameObject.AddComponent<MenuFocusVisual>();
            var shadow = label.gameObject.AddComponent<UnityEngine.UI.Shadow>();
            shadow.effectColor = theme.Accent; shadow.effectDistance = new Vector2(0, -3); shadow.enabled = false;
            Set(visual, "theme", theme); Set(visual, "selectable", selectable); Set(visual, "label", label);
            Set(visual, "sigil", sigil); Set(visual, "underline", underline); Set(visual, "rowBand", rowBand); Set(visual, "sliderFill", fill);
            Set(visual, "pressedSigil", MainMenuPlaceholderArt.Sprite("Sigil_A_BoneSealPressed")); Set(visual, "pressShadow", shadow);
            Set(visual, "buttonFrame", buttonFrame);
            Set(visual, "idleSprite", idleSprite);
            Set(visual, "hoverSprite", hoverSprite);
            Set(visual, "pressedSprite", pressedSprite);
            SetBool(visual, "hideSigilWhenFramed", buttonFrame != null);
        }
        internal static void Wrap(UnityEngine.UI.Selectable[] items, bool horizontal = false)
        {
            for (int i = 0; i < items.Length; i++)
            {
                var navigation = new UnityEngine.UI.Navigation
                {
                    mode = UnityEngine.UI.Navigation.Mode.Explicit,
                    selectOnUp = items[(i + items.Length - 1) % items.Length], selectOnDown = items[(i + 1) % items.Length]
                };
                if (horizontal) { navigation.selectOnLeft = navigation.selectOnUp; navigation.selectOnRight = navigation.selectOnDown; }
                items[i].navigation = navigation;
            }
        }
        internal static void Set(Object target, string property, Object value)
        {
            var serialized = new SerializedObject(target); serialized.FindProperty(property).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
        internal static void Set(Object target, string property, string value)
        {
            var serialized = new SerializedObject(target); serialized.FindProperty(property).stringValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
        internal static void SetBool(Object target, string property, bool value)
        {
            var serialized = new SerializedObject(target); serialized.FindProperty(property).boolValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
        internal static void SetArray<T>(Object target, string property, T[] values) where T : Object
        {
            var serialized = new SerializedObject(target); SerializedProperty array = serialized.FindProperty(property);
            array.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
        internal static void SetIntArray(Object target, string property, int[] values)
        {
            var serialized = new SerializedObject(target); SerializedProperty array = serialized.FindProperty(property);
            array.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).intValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
