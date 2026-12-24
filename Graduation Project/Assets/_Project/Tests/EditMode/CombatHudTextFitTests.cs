using NUnit.Framework;
using System.Globalization;
using RetroFPS.Settings;
using RetroFPS.Tests.EditMode;
using RetroFPS.UI.HUD;
using RetroFPS.UI.Menu;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace RetroFPS.Tests
{
    /// <summary>
    /// Regression: the health number (48px) sat in a 49px Ellipsis box; TMP hides a line that
    /// does not fit vertically, so the HUD showed no health value at all.
    /// </summary>
    public class CombatHudTextFitTests
    {
        private const string PrefabPath = "Assets/_Project/Prefabs/UI/CombatHud/CombatHud.prefab";
        private const float MinLineHeightRatio = 1.2f;

        [Test]
        public void ClippingLabels_AreTallEnoughForOneLine()
        {
            // Arrange
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null) Assert.Ignore("Run RetroFPS/Build Combat HUD first; the prefab is generated.");
            TMP_Text[] labels = prefab.GetComponentsInChildren<TMP_Text>(true);

            // Act + Assert
            foreach (TMP_Text label in labels)
            {
                bool clips = label.overflowMode == TextOverflowModes.Ellipsis || label.overflowMode == TextOverflowModes.Truncate;
                if (!clips) continue;
                float height = ((RectTransform)label.transform).rect.height;
                Assert.GreaterOrEqual(height, label.fontSize * MinLineHeightRatio,
                    label.name + " under " + label.transform.parent.name + " cannot fit one line and would render blank.");
            }
        }

        /// <summary>Measures authored boxes with real TMP layout for both complete translations.</summary>
        [TestCase(LanguageSetting.Turkish)]
        [TestCase(LanguageSetting.English)]
        public void LocalizedStaticAndDynamicCopyFitsItsAuthoredBox(LanguageSetting language)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.That(prefab, Is.Not.Null, "The authored CombatHud prefab is required.");
            var table = LocalizationHudTestContext.CreateTable();
            var canvas = new GameObject("HUD text fit", typeof(RectTransform), typeof(Canvas));
            var textObject = new GameObject("Measured text", typeof(RectTransform), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(canvas.transform, false);
            var measured = textObject.GetComponent<TextMeshProUGUI>();
            try
            {
                bool measuredCounterVerdict = false;
                foreach (LocalizedText localized in prefab.GetComponentsInChildren<LocalizedText>(true))
                {
                    string key = (string)LocalizationHudTestContext.Get(localized, "key");
                    TMP_Text source = (TMP_Text)LocalizationHudTestContext.Get(localized, "label");
                    if (source == null) source = localized.GetComponent<TMP_Text>();
                    // Dynamic labels have no static key and are measured against their templates below.
                    if (string.IsNullOrEmpty(key)) continue;
                    if (key == "hud.parry.label")
                    {
                        measuredCounterVerdict = true;
                        Assert.That(table.Get(key, language), Is.EqualTo(language == LanguageSetting.Turkish ? "HÜKÜM" : "PARRY"));
                    }
                    CheckFit(source, table.Get(key, language), measured, key == "hud.araf.warning" ? 2 : 1);
                }
                Assert.That(measuredCounterVerdict, Is.True, "Counter-Verdict must be measured in its authored label box.");
                var ability = prefab.GetComponentInChildren<AbilityHudView>(true);
                TMP_Text willCounter = (TMP_Text)LocalizationHudTestContext.Get(ability, "dashCurrent");
                string willTemplate = table.Get("hud.dash.counter", language);
                Assert.That(willTemplate, Is.EqualTo(language == LanguageSetting.Turkish ? "\u0130RADE {0}/{1}" : "WILL {0}/{1}"));
                CheckFit(willCounter, string.Format(CultureInfo.InvariantCulture, willTemplate, 3, 3), measured, 1);
                CheckFit(willCounter, string.Format(CultureInfo.InvariantCulture, willTemplate, 6, 6), measured, 1);
                FitKeys(ability, "parryState", "hud.parry.ready", "hud.parry.active", "hud.parry.cooldown", "hud.parry.success");
                var weapon = prefab.GetComponentInChildren<WeaponAmmoHudView>(true);
                FitKeys(weapon, "weaponName", "hud.weapon.RepeaterArbalest", "hud.weapon.ExecutionerBlade", "hud.weapon.GothicShotgun");
                FitKeys(weapon, "warningText", "hud.ammo.empty", "hud.symbol.warning");
                var encounter = prefab.GetComponentInChildren<EncounterRunHudView>(true);
                FitKeys(encounter, "waveText", "hud.wave.counter"); FitKeys(encounter, "remainingText", "hud.wave.remaining");
                FitKeys(encounter, "roomsText", "hud.araf.seals"); FitKeys(encounter, "chargeText", "hud.araf.ready", "hud.araf.used");
                var banner = prefab.GetComponentInChildren<HudBannerView>(true);
                var boss = prefab.GetComponentInChildren<BossBarView>(true);
                Assert.That(boss, Is.Not.Null, "Rebuild Combat HUD to include BossBarView.");
                FitKeys(boss, "nameText", "boss.judge.name");
                FitKeys(banner, "firstLine", "hud.banner.arenaSealed", "hud.banner.arenaCleared", "hud.banner.wave", "hud.banner.waveCleared");
                FitKeys(banner, "secondLine", "hud.banner.wave", "hud.banner.waveCleared");
                var offer = prefab.GetComponentInChildren<CardOfferView>(true);
                Assert.That(offer, Is.Not.Null, "Rebuild Combat HUD to include card offers.");
                var choice = (CardOfferChoiceView)LocalizationHudTestContext.Get(offer, "first");
                var cardBanner = prefab.GetComponentInChildren<CardAcquiredBannerView>(true);
                var active = prefab.GetComponentInChildren<ActiveCardsHudView>(true);
                var rows = (TMP_Text[])LocalizationHudTestContext.Get(active, "rows");
                string[] cardIds =
                {
                    "blood_debt", "starving_steel", "last_breath", "bone_wings", "brimming_chalice", "glutton_barrel",
                    "executioners_oath", "bell_tower", "mercury_step", "hollow_saint", "death_sentence"
                };
                foreach (string id in cardIds)
                {
                    string prefix = "hud.card." + id;
                    string name = table.Get(prefix + ".name", language);
                    CheckFit(choice.NameText, name, measured, 1);
                    CheckFit(choice.BoonText, table.Get(prefix + ".boon", language), measured, 3);
                    CheckFit(choice.CurseText, table.Get(prefix + ".curse", language), measured, 2);
                    CheckFit(choice.FlavorText, table.Get(prefix + ".flavor", language), measured, 3);
                    foreach (TMP_Text row in rows) CheckFit(row, name, measured, 1);
                    CheckFit((TMP_Text)LocalizationHudTestContext.Get(cardBanner, "label"),
                        string.Format(CultureInfo.InvariantCulture, table.Get("hud.card.acquired.banner", language), name), measured, 1);
                }

                void FitKeys(object view, string field, params string[] keys)
                {
                    TMP_Text source = (TMP_Text)LocalizationHudTestContext.Get(view, field);
                    foreach (string key in keys)
                        CheckFit(source, string.Format(CultureInfo.InvariantCulture, table.Get(key, language), 999, 999), measured, 1);
                }
            }
            finally { Object.DestroyImmediate(canvas); Object.DestroyImmediate(table); }
        }

        private static void CheckFit(TMP_Text source, string text, TMP_Text measured, int maxLines)
        {
            Assert.That(source, Is.Not.Null);
            measured.rectTransform.sizeDelta = source.rectTransform.rect.size;
            measured.font = source.font; measured.fontSize = source.fontSize; measured.fontStyle = source.fontStyle;
            measured.enableAutoSizing = false; measured.richText = source.richText;
            measured.characterSpacing = source.characterSpacing; measured.wordSpacing = source.wordSpacing;
            measured.lineSpacing = source.lineSpacing; measured.margin = source.margin;
            measured.textWrappingMode = source.textWrappingMode; measured.overflowMode = TextOverflowModes.Overflow;
            measured.text = text; measured.ForceMeshUpdate(true, true);
            string detail = source.transform.parent.name + "/" + source.name + ": " + text;
            Vector2 preferred = measured.GetPreferredValues(text, source.rectTransform.rect.width, float.PositiveInfinity);
            Assert.That(preferred.x, Is.LessThanOrEqualTo(source.rectTransform.rect.width + 1f), detail + " clips horizontally");
            Assert.That(preferred.y, Is.LessThanOrEqualTo(source.rectTransform.rect.height + 1f), detail + " clips vertically");
            Assert.That(measured.textInfo.lineCount, Is.LessThanOrEqualTo(maxLines), detail + " exceeds its line budget");
            Assert.That(source.fontSize, Is.GreaterThanOrEqualTo(20f), detail + " violates the HUD font floor");
        }
    }
}
