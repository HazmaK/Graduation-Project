using NUnit.Framework;
using RetroFPS.Settings;
using RetroFPS.Tests.EditMode;
using UnityEditor;
using UnityEngine;

namespace RetroFPS.Tests
{
    public sealed class CardHudStringTests
    {
        /// <summary>The shipped bilingual table describes every rebalanced boon and curse accurately.</summary>
        [TestCase("hud.card.blood_debt.boon", "Tüm hasar +%25", "All damage +25%")]
        [TestCase("hud.card.blood_debt.curse", "Maksimum can -%20", "Max health -20%")]
        [TestCase("hud.card.starving_steel.boon", "Bıçak hasarı +%45, Kan Hasadı %75 fazla iyileştirir", "Blade damage +45%, Blood Harvest heals +75%")]
        [TestCase("hud.card.starving_steel.curse", "Düşmanlar can küresi düşürmez", "Enemies drop no health orbs")]
        [TestCase("hud.card.last_breath.boon", "Can yarının altındayken hasar +%45, hız +%18", "Below half health: damage +45%, speed +18%")]
        [TestCase("hud.card.last_breath.curse", "Tüm iyileşmeler -%30", "All healing -30%")]
        [TestCase("hud.card.bone_wings.boon", "İrade dolumu -%18, hız +%10", "Will recharge -18%, speed +10%")]
        [TestCase("hud.card.bone_wings.curse", "Alınan hasar +%14", "Damage taken +14%")]
        [TestCase("hud.card.brimming_chalice.boon", "Fazla can sınırı +40; fazla can varken atış hızı +%28", "Overheal cap +40; while overhealed, fire rate +28%")]
        [TestCase("hud.card.brimming_chalice.curse", "Can yarının altındayken iyileşmeler -%15", "Below half health: healing -15%")]
        [TestCase("hud.card.glutton_barrel.boon", "Atış hızı +%32", "Fire rate +32%")]
        [TestCase("hud.card.glutton_barrel.curse", "Toplanan cephane -%35", "Ammo pickups -35%")]
        [TestCase("hud.card.iron_hide.boon", "Alınan hasar -%18", "Damage taken -18%")]
        [TestCase("hud.card.iron_hide.curse", "İyileşmeler -%20", "Healing -20%")]
        [TestCase("hud.card.carrion_crow.boon", "Toplanan cephane +%60, tüm hasar +%10", "Ammo pickups +60%, all damage +10%")]
        [TestCase("hud.card.carrion_crow.curse", "Can küresi şansı -%30", "Health orb chance -30%")]
        [TestCase("hud.card.pilgrims_flask.boon", "İyileşmeler +%35, can küresi şansı +%40", "Healing +35%, health orb chance +40%")]
        [TestCase("hud.card.pilgrims_flask.curse", "Tüm hasar -%12", "All damage -12%")]
        [TestCase("hud.card.gilded_vein.boon", "Fazla can sınırı +65; fazla can varken alınan hasar -%25", "Overheal cap +65; while overhealed, damage taken -25%")]
        [TestCase("hud.card.gilded_vein.curse", "Maksimum can -%18", "Max health -18%")]
        [TestCase("hud.card.executioners_oath.boon", "Bıçak hasarı +%60, İrade dolumu -%18", "Blade damage +60%, Will recharge -18%")]
        [TestCase("hud.card.executioners_oath.curse", "Tüm hasar -%18", "All damage -18%")]
        [TestCase("hud.card.bell_tower.boon", "Atış hızı +%38, alınan hasar -%14", "Fire rate +38%, damage taken -14%")]
        [TestCase("hud.card.bell_tower.curse", "İrade dolumu +%22", "Will recharge +22%")]
        [TestCase("hud.card.judges_scale.boon", "Tüm hasar +%50", "All damage +50%")]
        [TestCase("hud.card.judges_scale.curse", "Alınan hasar +%35", "Damage taken +35%")]
        [TestCase("hud.card.hollow_saint.boon", "+1 Maks. İrade, İrade dolumu -%25, hız +%20", "+1 Max Will, Will recharge -25%, speed +20%")]
        [TestCase("hud.card.hollow_saint.curse", "Maksimum can -%20, iyileşmeler -%20", "Max health -20%, healing -20%")]
        [TestCase("hud.card.red_hour.boon", "Atış hızı +%35, bıçak hasarı +%40, hız +%12", "Fire rate +35%, blade damage +40%, speed +12%")]
        [TestCase("hud.card.red_hour.curse", "İyileşmeler -%25, can küresi şansı -%50", "Healing -25%, health orb chance -50%")]
        public void SerializedCardDescriptionsMatchRebalancedEffects(string key, string turkish, string english)
        {
            var table = AssetDatabase.LoadAssetAtPath<RetroFPS.UI.Menu.StringTable>(
                "Assets/_Project/Data/UI/StringTable_CombatHud_tr.asset");
            Assert.That(table, Is.Not.Null, "The production bilingual HUD table must be present.");
            Assert.That(table.Get(key, LanguageSetting.Turkish), Is.EqualTo(turkish), key);
            Assert.That(table.Get(key, LanguageSetting.English), Is.EqualTo(english), key);
        }

