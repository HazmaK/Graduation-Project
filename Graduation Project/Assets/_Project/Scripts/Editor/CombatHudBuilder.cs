using System;
using System.Text;
using RetroFPS.Presentation;
using RetroFPS.Run;
using RetroFPS.Settings;
using RetroFPS.UI.HUD;
using RetroFPS.UI.Menu;
using RetroFPS.Weapons;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace RetroFPS.Editor
{
    /// <summary>Builds the combat HUD and performs only targeted player/director prefab and SampleScene migration.</summary>
    public static class CombatHudBuilder
    {
        private const string Data = "Assets/_Project/Data/UI/";
        private const string HudPath = "Assets/_Project/Prefabs/UI/CombatHud/CombatHud.prefab";
        private const string PlayerPath = "Assets/_Project/Prefabs/Player/Player.prefab";
        private const string DirectorPath = "Assets/_Project/Prefabs/Systems/RunDirector.prefab";
        private const string SamplePath = "Assets/Scenes/SampleScene.unity";
        private const string ActionsPath = "Assets/InputSystem_Actions.inputactions";
        private static HudConfig config;
        private static HudTheme theme;
        private static StringTable strings;
        private static MenuTheme Palette => theme.MenuTheme;

        [MenuItem("RetroFPS/Build Combat HUD", false, 23)]
        private static void BuildMenu() => BuildAll();

        /// <summary>Returns 0 on success, -1 in play mode, -2 for dirty scenes, -3 for missing dependencies, -4 on failure.</summary>
        public static int BuildAll()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Error(-1, "Exit Play Mode before building.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty) return Error(-2, "Save all open scenes before building.");
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPath) == null ||
                AssetDatabase.LoadAssetAtPath<GameObject>(DirectorPath) == null ||
                AssetDatabase.LoadAssetAtPath<SceneAsset>(SamplePath) == null)
                return Error(-3, "Player, RunDirector prefab or SampleScene is missing.");
            try
            {
                EnsureAssets();
                EditPrefab(PlayerPath, WirePlayerPrefab);
                EditPrefab(DirectorPath, WireDirectorPrefab);
                EnsureSampleDirector();
                AssetDatabase.SaveAssets();
                Debug.Log("[CombatHudBuilder] Combat HUD built; Player, RunDirector and SampleScene are wired. Final art/fonts and Play Mode profiling remain manual.");
                return 0;
            }
            catch (Exception exception) { Debug.LogException(exception); return -4; }
        }

        /// <summary>Idempotently wires a player created by QuickSetup, without rebuilding or saving its scene.</summary>
        public static void EnsurePlayerHud(GameObject player)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            EnsureAssets(); WirePlayer(player);
        }

        private static int Error(int code, string message) { Debug.LogError("[CombatHudBuilder] " + message); return code; }

        private static void EnsureAssets()
        {
            var menu = AssetDatabase.LoadAssetAtPath<MenuTheme>(Data + "MenuTheme_KanVeKemik.asset");
            if (menu == null || menu.UiFont == null || menu.TitleFont == null ||
                MainMenuPlaceholderArt.Sprite("Sigil_A_BoneSeal") == null || MainMenuPlaceholderArt.Sprite("Sigil_A_BoneSealPressed") == null)
                throw new InvalidOperationException("Build Main Menu first: its shared theme, fonts and both seal sprites are required.");
            if (AssetDatabase.LoadAssetAtPath<InputActionAsset>(ActionsPath) == null) throw new InvalidOperationException("Input actions are missing.");
            string[] actionNames = { "Point", "Navigate", "Submit", "Cancel", "Click", "RightClick", "ScrollWheel" };
            for (int i = 0; i < actionNames.Length; i++)
                if (ActionReference(actionNames[i]) == null) throw new InvalidOperationException("Missing importer-owned UI reference: " + actionNames[i]);
            EnsureFolder(Data.TrimEnd('/')); EnsureFolder("Assets/_Project/Prefabs/UI/CombatHud");
            config = Asset<HudConfig>(Data + "HudConfig_Default.asset");
            theme = Asset<HudTheme>(Data + "HudTheme_KanVeKemik.asset");
            strings = Asset<StringTable>(Data + "StringTable_CombatHud_tr.asset");
            PopulateStrings();
            EnsureLocalizationCatalog();
            HudPlaceholderArt.Generate();
            Set(theme, "menuTheme", menu);
            string[] fields = { "plate", "chip", "barTrack", "barFill", "cross", "diamond", "counterVerdict", "hook", "weaponBolt", "weaponShell", "weaponBlade", "sigilAraf", "arrow", "hatch" };
            string[] sprites = { "HUD_Plate_9S", "HUD_Chip_9S", "HUD_Bar_Track", "HUD_Bar_Fill", "HUD_Cross", "HUD_Diamond", "HUD_CounterVerdict", "HUD_Hook", "HUD_Weapon_Bolt", "HUD_Weapon_Shell", "HUD_Weapon_Blade", "HUD_Sigil_Araf", "HUD_Arrow", "HUD_Hatch" };
            for (int i = 0; i < fields.Length; i++) Set(theme, fields[i], HudPlaceholderArt.Sprite(sprites[i]));
            Set(theme, "deathSeal", MainMenuPlaceholderArt.Sprite("Sigil_A_BoneSeal"));
            Set(theme, "deathSealPressed", MainMenuPlaceholderArt.Sprite("Sigil_A_BoneSealPressed"));
            ValidateGlyphs(menu);
            // New child GameObjects originate in an owned scratch scene even while editing prefab
            // contents. Their construction cannot dirty the user's active scene. Additive creation
            // also preserves loaded menu fonts/themes (there is no NewScene(Single) asset unload).
            Scene previousActive = SceneManager.GetActiveScene();
            Scene scratch = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scratch);
                if (AssetDatabase.LoadAssetAtPath<GameObject>(HudPath) != null) EditPrefab(HudPath, BuildHud);
                else
                {
                    GameObject root = new GameObject("CombatHud");
                    try { BuildHud(root); Save(root, HudPath); }
                    finally { Object.DestroyImmediate(root); }
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scratch, true);
                if (previousActive.IsValid() && previousActive.isLoaded) SceneManager.SetActiveScene(previousActive);
            }
        }

        private static void PopulateStrings()
        {
            StringTable.Translation[] defaults =
            {
                new StringTable.Translation("hud.card.title", "B\u0130R BEDEL SE\u00c7", "CHOOSE YOUR PRICE"),
                new StringTable.Translation("hud.card.boon.label", "L\u00dcTUF", "BOON"),
                new StringTable.Translation("hud.card.curse.label", "LANET", "CURSE"),
                new StringTable.Translation("hud.card.refuse", "REDDET", "REFUSE"),
                new StringTable.Translation("hud.card.refuse_count", "REDDET ({0})", "REFUSE ({0})"),
                new StringTable.Translation("hud.card.hint", "SE\u00c7: A/D   ONAYLA: ENTER", "SELECT: A/D   CONFIRM: ENTER"),
                new StringTable.Translation("hud.card.acquired.banner", "BEDEL \u00d6DEND\u0130: {0}", "PRICE PAID: {0}"),
                new StringTable.Translation("hud.card.reroll", "YEN\u0130DEN \u00c7EK ({0}) [R]", "REROLL ({0}) [R]"),
                new StringTable.Translation("hud.card.strip.title", "KARTLAR", "CARDS"),
                new StringTable.Translation("hud.card.rarity.common", "SIRADAN", "COMMON"),
                new StringTable.Translation("hud.card.rarity.rare", "NAD\u0130R", "RARE"),
                new StringTable.Translation("hud.card.rarity.relic", "KAD\u0130M", "RELIC"),
                new StringTable.Translation("hud.card.archetype.executioner", "CELLAT", "EXECUTIONER"),
                new StringTable.Translation("hud.card.archetype.verdict", "H\u00dcK\u00dcM", "VERDICT"),
                new StringTable.Translation("hud.card.archetype.tempest", "FIRTINA", "TEMPEST"),
                new StringTable.Translation("hud.card.archetype.blood_oath", "KAD\u0130M KAN", "BLOOD OATH"),
                new StringTable.Translation("hud.card.set.unlock2", "SET 2/3 A\u00c7AR!", "UNLOCKS 2/3 SET!"),
                new StringTable.Translation("hud.card.set.unlock3", "SET 3/3 A\u00c7AR!", "UNLOCKS 3/3 SET!"),
                new StringTable.Translation("hud.card.blood_debt.name", "Kan Borcu", "Blood Debt"),
                new StringTable.Translation("hud.card.blood_debt.boon", "T\u00fcm hasar +%25", "All damage +25%"),
                new StringTable.Translation("hud.card.blood_debt.curse", "Maksimum can -%18", "Max health -18%"),
                new StringTable.Translation("hud.card.blood_debt.flavor", "Kule borcunu etinden tahsil eder.", "The tower collects its due in flesh."),
                new StringTable.Translation("hud.card.starving_steel.name", "A\u00e7 \u00c7elik", "Starving Steel"),
                new StringTable.Translation("hud.card.starving_steel.boon", "B\u0131\u00e7ak hasar\u0131 +%45, Kan Hasad\u0131 %75 fazla iyile\u015ftirir", "Blade damage +45%, Blood Harvest heals +75%"),
                new StringTable.Translation("hud.card.starving_steel.curse", "D\u00fc\u015fmanlar can k\u00fcresi d\u00fc\u015f\u00fcrmez", "Enemies drop no health orbs"),
                new StringTable.Translation("hud.card.starving_steel.flavor", "\u00c7elik doymad\u0131k\u00e7a sen de doymazs\u0131n.", "While the steel hungers, so do you."),
                new StringTable.Translation("hud.card.last_breath.name", "Son Nefes", "Last Breath"),
                new StringTable.Translation("hud.card.last_breath.boon", "Can yar\u0131n\u0131n alt\u0131ndayken hasar +%45, h\u0131z +%18", "Below half health: damage +45%, speed +18%"),
                new StringTable.Translation("hud.card.last_breath.curse", "T\u00fcm iyile\u015fmeler -%28", "All healing -28%"),
                new StringTable.Translation("hud.card.last_breath.flavor", "\u00d6l\u00fcm yakla\u015ft\u0131k\u00e7a elin a\u011f\u0131rla\u015f\u0131r.", "The nearer death comes, the heavier your hand."),
                new StringTable.Translation("hud.card.bone_wings.name", "Kemik Kanatlar", "Bone Wings"),
                new StringTable.Translation("hud.card.bone_wings.boon", "\u0130rade dolumu -%18, h\u0131z +%10", "Will recharge -18%, speed +10%"),
                new StringTable.Translation("hud.card.bone_wings.curse", "Al\u0131nan hasar +%14", "Damage taken +14%"),
                new StringTable.Translation("hud.card.bone_wings.flavor", "Hafif kemik \u00e7abuk k\u0131r\u0131l\u0131r.", "Light bones break fast."),
                new StringTable.Translation("hud.card.brimming_chalice.name", "Dolu Kadeh", "Brimming Chalice"),
                new StringTable.Translation("hud.card.brimming_chalice.boon", "Fazla can s\u0131n\u0131r\u0131 +40; fazla can varken at\u0131\u015f h\u0131z\u0131 +%25", "Overheal cap +40; while overhealed, fire rate +25%"),
                new StringTable.Translation("hud.card.brimming_chalice.curse", "Can yar\u0131n\u0131n alt\u0131ndayken iyile\u015fmeler -%15", "Below half health: healing -15%"),
                new StringTable.Translation("hud.card.brimming_chalice.flavor", "Kadeh doluyken herkes cesurdur.", "Everyone is brave while the cup is full."),
                new StringTable.Translation("hud.card.glutton_barrel.name", "Obur Namlu", "Glutton's Barrel"),
                new StringTable.Translation("hud.card.glutton_barrel.boon", "At\u0131\u015f h\u0131z\u0131 +%30", "Fire rate +30%"),
                new StringTable.Translation("hud.card.glutton_barrel.curse", "Toplanan cephane -%30", "Ammo pickups -30%"),
                new StringTable.Translation("hud.card.glutton_barrel.flavor", "\u00c7abuk yer, a\u00e7 kal\u0131r.", "It eats fast and starves faster."),
                new StringTable.Translation("hud.card.iron_hide.name", "Demir Post", "Iron Hide"),
                new StringTable.Translation("hud.card.iron_hide.boon", "Al\u0131nan hasar -%20, maksimum can +10", "Damage taken -20%, max health +10"),
                new StringTable.Translation("hud.card.iron_hide.curse", "\u0130yile\u015fmeler -%22", "Healing -22%"),
                new StringTable.Translation("hud.card.iron_hide.flavor", "Z\u0131rh etine kaynar, ad\u0131m\u0131n a\u011f\u0131rla\u015f\u0131r.", "Armor fuses to flesh, and every step grows heavy."),
                new StringTable.Translation("hud.card.carrion_crow.name", "Le\u015f Kargas\u0131", "Carrion Crow"),
                new StringTable.Translation("hud.card.carrion_crow.boon", "Toplanan cephane +%55, t\u00fcm hasar +%10", "Ammo pickups +55%, all damage +10%"),
                new StringTable.Translation("hud.card.carrion_crow.curse", "Can k\u00fcresi \u015fans\u0131 -%25", "Health orb chance -25%"),
                new StringTable.Translation("hud.card.carrion_crow.flavor", "Karga diriyi de\u011fil, geride kalan\u0131 besler.", "The crow feeds not the living, but what is left behind."),
                new StringTable.Translation("hud.card.pilgrims_flask.name", "Hac\u0131 Mataras\u0131", "Pilgrim's Flask"),
                new StringTable.Translation("hud.card.pilgrims_flask.boon", "\u0130yile\u015fmeler +%35, can k\u00fcresi \u015fans\u0131 +%40", "Healing +35%, health orb chance +40%"),
                new StringTable.Translation("hud.card.pilgrims_flask.curse", "T\u00fcm hasar -%10", "All damage -10%"),
                new StringTable.Translation("hud.card.pilgrims_flask.flavor", "Her yudum can verir, her dua eli yava\u015flat\u0131r.", "Every sip mends the flesh, every prayer slows the hand."),
                new StringTable.Translation("hud.card.gilded_vein.name", "Yald\u0131zl\u0131 Damar", "Gilded Vein"),
                new StringTable.Translation("hud.card.gilded_vein.boon", "Fazla can s\u0131n\u0131r\u0131 +65; fazla can varken al\u0131nan hasar -%25", "Overheal cap +65; while overhealed, damage taken -25%"),
                new StringTable.Translation("hud.card.gilded_vein.curse", "Maksimum can -%18", "Max health -18%"),
                new StringTable.Translation("hud.card.gilded_vein.flavor", "Alt\u0131n damarlar\u0131 korur ama kalbi daralt\u0131r.", "Gold shields the veins, yet narrows the heart."),
                new StringTable.Translation("hud.card.executioners_oath.name", "Cellat Yemini", "Executioner's Oath"),
                new StringTable.Translation("hud.card.executioners_oath.boon", "B\u0131\u00e7ak hasar\u0131 +%60, \u0130rade dolumu -%18", "Blade damage +60%, Will recharge -18%"),
                new StringTable.Translation("hud.card.executioners_oath.curse", "T\u00fcm hasar -%18", "All damage -18%"),
                new StringTable.Translation("hud.card.executioners_oath.flavor", "Yemin yaln\u0131zca yak\u0131ndan vurana sad\u0131kt\u0131r.", "The oath keeps faith only with those who strike up close."),
                new StringTable.Translation("hud.card.bell_tower.name", "\u00c7an Kulesi", "Bell Tower"),
                new StringTable.Translation("hud.card.bell_tower.boon", "At\u0131\u015f h\u0131z\u0131 +%38, al\u0131nan hasar -%14", "Fire rate +38%, damage taken -14%"),
                new StringTable.Translation("hud.card.bell_tower.curse", "\u0130rade dolumu +%22", "Will recharge +22%"),
                new StringTable.Translation("hud.card.bell_tower.flavor", "Tun\u00e7 \u00e7an\u0131n alt\u0131nda duran e\u011filmez ama k\u0131p\u0131rdayamaz.", "Who stands beneath the bronze bell never bends, yet barely moves."),
                new StringTable.Translation("hud.card.judges_scale.name", "Yarg\u0131\u00e7 Terazisi", "Judge's Scale"),
                new StringTable.Translation("hud.card.judges_scale.boon", "T\u00fcm hasar +%50", "All damage +50%"),
                new StringTable.Translation("hud.card.judges_scale.curse", "Al\u0131nan hasar +%32", "Damage taken +32%"),
                new StringTable.Translation("hud.card.judges_scale.flavor", "Terazi iki kefeyi de kanla tartar.", "The scale weighs both pans in blood."),
                new StringTable.Translation("hud.card.hollow_saint.name", "Oyuk Aziz", "Hollow Saint"),
                new StringTable.Translation("hud.card.hollow_saint.boon", "+1 Maks. \u0130rade, \u0130rade dolumu -%25, h\u0131z +%20", "+1 Max Will, Will recharge -25%, speed +20%"),
                new StringTable.Translation("hud.card.hollow_saint.curse", "Maksimum can -%20, iyile\u015fmeler -%20", "Max health -20%, healing -20%"),
                new StringTable.Translation("hud.card.hollow_saint.flavor", "Kemiklerinden bo\u015falan her gram r\u00fczg\u00e2ra d\u00f6n\u00fc\u015f\u00fcr.", "Every ounce hollowed from the bone turns to wind."),
                new StringTable.Translation("hud.card.red_hour.name", "K\u0131z\u0131l Saat", "Red Hour"),
                new StringTable.Translation("hud.card.red_hour.boon", "At\u0131\u015f h\u0131z\u0131 +%32, b\u0131\u00e7ak hasar\u0131 +%40, h\u0131z +%12", "Fire rate +32%, blade damage +40%, speed +12%"),
                new StringTable.Translation("hud.card.red_hour.curse", "\u0130yile\u015fmeler -%22, can k\u00fcresi \u015fans\u0131 -%50", "Healing -22%, health orb chance -50%"),
                new StringTable.Translation("hud.card.red_hour.flavor", "K\u0131z\u0131l saatte merhamet kurur, yaln\u0131zca k\u0131y\u0131m kal\u0131r.", "In the red hour mercy dries up, leaving only slaughter."),
                new StringTable.Translation("hud.card.serrated_edge.name", "T\u0131rt\u0131kl\u0131 A\u011f\u0131z", "Serrated Edge"),
                new StringTable.Translation("hud.card.serrated_edge.boon", "B\u0131\u00e7ak hasar\u0131 +%30", "Blade damage +30%"),
                new StringTable.Translation("hud.card.serrated_edge.curse", "Toplanan cephane -%20", "Ammo pickups -20%"),
                new StringTable.Translation("hud.card.serrated_edge.flavor", "T\u0131rt\u0131kl\u0131 \u00e7elik eti tutar, keseyi delik b\u0131rak\u0131r.", "Jagged steel bites deep, yet tears your pouches."),
                new StringTable.Translation("hud.card.butchers_apron.name", "Kasap \u00d6nl\u00fc\u011f\u00fc", "Butcher's Apron"),
                new StringTable.Translation("hud.card.butchers_apron.boon", "Kan Hasad\u0131 +%35, maksimum can +10", "Blood Harvest +35%, max health +10"),
                new StringTable.Translation("hud.card.butchers_apron.curse", "Hareket h\u0131z\u0131 -%6", "Move speed -6%"),
                new StringTable.Translation("hud.card.butchers_apron.flavor", "Kanla a\u011f\u0131rla\u015fm\u0131\u015f deri seni ya\u015fat\u0131r ama yava\u015flat\u0131r.", "Blood-soaked leather keeps you standing, though heavy."),
                new StringTable.Translation("hud.card.rusty_cleaver.name", "Pasl\u0131 Sat\u0131r", "Rusty Cleaver"),
                new StringTable.Translation("hud.card.rusty_cleaver.boon", "B\u0131\u00e7ak hasar\u0131 +%25, can k\u00fcresi \u015fans\u0131 +%20", "Blade damage +25%, health orb chance +20%"),
                new StringTable.Translation("hud.card.rusty_cleaver.curse", "At\u0131\u015f h\u0131z\u0131 -%15", "Fire rate -15%"),
                new StringTable.Translation("hud.card.rusty_cleaver.flavor", "Pasl\u0131 demir mermiden \u00f6nce konu\u015fur.", "Rusted iron speaks before gunpowder can."),
                new StringTable.Translation("hud.card.crimson_lunge.name", "K\u0131z\u0131l Hamle", "Crimson Lunge"),
                new StringTable.Translation("hud.card.crimson_lunge.boon", "B\u0131\u00e7ak hasar\u0131 +%35, h\u0131z +%12", "Blade damage +35%, speed +12%"),
                new StringTable.Translation("hud.card.crimson_lunge.curse", "Al\u0131nan hasar +%15", "Damage taken +15%"),
                new StringTable.Translation("hud.card.crimson_lunge.flavor", "\u00d6ne at\u0131lan kalkan\u0131n\u0131 geride b\u0131rak\u0131r.", "He who lunges forward leaves his guard behind."),
                new StringTable.Translation("hud.card.cracked_buckler.name", "\u00c7atlak Kalkan", "Cracked Buckler"),
                new StringTable.Translation("hud.card.cracked_buckler.boon", "Al\u0131nan hasar -%14, fazla can s\u0131n\u0131r\u0131 +20", "Damage taken -14%, overheal cap +20"),
                new StringTable.Translation("hud.card.cracked_buckler.curse", "Hareket h\u0131z\u0131 -%8", "Move speed -8%"),
                new StringTable.Translation("hud.card.cracked_buckler.flavor", "\u00c7atlam\u0131\u015f olsa da demir yine darbe emer.", "Even cracked, iron still drinks the blow."),
                new StringTable.Translation("hud.card.penitent_vow.name", "T\u00f6vbekar Yemini", "Penitent's Vow"),
                new StringTable.Translation("hud.card.penitent_vow.boon", "T\u00fcm hasar +%18, al\u0131nan hasar -%8", "All damage +18%, damage taken -8%"),
                new StringTable.Translation("hud.card.penitent_vow.curse", "Maksimum can -%15", "Max health -15%"),
                new StringTable.Translation("hud.card.penitent_vow.flavor", "Kefaret bedeni k\u00fc\u00e7\u00fclt\u00fcr, iradeyi biler.", "Penance whittles the flesh and sharpens the will."),
                new StringTable.Translation("hud.card.quickdraw_spurs.name", "Seri Mahmuz", "Quickdraw Spurs"),
                new StringTable.Translation("hud.card.quickdraw_spurs.boon", "Hareket h\u0131z\u0131 +%12, at\u0131\u015f h\u0131z\u0131 +%15", "Move speed +12%, fire rate +15%"),
                new StringTable.Translation("hud.card.quickdraw_spurs.curse", "Maksimum can -%12", "Max health -12%"),
                new StringTable.Translation("hud.card.quickdraw_spurs.flavor", "\u0130lk \u00e7eken ya\u015far, \u0131skalayan d\u00fc\u015fer.", "First to draw lives; first to miss falls."),
                new StringTable.Translation("hud.card.gale_quiver.name", "F\u0131rt\u0131na Sada\u011f\u0131", "Gale Quiver"),
                new StringTable.Translation("hud.card.gale_quiver.boon", "At\u0131\u015f h\u0131z\u0131 +%28, toplanan cephane +%35", "Fire rate +28%, ammo pickups +35%"),
                new StringTable.Translation("hud.card.gale_quiver.curse", "Al\u0131nan hasar +%18", "Damage taken +18%"),
                new StringTable.Translation("hud.card.gale_quiver.flavor", "R\u00fczgar mermiyi ta\u015f\u0131r ama z\u0131rh\u0131 a\u00e7ar.", "The gale carries your bolts, yet leaves armor thin."),
                new StringTable.Translation("hud.card.mercury_step.name", "C\u0131va Ad\u0131m", "Mercury Step"),
                new StringTable.Translation("hud.card.mercury_step.boon", "+1 Maks. \u0130rade, h\u0131z +%15", "+1 Max Will, speed +15%"),
                new StringTable.Translation("hud.card.mercury_step.curse", "T\u00fcm iyile\u015fmeler -%25", "All healing -25%"),
                new StringTable.Translation("hud.card.mercury_step.flavor", "C\u0131va gibi kayan bedene merhem tutunmaz.", "No salve clings to flesh swift as quicksilver."),
                new StringTable.Translation("hud.card.ashen_chalice.name", "K\u00fcl Kadehi", "Ashen Chalice"),
                new StringTable.Translation("hud.card.ashen_chalice.boon", "Fazla can s\u0131n\u0131r\u0131 +30, iyile\u015fmeler +%20", "Overheal cap +30, healing +20%"),
                new StringTable.Translation("hud.card.ashen_chalice.curse", "Al\u0131nan hasar +%12", "Damage taken +12%"),
                new StringTable.Translation("hud.card.ashen_chalice.flavor", "K\u00fclle kar\u0131\u015fan kan ta\u015far ama deriyi inceltir.", "Ash-mixed blood brims high, yet softens the skin."),
                new StringTable.Translation("hud.card.thin_skin.name", "\u0130nce Deri", "Thin Skin"),
                new StringTable.Translation("hud.card.thin_skin.boon", "T\u00fcm hasar +%22, at\u0131\u015f h\u0131z\u0131 +%12", "All damage +22%, fire rate +12%"),
                new StringTable.Translation("hud.card.thin_skin.curse", "Al\u0131nan hasar +%22", "Damage taken +22%"),
                new StringTable.Translation("hud.card.thin_skin.flavor", "Derin inceldik\u00e7e \u00f6fken d\u0131\u015far\u0131 ta\u015far.", "The thinner the skin, the fiercer the fury inside."),
                new StringTable.Translation("hud.card.martyrs_coin.name", "\u015eehit Sikkesi", "Martyr's Coin"),
                new StringTable.Translation("hud.card.martyrs_coin.boon", "Can yar\u0131n\u0131n alt\u0131ndayken hasar +%30; k\u00fcre \u015fans\u0131 +%30", "Below half health: damage +30%; orb chance +30%"),
                new StringTable.Translation("hud.card.martyrs_coin.curse", "Fazla can s\u0131n\u0131r\u0131 -20", "Overheal cap -20"),
                new StringTable.Translation("hud.card.martyrs_coin.flavor", "Sikke yaln\u0131zca kan d\u00f6k\u00fcl\u00fcnce de\u011fer kazan\u0131r.", "The coin gains worth only once blood is spilled."),
                new StringTable.Translation("hud.card.sanguine_pact.name", "Kanl\u0131 Anla\u015fma", "Sanguine Pact"),
                new StringTable.Translation("hud.card.sanguine_pact.boon", "T\u00fcm hasar +%30, Kan Hasad\u0131 +%40", "All damage +30%, Blood Harvest +40%"),
                new StringTable.Translation("hud.card.sanguine_pact.curse", "Maksimum can -%22", "Max health -22%"),
                new StringTable.Translation("hud.card.sanguine_pact.flavor", "Anla\u015fma damar\u0131n\u0131 k\u0131salt\u0131r, hasad\u0131 b\u00fcy\u00fct\u00fcr.", "The pact shortens your veins to swell the harvest."),
                new StringTable.Translation("hud.card.soul_furnace.name", "Ruh Oca\u011f\u0131", "Soul Furnace"),
                new StringTable.Translation("hud.card.soul_furnace.boon", "Fazla can s\u0131n\u0131r\u0131 +80; fazla can varken hasar +%35", "Overheal cap +80; while overhealed, damage +35%"),
                new StringTable.Translation("hud.card.soul_furnace.curse", "Can yar\u0131n\u0131n alt\u0131ndayken al\u0131nan hasar +%25", "Below half health: damage taken +25%"),
                new StringTable.Translation("hud.card.soul_furnace.flavor", "Ocak ta\u015farken g\u00fcrler, s\u00f6n\u00fcnce \u00e7\u00f6ker.", "The furnace roars when brimming, and crumbles when cold."),
                new StringTable.Translation("hud.card.undying_ember.name", "\u00d6lmez Kor", "Undying Ember"),
                new StringTable.Translation("hud.card.undying_ember.boon", "Can yar\u0131n\u0131n alt\u0131ndayken hasar +%55, al\u0131nan hasar -%20", "Below half health: damage +55%, damage taken -20%"),
                new StringTable.Translation("hud.card.undying_ember.curse", "Maksimum can -%25", "Max health -25%"),
                new StringTable.Translation("hud.card.undying_ember.flavor", "Son k\u0131v\u0131lc\u0131m s\u00f6nmez, yaln\u0131zca k\u00fcl\u00fc yakar.", "The final spark refuses to die, burning only ash."),
                new StringTable.Translation("hud.card.verdict_echo.name", "H\u00fck\u00fcm Yank\u0131s\u0131", "Verdict's Echo"),
                new StringTable.Translation("hud.card.verdict_echo.boon", "Ba\u015far\u0131l\u0131 parry 5 m \u015fok dalgas\u0131 patlat\u0131r (45 hasar + stun)", "Successful parry triggers a 5m shockwave (45 dmg + stun)"),
                new StringTable.Translation("hud.card.verdict_echo.curse", "Parry \u0131ska toparlanmas\u0131 +0.15 sn", "Parry whiff recovery +0.15s"),
                new StringTable.Translation("hud.card.verdict_echo.flavor", "Yank\u0131lanan h\u00fck\u00fcm tek bir kurbana raz\u0131 olmaz.", "An echoing verdict never settles for a single victim."),
                new StringTable.Translation("hud.card.broken_seal.name", "K\u0131r\u0131k M\u00fch\u00fcr", "Broken Seal"),
                new StringTable.Translation("hud.card.broken_seal.boon", "Yar\u0131kl\u0131 d\u00fc\u015fman silahla \u00f6l\u00fcnce patlar (60 hasar + Yar\u0131k bula\u015ft\u0131r\u0131r)", "Sundered enemy explodes on gun kill (60 dmg + spreads Sunder)"),
                new StringTable.Translation("hud.card.broken_seal.curse", "Yar\u0131k i\u015fareti s\u00fcresi 2.5 sn'ye d\u00fc\u015fer", "Sunder mark duration reduced to 2.5s"),
                new StringTable.Translation("hud.card.broken_seal.flavor", "\u00c7atlayan her m\u00fch\u00fcr Araf'\u0131n \u00f6fkesini serbest b\u0131rak\u0131r.", "Every cracked seal unleashes Purgatory's wrath."),
                new StringTable.Translation("hud.card.ash_wake.name", "K\u00fcl G\u00f6\u00e7\u00fc", "Ash Wake"),
                new StringTable.Translation("hud.card.ash_wake.boon", "At\u0131lma arkas\u0131nda 0.6 sn sonra patlayan kor b\u0131rak\u0131r (55 hasar)", "Dashing leaves a delayed ember blast behind (55 dmg)"),
                new StringTable.Translation("hud.card.ash_wake.curse", "At\u0131lma s\u00fcresi -0.04 sn k\u0131sal\u0131r", "Dash duration -0.04s"),
                new StringTable.Translation("hud.card.ash_wake.flavor", "Bast\u0131\u011f\u0131n yerde yaln\u0131zca s\u0131cak k\u00fcl kal\u0131r.", "Only burning ash remains where you stepped."),
                new StringTable.Translation("hud.card.blood_tempest.name", "Kan F\u0131rt\u0131nas\u0131", "Blood Tempest"),
                new StringTable.Translation("hud.card.blood_tempest.boon", "Meteor Slam isabet ba\u015f\u0131na +12 fazla can ve +2 fi\u015fek verir", "Meteor Slam grants +12 overheal and +2 shells per hit"),
                new StringTable.Translation("hud.card.blood_tempest.curse", "Normal cephane d\u00fc\u015f\u00fc\u015f \u015fans\u0131 yar\u0131lan\u0131r", "Normal ammo drop chance halved"),
                new StringTable.Translation("hud.card.blood_tempest.flavor", "F\u0131rt\u0131na durdu\u011funda kan da so\u011fur.", "When the tempest dies down, the blood runs cold."),
                new StringTable.Translation("hud.card.brief_ember.name", "K\u0131sa \u00d6m\u00fcrl\u00fc Kor", "Brief Ember"),
                new StringTable.Translation("hud.card.brief_ember.boon", "Silah de\u011fi\u015ftirdikten sonraki 1.5 sn boyunca +%40 hasar", "+40% damage for 1.5s after switching weapons"),
                new StringTable.Translation("hud.card.brief_ember.curse", "Ayn\u0131 silah\u0131 3 sn'den uzun tutunca -%15 hasar", "-15% damage after holding the same weapon for 3s"),
                new StringTable.Translation("hud.card.brief_ember.flavor", "K\u0131v\u0131lc\u0131m bir an parlar, ama tam kalpten vurur.", "The spark flares for an instant, striking straight at the heart."),
                new StringTable.Translation("hud.card.death_sentence.name", "\u00d6l\u00fcm Cezas\u0131", "Death Sentence"),
                new StringTable.Translation("hud.card.death_sentence.boon", "Yans\u0131t\u0131lan mermi \u00f6ld\u00fcrmesi t\u00fcm \u0130rade ve k\u0131l\u0131\u00e7 at\u0131lmas\u0131n\u0131 s\u0131f\u0131rlar", "Reflected projectile kill restores all Will and resets blade lunge"),
                new StringTable.Translation("hud.card.death_sentence.curse", "Maksimum can -%15", "Max health -15%"),
                new StringTable.Translation("hud.card.death_sentence.flavor", "Ferman yaz\u0131ld\u0131ysa aff\u0131 yoktur.", "Once the sentence is penned, no pardon follows."),
                new StringTable.Translation("boss.judge.name", "YARGI\u00C7", "THE JUDGE"),
                new StringTable.Translation("hud.health.label", "CAN", "HEALTH"),
                new StringTable.Translation("hud.dash.label", "ATILMA", "DASH"),
                new StringTable.Translation("hud.parry.label", "HÜKÜM", "PARRY"),
                new StringTable.Translation("hud.parry.ready", "HAZIR", "READY"),
                new StringTable.Translation("hud.parry.active", "AKTİF", "ACTIVE"),
                new StringTable.Translation("hud.parry.cooldown", "BEKLE", "WAIT"),
                new StringTable.Translation("hud.parry.success", "PARRY!", "PARRIED"),
                new StringTable.Translation("hud.hook.label", "KANCA", "HOOK"),
                new StringTable.Translation("hud.hook.ready", "HAZIR", "READY"),
                new StringTable.Translation("hud.hook.cooldown", "BEKLE", "WAIT"),
                new StringTable.Translation("hud.ammo.empty", "BOŞ", "EMPTY"),
                new StringTable.Translation("hud.weapon.melee", "YAKIN", "MELEE"),
                new StringTable.Translation("hud.ammo.bolts", "OK", "BOLTS"),
                new StringTable.Translation("hud.ammo.shells", "SAÇMA", "SHELLS"),
                new StringTable.Translation("hud.wave.counter", "DALGA {0}/{1}", "WAVE {0}/{1}"),
                new StringTable.Translation("hud.wave.remaining", "KALAN {0}", "LEFT {0}"),
                new StringTable.Translation("hud.wave.label", "DALGA", "WAVE"),
                new StringTable.Translation("hud.wave.remainingLabel", "KALAN", "LEFT"),
                new StringTable.Translation("hud.araf.sealsLabel", "MÜHÜR", "SEALS"),
                new StringTable.Translation("hud.araf.ready", "ARAF: HAZIR", "PURGATORY: READY"),
                new StringTable.Translation("hud.araf.used", "ARAF: KULLANILDI", "PURGATORY: USED"),
                new StringTable.Translation("hud.araf.warning", "ARAF'TASIN — 3 MÜHRÜ TOPLA", "IN PURGATORY — TAKE 3 SEALS"),
                new StringTable.Translation("hud.araf.seals", "MÜHÜR {0}/{1}", "SEALS {0}/{1}"),
                new StringTable.Translation("hud.araf.portalOpen", "PORTAL AÇIK", "PORTAL OPEN"),
                new StringTable.Translation("hud.banner.arenaSealed", "ARENA MÜHÜRLENDİ", "ARENA SEALED"),
                new StringTable.Translation("hud.banner.wave", "DALGA {0}", "WAVE {0}"),
                new StringTable.Translation("hud.banner.waveCleared", "DALGA {0} TEMİZLENDİ", "WAVE {0} CLEARED"),
                new StringTable.Translation("hud.banner.arenaCleared", "ARENA TEMİZLENDİ", "ARENA CLEARED"),
                new StringTable.Translation("hud.truedeath.title", "GERÇEK ÖLÜM", "TRUE DEATH"),
                new StringTable.Translation("hud.truedeath.restart", "TEKRAR DENE", "TRY AGAIN"),
                new StringTable.Translation("hud.truedeath.shards", "RUH CEVHER\u0130: +{0}  (TOPLAM: {1})", "SOUL SHARDS: +{0}  (TOTAL: {1})"),
                new StringTable.Translation("hud.truedeath.altar", "KEFARET SUNA\u011eI", "PENANCE ALTAR"),
                new StringTable.Translation("meta.altar.title", "KEFARET SUNA\u011eI", "PENANCE ALTAR"),
                new StringTable.Translation("meta.shards.balance", "RUH CEVHER\u0130: {0}", "SOUL SHARDS: {0}"),
                new StringTable.Translation("meta.level_format", "{0}  Lv {1}/{2}", "{0}  Lv {1}/{2}"),
                new StringTable.Translation("meta.cost_format", "Y\u00dcKSELT ({0})", "UPGRADE ({0})"),
                new StringTable.Translation("meta.maxed", "MAKS", "MAX"),
                new StringTable.Translation("meta.back", "GER\u0130", "BACK"),
                new StringTable.Translation("meta.upgrade.fate_dice.name", "Kader Zar\u0131", "Fate's Dice"),
                new StringTable.Translation("meta.upgrade.fate_dice.lv1", "Her ko\u015fuda +1 kart yenileme hakk\u0131", "+1 card reroll per run"),
                new StringTable.Translation("meta.upgrade.fate_dice.lv2", "Suna\u011f\u0131n sundu\u011fu kart se\u00e7imi 3'e \u00e7\u0131kar", "Card altars offer 3 choices"),
                new StringTable.Translation("meta.upgrade.fate_dice.lv3", "Her ko\u015fuda toplam 2 kart yenileme hakk\u0131", "Total 2 card rerolls per run"),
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
                new StringTable.Translation("hud.bounty.toast.title", "G\u00d6REV TAMAMLANDI!", "BOUNTY COMPLETE!"),
                new StringTable.Translation("hud.bounty.toast.detail", "{0}  (+{1} RUH CEVHER\u0130)", "{0}  (+{1} SOUL SHARDS)"),
                new StringTable.Translation("hud.buff.ember.hot", "KOR +%40", "EMBER +40%"),
                new StringTable.Translation("hud.buff.ember.cold", "SO\u011eUDU -%15", "COLD -15%"),
                new StringTable.Translation("hud.shrine.purify.prompt", "[E] ARINDIRMA SUNA\u011eI", "[E] PURIFICATION SHRINE"),
                new StringTable.Translation("shrine.purify.title", "ARINDIRMA SUNA\u011eI", "PURIFICATION SHRINE"),
                new StringTable.Translation("shrine.purify.subtitle", "B\u0130R KART SE\u00c7 VE KADER\u0130N\u0130 DE\u011e\u0130\u015eT\u0130R (TEK KULLANIM)", "SELECT A CARD TO ALTER ITS FATE (ONE USE)"),
                new StringTable.Translation("shrine.purify.action.purify", "LANET\u0130 ARINDIR", "PURIFY CURSE"),
                new StringTable.Translation("shrine.purify.action.empower", "L\u00dcTFU Y\u00dcCELT (+%50)", "EMPOWER BOON (+50%)"),
                new StringTable.Translation("shrine.purify.action.sacrifice", "FEDA ET (+50 CAN / +25 CEVHER)", "SACRIFICE (+50 HP / +25 SHARDS)"),
                new StringTable.Translation("shrine.purify.action.cancel", "VAZGE\u00c7", "CANCEL"),
                new StringTable.Translation("shrine.purify.tag.purified", "ARINDIRILDI", "PURIFIED"),
                new StringTable.Translation("shrine.purify.tag.empowered", "Y\u00dcCELT\u0130LD\u0130", "EMPOWERED"),
                new StringTable.Translation("shrine.purify.tag.cursed", "LANETL\u0130", "CURSED"),
                new StringTable.Translation("hud.stats.title", "KO\u015eU STATLARI", "RUN STATS"),
                new StringTable.Translation("hud.stats.sets_title", "ARKET\u0130P SETLER\u0130", "ARCHETYPE SETS"),
                new StringTable.Translation("hud.stats.max_health", "MAKS. CAN", "MAX HEALTH"),
                new StringTable.Translation("hud.stats.overheal", "FAZLA CAN", "OVERHEAL"),
                new StringTable.Translation("hud.stats.max_will", "MAKS. \u0130RADE", "MAX WILL"),
                new StringTable.Translation("hud.stats.damage", "GENEL HASAR", "DAMAGE"),
                new StringTable.Translation("hud.stats.melee", "BI\u00c7AK HASARI", "MELEE"),
                new StringTable.Translation("hud.stats.fire_rate", "ATI\u015e HIZI", "FIRE RATE"),
                new StringTable.Translation("hud.stats.move_speed", "HAREKET HIZI", "SPEED"),
                new StringTable.Translation("hud.stats.will_recharge", "\u0130RADE DOLUMU", "WILL RECHARGE"),
                new StringTable.Translation("hud.stats.damage_taken", "ALINAN HASAR", "DMG TAKEN"),
                new StringTable.Translation("hud.stats.healing", "\u0130Y\u0130LE\u015eME", "HEALING"),
                new StringTable.Translation("hud.stats.ammo_drop", "CEPHANE", "AMMO DROP"),
                new StringTable.Translation("hud.stats.orb_drop", "CAN K\u00dcRES\u0130", "ORB DROP"),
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
                new StringTable.Translation("meta.rune.shotgun_recoil_boost.desc", "Havada geri tepme itkisi +%65 artar; sa\u00e7ma da\u011f\u0131l\u0131m\u0131 +%15", "Airborne recoil impulse +65%; pellet spread +15%"),
                new StringTable.Translation("hud.weapon.RepeaterArbalest", "ARBALET", "ARBALEST"),
                new StringTable.Translation("hud.weapon.ExecutionerBlade", "CELLAT KILICI", "EXECUTIONER"),
                new StringTable.Translation("hud.weapon.GothicShotgun", "GOTİK POMPALI", "GOTHIC SHOTGUN"),
                new StringTable.Translation("hud.symbol.slash", "/", "/"),
                new StringTable.Translation("hud.symbol.plus", "+", "+"),
                new StringTable.Translation("hud.symbol.warning", "!", "!"),
                new StringTable.Translation("hud.symbol.slotOpen", "[", "["),
                new StringTable.Translation("hud.symbol.slotClose", "]", "]"),
                new StringTable.Translation("hud.dash.counter", "\u0130RADE {0}/{1}", "WILL {0}/{1}"),
                new StringTable.Translation("popup.critical", "CRIT!", "CRIT!"),
                new StringTable.Translation("popup.reflected", "PARRY", "PARRY"),
                new StringTable.Translation("popup.health", "HP", "HP"),
                new StringTable.Translation("popup.bolts", "OK", "BOLTS"),
                new StringTable.Translation("popup.shells", "SAÇMA", "SHELLS"),
                new StringTable.Translation("transition.araf.enter", "ARAF", "PURGATORY"),
                new StringTable.Translation("transition.araf.escape", "KAÇIŞ", "ESCAPE"),
                new StringTable.Translation("hud.floor_summary.title", "KAT TEMİZLENDİ", "FLOOR CLEARED"),
                new StringTable.Translation("hud.floor_summary.continue", "DEVAM", "CONTINUE"),
                new StringTable.Translation("hud.floor_summary.main_menu", "ANA MENÜ", "MAIN MENU"),
                new StringTable.Translation("hud.floor_summary.floor", "Kat", "Floor"),
                new StringTable.Translation("hud.floor_summary.total_time", "Toplam süre", "Total time"),
                new StringTable.Translation("hud.floor_summary.araf_time", "Araf'ta geçen süre", "Time in Purgatory"),
                new StringTable.Translation("hud.floor_summary.total_kills", "Öldürülen düşman", "Enemies killed"),
                new StringTable.Translation("hud.floor_summary.kills_split", "Kule / Araf öldürme", "Tower / Purgatory kills"),
                new StringTable.Translation("hud.floor_summary.crit_kills", "Kritik öldürme", "Critical kills"),
                new StringTable.Translation("hud.floor_summary.damage_taken", "Alınan hasar", "Damage taken"),
                new StringTable.Translation("hud.floor_summary.araf_charge", "Araf hakkı", "Purgatory charge"),
                new StringTable.Translation("hud.floor_summary.araf_used", "Kullanıldı", "Used"),
                new StringTable.Translation("hud.floor_summary.araf_ready", "Hazır", "Ready"),
                new StringTable.Translation("hud.floor_summary.cards", "Alınan kartlar", "Cards acquired"),
                new StringTable.Translation("hud.floor_summary.cards_none", "\u2014", "\u2014"),
                new StringTable.Translation("hud.altar.prompt", "[E] KEFARET SUNA\u011eI", "[E] PENANCE ALTAR"),
                new StringTable.Translation("hud.relic.bell_of_penance.name", "KEFARET \u00c7ANI", "BELL OF PENANCE"),
                new StringTable.Translation("hud.relic.bell_of_penance.desc", "Yak\u0131ndaki d\u00fc\u015fmanlar\u0131 sersemletir ve gard k\u0131rar", "Stuns nearby foes and shatters guards"),
                new StringTable.Translation("hud.relic.blood_chalice.name", "KAN KADEH\u0130", "BLOOD CHALICE"),
                new StringTable.Translation("hud.relic.blood_chalice.desc", "Can/fazla can yakar, 4 sn s\u0131n\u0131rs\u0131z \u0130rade verir", "Burns health/overheal for 4s infinite Will"),
                new StringTable.Translation("hud.relic.cinder_flask.name", "KOR \u015e\u0130\u015eES\u0130", "CINDER FLASK"),
                new StringTable.Translation("hud.relic.cinder_flask.desc", "Vurulunca s\u00fcper patlayan kor \u00e7ekirde\u011fi atar", "Hurls an ember core you can shoot to super-detonate"),
                new StringTable.Translation("hud.relic.purgatory_mirror.name", "ARAF AYNASI", "PURGATORY MIRROR"),
                new StringTable.Translation("hud.relic.purgatory_mirror.desc", "\u0130lk darbeyi 3x yans\u0131t\u0131r ve +1 \u0130rade verir", "Reflects the next hit for 3x damage and +1 Will"),
                new StringTable.Translation("hud.relic.bone_magnet.name", "KEM\u0130K MIKNATISI", "BONE MAGNET"),
                new StringTable.Translation("hud.relic.bone_magnet.desc", "T\u00fcm k\u00fcre ve cephaneyi \u00e7eker, +35 fazla can verir", "Vacuums all orbs & ammo and grants +35 overheal"),
                new StringTable.Translation("hud.relic.ready", "[F] HAZIR", "[F] READY"),
                new StringTable.Translation("hud.relic.key_label", "ANAHTAR", "KEYS"),
                new StringTable.Translation("hud.prompt.relic_take", "[E] YAD\u0130G\u00c2RI AL: {0}", "[E] TAKE RELIC: {0}"),
                new StringTable.Translation("hud.prompt.relic_swap", "[E] TAKAS ET: {0}", "[E] SWAP RELIC: {0}"),
                new StringTable.Translation("hud.prompt.locked_open", "[E] K\u0130L\u0130TL\u0130 KASAYI A\u00c7 (1 ANAHTAR)", "[E] OPEN LOCKED VAULT (1 KEY)"),
                new StringTable.Translation("hud.prompt.locked_need_key", "K\u0130L\u0130TL\u0130 KASA \u2014 KEM\u0130K ANAHTAR GEREKL\u0130", "LOCKED VAULT \u2014 BONE KEY REQUIRED"),
                new StringTable.Translation("hud.prompt.cursed_open", "[E] LANETL\u0130 SANDI\u011eI A\u00c7 (PUSU R\u0130SK\u0130!)", "[E] OPEN CURSED CHEST (AMBUSH RISK!)")
            };
            if (strings.UpsertEntries(defaults)) EditorUtility.SetDirty(strings);
            ApplyEnglishCopyV1();
            ApplyTurkishCopyV2();
            ApplyCounterVerdictCopy();
            ApplyCardBalanceV2Copy();
            ApplyWillEnergyCopy();
            strings.ValidateEntries();
            for (int i = 0; i < defaults.Length; i++)
            {
                string key = defaults[i].Key;
                string tr = strings.Get(key, LanguageSetting.Turkish), en = strings.Get(key, LanguageSetting.English);
                if (tr.Length > 200 || en.Length > 200)
                    throw new InvalidOperationException("HUD text exceeds fixed capacity: " + key);
                // Formatting outside gameplay catches malformed or mismatched authored placeholders.
                string.Format(System.Globalization.CultureInfo.InvariantCulture, tr, "999", "999", "999");
                string.Format(System.Globalization.CultureInfo.InvariantCulture, en, "999", "999", "999");
                if (PlaceholderSignature(tr) != PlaceholderSignature(en) ||
                    PlaceholderSignature(tr) != PlaceholderSignature(defaults[i].Turkish))
                    throw new InvalidOperationException("HUD placeholder mismatch: " + key);
            }
        }

        // P3 copy revision v1: migrate only the original oversized English weapon name.
        // Other authored cells (including a custom replacement for this name) remain untouched.
        private static void ApplyEnglishCopyV1()
        {
            var serialized = new SerializedObject(strings);
            SerializedProperty entries = serialized.FindProperty("entries");
            for (int i = 0; i < entries.arraySize; i++)
            {
                SerializedProperty entry = entries.GetArrayElementAtIndex(i);
                if (entry.FindPropertyRelative("key").stringValue != "hud.weapon.ExecutionerBlade") continue;
                SerializedProperty english = entry.FindPropertyRelative("en");
                if (english.stringValue != "EXECUTIONER BLADE") return;
                english.stringValue = "EXECUTIONER";
                serialized.ApplyModifiedPropertiesWithoutUndo();
                strings.RebuildCache();
                EditorUtility.SetDirty(strings);
                return;
            }
        }

        // Retain the approved short success state; the ability label is migrated separately below.
        private static void ApplyTurkishCopyV2()
        {
            var serialized = new SerializedObject(strings);
            SerializedProperty entries = serialized.FindProperty("entries");
            bool changed = false;
            for (int i = 0; i < entries.arraySize; i++)
            {
                SerializedProperty entry = entries.GetArrayElementAtIndex(i);
                string key = entry.FindPropertyRelative("key").stringValue;
                SerializedProperty turkish = entry.FindPropertyRelative("value");
                // "SAVUŞTURULDU" overflowed the parry state cell.
                if (key == "hud.parry.success" && turkish.stringValue == "SAVUŞTURULDU") { turkish.stringValue = "PARRY!"; changed = true; }
            }
            if (!changed) return;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            strings.RebuildCache();
            EditorUtility.SetDirty(strings);
        }

        // Migrate existing StringTable assets from legacy Dash copy to unified Will (İRADE) copy.
        private static void ApplyWillEnergyCopy()
        {
            (string key, string tr, string en)[] updates =
            {
                ("hud.dash.counter", "\u0130RADE {0}/{1}", "WILL {0}/{1}"),
                ("meta.upgrade.wind_step.lv1", "\u0130rade dolumu -%12", "Will recharge -12%"),
                ("meta.upgrade.wind_step.lv2", "Parry +1 \u0130rade iade eder", "Parry restores +1 Will"),
                ("meta.upgrade.wind_step.lv3", "+1 Maks. \u0130rade (4 pip)", "+1 Max Will (4 pips)"),
                ("hud.card.bone_wings.boon", "\u0130rade dolumu -%18, h\u0131z +%10", "Will recharge -18%, speed +10%"),
                ("hud.card.executioners_oath.boon", "B\u0131\u00e7ak hasar\u0131 +%60, \u0130rade dolumu -%18", "Blade damage +60%, Will recharge -18%"),
                ("hud.card.bell_tower.curse", "\u0130rade dolumu +%22", "Will recharge +22%"),
                ("hud.card.mercury_step.boon", "+1 Maks. \u0130rade, h\u0131z +%15", "+1 Max Will, speed +15%"),
                ("hud.card.hollow_saint.boon", "+1 Maks. \u0130rade, \u0130rade dolumu -%25, h\u0131z +%20", "+1 Max Will, Will recharge -25%, speed +20%"),
                ("hud.card.death_sentence.boon", "Yans\u0131t\u0131lan mermi \u00f6ld\u00fcrmesi t\u00fcm \u0130rade ve k\u0131l\u0131\u00e7 at\u0131lmas\u0131n\u0131 s\u0131f\u0131rlar", "Reflected projectile kill restores all Will and resets blade lunge"),
                ("meta.card.death_sentence.desc", "Yans\u0131tma \u00f6ld\u00fcrmesi t\u00fcm \u0130rade ve k\u0131l\u0131\u00e7 at\u0131lmas\u0131n\u0131 s\u0131f\u0131rlar; maks can -%15", "Reflect kill restores all Will & blade lunge; max health -15%")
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

        // The ability identity changed. Replace both label translations even in an already populated table.
        // Keep the stable localization key so existing prefab bindings survive until the next rebuild.
        private static void ApplyCounterVerdictCopy()
        {
            var serialized = new SerializedObject(strings);
            SerializedProperty entries = serialized.FindProperty("entries");
            for (int i = 0; i < entries.arraySize; i++)
            {
                SerializedProperty entry = entries.GetArrayElementAtIndex(i);
                if (entry.FindPropertyRelative("key").stringValue != "hud.parry.label") continue;
                SerializedProperty turkish = entry.FindPropertyRelative("value");
                SerializedProperty english = entry.FindPropertyRelative("en");
                if (turkish.stringValue == "HÜKÜM" && english.stringValue == "PARRY") return;
                turkish.stringValue = "HÜKÜM";
                english.stringValue = "PARRY";
                serialized.ApplyModifiedPropertiesWithoutUndo();
                strings.RebuildCache();
                EditorUtility.SetDirty(strings);
                return;
            }
        }

        // Keep existing authored StringTable assets aligned with rebalanced 36-card numbers.
        private static void ApplyCardBalanceV2Copy()
        {
            (string key, string oldTr, string newTr, string oldEn, string newEn)[] migrations =
            {
                ("hud.card.brimming_chalice.boon", "Fazla can s\u0131n\u0131r\u0131 +40; fazla can varken at\u0131\u015f h\u0131z\u0131 +%28", "Fazla can s\u0131n\u0131r\u0131 +40; fazla can varken at\u0131\u015f h\u0131z\u0131 +%25", "Overheal cap +40; while overhealed, fire rate +28%", "Overheal cap +40; while overhealed, fire rate +25%"),
                ("hud.card.iron_hide.boon", "Al\u0131nan hasar -%18", "Al\u0131nan hasar -%20, maksimum can +10", "Damage taken -18%", "Damage taken -20%, max health +10"),
                ("hud.card.iron_hide.curse", "\u0130yile\u015fmeler -%20", "\u0130yile\u015fmeler -%22", "Healing -20%", "Healing -22%"),
                ("hud.card.pilgrims_flask.curse", "T\u00fcm hasar -%12", "T\u00fcm hasar -%10", "All damage -12%", "All damage -10%"),
                ("hud.card.executioners_oath.boon", "B\u0131\u00e7ak hasar\u0131 +%65, dash dolum s\u00fcresi -%18", "B\u0131\u00e7ak hasar\u0131 +%60, dash dolum s\u00fcresi -%18", "Blade damage +65%, dash recharge time -18%", "Blade damage +60%, dash recharge time -18%"),
                ("hud.card.executioners_oath.curse", "T\u00fcm hasar -%20", "T\u00fcm hasar -%18", "All damage -20%", "All damage -18%"),
                ("hud.card.bell_tower.boon", "At\u0131\u015f h\u0131z\u0131 +%40, al\u0131nan hasar -%12", "At\u0131\u015f h\u0131z\u0131 +%38, al\u0131nan hasar -%14", "Fire rate +40%, damage taken -12%", "Fire rate +38%, damage taken -14%"),
                ("hud.card.bell_tower.curse", "Dash dolum s\u00fcresi +%25", "Dash dolum s\u00fcresi +%22", "Dash recharge time +25%", "Dash recharge time +22%"),
                ("hud.card.judges_scale.curse", "Al\u0131nan hasar +%35", "Al\u0131nan hasar +%32", "Damage taken +35%", "Damage taken +32%"),
                ("hud.card.bone_wings.curse", "Al\u0131nan hasar +%15", "Al\u0131nan hasar +%14", "Damage taken +15%", "Damage taken +14%"),
                ("hud.card.glutton_barrel.boon", "At\u0131\u015f h\u0131z\u0131 +%32", "At\u0131\u015f h\u0131z\u0131 +%30", "Fire rate +32%", "Fire rate +30%"),
                ("hud.card.glutton_barrel.curse", "Toplanan cephane -%35", "Toplanan cephane -%30", "Ammo pickups -35%", "Ammo pickups -30%"),
                ("hud.card.carrion_crow.boon", "Toplanan cephane +%60, t\u00fcm hasar +%10", "Toplanan cephane +%55, t\u00fcm hasar +%10", "Ammo pickups +60%, all damage +10%", "Ammo pickups +55%, all damage +10%"),
                ("hud.card.carrion_crow.curse", "Can k\u00fcresi \u015fans\u0131 -%30", "Can k\u00fcresi \u015fans\u0131 -%25", "Health orb chance -30%", "Health orb chance -25%"),
                ("hud.card.hollow_saint.curse", "Maksimum can -%22, iyile\u015fmeler -%20", "Maksimum can -%20, iyile\u015fmeler -%20", "Max health -22%, healing -20%", "Max health -20%, healing -20%"),
                ("hud.card.blood_debt.curse", "Maksimum can -%20", "Maksimum can -%18", "Max health -20%", "Max health -18%"),
                ("hud.card.last_breath.curse", "T\u00fcm iyile\u015fmeler -%30", "T\u00fcm iyile\u015fmeler -%28", "All healing -30%", "All healing -28%"),
                ("hud.card.red_hour.boon", "At\u0131\u015f h\u0131z\u0131 +%35, b\u0131\u00e7ak hasar\u0131 +%40, h\u0131z +%12", "At\u0131\u015f h\u0131z\u0131 +%32, b\u0131\u00e7ak hasar\u0131 +%40, h\u0131z +%12", "Fire rate +35%, blade damage +40%, speed +12%", "Fire rate +32%, blade damage +40%, speed +12%"),
                ("hud.card.red_hour.curse", "\u0130yile\u015fmeler -%25, can k\u00fcresi \u015fans\u0131 -%50", "\u0130yile\u015fmeler -%22, can k\u00fcresi \u015fans\u0131 -%50", "Healing -25%, health orb chance -50%", "Healing -22%, health orb chance -50%")
            };
            var serialized = new SerializedObject(strings);
            SerializedProperty entries = serialized.FindProperty("entries");
            bool changed = false;
            for (int i = 0; i < entries.arraySize; i++)
            {
                SerializedProperty entry = entries.GetArrayElementAtIndex(i);
                string key = entry.FindPropertyRelative("key").stringValue;
                for (int m = 0; m < migrations.Length; m++)
                {
                    if (key != migrations[m].key) continue;
                    SerializedProperty turkish = entry.FindPropertyRelative("value");
                    SerializedProperty english = entry.FindPropertyRelative("en");
                    if (turkish.stringValue == migrations[m].oldTr) { turkish.stringValue = migrations[m].newTr; changed = true; }
                    if (english.stringValue == migrations[m].oldEn) { english.stringValue = migrations[m].newEn; changed = true; }
                    break;
                }
            }
            if (!changed) return;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            strings.RebuildCache();
            EditorUtility.SetDirty(strings);
        }

        private static string PlaceholderSignature(string text)
        {
            var tokens = new System.Collections.Generic.List<string>();
            foreach (System.Text.RegularExpressions.Match token in System.Text.RegularExpressions.Regex.Matches(text, @"\{[^{}]+\}"))
                tokens.Add(token.Value);
            tokens.Sort(StringComparer.Ordinal);
            return string.Join("|", tokens);
        }

        private static void EnsureLocalizationCatalog()
        {
            EnsureFolder("Assets/_Project/Resources/Localization");
            var catalog = Asset<LocalizationCatalog>("Assets/_Project/Resources/Localization/LocalizationCatalog.asset");
            var serialized = new SerializedObject(catalog);
            SerializedProperty reference = serialized.FindProperty("combatTable");
            if (reference.objectReferenceValue == strings) return;
            reference.objectReferenceValue = strings;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(catalog);
        }

        private static void ValidateGlyphs(MenuTheme menu)
        {
            var all = new StringBuilder("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyzÇçĞğİıÖöŞşÜü%/+!—'[]0123456789");
            var so = new SerializedObject(strings); SerializedProperty entries = so.FindProperty("entries");
            for (int i = 0; i < entries.arraySize; i++)
            {
                all.Append(entries.GetArrayElementAtIndex(i).FindPropertyRelative("value").stringValue);
                all.Append(entries.GetArrayElementAtIndex(i).FindPropertyRelative("en").stringValue);
            }
            string characters = all.ToString();
            if (menu.FallbackFont != null && menu.FallbackFont.atlasPopulationMode == AtlasPopulationMode.Dynamic)
            {
                int glyphCount = menu.FallbackFont.glyphTable.Count;
                menu.FallbackFont.TryAddCharacters(characters, out string missing);
                if (!string.IsNullOrEmpty(missing)) Debug.LogWarning("[CombatHudBuilder] Missing fallback glyphs: " + missing);
                if (menu.FallbackFont.glyphTable.Count != glyphCount) EditorUtility.SetDirty(menu.FallbackFont);
            }
            foreach (TMP_FontAsset font in new[] { menu.UiFont, menu.TitleFont })
                if (!font.HasCharacters(characters, out uint[] missing, true, true))
                    throw new InvalidOperationException("Shared HUD font lacks required characters; missing count: " + missing.Length);
            Font legacyFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            legacyFont.RequestCharactersInTexture(characters, 52, FontStyle.Normal);
            for (int i = 0; i < characters.Length; i++)
                if (!char.IsWhiteSpace(characters[i]) && !legacyFont.HasCharacter(characters[i]))
                    throw new InvalidOperationException("Transition/popup font lacks required character: " + characters[i]);
        }

        private static void BuildHud(GameObject root)
        {
            RectTransform canvasRect = Rect("Canvas", root.transform); Stretch(canvasRect);
            Canvas canvas = Component<Canvas>(canvasRect.gameObject); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100; canvas.pixelPerfect = true;
            var scaler = Component<UnityEngine.UI.CanvasScaler>(canvasRect.gameObject);
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 1f;
            Component<UnityEngine.UI.GraphicRaycaster>(canvasRect.gameObject);
            RectTransform hudRoot = Rect("HudRoot", canvasRect); Stretch(hudRoot);
            CanvasGroup gameplay = Component<CanvasGroup>(hudRoot.gameObject); gameplay.alpha = 1f;
            gameplay.interactable = false; gameplay.blocksRaycasts = false;
            RectTransform safe = Rect("SafeArea", hudRoot); Stretch(safe);
            RectTransform bl = Corner("BottomLeft", safe, Vector2.zero, theme.HealthPlateSize);
            RectTransform br = Corner("BottomRight", safe, Vector2.right, theme.AmmoPlateSize);
            RectTransform tr = Corner("TopRight", safe, Vector2.one, theme.EncounterZoneSize);
            RectTransform announcements = Rect("Announcements", safe);
            announcements.anchorMin = announcements.anchorMax = announcements.pivot = new Vector2(0.5f, 1f);
            announcements.anchoredPosition = new Vector2(0f, -76f); announcements.sizeDelta = theme.MergedBannerSize;
            BuildHealth(bl); BuildAbilities(bl); BuildActiveRelic(bl, safe); BuildAmmo(br); BuildEncounter(tr); BuildBanner(announcements); BuildBoss(safe);
            BuildActiveCards(tr, safe);
            BuildBountyToast(safe);
            BuildTowerBanner(safe);
            BuildWeaponBuffPill(safe);
            BuildAltarPrompt(safe, out GameObject altarPromptRoot, out TMP_Text altarPromptLabel);
            BuildPurifyPrompt(safe, out GameObject purifyPromptRoot, out TMP_Text purifyPromptLabel);
            HudEventSystemGuard guard = BuildEventSystem(root);
            RectTransform offers = Rect("CardOfferLayer", canvasRect); Stretch(offers);
            BuildCardOffer(offers, canvasRect);
            RectTransform altarModal = Rect("AltarModalLayer", canvasRect); Stretch(altarModal);
            BuildInGameAltarModal(altarModal, canvasRect, altarPromptRoot, altarPromptLabel, guard);
            RectTransform purifyModal = Rect("PurificationShrineLayer", canvasRect); Stretch(purifyModal);
            BuildPurificationShrineModal(purifyModal, canvasRect, purifyPromptRoot, purifyPromptLabel, guard);
            RectTransform statsSidebar = Rect("RunStatsSidebarLayer", canvasRect); Stretch(statsSidebar);
            BuildRunStatsSidebar(statsSidebar, canvasRect);
            RectTransform floorSummary = Rect("FloorSummaryLayer", canvasRect); Stretch(floorSummary);
            RectTransform floorSummaryContent = BuildFloorSummary(floorSummary, canvasRect, gameplay, guard);
            RectTransform death = Rect("DeathLayer", canvasRect); Stretch(death);
            RectTransform deathContent = BuildDeath(death, canvasRect, gameplay, guard);
            HudLayout layout = Component<HudLayout>(root);
            Set(layout, "config", config); Set(layout, "canvasRect", canvasRect); Set(layout, "hudRoot", hudRoot);
            Set(layout, "safeArea", safe); Set(layout, "deathContent", deathContent);
            Set(layout, "floorSummaryContent", floorSummaryContent);
            UiFontBuilder.SyncStaleFonts(root, Palette.UiFont);
        }

        private static void BuildHealth(RectTransform parent)
        {
            RectTransform plate = Plate("HealthPlate", parent, theme.HealthPlateSize);
            var view = Component<HealthHudView>(plate.gameObject); Style(view);
            var low = Image("LowBorder", plate, theme.Chip, Palette.Danger, 0, 0, 400, 150);
            Stretch(low.rectTransform); low.type = UnityEngine.UI.Image.Type.Sliced; low.fillCenter = false;
            low.pixelsPerUnitMultiplier = 1f / theme.LowHealthBorderWidth; low.enabled = false;
            Image("Cross", plate, theme.Cross, Palette.Text, 12, 14, 27, 27);
            TMP_Text number = Label("Current", plate, null, theme.HealthNumberSize, 96, 3, 156, 52);
            // Ellipsis hides the whole line when the large number's line height exceeds the rect,
            // which left the health value blank. Digits are bounded, so let it overflow instead.
            number.overflowMode = TextOverflowModes.Overflow;
            RetireLabels(plate, "Maximum", "Slash");
            RectTransform overflow = At("Overflow", plate, 258, 11, 106, 36);
            RetireLabels(overflow, "Plus");
            TMP_Text extra = Label("Amount", overflow, null, theme.OverhealNumberSize, 0, 0, 106, 36); extra.color = Palette.Focus;
            overflow.gameObject.SetActive(false);
            RectTransform warning = Chip("Warning", plate, 49, 10, 36, 36, "hud.symbol.warning", 28); warning.gameObject.SetActive(false);
            UnityEngine.UI.Image fill = Bar("HealthBar", plate, 12, 56, theme.HealthBarSize.x, theme.HealthBarSize.y, Palette.Accent);
            var tick = Image("LeadingTick", fill.transform.parent, null, Palette.Text, 0, 0, 3, theme.HealthBarSize.y);
            tick.rectTransform.anchorMin = tick.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            tick.rectTransform.pivot = new Vector2(1f, 0.5f); tick.rectTransform.anchoredPosition = Vector2.zero;
            var edge = Image("DamageEdge", fill.transform.parent, null, Palette.Focus, 0, 0, 0, 0); Stretch(edge.rectTransform); edge.enabled = false;
            Set(view, "currentText", number); Set(view, "overflowText", extra);
            Set(view, "overflowGroup", overflow.gameObject); Set(view, "warningChip", warning.gameObject);
            Set(view, "fill", fill); Set(view, "leadingTick", tick); Set(view, "lowBorder", low); Set(view, "damageEdge", edge);
        }

        private static void BuildActiveCards(RectTransform zone, RectTransform safe)
        {
            // Encounter/Araf plate reaches 150px; leave 18px before the compact card list.
            RectTransform container = At("ActiveCards", zone, 0, 168, 340, 180);
            container.anchorMin = container.anchorMax = container.pivot = Vector2.one;
            container.anchoredPosition = new Vector2(0, -168);
            RectTransform plate = Plate("List", container, new Vector2(340, 180));
            var view = Component<ActiveCardsHudView>(container.gameObject); Set(view, "strings", strings); Set(view, "list", plate.gameObject);
            Set(view, "plate", plate);
            // Plate height is driven at runtime from the visible row count (8 pad + 32 header + 28 per row + 8 pad).
            TMP_Text header = Label("Header", plate, "hud.card.strip.title", 20, 12, 8, 316, 28);
            header.color = Palette.Focus; header.fontStyle = FontStyles.Bold | FontStyles.SmallCaps;
            var serialized = new SerializedObject(view);
            SerializedProperty rows = serialized.FindProperty("rows"); rows.arraySize = 6;
            SerializedProperty markers = serialized.FindProperty("markers"); markers.arraySize = 6;
            for (int i = 0; i < 6; i++)
            {
                float y = 40 + i * 28;
                var marker = Image("Marker" + i, plate, null, Palette.Text, 12, y + 4, 4, 20);
                TMP_Text row = Label("Card" + i, plate, null, 20, 24, y, 304, 28);
                row.fontStyle = FontStyles.Bold | FontStyles.SmallCaps; row.color = Palette.Text;
                rows.GetArrayElementAtIndex(i).objectReferenceValue = row;
                markers.GetArrayElementAtIndex(i).objectReferenceValue = marker;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            TMP_Text setBonus = Label("SetBonusText", plate, null, 15, 12, 40, 316, 24);
            setBonus.fontStyle = FontStyles.Bold | FontStyles.UpperCase;
            setBonus.color = new Color(1f, 0.78f, 0.28f, 1f);
            setBonus.enableAutoSizing = true;
            setBonus.fontSizeMin = 12f;
            setBonus.fontSizeMax = 15f;
            setBonus.gameObject.SetActive(false);
            Set(view, "setBonusText", setBonus);
            plate.gameObject.SetActive(false);
            RectTransform bannerRoot = Rect("CardAnnouncement", safe);
            bannerRoot.anchorMin = bannerRoot.anchorMax = bannerRoot.pivot = new Vector2(0.5f, 1f);
            // Separate from the encounter queue's reserved two-line announcement area.
            bannerRoot.anchoredPosition = new Vector2(0, -240); bannerRoot.sizeDelta = new Vector2(880, 72);
            RectTransform bannerPlate = Plate("Plate", bannerRoot, new Vector2(880, 72));
            TMP_Text message = Label("Message", bannerPlate, null, 24, 18, 12, 844, 48);
            message.alignment = TextAlignmentOptions.Center;
            var group = Component<CanvasGroup>(bannerRoot.gameObject); group.alpha = 0; group.blocksRaycasts = false; group.interactable = false;
            var banner = Component<CardAcquiredBannerView>(bannerRoot.gameObject);
            Set(banner, "config", config); Set(banner, "strings", strings); Set(banner, "group", group); Set(banner, "label", message);
            Set(view, "banner", banner);
            // No own Canvas: the banner was verified visible with the shared HUD canvas (the "invisible" captures were stale frames).
            if (bannerRoot.TryGetComponent(out Canvas staleBannerCanvas)) UnityEngine.Object.DestroyImmediate(staleBannerCanvas);
            bannerRoot.SetAsLastSibling();
        }

        private static void BuildCardOffer(RectTransform layer, RectTransform canvas)
        {
            var layerGroup = Component<CanvasGroup>(layer.gameObject);
            layerGroup.alpha = 1f;
            layerGroup.interactable = true;
            layerGroup.blocksRaycasts = true;
            var backdrop = Image("Backdrop", layer, null, theme.DeathOverlay, 0, 0, 0, 0);
            Stretch(backdrop.rectTransform); backdrop.raycastTarget = true;
            RectTransform content = Rect("Content", layer);
            content.anchorMin = content.anchorMax = content.pivot = Vector2.one * 0.5f;
            content.anchoredPosition = new Vector2(-160f, 0f); content.sizeDelta = new Vector2(1500f, 700f);
            TMP_Text title = Label("Title", content, "hud.card.title", 42, 0, 0, 1500, 70);
            title.font = Palette.TitleFont; title.alignment = TextAlignmentOptions.Center;
            CardOfferChoiceView first = BuildOfferChoice("First", content, 14);
            CardOfferChoiceView second = BuildOfferChoice("Second", content, 512);
            CardOfferChoiceView third = BuildOfferChoice("Third", content, 1010);
            RectTransform refuseRect = Plate("Refuse", content, new Vector2(360, 72));
            refuseRect.anchoredPosition = new Vector2(400, -556);
            refuseRect.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
            var refuseGroup = Component<CanvasGroup>(refuseRect.gameObject);
            refuseGroup.alpha = 1f;
            // CardOfferView formats refuse count dynamically (REDDET ({0}) / REFUSE ({0})); avoid LocalizedText overwriting it.
            TMP_Text refuseLabel = Label("Label", refuseRect, null, 28, 12, 8, 336, 56);
            LocalizedText staleRefuseLocalized = refuseLabel.GetComponent<LocalizedText>();
            if (staleRefuseLocalized != null) Object.DestroyImmediate(staleRefuseLocalized, true);
            refuseLabel.alignment = TextAlignmentOptions.Center;
            var refuse = Component<CardOfferChoiceView>(refuseRect.gameObject);
            Set(refuse, "canvasGroup", refuseGroup);
            Set(refuse, "nameText", refuseLabel); Set(refuse, "frame", ChoiceFrame(refuseRect, 360, 72));
            WireChoiceButton(refuse, refuseRect);
            RectTransform rerollRect = Plate("RerollButton", content, new Vector2(380, 72));
            rerollRect.anchoredPosition = new Vector2(800, -556);
            rerollRect.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
            var rerollGroup = Component<CanvasGroup>(rerollRect.gameObject);
            rerollGroup.alpha = 1f;
            TMP_Text rerollLabel = Label("Label", rerollRect, null, 26, 12, 8, 356, 56);
            rerollLabel.alignment = TextAlignmentOptions.Center;
            var rerollBtn = Component<UnityEngine.UI.Button>(rerollRect.gameObject);
            rerollBtn.targetGraphic = rerollRect.GetComponent<UnityEngine.UI.Image>();
            rerollBtn.transition = UnityEngine.UI.Selectable.Transition.None;
            rerollBtn.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
            TMP_Text hint = Label("Hint", content, "hud.card.hint", 22, 0, 650, 1500, 40);
            hint.alignment = TextAlignmentOptions.Center;
            var audioSource = Component<AudioSource>(canvas.gameObject);
            audioSource.ignoreListenerPause = true;
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;
            var offerAudio = Component<CardOfferAudio>(canvas.gameObject);
            Set(offerAudio, "source", audioSource);
            var view = Component<CardOfferView>(canvas.gameObject);
            Set(view, "strings", strings); Set(view, "offerLayer", layer.gameObject);
            Set(view, "offerCanvasGroup", layerGroup); Set(view, "offerAudio", offerAudio);
            Set(view, "first", first); Set(view, "second", second); Set(view, "third", third); Set(view, "refuse", refuse);
            Set(view, "rerollButton", rerollBtn); Set(view, "rerollLabel", rerollLabel);
            layer.SetAsLastSibling(); layer.gameObject.SetActive(false);
        }

        private static CardOfferChoiceView BuildOfferChoice(string name, Transform content, float x)
        {
            RectTransform card = Plate(name, content, new Vector2(476, 440));
            card.anchoredPosition = new Vector2(x, -90);
            card.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
            var cardGroup = Component<CanvasGroup>(card.gameObject);
            cardGroup.alpha = 1f;
            TMP_Text nameText = Label("Name", card, null, 28, 20, 16, 282, 44);
            TMP_Text rarity = Label("Rarity", card, null, 20, 306, 18, 150, 28);
            rarity.alignment = TextAlignmentOptions.MidlineRight;
            rarity.fontStyle = FontStyles.Bold | FontStyles.UpperCase;
            TMP_Text archetype = Label("Archetype", card, null, 16, 20, 64, 220, 24);
            archetype.fontStyle = FontStyles.Bold | FontStyles.UpperCase;
            TMP_Text setPreview = Label("SetPreview", card, null, 15, 240, 64, 216, 24);
            setPreview.alignment = TextAlignmentOptions.MidlineRight;
            setPreview.fontStyle = FontStyles.Bold | FontStyles.UpperCase;
            setPreview.color = new Color(1f, 0.80f, 0.32f, 1f);
            Label("BoonLabel", card, "hud.card.boon.label", 22, 20, 94, 436, 30).color = new Color(1f, 0.70f, 0.15f);
            TMP_Text boon = Label("Boon", card, null, 23, 20, 126, 436, 92);
            boon.color = new Color(1f, 0.70f, 0.15f); boon.textWrappingMode = TextWrappingModes.Normal;
            Label("CurseLabel", card, "hud.card.curse.label", 22, 20, 228, 436, 34).color = Palette.Danger;
            TMP_Text curse = Label("Curse", card, null, 23, 20, 264, 436, 68);
            curse.color = Palette.Danger; curse.textWrappingMode = TextWrappingModes.Normal;
            TMP_Text flavor = Label("Flavor", card, null, 19, 20, 350, 436, 72);
            flavor.fontStyle = FontStyles.Italic; flavor.color = new Color(160f / 255f, 150f / 255f, 132f / 255f);
            flavor.textWrappingMode = TextWrappingModes.Normal;
            var rarityBorder = Image("RarityBorder", card, theme.Chip, Palette.Text, 0, 0, 476, 440);
            Stretch(rarityBorder.rectTransform); rarityBorder.type = UnityEngine.UI.Image.Type.Sliced;
            rarityBorder.fillCenter = false; rarityBorder.pixelsPerUnitMultiplier = 1f / 2f; rarityBorder.enabled = true;
            var view = Component<CardOfferChoiceView>(card.gameObject);
            Set(view, "canvasGroup", cardGroup);
            Set(view, "nameText", nameText); Set(view, "boonText", boon); Set(view, "curseText", curse); Set(view, "flavorText", flavor);
            Set(view, "rarityText", rarity); Set(view, "rarityBorder", rarityBorder);
            Set(view, "archetypeText", archetype); Set(view, "setPreviewText", setPreview);
            Set(view, "frame", ChoiceFrame(card, 476, 440));
            WireChoiceButton(view, card);
            return view;
        }

        private static void WireChoiceButton(CardOfferChoiceView view, RectTransform rect)
        {
            var button = Component<CardOfferButton>(rect.gameObject);
            button.targetGraphic = rect.GetComponent<UnityEngine.UI.Image>();
            button.transition = UnityEngine.UI.Selectable.Transition.None;
            button.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
            Set(view, "button", button);
        }

        private static UnityEngine.UI.Image ChoiceFrame(RectTransform rect, float width, float height)
        {
            var frame = Image("SelectionFrame", rect, theme.Chip, Palette.Focus, 0, 0, width, height);
            Stretch(frame.rectTransform); frame.type = UnityEngine.UI.Image.Type.Sliced;
            frame.fillCenter = false; frame.pixelsPerUnitMultiplier = 1f / 3f; frame.enabled = false;
            return frame;
        }

        private static void BuildAbilities(RectTransform parent)
        {
            RectTransform row = At("Abilities", parent, 12, 78, 376, 60);
            var view = Component<AbilityHudView>(row.gameObject); Style(view); Set(view, "strings", strings);
            RectTransform dash = At("Dash", row, 0, 0, 128, 60);
            var pip = Image("PipTemplate", dash, theme.Diamond, Palette.Text, 0, 0, 27, 27);
            Image("Inner", pip.transform, theme.Diamond, theme.Track, 6, 6, 15, 15);
            var pipFill = Image("Fill", pip.transform, theme.Diamond, Palette.Text, 0, 0, 27, 27); Radial(pipFill);
            pip.gameObject.SetActive(false);
            RetireLabels(dash, "Label", "Slash", "Maximum");
            TMP_Text count = Label("Current", dash, null, 20, 0, 31, 128, 27);
            count.characterSpacing = 0f;
            RectTransform parry = At("Parry", row, 136, 0, 128, 60);
            CanvasGroup parryGroup = Component<CanvasGroup>(parry.gameObject);
            // Retain the Parry hierarchy and serialized bindings; this cell now presents Counter-Verdict.
            var parryFill = AbilityGlyph(parry, theme.CounterVerdict, 18f);
            // KARŞI HÜKÜM exceeds this single-line cell; HÜKÜM keeps the 20px text floor.
            Label("Label", parry, "hud.parry.label", 20, 22, 0, 106, 27).characterSpacing = 0f;

            var activeChip = Image("ActiveChip", parry, theme.Chip, Palette.Focus, 0, 30, 128, 28);
            activeChip.type = UnityEngine.UI.Image.Type.Sliced; activeChip.enabled = false;
            TMP_Text parryState = Label("State", parry, null, 20, 0, 30, 128, 28);
            RectTransform hook = At("Hook", row, 270, 0, 106, 60);
            CanvasGroup hookGroup = Component<CanvasGroup>(hook.gameObject);
            var hookFill = AbilityGlyph(hook, theme.Hook);
            TMP_Text hookLabel = Label("Label", hook, "hud.hook.label", 20, 30, 0, 76, 27);
            // "KANCA" is slightly wider than the 106px cell allows after the glyph; the plate has a 12px margin to absorb it.
            hookLabel.characterSpacing = 0f; hookLabel.overflowMode = TextOverflowModes.Overflow;
            TMP_Text hookState = Label("State", hook, null, 20, 0, 30, 106, 28);
            parryState.characterSpacing = hookState.characterSpacing = 0f;
            // Meat Hook now consumes unified Will pips; retire the legacy hook cooldown cell without breaking serialized refs.
            hookGroup.alpha = 0f;
            hook.gameObject.SetActive(false);
            Set(view, "pipRoot", dash); Set(view, "pipTemplate", pip); Set(view, "dashCurrent", count);
            Set(view, "parryCell", parryGroup); Set(view, "hookCell", hookGroup); Set(view, "parryState", parryState); Set(view, "hookState", hookState);
            Set(view, "parryFill", parryFill); Set(view, "hookFill", hookFill); Set(view, "activeChip", activeChip);
        }

        private static UnityEngine.UI.Image AbilityGlyph(Transform parent, Sprite sprite, float size = 27f)
        {
            var outline = Image("GlyphOutline", parent, sprite, Palette.Text, 0, 0, size, size);
            Image("Inner", outline.transform, sprite, theme.Track, size * 2f / 9f, size * 2f / 9f, size * 5f / 9f, size * 5f / 9f);
            var fill = Image("Fill", outline.transform, sprite, Palette.Text, 0, 0, size, size); Radial(fill); return fill;
        }

        private static void BuildAmmo(RectTransform parent)
        {
            RectTransform plate = Plate("WeaponPlate", parent, theme.AmmoPlateSize);
            var view = Component<WeaponAmmoHudView>(plate.gameObject); Style(view); Set(view, "strings", strings);
            var glyphOutline = Image("WeaponOutline", plate, theme.WeaponBolt, Palette.Text, 9, 9, 42, 33);
            var glyph = Image("WeaponGlyph", plate, theme.WeaponBolt, theme.TypeBolts, 12, 12, 36, 27);
            TMP_Text name = Label("WeaponName", plate, null, 20, 56, 12, 206, 27);
            name.characterSpacing = 0f;
            RetireLabels(plate, "SlotOpen", "SlotClose");
            TMP_Text slot = Label("Slot", plate, null, 20, 270, 12, 38, 27);
            slot.characterSpacing = 0f; slot.alignment = TextAlignmentOptions.MidlineRight;
            RectTransform ammo = At("Ammo", plate, 0, 43, 320, 65);
            TMP_Text current = Label("Current", ammo, null, 48, 12, 0, 216, 54);
            current.overflowMode = TextOverflowModes.Overflow; // bounded digits; Ellipsis would blank the 48px line
            RetireLabels(ammo, "Slash", "Maximum");
            var fill = Bar("AmmoBar", ammo, 12, 53, theme.AmmoBarSize.x, theme.AmmoBarSize.y, theme.TypeBolts);
            // 88px fits "EMPTY"/"BOŞ" at 20px; ends at 308 inside the 320px plate.
            // WeaponAmmoHudView owns this text (BOŞ/EMPTY); a LocalizedText on it overwrote the word with "!"
            // on every language change, so the chip gets no key and any previously generated one is removed.
            RectTransform warning = Chip("Warning", ammo, 220, 12, 88, 36, null, 20);
            LocalizedText staleLocalized = warning.Find("Text").GetComponent<LocalizedText>();
            if (staleLocalized != null) Object.DestroyImmediate(staleLocalized, true);
            var highlight = Image("Highlight", warning, theme.Chip, Palette.Text, 0, 0, 88, 36);
            Stretch(highlight.rectTransform); highlight.type = UnityEngine.UI.Image.Type.Sliced; highlight.fillCenter = false; highlight.pixelsPerUnitMultiplier = 1f / 3f;
            TMP_Text warningText = warning.Find("Text").GetComponent<TMP_Text>(); warningText.transform.SetAsLastSibling();
            TMP_Text melee = Label("Melee", plate, "hud.weapon.melee", 20, 12, 56, 296, 35);
            warning.gameObject.SetActive(false); melee.gameObject.SetActive(false);
            Set(view, "weaponName", name); Set(view, "slotText", slot); Set(view, "currentText", current);
            Set(view, "warningText", warningText); Set(view, "meleeText", melee); Set(view, "ammoGroup", ammo.gameObject);
            Set(view, "warningChip", warning.gameObject); Set(view, "glyph", glyph); Set(view, "glyphOutline", glyphOutline); Set(view, "fill", fill); Set(view, "warningHighlight", highlight);
        }

        private static void BuildEncounter(RectTransform zone)
        {
            RectTransform plate = Plate("EncounterPlate", zone, new Vector2(theme.EncounterPlateWidth, theme.ExplorationPlateHeight));
            plate.anchorMin = plate.anchorMax = plate.pivot = Vector2.one; plate.anchoredPosition = Vector2.zero;
            var view = Component<EncounterRunHudView>(zone.gameObject); Style(view); Set(view, "strings", strings); Set(view, "plate", plate);
            RectTransform run = At("Run", plate, 12, 7, 316, 27);
            var sigil = Image("SigilOutline", run, theme.SigilAraf, Palette.Text, 0, 3, 15, 21);
            Image("Inner", sigil.transform, theme.SigilAraf, theme.Track, 3, 3, 9, 15);
            var sigilFill = Image("SigilFill", sigil.transform, theme.SigilAraf, Palette.Accent, 3, 3, 9, 15);
            TMP_Text charge = Label("Charge", run, null, 20, 24, 0, 292, 27);
            RectTransform wave = At("Wave", plate, 12, 40, 316, 68);
            var opacity = Component<CanvasGroup>(wave.gameObject);
            RetireLabels(wave, "CounterLabel", "WaveSlash", "WaveMaximum", "RemainingLabel");
            TMP_Text counter = Label("Counter", wave, null, 28, 0, 0, 316, 34);
            TMP_Text remaining = Label("Remaining", wave, null, 24, 0, 33, 316, 29);
            var remainingFill = Bar("RemainingBar", wave, 0, 62, 316, theme.RemainingBarHeight, Palette.Text);
            var underline = Image("RemainingUnderline", remaining.transform, null, Palette.Text, 0, 27, 120, 3); underline.enabled = false;
            // Two 20px lines need ~52px; at 44px the second line was cut to "ÇIKIŞ OD…". Araf plate is 150 high: 40 + 110 fits.
            RectTransform araf = At("Araf", plate, 12, 40, 316, 110);
            RectTransform warning = Chip("Warning", araf, 0, 0, 316, 52, "hud.araf.warning", 20);
            TMP_Text warningText = warning.Find("Text").GetComponent<TMP_Text>(); warningText.textWrappingMode = TextWrappingModes.Normal;
            warningText.lineSpacing = -4f;
            warningText.characterSpacing = 0f;
            // A persistent shape cue accompanies the warning copy inside the same opaque chip.
            Label("Exclamation", warning, "hud.symbol.warning", 20, 4, 0, 12, 52).color = Palette.Background;
            warningText.rectTransform.offsetMin = new Vector2(20, warningText.rectTransform.offsetMin.y);
            RetireLabels(araf, "RoomsLabel", "RoomsSlash", "RoomsMaximum");
            TMP_Text rooms = Label("Rooms", araf, null, 24, 0, 54, 316, 30);
            RectTransform exit = At("Exit", araf, 0, 85, 316, 25);
            Image("Arrow", exit, theme.Arrow, Palette.Text, 0, 4, 15, 15);
            Label("Text", exit, "hud.araf.portalOpen", 20, 24, 0, 292, 25);
            wave.gameObject.SetActive(false); araf.gameObject.SetActive(false); exit.gameObject.SetActive(false);
            Set(view, "runGroup", run.gameObject); Set(view, "waveGroup", wave.gameObject); Set(view, "arafGroup", araf.gameObject);
            Set(view, "exitGroup", exit.gameObject); Set(view, "waveOpacity", opacity); Set(view, "waveText", counter);
            Set(view, "remainingText", remaining); Set(view, "chargeText", charge); Set(view, "roomsText", rooms);
            Set(view, "remainingFill", remainingFill); Set(view, "remainingUnderline", underline); Set(view, "sigilFill", sigilFill);
        }

        private static void BuildBoss(RectTransform parent)
        {
            RectTransform container = Corner("BossBar", parent, new Vector2(0.5f, 1f), new Vector2(520f, 44f));
            container.anchoredPosition = new Vector2(0f, -16f);
            RectTransform plate = Plate("BossPlate", container, new Vector2(520f, 44f));
            TMP_Text name = Label("Name", plate, null, 20f, 12f, 2f, 448f, 25f);
            name.font = Palette.TitleFont; name.alignment = TextAlignmentOptions.Center;
            // This dynamic label belongs exclusively to BossBarView, including language changes.
            LocalizedText obsoleteOwner = name.GetComponent<LocalizedText>();
            if (obsoleteOwner != null) Object.DestroyImmediate(obsoleteOwner);
            var fill = Bar("Health", plate, 12f, 29f, 496f, 9f, Palette.Accent);
            Image("PhaseOneTrack", plate, theme.Diamond, theme.Track, 472f, 9f, 12f, 12f);
            Image("PhaseTwoTrack", plate, theme.Diamond, theme.Track, 490f, 9f, 12f, 12f);
            var first = Image("PhaseOne", plate, theme.Diamond, Palette.Accent, 472f, 9f, 12f, 12f);
            var second = Image("PhaseTwo", plate, theme.Diamond, Palette.Accent, 490f, 9f, 12f, 12f);
            var view = Component<BossBarView>(container.gameObject);
            Set(view, "strings", strings); Set(view, "plate", plate.gameObject); Set(view, "nameText", name);
            Set(view, "healthFill", fill); Set(view, "firstPip", first); Set(view, "secondPip", second);
            fill.fillAmount = 0f; first.enabled = second.enabled = false;
            plate.gameObject.SetActive(false);
        }

        private static void BuildBanner(RectTransform parent)
        {
            RectTransform plate = Plate("BannerPlate", parent, theme.BannerSize);
            plate.anchorMin = plate.anchorMax = plate.pivot = new Vector2(0.5f, 1f); plate.anchoredPosition = Vector2.zero;
            var group = Component<CanvasGroup>(plate.gameObject); group.alpha = 0f; group.blocksRaycasts = false;
            TMP_Text first = Label("FirstLine", plate, null, theme.BannerTextSize, 12, 3, 576, 50);
            first.alignment = TextAlignmentOptions.Center;
            first.rectTransform.anchorMin = first.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            first.rectTransform.pivot = Vector2.one * 0.5f; first.rectTransform.anchoredPosition = new Vector2(0, -30);
            TMP_Text second = Label("SecondLine", plate, null, theme.MergedBannerTextSize, 12, 52, 576, 36); second.alignment = TextAlignmentOptions.Center;
            var rule = Image("Rule", plate, null, Palette.Accent, 12, 0, 576, theme.BannerRuleHeight);
            rule.rectTransform.anchorMin = rule.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            rule.rectTransform.pivot = new Vector2(0.5f, 0f); rule.rectTransform.anchoredPosition = new Vector2(0, 3);
            var view = Component<HudBannerView>(parent.gameObject); Style(view); Set(view, "strings", strings);
            Set(view, "group", group); Set(view, "plate", plate); Set(view, "firstLine", first); Set(view, "secondLine", second); Set(view, "rule", rule);
        }

        private static HudEventSystemGuard BuildEventSystem(GameObject root)
        {
            Transform child = root.transform.Find("EventSystem");
            GameObject events = child != null ? child.gameObject : new GameObject("EventSystem");
            events.transform.SetParent(root.transform, false);
            var system = Component<EventSystem>(events); var module = Component<InputSystemUIInputModule>(events);
            module.deselectOnBackgroundClick = false;
            Set(module, "m_ActionsAsset", AssetDatabase.LoadAssetAtPath<InputActionAsset>(ActionsPath));
            string[] fields = { "m_PointAction", "m_MoveAction", "m_SubmitAction", "m_CancelAction", "m_LeftClickAction", "m_RightClickAction", "m_ScrollWheelAction" };
            string[] names = { "Point", "Navigate", "Submit", "Cancel", "Click", "RightClick", "ScrollWheel" };
            for (int i = 0; i < fields.Length; i++) Set(module, fields[i], ActionReference(names[i]));
            var guard = Component<HudEventSystemGuard>(events); Set(guard, "bundledSystem", system); Set(guard, "bundledModule", module);
            return guard;
        }

        private static RectTransform BuildFloorSummary(RectTransform layer, RectTransform canvas, CanvasGroup gameplay, HudEventSystemGuard guard)
        {
            var group = Component<CanvasGroup>(layer.gameObject); group.alpha = 1f; group.blocksRaycasts = true; group.interactable = true;
            var backdrop = Image("Backdrop", layer, null, theme.DeathOverlay, 0, 0, 0, 0); Stretch(backdrop.rectTransform); backdrop.raycastTarget = true;
            RectTransform content = Rect("Content", layer); content.anchorMin = content.anchorMax = content.pivot = Vector2.one * 0.5f;
            content.anchoredPosition = Vector2.zero; content.sizeDelta = new Vector2(880, 702);
            RectTransform cardPlate = Plate("CardPlate", content, new Vector2(880, 702));
            cardPlate.SetAsFirstSibling();
            TMP_Text title = Label("Title", content, "hud.floor_summary.title", 56f, 24, 24, 832, 74);
            title.font = Palette.TitleFont; title.characterSpacing = theme.DeathTitleTracking;
            title.alignment = TextAlignmentOptions.Center; title.color = Palette.Focus;
            Image("TitleRule", content, null, Palette.Accent, (880f - 220f) * 0.5f, 104, 220f, theme.BannerRuleHeight);

            var view = Component<FloorSummaryView>(canvas.gameObject); Style(view);
            Set(view, "strings", strings); Set(view, "summaryLayer", layer.gameObject);
            Set(view, "cardGroup", group); Set(view, "gameplayGroup", gameplay); Set(view, "eventSystemGuard", guard);

            var serialized = new SerializedObject(view);
            SerializedProperty labelProps = serialized.FindProperty("statLabels");
            SerializedProperty valueProps = serialized.FindProperty("statValues");
            labelProps.arraySize = RunSummaryModel.StatRowCount;
            valueProps.arraySize = RunSummaryModel.StatRowCount;
            for (int i = 0; i < RunSummaryModel.StatRowCount; i++)
            {
                float y = 124f + i * 38f;
                if ((i & 1) == 0) Image("RowBand" + i, content, null, Palette.RowBand, 40f, y, 800f, 34f);
                TMP_Text rowLabel = Label("StatLabel" + i, content, null, 22f, 52f, y, 480f, 34f);
                // A shared baseline avoids glyph-dependent midline shifts between stat rows.
                rowLabel.alignment = TextAlignmentOptions.BaselineLeft;
                rowLabel.margin = Vector4.zero;
                rowLabel.color = Palette.Text;
                TMP_Text rowValue = Label("StatValue" + i, content, null, 22f, 540f, y, 288f, 34f);
                rowValue.alignment = TextAlignmentOptions.BaselineRight;
                rowValue.margin = Vector4.zero; rowValue.color = Palette.Focus;
                labelProps.GetArrayElementAtIndex(i).objectReferenceValue = rowLabel;
                valueProps.GetArrayElementAtIndex(i).objectReferenceValue = rowValue;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();

            Image("CardsRule", content, null, theme.Border, 40f, 434f, 800f, 2f);
            // Use the remaining space through y=582, leaving 12 px before the buttons at y=594.
            const float cardsHeight = 138f;
            TMP_Text cardsLabel = Label("CardsLabel", content, null, 22f, 52f, 444f, 260f, cardsHeight);
            cardsLabel.alignment = TextAlignmentOptions.TopLeft;
            cardsLabel.color = Palette.Text;
            TMP_Text cardsValue = Label("CardsValue", content, null, 22f, 320f, 444f, 508f, cardsHeight);
            cardsValue.alignment = TextAlignmentOptions.TopRight; cardsValue.color = Palette.Focus;
            cardsValue.textWrappingMode = TextWrappingModes.Normal;
            cardsValue.enableAutoSizing = true;
            cardsValue.fontSizeMin = 18f;
            cardsValue.fontSizeMax = 22f;
            Set(view, "cardsLabel", cardsLabel); Set(view, "cardsValue", cardsValue);

            BuildDeathStyleButton("ContinueButton", content, 60f, 594f, "hud.floor_summary.continue",
                out UnityEngine.UI.Button continueButton, out TMP_Text continueLabel,
                out UnityEngine.UI.Image continueSeal, out UnityEngine.UI.Image continueUnderline);
            BuildDeathStyleButton("MainMenuButton", content, 460f, 594f, "hud.floor_summary.main_menu",
                out UnityEngine.UI.Button mainMenuButton, out TMP_Text mainMenuLabel,
                out UnityEngine.UI.Image mainMenuSeal, out UnityEngine.UI.Image mainMenuUnderline);

            continueButton.navigation = new UnityEngine.UI.Navigation
            {
                mode = UnityEngine.UI.Navigation.Mode.Explicit,
                selectOnLeft = mainMenuButton, selectOnRight = mainMenuButton,
                selectOnUp = mainMenuButton, selectOnDown = mainMenuButton
            };
            mainMenuButton.navigation = new UnityEngine.UI.Navigation
            {
                mode = UnityEngine.UI.Navigation.Mode.Explicit,
                selectOnLeft = continueButton, selectOnRight = continueButton,
                selectOnUp = continueButton, selectOnDown = continueButton
            };
            mainMenuSeal.enabled = false;
            mainMenuUnderline.enabled = false;

            Set(view, "continueButton", continueButton); Set(view, "continueLabel", continueLabel);
            Set(view, "continueSeal", continueSeal); Set(view, "continueUnderline", continueUnderline);
            Set(view, "mainMenuButton", mainMenuButton); Set(view, "mainMenuLabel", mainMenuLabel);
            Set(view, "mainMenuSeal", mainMenuSeal); Set(view, "mainMenuUnderline", mainMenuUnderline);

            layer.SetAsLastSibling(); layer.gameObject.SetActive(false);
            return content;
        }

        private static void BuildDeathStyleButton(string name, Transform parent, float x, float y, string key,
            out UnityEngine.UI.Button button, out TMP_Text label, out UnityEngine.UI.Image seal, out UnityEngine.UI.Image underline)
        {
            RectTransform buttonRect = At(name, parent, x, y, theme.DeathButtonSize.x, theme.DeathButtonSize.y);
            // Set the graphic before adding Selectable: its edit-mode Awake must see valid dependencies.
            var background = Component<UnityEngine.UI.Image>(buttonRect.gameObject); background.color = Palette.Panel; background.raycastTarget = true;
            var border = Image("Border", buttonRect, theme.Chip, Palette.Text, 0, 0, theme.DeathButtonSize.x, theme.DeathButtonSize.y);
            Stretch(border.rectTransform); border.type = UnityEngine.UI.Image.Type.Sliced; border.fillCenter = false;
            border.pixelsPerUnitMultiplier = 1f / theme.DeathButtonBorderWidth;
            button = Component<UnityEngine.UI.Button>(buttonRect.gameObject);
            button.targetGraphic = background; button.transition = UnityEngine.UI.Selectable.Transition.None;
            label = Label("Label", buttonRect, key, theme.DeathButtonTextSize, 62, 0, 270, theme.DeathButtonSize.y);
            seal = Image("FocusSeal", buttonRect, theme.DeathSeal, Color.white, 19, 19.5f, 27, 33);
            underline = Image("FocusUnderline", buttonRect, MainMenuPlaceholderArt.Sprite("FocusUnderline"), Color.white, 62, 58, 264, 6);
            underline.type = UnityEngine.UI.Image.Type.Sliced; underline.pixelsPerUnitMultiplier = 1f / 3f;
        }

        private static RectTransform BuildDeath(RectTransform layer, RectTransform canvas, CanvasGroup gameplay, HudEventSystemGuard guard)
        {
            var group = Component<CanvasGroup>(layer.gameObject); group.alpha = 1f; group.blocksRaycasts = true; group.interactable = true;
            var backdrop = Image("Backdrop", layer, null, theme.DeathOverlay, 0, 0, 0, 0); Stretch(backdrop.rectTransform); backdrop.raycastTarget = true;
            RectTransform content = Rect("Content", layer); content.anchorMin = content.anchorMax = content.pivot = Vector2.one * 0.5f;
            content.anchoredPosition = Vector2.zero; content.sizeDelta = new Vector2(800, 640);
            TMP_Text title = Label("Title", content, "hud.truedeath.title", theme.DeathTitleSize, 0, 0, 800, 90);
            title.font = Palette.TitleFont; title.characterSpacing = theme.DeathTitleTracking; title.alignment = TextAlignmentOptions.Center;
            Image("TitleRule", content, null, Palette.Accent, (800f - theme.DeathTitleRuleWidth) * 0.5f, 97, theme.DeathTitleRuleWidth, theme.BannerRuleHeight);
            RectTransform statsPlate = Plate("StatsPlate", content, new Vector2(720, 358));
            statsPlate.anchoredPosition = new Vector2(40, -118);
            TMP_Text statsText = Label("StatsText", statsPlate, null, 22f, 24f, 14f, 672f, 330f);
            statsText.alignment = TextAlignmentOptions.TopLeft; statsText.textWrappingMode = TextWrappingModes.Normal;
            statsText.overflowMode = TextOverflowModes.Overflow; statsText.color = Palette.Text;
            TMP_Text shardsText = Label("ShardsText", content, null, 24f, 40f, 488f, 720f, 36f);
            shardsText.alignment = TextAlignmentOptions.Center; shardsText.color = Palette.Focus;
            BuildDeathStyleButton("RestartButton", content, 28f, 540f, "hud.truedeath.restart",
                out UnityEngine.UI.Button button, out TMP_Text label, out UnityEngine.UI.Image seal, out UnityEngine.UI.Image underline);
            BuildDeathStyleButton("AltarButton", content, 412f, 540f, "hud.truedeath.altar",
                out UnityEngine.UI.Button altarButton, out TMP_Text altarLabel, out UnityEngine.UI.Image altarSeal, out UnityEngine.UI.Image altarUnderline);
            altarLabel.enableAutoSizing = true;
            altarLabel.fontSizeMin = 22f;
            altarLabel.fontSizeMax = theme.DeathButtonTextSize;
            altarLabel.color = Palette.Text;
            altarSeal.enabled = false;
            altarUnderline.enabled = false;
            button.navigation = new UnityEngine.UI.Navigation
            {
                mode = UnityEngine.UI.Navigation.Mode.Explicit,
                selectOnUp = altarButton, selectOnDown = altarButton, selectOnLeft = altarButton, selectOnRight = altarButton
            };
            altarButton.navigation = new UnityEngine.UI.Navigation
            {
                mode = UnityEngine.UI.Navigation.Mode.Explicit,
                selectOnUp = button, selectOnDown = button, selectOnLeft = button, selectOnRight = button
            };
            AltarPanelView altarPanel = BuildAltarPanel(layer, strings);
            var view = Component<TrueDeathView>(canvas.gameObject); Style(view);
            Set(view, "strings", strings); Set(view, "statsText", statsText); Set(view, "shardsText", shardsText);
            Set(view, "deathLayer", layer.gameObject); Set(view, "cardGroup", group); Set(view, "gameplayGroup", gameplay);
            Set(view, "restartButton", button); Set(view, "buttonLabel", label); Set(view, "focusSeal", seal); Set(view, "focusUnderline", underline); Set(view, "eventSystemGuard", guard);
            Set(view, "altarButton", altarButton); Set(view, "altarLabel", altarLabel); Set(view, "altarFocusSeal", altarSeal); Set(view, "altarFocusUnderline", altarUnderline); Set(view, "altarPanel", altarPanel);
            guard.GetComponent<EventSystem>().firstSelectedGameObject = button.gameObject;
            layer.SetAsLastSibling(); layer.gameObject.SetActive(false);
            return content;
        }

        private static void BuildAltarPrompt(RectTransform safe, out GameObject promptRoot, out TMP_Text promptLabel)
        {
            RectTransform plate = Plate("AltarPrompt", safe, new Vector2(380f, 52f));
            plate.anchorMin = plate.anchorMax = plate.pivot = new Vector2(0.5f, 0f);
            plate.anchoredPosition = new Vector2(0f, 150f);
            TMP_Text label = Label("Label", plate, null, 22f, 12f, 6f, 356f, 40f);
            label.alignment = TextAlignmentOptions.Center;
            label.color = Palette.Focus;
            plate.gameObject.SetActive(false);
            promptRoot = plate.gameObject;
            promptLabel = label;
        }

        private static void BuildPurifyPrompt(RectTransform safe, out GameObject promptRoot, out TMP_Text promptLabel)
        {
            RectTransform plate = Plate("PurifyPrompt", safe, new Vector2(400f, 52f));
            plate.anchorMin = plate.anchorMax = plate.pivot = new Vector2(0.5f, 0f);
            plate.anchoredPosition = new Vector2(0f, 150f);
            TMP_Text label = Label("Label", plate, null, 22f, 12f, 6f, 376f, 40f);
            label.alignment = TextAlignmentOptions.Center;
            label.color = new Color(0.68f, 0.90f, 1f, 1f);
            plate.gameObject.SetActive(false);
            promptRoot = plate.gameObject;
            promptLabel = label;
        }

        private static void BuildBountyToast(RectTransform safe)
        {
            RectTransform plate = Plate("BountyToast", safe, new Vector2(540f, 76f));
            plate.anchorMin = plate.anchorMax = plate.pivot = new Vector2(0f, 1f);
            plate.anchoredPosition = new Vector2(24f, -24f);
            var cg = Component<CanvasGroup>(plate.gameObject);
            cg.alpha = 0f;
            cg.interactable = false;
            cg.blocksRaycasts = false;
            Image("GoldRule", plate, null, new Color(1f, 0.80f, 0.30f, 1f), 16f, 4f, 508f, 3f);
            TMP_Text title = Label("Title", plate, null, 20f, 16f, 10f, 508f, 26f);
            title.alignment = TextAlignmentOptions.Center;
            title.color = new Color(1f, 0.84f, 0.36f, 1f);
            TMP_Text detail = Label("Detail", plate, null, 19f, 16f, 38f, 508f, 30f);
            detail.alignment = TextAlignmentOptions.Center;
            detail.color = Palette.Text;
            var view = Component<BountyToastView>(safe.gameObject);
            Set(view, "toastRoot", plate.gameObject);
            Set(view, "canvasGroup", cg);
            Set(view, "titleText", title);
            Set(view, "detailText", detail);
            Set(view, "strings", strings);
            plate.gameObject.SetActive(false);
        }

        private static void BuildTowerBanner(RectTransform safe)
        {
            RectTransform plate = Plate("TowerBanner", safe, new Vector2(620f, 88f));
            plate.anchorMin = plate.anchorMax = plate.pivot = new Vector2(0.5f, 1f);
            plate.anchoredPosition = new Vector2(0f, -96f);

            var border = plate.GetComponent<UnityEngine.UI.Image>();
            if (border != null) border.color = new Color(0.56f, 0.14f, 0.16f, 0.95f);

            Transform backingTransform = plate.Find("Backing");
            if (backingTransform != null && backingTransform.TryGetComponent(out UnityEngine.UI.Image backing))
                backing.color = new Color(0.11f, 0.03f, 0.04f, 0.92f);

            var cg = Component<CanvasGroup>(plate.gameObject);
            cg.alpha = 0f;
            cg.interactable = false;
            cg.blocksRaycasts = false;

            Image("TopEmberRule", plate, null, new Color(1f, 0.78f, 0.28f, 0.95f), 20f, 4f, 580f, 2f);
            Image("BottomEmberRule", plate, null, new Color(0.78f, 0.22f, 0.20f, 0.85f), 20f, 82f, 580f, 2f);

            TMP_Text title = Label("Title", plate, null, 26f, 20f, 10f, 580f, 36f);
            title.font = Palette.TitleFont;
            title.alignment = TextAlignmentOptions.Center;
            title.color = new Color(1f, 0.80f, 0.30f, 1f);
            title.enableAutoSizing = true;
            title.fontSizeMin = 18f;
            title.fontSizeMax = 26f;

            TMP_Text subtitle = Label("Subtitle", plate, null, 18f, 20f, 48f, 580f, 30f);
            subtitle.alignment = TextAlignmentOptions.Center;
            subtitle.color = Palette.Text;
            subtitle.enableAutoSizing = true;
            subtitle.fontSizeMin = 13f;
            subtitle.fontSizeMax = 18f;

            var view = Component<TowerBannerToastView>(plate.gameObject);
            view.Configure(cg, title, subtitle);
            plate.gameObject.SetActive(true);
        }

        private static void BuildWeaponBuffPill(RectTransform safe)
        {
            RectTransform pill = Rect("WeaponBuffPill", safe);
            pill.anchorMin = pill.anchorMax = pill.pivot = new Vector2(1f, 0f);
            pill.anchoredPosition = new Vector2(-24f, 146f);
            pill.sizeDelta = new Vector2(210f, 36f);
            var bg = Component<UnityEngine.UI.Image>(pill.gameObject);
            bg.color = new Color(0.18f, 0.12f, 0.04f, 0.88f);
            bg.raycastTarget = false;
            var border = Image("Border", pill, theme.Chip, new Color(1f, 0.78f, 0.25f, 1f), 0f, 0f, 210f, 36f);
            Stretch(border.rectTransform);
            border.type = UnityEngine.UI.Image.Type.Sliced;
            border.fillCenter = false;
            border.pixelsPerUnitMultiplier = 0.5f;
            TMP_Text label = Label("Label", pill, null, 18f, 8f, 4f, 194f, 28f);
            label.alignment = TextAlignmentOptions.Center;
            label.color = new Color(1f, 0.86f, 0.42f, 1f);
            var view = Component<WeaponBuffHudView>(safe.gameObject);
            Set(view, "pillRoot", pill.gameObject);
            Set(view, "backgroundImage", bg);
            Set(view, "borderImage", border);
            Set(view, "labelText", label);
            Set(view, "strings", strings);
            pill.gameObject.SetActive(false);
        }

        private static void BuildActiveRelic(RectTransform bottomLeft, RectTransform safe)
        {
            RectTransform panelRoot = Rect("ActiveRelicPanel", bottomLeft);
            panelRoot.anchorMin = panelRoot.anchorMax = panelRoot.pivot = Vector2.zero;
            panelRoot.anchoredPosition = new Vector2(0f, 160f);
            panelRoot.sizeDelta = new Vector2(340f, 56f);

            RectTransform relicPlate = Plate("RelicPlate", panelRoot, new Vector2(340f, 56f));
            relicPlate.anchorMin = relicPlate.anchorMax = relicPlate.pivot = Vector2.zero;
            relicPlate.anchoredPosition = Vector2.zero;
            var accentStrip = Image("AccentStrip", relicPlate, null, Palette.Accent, 3f, 3f, 6f, 50f);
            TMP_Text relicName = Label("RelicName", relicPlate, null, 20f, 16f, 4f, 208f, 26f);
            relicName.characterSpacing = 0f;
            TMP_Text chargeText = Label("ChargeText", relicPlate, null, 18f, 224f, 4f, 104f, 24f);
            chargeText.characterSpacing = 0f;
            chargeText.alignment = TextAlignmentOptions.MidlineRight;
            chargeText.enableAutoSizing = true;
            chargeText.fontSizeMin = 14f;
            chargeText.fontSizeMax = 18f;
            var chargeFill = Bar("ChargeBar", relicPlate, 16f, 34f, 312f, 12f, Palette.Focus);
            relicPlate.gameObject.SetActive(false);

            RectTransform keyBadge = Plate("BoneKeyBadge", panelRoot, new Vector2(180f, 34f));
            keyBadge.anchorMin = keyBadge.anchorMax = keyBadge.pivot = Vector2.zero;
            keyBadge.anchoredPosition = new Vector2(0f, 64f);
            var keyIcon = Image("KeyIcon", keyBadge, theme.Diamond, new Color(0.95f, 0.82f, 0.42f, 1f), 10f, 7f, 20f, 20f);
            TMP_Text keyLabel = Label("KeyLabel", keyBadge, null, 18f, 36f, 5f, 134f, 24f);
            keyLabel.characterSpacing = 0f;
            keyLabel.color = new Color(0.95f, 0.86f, 0.56f, 1f);
            keyBadge.gameObject.SetActive(false);

            RectTransform worldPrompt = Plate("WorldPrompt", safe, new Vector2(560f, 52f));
            worldPrompt.anchorMin = worldPrompt.anchorMax = worldPrompt.pivot = new Vector2(0.5f, 0f);
            worldPrompt.anchoredPosition = new Vector2(0f, 195f);
            TMP_Text promptLabel = Label("Label", worldPrompt, null, 20f, 14f, 6f, 532f, 40f);
            promptLabel.alignment = TextAlignmentOptions.Center;
            promptLabel.color = Palette.Focus;
            promptLabel.enableAutoSizing = true;
            promptLabel.fontSizeMin = 14f;
            promptLabel.fontSizeMax = 20f;
            worldPrompt.gameObject.SetActive(false);

            var view = Component<ActiveRelicHudView>(panelRoot.gameObject);
            Style(view);
            Set(view, "strings", strings);
            Set(view, "relicPlateRoot", relicPlate.gameObject);
            Set(view, "accentStrip", accentStrip);
            Set(view, "relicNameText", relicName);
            Set(view, "chargeFill", chargeFill);
            Set(view, "chargeText", chargeText);
            Set(view, "keyBadgeRoot", keyBadge.gameObject);
            Set(view, "keyIcon", keyIcon);
            Set(view, "keyLabelText", keyLabel);
            Set(view, "worldPromptRoot", worldPrompt.gameObject);
            Set(view, "worldPromptLabel", promptLabel);
        }

        private static void BuildPurificationShrineModal(RectTransform layer, RectTransform canvas,
            GameObject promptRoot, TMP_Text promptLabel, HudEventSystemGuard guard)
        {
            var backdrop = Image("Backdrop", layer, null, theme.DeathOverlay, 0, 0, 0, 0);
            Stretch(backdrop.rectTransform);
            backdrop.raycastTarget = true;

            RectTransform panel = Rect("PurifyPanel", layer);
            panel.anchorMin = panel.anchorMax = panel.pivot = Vector2.one * 0.5f;
            panel.anchoredPosition = Vector2.zero;
            panel.sizeDelta = new Vector2(960f, 760f);
            var blocker = Component<UnityEngine.UI.Image>(panel.gameObject);
            blocker.color = new Color(0f, 0f, 0f, 0.92f);
            blocker.raycastTarget = true;
            RectTransform plate = Plate("PanelPlate", panel, new Vector2(960f, 760f));
            plate.SetAsFirstSibling();

            TMP_Text title = Label("Title", panel, null, 40f, 40f, 20f, 880f, 52f);
            title.font = Palette.TitleFont; title.alignment = TextAlignmentOptions.Center; title.color = new Color(0.75f, 0.92f, 1f, 1f);
            TMP_Text subtitle = Label("Subtitle", panel, null, 20f, 40f, 76f, 880f, 30f);
            subtitle.alignment = TextAlignmentOptions.Center; subtitle.color = Palette.Text;
            Image("TitleRule", panel, null, new Color(0.45f, 0.78f, 1f, 1f), 280f, 110f, 400f, theme.BannerRuleHeight);

            const int maxCards = 6;
            var cardRows = new GameObject[maxCards];
            var cardButtons = new UnityEngine.UI.Button[maxCards];
            var cardBorders = new UnityEngine.UI.Image[maxCards];
            var cardNames = new TMP_Text[maxCards];
            var cardStatuses = new TMP_Text[maxCards];
            for (int i = 0; i < maxCards; i++)
            {
                float y = 130f + i * 68f;
                RectTransform row = Plate("CardRow" + i, panel, new Vector2(880f, 60f));
                row.anchoredPosition = new Vector2(40f, -y);
                var rowImg = row.GetComponent<UnityEngine.UI.Image>();
                rowImg.raycastTarget = true;
                var btn = Component<UnityEngine.UI.Button>(row.gameObject);
                btn.targetGraphic = rowImg;
                btn.transition = UnityEngine.UI.Selectable.Transition.None;
                var border = Image("SelectionBorder", row, theme.Chip, new Color(0.35f, 0.32f, 0.30f, 0.9f), 0f, 0f, 880f, 60f);
                Stretch(border.rectTransform);
                border.type = UnityEngine.UI.Image.Type.Sliced;
                border.fillCenter = false;
                border.pixelsPerUnitMultiplier = 0.5f;
                TMP_Text nameText = Label("Name", row, null, 22f, 18f, 12f, 560f, 36f);
                nameText.color = Palette.Focus;
                TMP_Text statusText = Label("Status", row, null, 18f, 590f, 14f, 272f, 32f);
                statusText.alignment = TextAlignmentOptions.MidlineRight;
                statusText.color = Palette.Text;

                cardRows[i] = row.gameObject;
                cardButtons[i] = btn;
                cardBorders[i] = border;
                cardNames[i] = nameText;
                cardStatuses[i] = statusText;
            }

            RectTransform purifyRect = Plate("PurifyButton", panel, new Vector2(280f, 62f));
            purifyRect.anchoredPosition = new Vector2(40f, -560f);
            purifyRect.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
            var purifyBtn = Component<UnityEngine.UI.Button>(purifyRect.gameObject);
            purifyBtn.targetGraphic = purifyRect.GetComponent<UnityEngine.UI.Image>();
            purifyBtn.transition = UnityEngine.UI.Selectable.Transition.None;
            TMP_Text purifyLbl = Label("Label", purifyRect, null, 18f, 8f, 6f, 264f, 50f);
            purifyLbl.alignment = TextAlignmentOptions.Center; purifyLbl.color = new Color(0.75f, 0.92f, 1f, 1f);
            purifyLbl.textWrappingMode = TextWrappingModes.Normal; purifyLbl.enableAutoSizing = true; purifyLbl.fontSizeMin = 13f; purifyLbl.fontSizeMax = 18f;

            RectTransform empowerRect = Plate("EmpowerButton", panel, new Vector2(280f, 62f));
            empowerRect.anchoredPosition = new Vector2(340f, -560f);
            empowerRect.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
            var empowerBtn = Component<UnityEngine.UI.Button>(empowerRect.gameObject);
            empowerBtn.targetGraphic = empowerRect.GetComponent<UnityEngine.UI.Image>();
            empowerBtn.transition = UnityEngine.UI.Selectable.Transition.None;
            TMP_Text empowerLbl = Label("Label", empowerRect, null, 18f, 8f, 6f, 264f, 50f);
            empowerLbl.alignment = TextAlignmentOptions.Center; empowerLbl.color = new Color(1f, 0.82f, 0.30f, 1f);
            empowerLbl.textWrappingMode = TextWrappingModes.Normal; empowerLbl.enableAutoSizing = true; empowerLbl.fontSizeMin = 13f; empowerLbl.fontSizeMax = 18f;

            RectTransform sacrificeRect = Plate("SacrificeButton", panel, new Vector2(280f, 62f));
            sacrificeRect.anchoredPosition = new Vector2(640f, -560f);
            sacrificeRect.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
            var sacrificeBtn = Component<UnityEngine.UI.Button>(sacrificeRect.gameObject);
            sacrificeBtn.targetGraphic = sacrificeRect.GetComponent<UnityEngine.UI.Image>();
            sacrificeBtn.transition = UnityEngine.UI.Selectable.Transition.None;
            TMP_Text sacrificeLbl = Label("Label", sacrificeRect, null, 17f, 8f, 6f, 264f, 50f);
            sacrificeLbl.alignment = TextAlignmentOptions.Center; sacrificeLbl.color = Palette.Danger;
            sacrificeLbl.textWrappingMode = TextWrappingModes.Normal; sacrificeLbl.enableAutoSizing = true; sacrificeLbl.fontSizeMin = 13f; sacrificeLbl.fontSizeMax = 17f;

            RectTransform cancelRect = Plate("CancelButton", panel, new Vector2(280f, 56f));
            cancelRect.anchoredPosition = new Vector2(340f, -660f);
            cancelRect.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
            var cancelBtn = Component<UnityEngine.UI.Button>(cancelRect.gameObject);
            cancelBtn.targetGraphic = cancelRect.GetComponent<UnityEngine.UI.Image>();
            cancelBtn.transition = UnityEngine.UI.Selectable.Transition.None;
            TMP_Text cancelLbl = Label("Label", cancelRect, null, 22f, 8f, 6f, 264f, 44f);
            cancelLbl.alignment = TextAlignmentOptions.Center; cancelLbl.color = Palette.Text;

            var view = Component<PurificationShrineView>(canvas.gameObject);
            Set(view, "modalLayer", layer.gameObject);
            Set(view, "promptRoot", promptRoot);
            Set(view, "promptLabel", promptLabel);
            Set(view, "titleText", title);
            Set(view, "subtitleText", subtitle);
            Set(view, "purifyButton", purifyBtn);
            Set(view, "purifyLabel", purifyLbl);
            Set(view, "empowerButton", empowerBtn);
            Set(view, "empowerLabel", empowerLbl);
            Set(view, "sacrificeButton", sacrificeBtn);
            Set(view, "sacrificeLabel", sacrificeLbl);
            Set(view, "cancelButton", cancelBtn);
            Set(view, "cancelLabel", cancelLbl);
            Set(view, "strings", strings);
            Set(view, "eventSystemGuard", guard);

            var so = new SerializedObject(view);
            SetObjectArray(so, "cardRowRoots", cardRows);
            SetObjectArray(so, "cardSelectButtons", cardButtons);
            SetObjectArray(so, "cardRowBorders", cardBorders);
            SetObjectArray(so, "cardNameTexts", cardNames);
            SetObjectArray(so, "cardStatusTexts", cardStatuses);
            so.ApplyModifiedPropertiesWithoutUndo();

            layer.SetAsLastSibling();
            layer.gameObject.SetActive(false);
        }

        private static void BuildRunStatsSidebar(RectTransform layer, RectTransform canvas)
        {
            // Render above PauseMenu's Scrim (sortingOrder 200) so stats remain clearly visible in the ESC pause menu.
            Canvas layerCanvas = Component<Canvas>(layer.gameObject);
            layerCanvas.overrideSorting = true;
            layerCanvas.sortingOrder = 210;

            RectTransform panel = Plate("RunStatsSidebar", layer, new Vector2(310f, 700f));
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(1f, 0.5f);
            panel.anchoredPosition = new Vector2(-24f, 0f);
            panel.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;

            TMP_Text header = Label("Header", panel, null, 22f, 16f, 14f, 278f, 32f);
            header.alignment = TextAlignmentOptions.Center;
            header.color = Palette.Focus;
            header.fontStyle = FontStyles.Bold | FontStyles.UpperCase;
            Image("HeaderRule", panel, null, Palette.Accent, 24f, 50f, 262f, 2f);

            int statCount = RunStatsSidebarView.StatRowCount;
            var statNames = new TMP_Text[statCount];
            var statValues = new TMP_Text[statCount];
            for (int i = 0; i < statCount; i++)
            {
                float y = 60f + i * 34f;
                if ((i & 1) == 0) Image("StatBand" + i, panel, null, Palette.RowBand, 12f, y, 286f, 30f);
                TMP_Text name = Label("StatName" + i, panel, null, 16f, 18f, y + 2f, 182f, 26f);
                name.color = Palette.Text;
                TMP_Text val = Label("StatVal" + i, panel, null, 17f, 202f, y + 2f, 90f, 26f);
                val.alignment = TextAlignmentOptions.MidlineRight;
                val.fontStyle = FontStyles.Bold;
                val.color = Palette.Focus;
                statNames[i] = name;
                statValues[i] = val;
            }

            Image("SetsRule", panel, null, theme.Border, 24f, 476f, 262f, 2f);
            TMP_Text setsHeader = Label("SetsHeader", panel, null, 18f, 16f, 488f, 278f, 28f);
            setsHeader.alignment = TextAlignmentOptions.Center;
            setsHeader.color = Palette.Focus;
            setsHeader.fontStyle = FontStyles.Bold | FontStyles.UpperCase;

            int setCount = RetroFPS.Run.Cards.CardSetBonusCatalog.Count;
            var setNames = new TMP_Text[setCount];
            var setCounts = new TMP_Text[setCount];
            for (int i = 0; i < setCount; i++)
            {
                float y = 524f + i * 36f;
                if ((i & 1) == 0) Image("SetBand" + i, panel, null, Palette.RowBand, 12f, y, 286f, 32f);
                TMP_Text sName = Label("SetName" + i, panel, null, 16f, 18f, y + 3f, 196f, 26f);
                sName.fontStyle = FontStyles.Bold | FontStyles.UpperCase;
                TMP_Text sCount = Label("SetCount" + i, panel, null, 17f, 218f, y + 3f, 74f, 26f);
                sCount.alignment = TextAlignmentOptions.MidlineRight;
                sCount.fontStyle = FontStyles.Bold;
                setNames[i] = sName;
                setCounts[i] = sCount;
            }

            var view = Component<RunStatsSidebarView>(canvas.gameObject);
            Set(view, "panelRoot", panel.gameObject);
            Set(view, "headerText", header);
            Set(view, "setsHeaderText", setsHeader);
            Set(view, "strings", strings);
            var so = new SerializedObject(view);
            SetObjectArray(so, "statNameTexts", statNames);
            SetObjectArray(so, "statValueTexts", statValues);
            SetObjectArray(so, "setNameTexts", setNames);
            SetObjectArray(so, "setCountTexts", setCounts);
            so.ApplyModifiedPropertiesWithoutUndo();

            panel.gameObject.SetActive(false);
            layer.SetAsLastSibling();
        }

        private static void BuildInGameAltarModal(RectTransform layer, RectTransform canvas,
            GameObject promptRoot, TMP_Text promptLabel, HudEventSystemGuard guard)
        {
            var backdrop = Image("Backdrop", layer, null, theme.DeathOverlay, 0, 0, 0, 0);
            Stretch(backdrop.rectTransform);
            backdrop.raycastTarget = true;

            AltarPanelView altarPanel = BuildAltarPanel(layer, strings);

            var view = Component<InGameAltarModalView>(canvas.gameObject);
            Set(view, "modalLayer", layer.gameObject);
            Set(view, "altarPanel", altarPanel);
            Set(view, "promptRoot", promptRoot);
            Set(view, "promptLabel", promptLabel);
            Set(view, "strings", strings);
            Set(view, "eventSystemGuard", guard);

            layer.SetAsLastSibling();
            layer.gameObject.SetActive(false);
        }

        private static AltarPanelView BuildAltarPanel(RectTransform layer, StringTable altarStrings)
        {
            RectTransform panel = Rect("AltarPanel", layer);
            panel.anchorMin = panel.anchorMax = panel.pivot = Vector2.one * 0.5f;
            panel.anchoredPosition = Vector2.zero; panel.sizeDelta = new Vector2(1180f, 820f);
            var blocker = Component<UnityEngine.UI.Image>(panel.gameObject);
            blocker.color = new Color(0f, 0f, 0f, 0.92f); blocker.raycastTarget = true;
            RectTransform plate = Plate("PanelPlate", panel, new Vector2(1180f, 820f));
            plate.SetAsFirstSibling();

            RetireLabels(panel,
                "RowBand0", "RowBand1", "RowBand2", "RowBand3", "RowBand4",
                "Name0", "Name1", "Name2", "Name3", "Name4",
                "Desc0", "Desc1", "Desc2", "Desc3", "Desc4",
                "Buy0", "Buy1", "Buy2", "Buy3", "Buy4");

            TMP_Text title = Label("Title", panel, null, 42f, 40f, 18f, 1100f, 56f);
            title.font = Palette.TitleFont; title.alignment = TextAlignmentOptions.Center; title.color = Palette.Focus;
            TMP_Text balance = Label("ShardsBalance", panel, null, 22f, 40f, 76f, 1100f, 30f);
            balance.alignment = TextAlignmentOptions.Center; balance.color = new Color(1f, 0.80f, 0.32f);
            Image("TitleRule", panel, null, Palette.Accent, 390f, 110f, 400f, theme.BannerRuleHeight);

            const int tabCount = 4;
            var tabButtons = new UnityEngine.UI.Button[tabCount];
            var tabLabels = new TMP_Text[tabCount];
            for (int t = 0; t < tabCount; t++)
            {
                float x = 36f + t * 280f;
                RectTransform tabRect = Plate("Tab" + t, panel, new Vector2(268f, 44f));
                tabRect.anchoredPosition = new Vector2(x, -122f);
                tabRect.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
                var tabBtn = Component<UnityEngine.UI.Button>(tabRect.gameObject);
                tabBtn.targetGraphic = tabRect.GetComponent<UnityEngine.UI.Image>();
                tabBtn.transition = UnityEngine.UI.Selectable.Transition.None;
                TMP_Text tabLabel = Label("Label", tabRect, null, 18f, 8f, 4f, 252f, 36f);
                tabLabel.alignment = TextAlignmentOptions.Center; tabLabel.color = Palette.Text;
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
                float y = 180f + i * 90f;
                RectTransform rowRoot = At("Row" + i, panel, 36f, y, 1108f, 84f);
                rowRoots[i] = rowRoot.gameObject;
                if ((i & 1) == 0) Image("RowBand", rowRoot, null, Palette.RowBand, 0f, 0f, 1108f, 84f);
                TMP_Text name = Label("Name", rowRoot, null, 22f, 16f, 4f, 740f, 30f);
                name.color = Palette.Focus;
                TMP_Text desc = Label("Desc", rowRoot, null, 18f, 16f, 36f, 740f, 42f);
                desc.color = Palette.Text; desc.textWrappingMode = TextWrappingModes.Normal;

                RectTransform buyRect = Plate("Buy", rowRoot, new Vector2(280f, 58f));
                buyRect.anchoredPosition = new Vector2(812f, -13f);
                buyRect.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
                var buyBtn = Component<UnityEngine.UI.Button>(buyRect.gameObject);
                buyBtn.targetGraphic = buyRect.GetComponent<UnityEngine.UI.Image>();
                buyBtn.transition = UnityEngine.UI.Selectable.Transition.None;
                TMP_Text cost = Label("Cost", buyRect, null, 20f, 10f, 5f, 260f, 48f);
                cost.alignment = TextAlignmentOptions.Center; cost.color = Palette.Focus;
                buyButtons[i] = buyBtn; nameTexts[i] = name; descTexts[i] = desc; costTexts[i] = cost;
            }

            RectTransform backRect = Plate("BackButton", panel, new Vector2(320f, 60f));
            backRect.anchoredPosition = new Vector2(430f, -734f);
            backRect.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
            var backBtn = Component<UnityEngine.UI.Button>(backRect.gameObject);
            backBtn.targetGraphic = backRect.GetComponent<UnityEngine.UI.Image>();
            backBtn.transition = UnityEngine.UI.Selectable.Transition.None;
            TMP_Text backLabel = Label("Label", backRect, null, 24f, 12f, 6f, 296f, 48f);
            backLabel.alignment = TextAlignmentOptions.Center; backLabel.color = Palette.Text;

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
                UnityEngine.UI.Selectable up = i == 0 ? (UnityEngine.UI.Selectable)tabButtons[0] : buyButtons[i - 1];
                UnityEngine.UI.Selectable down = i == count - 1 ? (UnityEngine.UI.Selectable)backBtn : buyButtons[i + 1];
                buyButtons[i].navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.Explicit, selectOnUp = up, selectOnDown = down };
            }
            backBtn.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.Explicit, selectOnUp = buyButtons[count - 1], selectOnDown = tabButtons[0] };

            var altarView = Component<AltarPanelView>(panel.gameObject);
            Set(altarView, "strings", altarStrings);
            Set(altarView, "panelRoot", panel.gameObject);
            Set(altarView, "titleText", title);
            Set(altarView, "shardsBalanceText", balance);
            Set(altarView, "backButton", backBtn);
            Set(altarView, "backLabel", backLabel);
            var so = new SerializedObject(altarView);
            SetObjectArray(so, "tabButtons", tabButtons);
            SetObjectArray(so, "tabLabels", tabLabels);
            SetObjectArray(so, "rowRoots", rowRoots);
            SetObjectArray(so, "buyButtons", buyButtons);
            SetObjectArray(so, "nameTexts", nameTexts);
            SetObjectArray(so, "descTexts", descTexts);
            SetObjectArray(so, "costTexts", costTexts);
            so.ApplyModifiedPropertiesWithoutUndo();
            panel.gameObject.SetActive(false);
            return altarView;
        }

        private static void SetObjectArray<T>(SerializedObject so, string property, T[] values) where T : Object
        {
            SerializedProperty prop = so.FindProperty(property);
            prop.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        private static void WirePlayerPrefab(GameObject player)
        {
            WirePlayer(player);
        }

        private static void WirePlayer(GameObject player)
        {
            EnsurePlayerHudWiring(player);
            PauseMenuBuilder.EnsurePlayerPauseWiring(player);
        }

        /// <summary>Repairs only Player HUD ownership and references, without rebuilding assets or saving scenes.</summary>
        internal static void EnsurePlayerHudWiring(GameObject player)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            config = AssetDatabase.LoadAssetAtPath<HudConfig>(Data + "HudConfig_Default.asset");
            if (config == null) throw new InvalidOperationException("Build Combat HUD before wiring Player.");
            HudBindings bindings = SinglePlayerComponent<HudBindings>(player);
            SinglePlayerComponent<RetroFPS.Player.PlayerEnergy>(player);
            SinglePlayerComponent<RetroFPS.Player.PlayerRelicController>(player);
            GameObject hud = SingleNestedPrefab(player, AssetDatabase.LoadAssetAtPath<GameObject>(HudPath));
            hud.name = "CombatHud"; hud.transform.localPosition = Vector3.zero; hud.transform.localRotation = Quaternion.identity; hud.transform.localScale = Vector3.one;
            Set(bindings, "health", player.GetComponent<PlayerHealth>()); Set(bindings, "movement", player.GetComponent<PlayerMovement>());
            Set(bindings, "parry", player.GetComponent<PlayerParryController>()); Set(bindings, "weapons", player.GetComponent<WeaponController>());
            Set(bindings, "ammo", player.GetComponent<PlayerAmmoInventory>()); Set(bindings, "config", config); Set(bindings, "hud", hud);
            Set(bindings, "healthView", hud.GetComponentInChildren<HealthHudView>(true)); Set(bindings, "abilityView", hud.GetComponentInChildren<AbilityHudView>(true));
            Set(bindings, "weaponView", hud.GetComponentInChildren<WeaponAmmoHudView>(true)); Set(bindings, "encounterView", hud.GetComponentInChildren<EncounterRunHudView>(true));
            Set(bindings, "bossView", hud.GetComponentInChildren<BossBarView>(true));
            Set(bindings, "bannerView", hud.GetComponentInChildren<HudBannerView>(true)); Set(bindings, "deathView", hud.GetComponentInChildren<TrueDeathView>(true));
            Set(bindings, "floorSummaryView", hud.GetComponentInChildren<FloorSummaryView>(true));
            Set(bindings, "pauseRuntime", player.GetComponent<RetroFPS.Pause.PauseRuntime>());
            Set(bindings, "cardOfferView", hud.GetComponentInChildren<CardOfferView>(true));
            Set(bindings, "activeCardsView", hud.GetComponentInChildren<ActiveCardsHudView>(true));
            var feedback = Component<PlayerDamageFeedback>(player); Set(feedback, "hudConfig", config);
            var debug = Component<PlayerDebugHUD>(player); Set(debug, "hudConfig", config); Set(debug, "showHUD", false);
            string[] sources = { "health", "movement", "parry", "weapons", "ammo" };
            foreach (string source in sources)
                if (new SerializedObject(bindings).FindProperty(source).objectReferenceValue == null) throw new InvalidOperationException("Player is missing HUD source: " + source);
        }

        // Retain the first authored instance (and its local IDs); later duplicates are builder debris.
        internal static GameObject SingleNestedPrefab(GameObject player, GameObject prefab)
        {
            if (prefab == null) throw new InvalidOperationException("Required nested prefab is missing.");
            string path = AssetDatabase.GetAssetPath(prefab);
            GameObject retained = null;
            for (int i = 0; i < player.transform.childCount;)
            {
                GameObject child = player.transform.GetChild(i).gameObject;
                if (PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(child) != path) { i++; continue; }
                if (retained == null) { retained = child; i++; }
                else Object.DestroyImmediate(child);
            }
            return retained != null ? retained : (GameObject)PrefabUtility.InstantiatePrefab(prefab, player.transform);
        }

        internal static T SinglePlayerComponent<T>(GameObject player) where T : Component
        {
            T retained = Component<T>(player);
            foreach (T candidate in player.GetComponentsInChildren<T>(true))
                if (candidate != retained) Object.DestroyImmediate(candidate);
            return retained;
        }

        private static void WireDirectorPrefab(GameObject root)
        {
            var handler = Component<RunRestartHandler>(root); Set(handler, "director", root.GetComponent<RunDirector>());
        }

        private static void EnsureSampleDirector()
        {
            Scene originalActive = SceneManager.GetActiveScene();
            Scene scene = SceneManager.GetSceneByPath(SamplePath); bool opened = !scene.IsValid() || !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(SamplePath, OpenSceneMode.Additive);
            try
            {
                int count = 0;
                foreach (GameObject root in scene.GetRootGameObjects()) count += root.GetComponentsInChildren<RunDirector>(true).Length;
                if (count > 1) throw new InvalidOperationException("SampleScene already contains multiple RunDirectors; resolve them without deleting authored objects.");
                if (count == 0)
                {
                    PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(DirectorPath), scene);
                    EditorSceneManager.MarkSceneDirty(scene);
                    if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Cannot save SampleScene.");
                }
            }
            finally
            {
                if (opened) EditorSceneManager.CloseScene(scene, true);
                if (originalActive.IsValid() && originalActive.isLoaded) SceneManager.SetActiveScene(originalActive);
            }
        }

        private static void EditPrefab(string path, Action<GameObject> edit)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try { string before = Fingerprint(root); edit(root); if (before != Fingerprint(root)) Save(root, path); }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        private static string Fingerprint(GameObject root)
        {
            var result = new StringBuilder();
            foreach (Component component in root.GetComponentsInChildren<Component>(true))
            {
                if (component == null) continue;
                result.Append(EditorJsonUtility.ToJson(component)); result.Append(EditorJsonUtility.ToJson(component.gameObject));
                // ToJson does not reflect object-reference changes, so fold references in explicitly.
                SerializedProperty it = new SerializedObject(component).GetIterator();
                while (it.NextVisible(true))
                    if (it.propertyType == SerializedPropertyType.ObjectReference)
                    { Object reference = it.objectReferenceValue; result.Append(it.propertyPath).Append('=').Append(reference == null ? "null" : reference.GetType().Name + ":" + reference.name).Append(';'); }
            }
            return result.ToString();
        }
        private static void Save(GameObject root, string path)
        {
            foreach (Component component in root.GetComponentsInChildren<Component>(true))
                if (component != null && PrefabUtility.IsPartOfPrefabInstance(component))
                { PrefabUtility.RecordPrefabInstancePropertyModifications(component); PrefabUtility.RecordPrefabInstancePropertyModifications(component.gameObject); }
            PrefabUtility.SaveAsPrefabAsset(root, path, out bool success);
            if (!success) throw new InvalidOperationException("Cannot save prefab: " + path);
        }
        private static T Asset<T>(string path) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) { asset = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(asset, path); }
            return asset;
        }
        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int split = path.LastIndexOf('/'); EnsureFolder(path.Substring(0, split)); AssetDatabase.CreateFolder(path.Substring(0, split), path.Substring(split + 1));
        }
        private static InputActionReference ActionReference(string name)
        {
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(ActionsPath))
                if (asset is InputActionReference reference && reference.action != null && reference.action.actionMap.name == "UI" && reference.action.name == name) return reference;
            return null;
        }
        private static T Component<T>(GameObject root) where T : Component
        { T component = root.GetComponent<T>(); return component != null ? component : root.AddComponent<T>(); }
        private static void Style(Object view) { Set(view, "config", config); Set(view, "theme", theme); }
        private static RectTransform Rect(string name, Transform parent)
        {
            Transform existing = parent.Find(name);
            if (existing != null) return (RectTransform)existing;
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform; rect.SetParent(parent, false); return rect;
        }
        private static void Stretch(RectTransform rect)
        { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero; }
        private static RectTransform At(string name, Transform parent, float x, float y, float width, float height)
        {
            RectTransform rect = Rect(name, parent); rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y); rect.sizeDelta = new Vector2(width, height); return rect;
        }
        private static RectTransform Corner(string name, Transform parent, Vector2 anchor, Vector2 size)
        {
            RectTransform rect = Rect(name, parent); rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = Vector2.zero; rect.sizeDelta = size; return rect;
        }
        private static RectTransform Plate(string name, Transform parent, Vector2 size)
        {
            RectTransform rect = At(name, parent, 0, 0, size.x, size.y);
            // Separate tinted layers keep palette swaps in theme data, including the border and opaque bar tracks.
            var border = Component<UnityEngine.UI.Image>(rect.gameObject); border.sprite = theme.Plate;
            border.color = theme.Border; border.type = UnityEngine.UI.Image.Type.Sliced; border.pixelsPerUnitMultiplier = 1f / 3f; border.raycastTarget = false;
            var inner = Image("Backing", rect, theme.Plate, Palette.Background, 3, 3, size.x - 6, size.y - 6);
            Stretch(inner.rectTransform); inner.rectTransform.offsetMin = new Vector2(3, 3); inner.rectTransform.offsetMax = new Vector2(-3, -3);
            Color color = Palette.Background; color.a = config.PlateAlpha; inner.color = color;
            inner.type = UnityEngine.UI.Image.Type.Sliced; inner.pixelsPerUnitMultiplier = 1f / 3f;
            // Border-only source prevents stacking a second opaque backing behind the 0.90 plate.
            border.fillCenter = false;
            inner.transform.SetAsFirstSibling(); return rect;
        }
        private static UnityEngine.UI.Image Image(string name, Transform parent, Sprite sprite, Color color, float x, float y, float width, float height)
        {
            RectTransform rect = At(name, parent, x, y, width, height);
            var image = Component<UnityEngine.UI.Image>(rect.gameObject); image.sprite = sprite; image.color = color; image.raycastTarget = false; return image;
        }
        private static UnityEngine.UI.Image Bar(string name, Transform parent, float x, float y, float width, float height, Color color)
        {
            var outline = Image(name, parent, theme.BarTrack, Palette.Text, x, y, width, height);
            var track = Image("Track", outline.transform, theme.BarTrack, theme.Track, 3, 3, width - 6, Mathf.Max(1, height - 6));
            if (height <= 6) { track.rectTransform.sizeDelta = new Vector2(width - 6, height - 2); track.rectTransform.anchoredPosition = new Vector2(3, -1); }
            var fill = Image("Fill", track.transform, theme.BarFill, color, 0, 0, width - 6, Mathf.Max(1, height - 6));
            Stretch(fill.rectTransform); fill.type = UnityEngine.UI.Image.Type.Filled; fill.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal; return fill;
        }
        private static void Radial(UnityEngine.UI.Image image)
        { image.type = UnityEngine.UI.Image.Type.Filled; image.fillMethod = UnityEngine.UI.Image.FillMethod.Radial360; image.fillOrigin = 2; }
        private static RectTransform Chip(string name, Transform parent, float x, float y, float width, float height, string key, float size)
        {
            var chip = Image(name, parent, theme.Chip, Palette.Danger, x, y, width, height); chip.type = UnityEngine.UI.Image.Type.Sliced;
            TMP_Text text = Label("Text", chip.transform, key, size, 3, 0, width - 6, height); text.color = Palette.Background; text.alignment = TextAlignmentOptions.Center;
            return chip.rectTransform;
        }
        // Obsolete text leaves have no live bindings; remove them from the generated prefab.
        private static void RetireLabels(Transform parent, params string[] names)
        {
            for (int i = 0; i < names.Length; i++)
            {
                Transform child = parent.Find(names[i]);
                if (child != null) Object.DestroyImmediate(child.gameObject);
            }
        }
        private static TMP_Text Label(string name, Transform parent, string key, float size, float x, float y, float width, float height)
        {
            RectTransform rect = At(name, parent, x, y, width, height);
            var label = Component<TextMeshProUGUI>(rect.gameObject); label.font = Palette.UiFont; label.fontSize = size;
            label.fontStyle = FontStyles.Bold; label.color = Palette.Text; label.raycastTarget = false;
            label.enableAutoSizing = false; label.fontSizeMin = theme.MinimumTextSize; label.fontSizeMax = size;
            label.characterSpacing = size == theme.LabelSize ? theme.LabelTracking : 0f;
            label.textWrappingMode = TextWrappingModes.NoWrap; label.overflowMode = TextOverflowModes.Ellipsis; label.alignment = TextAlignmentOptions.MidlineLeft;
            label.vertexBufferAutoSizeReduction = false; label.richText = true;
            label.gameObject.SetActive(true);
            label.text = string.Empty;
            if (key != null)
            {
                var localized = Component<LocalizedText>(rect.gameObject); Set(localized, "strings", strings); Set(localized, "key", key); Set(localized, "label", label);
                // Runtime labels resolve the table on enable; prefab text contains no hardcoded copy.
            }
            return label;
        }
        private static void Set(Object target, string property, Object value)
        { var so = new SerializedObject(target); so.FindProperty(property).objectReferenceValue = value; so.ApplyModifiedPropertiesWithoutUndo(); }
        private static void Set(Object target, string property, string value)
        { var so = new SerializedObject(target); so.FindProperty(property).stringValue = value; so.ApplyModifiedPropertiesWithoutUndo(); }
        private static void Set(Object target, string property, bool value)
        { var so = new SerializedObject(target); so.FindProperty(property).boolValue = value; so.ApplyModifiedPropertiesWithoutUndo(); }
    }
}
