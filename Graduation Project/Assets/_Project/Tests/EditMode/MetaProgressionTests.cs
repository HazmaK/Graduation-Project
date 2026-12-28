using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using RetroFPS.Meta;
using RetroFPS.Stats;
using UnityEngine;
using UnityEngine.TestTools;

namespace RetroFPS.Tests.EditMode
{
    /// <summary>Permanent upgrades, profile persistence, stat integration and run rewards.</summary>
    public sealed class MetaProgressionTests
    {
        private string _directory;
        private string ProfilePath => Path.Combine(_directory, "nested", "profile.json");

        [SetUp]
        public void SetUp()
        {
            MetaRuntime.ResetForTesting();
            _directory = Path.Combine(Path.GetTempPath(), "RetroFPS.MetaTests." + Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void TearDown()
        {
            MetaRuntime.ResetForTesting();
            if (Directory.Exists(_directory)) Directory.Delete(_directory, true);
        }

        [Test]
        public void UpgradeIdentifiers_MatchPersistentIndices()
        {
            Assert.That((int)MetaUpgradeId.FateDice, Is.EqualTo(0));
            Assert.That((int)MetaUpgradeId.WindStep, Is.EqualTo(1));
            Assert.That((int)MetaUpgradeId.ArafResilience, Is.EqualTo(2));
            Assert.That((int)MetaUpgradeId.KeenVerdict, Is.EqualTo(3));
            Assert.That((int)MetaUpgradeId.BloodVein, Is.EqualTo(4));
            Assert.That(MetaUpgradeIds.Count, Is.EqualTo(5));
            Assert.That(MetaProfileData.CurrentSchemaVersion, Is.EqualTo(2));
            Assert.That(MetaProfileData.MetaSourceId, Is.EqualTo(2000));
        }

        [TestCase(MetaUpgradeId.FateDice, 55, 180, 360, "fate_dice")]
        [TestCase(MetaUpgradeId.WindStep, 70, 200, 390, "wind_step")]
        [TestCase(MetaUpgradeId.ArafResilience, 75, 200, 380, "araf_resilience")]
        [TestCase(MetaUpgradeId.KeenVerdict, 85, 220, 420, "keen_verdict")]
        [TestCase(MetaUpgradeId.BloodVein, 60, 175, 350, "blood_vein")]
        public void Catalog_ReturnsExactCostsCapsAndLocalizationKeys(MetaUpgradeId id, int first, int second, int third, string key)
        {
            Assert.That(MetaUpgradeCatalog.MaxUpgradeLevel, Is.EqualTo(3));
            Assert.That(MetaUpgradeCatalog.GetMaxLevel(id), Is.EqualTo(3));
            Assert.That(MetaUpgradeCatalog.GetNextCost(id, 0), Is.EqualTo(first));
            Assert.That(MetaUpgradeCatalog.GetNextCost(id, 1), Is.EqualTo(second));
            Assert.That(MetaUpgradeCatalog.GetNextCost(id, 2), Is.EqualTo(third));
            Assert.That(MetaUpgradeCatalog.GetNextCost(id, -1), Is.EqualTo(-1));
            Assert.That(MetaUpgradeCatalog.GetNextCost(id, 3), Is.EqualTo(-1));
            Assert.That(MetaUpgradeCatalog.GetNextCost(id, int.MaxValue), Is.EqualTo(-1));
            Assert.That(MetaUpgradeCatalog.GetNameKey(id), Is.EqualTo("meta.upgrade." + key + ".name"));
            for (int level = 1; level <= 3; level++)
                Assert.That(MetaUpgradeCatalog.GetLevelDescKey(id, level), Is.EqualTo("meta.upgrade." + key + ".lv" + level));
            Assert.That(MetaUpgradeCatalog.GetLevelDescKey(id, 0), Is.Empty);
            Assert.That(MetaUpgradeCatalog.GetLevelDescKey(id, 4), Is.Empty);
        }

        [TestCase(MetaUpgradeId.FateDice, 55, 180, 360)]
        [TestCase(MetaUpgradeId.WindStep, 70, 200, 390)]
        [TestCase(MetaUpgradeId.ArafResilience, 75, 200, 380)]
        [TestCase(MetaUpgradeId.KeenVerdict, 85, 220, 420)]
        [TestCase(MetaUpgradeId.BloodVein, 60, 175, 350)]
        public void Purchase_ChargesEachLevelAndStopsAtCap(MetaUpgradeId id, int first, int second, int third)
        {
            var profile = new MetaProfileData();
            int totalCost = first + second + third;
            profile.AddSoulShards(totalCost + 1000);
            int[] costs = { first, second, third };
            int spent = 0;
            for (int level = 0; level < 3; level++)
            {
                Assert.That(profile.CanPurchase(id), Is.True);
                Assert.That(profile.TryPurchase(id), Is.True);
                spent += costs[level];
                Assert.That(profile.GetLevel(id), Is.EqualTo(level + 1));
                Assert.That(profile.SoulShards, Is.EqualTo(totalCost + 1000 - spent));
                Assert.That(profile.TotalSoulShardsEarned, Is.EqualTo(totalCost + 1000));
            }
            Assert.That(profile.CanPurchase(id), Is.False);
            Assert.That(profile.TryPurchase(id), Is.False);
            Assert.That(profile.SoulShards, Is.EqualTo(1000));
            for (int index = 0; index < MetaUpgradeIds.Count; index++)
                if ((MetaUpgradeId)index != id) Assert.That(profile.GetLevel((MetaUpgradeId)index), Is.Zero);
        }

        [TestCase(MetaUpgradeId.FateDice, 55)]
        [TestCase(MetaUpgradeId.WindStep, 70)]
        [TestCase(MetaUpgradeId.ArafResilience, 75)]
        [TestCase(MetaUpgradeId.KeenVerdict, 85)]
        [TestCase(MetaUpgradeId.BloodVein, 60)]
        public void Purchase_RequiresFullPriceAndAllowsExactBalance(MetaUpgradeId id, int price)
        {
            var profile = new MetaProfileData();
            profile.AddSoulShards(price - 1);
            Assert.That(profile.CanPurchase(id), Is.False);
            Assert.That(profile.TryPurchase(id), Is.False);
            Assert.That(profile.SoulShards, Is.EqualTo(price - 1));
            Assert.That(profile.GetLevel(id), Is.Zero);
            profile.AddSoulShards(1);
            Assert.That(profile.TryPurchase(id), Is.True);
            Assert.That(profile.SoulShards, Is.Zero);
            Assert.That(profile.TotalSoulShardsEarned, Is.EqualTo(price));
        }

        [TestCase(-1)]
        [TestCase(5)]
        [TestCase(int.MaxValue)]
        public void UnknownUpgrade_IsRejectedWithoutSpending(int index)
        {
            var profile = new MetaProfileData();
            profile.AddSoulShards(1000);
            var id = (MetaUpgradeId)index;
            Assert.That(profile.GetLevel(id), Is.Zero);
            Assert.That(profile.CanPurchase(id), Is.False);
            Assert.That(profile.TryPurchase(id), Is.False);
            Assert.That(profile.SoulShards, Is.EqualTo(1000));
            Assert.That(MetaUpgradeCatalog.GetMaxLevel(id), Is.Zero);
            Assert.That(MetaUpgradeCatalog.GetNextCost(id, 0), Is.EqualTo(-1));
            Assert.That(MetaUpgradeCatalog.GetNameKey(id), Is.Empty);
            Assert.That(MetaUpgradeCatalog.GetLevelDescKey(id, 1), Is.Empty);
        }

        [TestCase(0, 1, 2, 0f, false, 0f, 0f, 0f, 0f, 0f, 0f, 1f)]
        [TestCase(1, 2, 2, -0.12f, false, 5f, 0f, 4f, 0f, 0f, 10f, 1f)]
        [TestCase(2, 2, 3, -0.12f, true, 5f, 15f, 4f, 0.02f, 0f, 10f, 0.75f)]
        [TestCase(3, 3, 3, -0.12f, true, 10f, 15f, 4f, 0.02f, 0.50f, 20f, 0.75f)]
        public void GameplayBonuses_MatchEveryLevel(int level, int rerolls, int choices, float recharge, bool refund,
            float wound, float sealHeal, float parryHeal, float window, float reflection, float health, float decay)
        {
            MetaProfileData profile = WithAllLevels(level);
            Assert.That(profile.RerollsPerRun, Is.EqualTo(rerolls));
            Assert.That(profile.CardChoiceCount, Is.EqualTo(choices));
            Assert.That(profile.DashRechargePercentModifier, Is.EqualTo(recharge));
            Assert.That(profile.ParryRefundsDash, Is.EqualTo(refund));
            Assert.That(profile.ArafWoundReduction, Is.EqualTo(wound));
            Assert.That(profile.ArafSealHealAmount, Is.EqualTo(sealHeal));
            Assert.That(profile.ParryOverhealBonus, Is.EqualTo(parryHeal));
            Assert.That(profile.ParryActiveWindowBonus, Is.EqualTo(window));
            Assert.That(profile.ReflectedDamageBonus, Is.EqualTo(reflection));
            Assert.That(profile.MaxHealthFlatBonus, Is.EqualTo(health));
            Assert.That(profile.OverhealDecayMultiplier, Is.EqualTo(decay));
        }

        [TestCase(MetaUpgradeId.FateDice)]
        [TestCase(MetaUpgradeId.WindStep)]
        [TestCase(MetaUpgradeId.ArafResilience)]
        [TestCase(MetaUpgradeId.KeenVerdict)]
        [TestCase(MetaUpgradeId.BloodVein)]
        public void GameplayBonuses_OnlyUseTheirOwningUpgrade(MetaUpgradeId id)
        {
            var profile = new MetaProfileData();
            profile.AddSoulShards(1000);
            for (int level = 0; level < 3; level++) Assert.That(profile.TryPurchase(id), Is.True);
            Assert.That(profile.RerollsPerRun, Is.EqualTo(id == MetaUpgradeId.FateDice ? 3 : 1));
            Assert.That(profile.CardChoiceCount, Is.EqualTo(id == MetaUpgradeId.FateDice ? 3 : 2));
            Assert.That(profile.DashRechargePercentModifier, Is.EqualTo(id == MetaUpgradeId.WindStep ? -0.12f : 0f));
            Assert.That(profile.ParryRefundsDash, Is.EqualTo(id == MetaUpgradeId.WindStep));
            Assert.That(profile.MaxEnergyBonus, Is.EqualTo(id == MetaUpgradeId.WindStep ? 1 : 0));
            Assert.That(profile.ArafWoundReduction, Is.EqualTo(id == MetaUpgradeId.ArafResilience ? 10f : 0f));
            Assert.That(profile.ArafSealHealAmount, Is.EqualTo(id == MetaUpgradeId.ArafResilience ? 15f : 0f));
            Assert.That(profile.ParryOverhealBonus, Is.EqualTo(id == MetaUpgradeId.KeenVerdict ? 4f : 0f));
            Assert.That(profile.ParryActiveWindowBonus, Is.EqualTo(id == MetaUpgradeId.KeenVerdict ? 0.02f : 0f));
            Assert.That(profile.ReflectedDamageBonus, Is.EqualTo(id == MetaUpgradeId.KeenVerdict ? 0.50f : 0f));
            Assert.That(profile.MaxHealthFlatBonus, Is.EqualTo(id == MetaUpgradeId.BloodVein ? 20f : 0f));
            Assert.That(profile.OverhealDecayMultiplier, Is.EqualTo(id == MetaUpgradeId.BloodVein ? 0.75f : 1f));
        }

        [Test]
        public void ShardCredits_IgnoreNonPositiveAmountsAndPreserveLifetimeEarned()
        {
            var profile = new MetaProfileData();
            profile.AddSoulShards(-10);
            profile.AddSoulShards(0);
            Assert.That(profile.SoulShards, Is.Zero);
            Assert.That(profile.TotalSoulShardsEarned, Is.Zero);
            profile.AddSoulShards(50);
            profile.AddSoulShards(20);
            profile.TryPurchase(MetaUpgradeId.FateDice);
            Assert.That(profile.SoulShards, Is.EqualTo(70 - MetaUpgradeCatalog.GetNextCost(MetaUpgradeId.FateDice, 0)));
            Assert.That(profile.TotalSoulShardsEarned, Is.EqualTo(70));
            profile.RecordRunFinished(false);
            profile.RecordRunFinished(true);
            Assert.That(profile.TotalRuns, Is.EqualTo(2));
            Assert.That(profile.TotalVictories, Is.EqualTo(1));
        }

        [Test]
        public void Counters_AtIntegerLimitDoNotWrapNegative()
        {
            var profile = JsonUtility.FromJson<MetaProfileData>(
                "{\"soulShards\":2147483640,\"totalSoulShardsEarned\":2147483640,\"totalRuns\":2147483647,\"totalVictories\":2147483647}");
            profile.EnsureValid();
            profile.AddSoulShards(100);
            profile.RecordRunFinished(true);
            Assert.That(profile.SoulShards, Is.EqualTo(int.MaxValue));
            Assert.That(profile.TotalSoulShardsEarned, Is.EqualTo(int.MaxValue));
            Assert.That(profile.TotalRuns, Is.EqualTo(int.MaxValue));
            Assert.That(profile.TotalVictories, Is.EqualTo(int.MaxValue));
        }

        [TestCase("null", 0, 0, 0, 0, 0)]
        [TestCase("[]", 0, 0, 0, 0, 0)]
        [TestCase("[-3,9]", 0, 3, 0, 0, 0)]
        [TestCase("[1,2,3,4,-1,99]", 1, 2, 3, 3, 0)]
        public void EnsureValid_RepairsArrayAndNegativeCounters(string levels, int fate, int wind, int araf, int keen, int blood)
        {
            MetaProfileData profile = JsonUtility.FromJson<MetaProfileData>(
                "{\"schemaVersion\":-1,\"soulShards\":-1,\"totalSoulShardsEarned\":-2,\"totalRuns\":-3,\"totalVictories\":-4,\"upgradeLevels\":" + levels + "}");
            profile.EnsureValid();
            Assert.That(profile.SoulShards, Is.Zero);
            Assert.That(profile.TotalSoulShardsEarned, Is.Zero);
            Assert.That(profile.TotalRuns, Is.Zero);
            Assert.That(profile.TotalVictories, Is.Zero);
            int[] expected = { fate, wind, araf, keen, blood };
            for (int i = 0; i < expected.Length; i++)
                Assert.That(profile.GetLevel((MetaUpgradeId)i), Is.EqualTo(expected[i]));
            var array = (int[])typeof(MetaProfileData).GetField("upgradeLevels", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(profile);
            Assert.That(array.Length, Is.EqualTo(5));
            profile.EnsureValid();
            Assert.That(typeof(MetaProfileData).GetField("upgradeLevels", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(profile), Is.SameAs(array));
            Assert.That(JsonUtility.ToJson(profile), Does.Contain("\"schemaVersion\":" + MetaProfileData.CurrentSchemaVersion));
        }

        [TestCase(0, 100f, 2f, 0)]
        [TestCase(1, 110f, 1.76f, 2)]
        [TestCase(2, 110f, 1.76f, 2)]
        [TestCase(3, 120f, 1.76f, 3)]
        public void ApplyStatModifiers_UsesExpectedHealthAndRecharge(int level, float health, float recharge, int count)
        {
            var sheet = new StatSheet();
            MetaProfileData profile = WithAllLevels(level);
            int notifications = 0;
            sheet.OnChanged += () => notifications++;
            profile.ApplyStatModifiers(sheet);
            Assert.That(sheet.Count, Is.EqualTo(count));
            Assert.That(sheet.Evaluate(StatId.MaxHealth, 100f), Is.EqualTo(health).Within(0.0001f));
            Assert.That(sheet.Evaluate(StatId.DashRechargeTime, 2f), Is.EqualTo(recharge).Within(0.0001f));
            Assert.That(notifications, Is.EqualTo(count == 0 ? 0 : 1));
        }

        [Test]
        public void ApplyStatModifiers_ReplacesOwnSourceAndPreservesOtherSources()
        {
            var sheet = new StatSheet();
            sheet.Add(17, new StatModifier(StatId.MaxHealth, StatOp.AddFlat, 5f));
            sheet.Add(18, new StatModifier(StatId.DashRechargeTime, StatOp.AddPercent, -0.05f));
            MetaProfileData profile = WithAllLevels(3);
            profile.ApplyStatModifiers(sheet);
            int notifications = 0;
            sheet.OnChanged += () => notifications++;
            profile.ApplyStatModifiers(sheet);
            Assert.That(sheet.Count, Is.EqualTo(5));
            Assert.That(sheet.Evaluate(StatId.MaxHealth, 100f), Is.EqualTo(125f));
            Assert.That(sheet.Evaluate(StatId.DashRechargeTime, 2f), Is.EqualTo(1.66f).Within(0.0001f));
            Assert.That(notifications, Is.EqualTo(1));
            new MetaProfileData().ApplyStatModifiers(sheet);
            Assert.That(sheet.Count, Is.EqualTo(2));
            Assert.That(sheet.Evaluate(StatId.MaxHealth, 100f), Is.EqualTo(105f));
            Assert.That(sheet.Evaluate(StatId.DashRechargeTime, 2f), Is.EqualTo(1.9f).Within(0.0001f));
            Assert.That(notifications, Is.EqualTo(2));
            Assert.DoesNotThrow(() => profile.ApplyStatModifiers(null));
        }

        [Test]
        public void ApplyStatModifiers_RespectsAnExistingOuterBatch()
        {
            var sheet = new StatSheet();
            int notifications = 0;
            sheet.OnChanged += () => notifications++;
            sheet.BeginBatch();
            WithAllLevels(3).ApplyStatModifiers(sheet);
            Assert.That(notifications, Is.Zero);
            sheet.EndBatch();
            Assert.That(notifications, Is.EqualTo(1));
        }

        [Test]
        public void SaveLoad_RoundTripsEveryFieldAndReplacesExistingFile()
        {
            var service = new MetaProfileService(ProfilePath);
            var profile = new MetaProfileData();
            profile.AddSoulShards(5000);
            for (int id = 0; id < MetaUpgradeIds.Count; id++)
                for (int level = 0; level < 3; level++) Assert.That(profile.TryPurchase((MetaUpgradeId)id), Is.True);
            profile.RecordRunFinished(false);
            profile.RecordRunFinished(true);
            service.Save(profile);
            MetaProfileData loaded = service.Load();
            Assert.That(JsonUtility.ToJson(loaded), Is.EqualTo(JsonUtility.ToJson(profile)));
            Assert.That(loaded, Is.Not.SameAs(profile));
            Assert.That(loaded.TotalSoulShardsEarned, Is.EqualTo(5000));
            Assert.That(loaded.TotalRuns, Is.EqualTo(2));
            Assert.That(loaded.TotalVictories, Is.EqualTo(1));
            profile.AddSoulShards(17);
            profile.RecordRunFinished(true);
            service.Save(profile);
            Assert.That(JsonUtility.ToJson(service.Load()), Is.EqualTo(JsonUtility.ToJson(profile)));
            Assert.That(File.Exists(ProfilePath + ".tmp"), Is.False);
        }

        [Test]
        public void Load_MissingProfileReturnsValidDefaultsWithoutWriting()
        {
            MetaProfileData profile = new MetaProfileService(ProfilePath).Load();
            AssertDefaultProfile(profile);
            Assert.That(Directory.Exists(_directory), Is.False);
        }

        [TestCase("")]
        [TestCase("   ")]
        [TestCase("not valid JSON")]
        [TestCase("{\"soulShards\":")]
        [TestCase("null")]
        [TestCase("[]")]
        [TestCase("{}")]
        public void Load_CorruptOrEmptyProfileRecoversAndCanBeSaved(string json)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ProfilePath));
            File.WriteAllText(ProfilePath, json);
            var service = new MetaProfileService(ProfilePath);
            MetaProfileData profile = service.Load();
            AssertDefaultProfile(profile);
            profile.AddSoulShards(42);
            service.Save(profile);
            Assert.That(service.Load().SoulShards, Is.EqualTo(42));
            Assert.That(File.Exists(ProfilePath + ".tmp"), Is.False);
        }

        [Test]
        public void Load_RepairsPartiallyValidProfileAndKeepsKnownProgress()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ProfilePath));
            File.WriteAllText(ProfilePath, "{\"soulShards\":77,\"totalRuns\":-1,\"upgradeLevels\":[2,99,-3]}");
            MetaProfileData profile = new MetaProfileService(ProfilePath).Load();
            Assert.That(profile.SoulShards, Is.EqualTo(77));
            Assert.That(profile.TotalRuns, Is.Zero);
            Assert.That(profile.GetLevel(MetaUpgradeId.FateDice), Is.EqualTo(2));
            Assert.That(profile.GetLevel(MetaUpgradeId.WindStep), Is.EqualTo(3));
            Assert.That(profile.GetLevel(MetaUpgradeId.ArafResilience), Is.Zero);
            Assert.That(profile.GetLevel(MetaUpgradeId.BloodVein), Is.Zero);
        }

        [Test]
        public void Save_UnwritableDirectoryDoesNotThrowOrLeaveTemporaryFile()
        {
            Directory.CreateDirectory(_directory);
            string blocker = Path.Combine(_directory, "blocker");
            File.WriteAllText(blocker, "existing data");
            string blockedProfile = Path.Combine(blocker, "profile.json");
            LogAssert.Expect(LogType.Warning, new Regex("^Meta profile could not be saved:"));
            Assert.DoesNotThrow(() => new MetaProfileService(blockedProfile).Save(new MetaProfileData()));
            Assert.That(File.ReadAllText(blocker), Is.EqualTo("existing data"));
            Assert.That(File.Exists(blockedProfile + ".tmp"), Is.False);
        }

        [Test]
        public void Runtime_PurchasesAndAwardsNotifyAfterUpdatingWithoutDiskAccess()
        {
            var profile = new MetaProfileData();
            MetaRuntime.SetForTesting(profile);
            int notifications = 0;
            int notifiedBalance = -1;
            MetaRuntime.OnProfileChanged += () => { notifications++; notifiedBalance = MetaRuntime.Profile.SoulShards; };
            Assert.That(MetaRuntime.Profile, Is.SameAs(profile));
            Assert.That(MetaRuntime.TryPurchase(MetaUpgradeId.FateDice), Is.False);
            Assert.That(notifications, Is.Zero);
            Assert.That(MetaRuntime.AwardRunShards(130, true), Is.EqualTo(130));
            Assert.That(notifiedBalance, Is.EqualTo(130));
            Assert.That(profile.TotalRuns, Is.EqualTo(1));
            Assert.That(profile.TotalVictories, Is.EqualTo(1));
            Assert.That(MetaRuntime.TryPurchase(MetaUpgradeId.FateDice), Is.True);
            Assert.That(profile.GetLevel(MetaUpgradeId.FateDice), Is.EqualTo(1));
            Assert.That(notifiedBalance, Is.EqualTo(130 - MetaUpgradeCatalog.GetNextCost(MetaUpgradeId.FateDice, 0)));
            Assert.That(profile.TotalSoulShardsEarned, Is.EqualTo(130));
            Assert.That(notifications, Is.EqualTo(2));
            MetaRuntime.Save();
            Assert.That(notifications, Is.EqualTo(3));
            Assert.That(typeof(MetaRuntime).GetField("_service", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null), Is.Null);
        }

        [TestCase(0)]
        [TestCase(-10)]
        public void Runtime_NonPositiveRewardStillRecordsRun(int amount)
        {
            MetaRuntime.SetForTesting(new MetaProfileData());
            int notifications = 0;
            MetaRuntime.OnProfileChanged += () => notifications++;
            Assert.That(MetaRuntime.AwardRunShards(amount, false), Is.EqualTo(amount));
            Assert.That(MetaRuntime.Profile.SoulShards, Is.Zero);
            Assert.That(MetaRuntime.Profile.TotalSoulShardsEarned, Is.Zero);
            Assert.That(MetaRuntime.Profile.TotalRuns, Is.EqualTo(1));
            Assert.That(MetaRuntime.Profile.TotalVictories, Is.Zero);
            Assert.That(notifications, Is.EqualTo(1));
        }

        [Test]
        public void Runtime_LazyLoadsOnceAndPersistsSuccessfulPurchase()
        {
            var service = new MetaProfileService(ProfilePath);
            var original = new MetaProfileData();
            original.AddSoulShards(100);
            service.Save(original);
            typeof(MetaRuntime).GetField("_service", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, service);
            MetaRuntime.LoadIfNeeded();
            MetaProfileData loaded = MetaRuntime.Profile;
            Assert.That(loaded.SoulShards, Is.EqualTo(100));
            Assert.That(MetaRuntime.TryPurchase(MetaUpgradeId.FateDice), Is.True);
            Assert.That(service.Load().SoulShards, Is.EqualTo(45));
            Assert.That(service.Load().GetLevel(MetaUpgradeId.FateDice), Is.EqualTo(1));
            MetaRuntime.LoadIfNeeded();
            Assert.That(MetaRuntime.Profile, Is.SameAs(loaded));
        }

        [Test]
        public void Runtime_ResetClearsSubscribersAndNullOverrideRemainsInMemory()
        {
            MetaRuntime.SetForTesting(WithAllLevels(3));
            int notifications = 0;
            MetaRuntime.OnProfileChanged += () => notifications++;
            MetaRuntime.ResetForTesting();
            MetaRuntime.SetForTesting(null);
            AssertDefaultProfile(MetaRuntime.Profile);
            MetaRuntime.Save();
            Assert.That(notifications, Is.Zero);
            Assert.That(typeof(MetaRuntime).GetField("_service", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null), Is.Null);
        }

        [TestCase(0, 0, 0, 0, 0, 0, 0, 0, 0)]
        [TestCase(3, 2, 1, 30, 18, 16, 45, 2, 81)]
        [TestCase(-1, -2, -3, -4, 0, 0, 0, 0, 0)]
        [TestCase(-1, 2, 0, 15, 0, 16, 0, 1, 17)]
        [TestCase(0, 0, 0, 14, 0, 0, 0, 0, 0)]
        [TestCase(0, 0, 0, 15, 0, 0, 0, 1, 1)]
        [TestCase(0, 0, 0, 29, 0, 0, 0, 1, 1)]
        [TestCase(0, 0, 0, 30, 0, 0, 0, 2, 2)]
        public void ShardCalculator_ClampsInputsAndRewardsCompleteKillGroups(int rooms, int seals, int bosses, int kills,
            int roomReward, int sealReward, int bossReward, int killReward, int total)
        {
            SoulShardBreakdown result = SoulShardCalculator.Calculate(rooms, seals, bosses, kills);
            Assert.That(result.RoomsCleared, Is.EqualTo(roomReward));
            Assert.That(result.SealsBroken, Is.EqualTo(sealReward));
            Assert.That(result.BossClears, Is.EqualTo(bossReward));
            Assert.That(result.KillBonus, Is.EqualTo(killReward));
            Assert.That(result.Total, Is.EqualTo(total));
        }

        [Test]
        public void ShardCalculator_ExtremeInputsDoNotOverflow()
        {
            SoulShardBreakdown result = SoulShardCalculator.Calculate(int.MaxValue, int.MaxValue, int.MaxValue, int.MaxValue);
            Assert.That(result.RoomsCleared, Is.EqualTo(int.MaxValue));
            Assert.That(result.SealsBroken, Is.EqualTo(int.MaxValue));
            Assert.That(result.BossClears, Is.EqualTo(int.MaxValue));
            Assert.That(result.KillBonus, Is.EqualTo(int.MaxValue / 15));
            Assert.That(result.Total, Is.EqualTo(int.MaxValue));
        }

        [Test]
        public void GameplayQueriesStatApplicationAndRewardCalculation_AllocateNoMemoryAfterWarmup()
        {
            MetaProfileData profile = WithAllLevels(3);
            var sheet = new StatSheet();
            for (int i = 0; i < 10; i++) ReadGameplayValues(profile, sheet);
            long before = GC.GetAllocatedBytesForCurrentThread();
            float checksum = 0f;
            for (int i = 0; i < 1000; i++) checksum += ReadGameplayValues(profile, sheet);
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.That(allocated, Is.Zero);
            Assert.That(checksum, Is.GreaterThan(0f));
        }

        private static float ReadGameplayValues(MetaProfileData profile, StatSheet sheet)
        {
            profile.ApplyStatModifiers(sheet);
            float sum = profile.RerollsPerRun + profile.CardChoiceCount + profile.DashRechargePercentModifier + profile.MaxEnergyBonus +
                profile.ArafWoundReduction + profile.ArafSealHealAmount + profile.ParryOverhealBonus +
                profile.ParryActiveWindowBonus + profile.ReflectedDamageBonus + profile.MaxHealthFlatBonus +
                profile.OverhealDecayMultiplier + (profile.ParryRefundsDash ? 1f : 0f);
            sum += MetaUpgradeCatalog.GetNameKey(MetaUpgradeId.FateDice).Length;
            sum += MetaUpgradeCatalog.GetLevelDescKey(MetaUpgradeId.FateDice, 3).Length;
            sum += SoulShardCalculator.Calculate(3, 2, 1, 14).Total;
            return sum;
        }

        private static MetaProfileData WithAllLevels(int level)
        {
            var profile = new MetaProfileData();
            profile.AddSoulShards(5000);
            for (int id = 0; id < MetaUpgradeIds.Count; id++)
                for (int current = 0; current < level; current++) profile.TryPurchase((MetaUpgradeId)id);
            return profile;
        }

        private static void AssertDefaultProfile(MetaProfileData profile)
        {
            Assert.That(profile, Is.Not.Null);
            Assert.That(profile.SoulShards, Is.Zero);
            Assert.That(profile.TotalSoulShardsEarned, Is.Zero);
            Assert.That(profile.TotalRuns, Is.Zero);
            Assert.That(profile.TotalVictories, Is.Zero);
            for (int i = 0; i < MetaUpgradeIds.Count; i++) Assert.That(profile.GetLevel((MetaUpgradeId)i), Is.Zero);
            Assert.That(profile.RerollsPerRun, Is.EqualTo(MetaProfileData.BaseRerollsPerRun));
            Assert.That(profile.CardChoiceCount, Is.EqualTo(2));
            Assert.That(profile.OverhealDecayMultiplier, Is.EqualTo(1f));
        }
    }
}