        [TestCase(LanguageSetting.Turkish)]
        [TestCase(LanguageSetting.English)]
        public void ProductionManifestContainsAllCardKeys(LanguageSetting language)
        {
            var table = LocalizationHudTestContext.CreateTable();
            try
            {
                string[] keys =
                {
                    "hud.card.title",
                    "hud.card.boon.label",
                    "hud.card.curse.label",
                    "hud.card.refuse",
                    "hud.card.hint",
                    "hud.card.acquired.banner",
                    "hud.card.strip.title",
                    "hud.card.rarity.common",
                    "hud.card.rarity.rare",
                    "hud.card.rarity.relic",
                    "hud.card.blood_debt.name",
                    "hud.card.blood_debt.boon",
                    "hud.card.blood_debt.curse",
                    "hud.card.blood_debt.flavor",
                    "hud.card.starving_steel.name",
                    "hud.card.starving_steel.boon",
                    "hud.card.starving_steel.curse",
                    "hud.card.starving_steel.flavor",
                    "hud.card.last_breath.name",
                    "hud.card.last_breath.boon",
                    "hud.card.last_breath.curse",
                    "hud.card.last_breath.flavor",
                    "hud.card.bone_wings.name",
                    "hud.card.bone_wings.boon",
                    "hud.card.bone_wings.curse",
                    "hud.card.bone_wings.flavor",
                    "hud.card.brimming_chalice.name",
                    "hud.card.brimming_chalice.boon",
                    "hud.card.brimming_chalice.curse",
                    "hud.card.brimming_chalice.flavor",
                    "hud.card.glutton_barrel.name",
                    "hud.card.glutton_barrel.boon",
                    "hud.card.glutton_barrel.curse",
                    "hud.card.glutton_barrel.flavor",
                    "hud.card.iron_hide.name",
                    "hud.card.iron_hide.boon",
                    "hud.card.iron_hide.curse",
                    "hud.card.iron_hide.flavor",
                    "hud.card.carrion_crow.name",
                    "hud.card.carrion_crow.boon",
                    "hud.card.carrion_crow.curse",
                    "hud.card.carrion_crow.flavor",
                    "hud.card.pilgrims_flask.name",
                    "hud.card.pilgrims_flask.boon",
                    "hud.card.pilgrims_flask.curse",
                    "hud.card.pilgrims_flask.flavor",
                    "hud.card.gilded_vein.name",
                    "hud.card.gilded_vein.boon",
                    "hud.card.gilded_vein.curse",
                    "hud.card.gilded_vein.flavor",
                    "hud.card.executioners_oath.name",
                    "hud.card.executioners_oath.boon",
                    "hud.card.executioners_oath.curse",
                    "hud.card.executioners_oath.flavor",
                    "hud.card.bell_tower.name",
                    "hud.card.bell_tower.boon",
                    "hud.card.bell_tower.curse",
                    "hud.card.bell_tower.flavor",
                    "hud.card.judges_scale.name",
                    "hud.card.judges_scale.boon",
                    "hud.card.judges_scale.curse",
                    "hud.card.judges_scale.flavor",
                    "hud.card.hollow_saint.name",
                    "hud.card.hollow_saint.boon",
                    "hud.card.hollow_saint.curse",
                    "hud.card.hollow_saint.flavor",
                    "hud.card.red_hour.name",
                    "hud.card.red_hour.boon",
                    "hud.card.red_hour.curse",
                    "hud.card.red_hour.flavor",
                };
                foreach (string key in keys)
                {
                    string text = table.Get(key, language);
                    Assert.That(text, Is.Not.Null.And.Not.Empty, key);
                    Assert.That(text, Does.Not.Contain(key), key + " returned a missing-key marker");
                    if (key == "hud.card.acquired.banner") Assert.That(text, Does.Contain("{0}"));
                }
            }
            finally { Object.DestroyImmediate(table); }
        }
    }
}
