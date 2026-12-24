using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using RetroFPS.Meta;
using UnityEngine;

namespace RetroFPS.Tests.EditMode
{
    /// <summary>S1 catalogs, migration, ownership, equipment, bounty payouts and allocation regressions.</summary>
    public sealed class Step3MetaExpansionTests
    {
        [SetUp]
        public void SetUp() => MetaRuntime.ResetForTesting();

        [TearDown]
        public void TearDown() => MetaRuntime.ResetForTesting();

        [Test]
        public void VersionOneJson_MigratesWithoutLosingExistingProgress()
        {
            const string json = "{\"schemaVersion\":1,\"soulShards\":123,\"totalSoulShardsEarned\":456," +
                "\"totalRuns\":7,\"totalVictories\":2,\"upgradeLevels\":[1,2,3,2,1]}";
            MetaProfileData profile = JsonUtility.FromJson<MetaProfileData>(json);
            profile.EnsureValid();

            Assert.That(MetaProfileData.CurrentSchemaVersion, Is.EqualTo(2));
            Assert.That(ReadField<int>(profile, "schemaVersion"), Is.EqualTo(2));
            Assert.That(profile.SoulShards, Is.EqualTo(123));
            Assert.That(profile.TotalSoulShardsEarned, Is.EqualTo(456));
            Assert.That(profile.TotalRuns, Is.EqualTo(7));
            Assert.That(profile.TotalVictories, Is.EqualTo(2));
            CollectionAssert.AreEqual(new[] { 1, 2, 3, 2, 1 }, ReadField<int[]>(profile, "upgradeLevels"));
            AssertEmptyExpansion(profile);

            MetaProfileData reloaded = JsonUtility.FromJson<MetaProfileData>(JsonUtility.ToJson(profile));
            Assert.That(reloaded.SoulShards, Is.EqualTo(123));
            AssertEmptyExpansion(reloaded);
        }

        [Test]
        public void NullArrays_MigrateAndSupportNewPurchases()
        {
            MetaProfileData profile = JsonUtility.FromJson<MetaProfileData>(
                "{\"schemaVersion\":1,\"upgradeLevels\":null,\"unlockedCardIds\":null," +
                "\"unlockedRunes\":null,\"equippedRunes\":null,\"completedBounties\":null}");
            profile.EnsureValid();
            AssertEmptyExpansion(profile);
            profile.AddSoulShards(250);
            Assert.That(profile.TryPurchaseCardUnlock("verdict_echo"), Is.True);
            Assert.That(profile.TryPurchaseRune(WeaponRuneId.ArbalestPiercing), Is.True);
            Assert.That(profile.TryEquipRune(0, WeaponRuneId.ArbalestPiercing), Is.True);
            Assert.That(profile.TryCompleteBounty(MetaBountyId.FirstBlood, out int reward), Is.True);
            Assert.That(reward, Is.EqualTo(15));
        }

        [Test]
        public void EnsureValid_DeduplicatesAndRemovesUnknownIdsAndInvalidEquipment()
        {
            MetaProfileData profile = JsonUtility.FromJson<MetaProfileData>(
                "{\"unlockedCardIds\":[\"verdict_echo\",\"verdict_echo\",null,\"VERDICT_ECHO\",\"unknown\",\"ash_wake\"]," +
                "\"unlockedRunes\":[1,1,0,-1,99,3],\"equippedRunes\":[1,5,6,3]," +
                "\"completedBounties\":[0,0,-1,12,11,2147483647]}");
            profile.EnsureValid();
            CollectionAssert.AreEqual(new[] { "verdict_echo", "ash_wake" }, ReadField<string[]>(profile, "unlockedCardIds"));
            CollectionAssert.AreEqual(new[] { 1, 3 }, ReadField<int[]>(profile, "unlockedRunes"));
            CollectionAssert.AreEqual(new[] { 0, 11 }, ReadField<int[]>(profile, "completedBounties"));
            CollectionAssert.AreEqual(new[] { 1, 0, 0 }, ReadField<int[]>(profile, "equippedRunes"));
            Assert.That(profile.IsRuneEquipped(WeaponRuneId.ArbalestPiercing), Is.True);
            Assert.That(profile.IsRuneUnlocked(WeaponRuneId.None), Is.False);
            Assert.That(profile.IsBountyCompleted(MetaBountyId.ParryInitiate), Is.False);

            string canonicalJson = JsonUtility.ToJson(profile);
            profile.EnsureValid();
            Assert.That(JsonUtility.ToJson(profile), Is.EqualTo(canonicalJson));
        }

        [TestCase("[]", 0, 0, 0)]
        [TestCase("[1]", 1, 0, 0)]
        [TestCase("[1,3,5,6]", 1, 3, 5)]
        [TestCase("[3,1,5]", 0, 0, 5)]
        [TestCase("[-1,99,0]", 0, 0, 0)]
        public void EquipmentMigration_ResizesToThreeAndValidatesEachSlot(string equipment, int first, int second, int third)
        {
            MetaProfileData profile = JsonUtility.FromJson<MetaProfileData>(
                "{\"unlockedRunes\":[1,3,5],\"equippedRunes\":" + equipment + "}");
            profile.EnsureValid();
            CollectionAssert.AreEqual(new[] { first, second, third }, ReadField<int[]>(profile, "equippedRunes"));
        }

        [TestCase("verdict_echo", 110)]
        [TestCase("broken_seal", 130)]
        [TestCase("ash_wake", 130)]
        [TestCase("blood_tempest", 190)]
        [TestCase("brief_ember", 210)]
        [TestCase("death_sentence", 240)]
        public void CardUnlock_ChargesExactPriceOnceAndPreservesLifetimeEarnings(string cardId, int cost)
        {
            var profile = new MetaProfileData();
            Assert.That(UnlockableCardCatalog.AllUnlockableCardIds.Length, Is.EqualTo(6));
            Assert.That(UnlockableCardCatalog.IsUnlockableCard(cardId), Is.True);
            Assert.That(UnlockableCardCatalog.GetUnlockCost(cardId), Is.EqualTo(cost));
            Assert.That(profile.IsCardUnlocked(cardId), Is.False);
            profile.AddSoulShards(cost - 1);
            Assert.That(profile.CanPurchaseCardUnlock(cardId), Is.False);
            Assert.That(profile.TryPurchaseCardUnlock(cardId), Is.False);
            Assert.That(profile.SoulShards, Is.EqualTo(cost - 1));
            profile.AddSoulShards(1);
            Assert.That(profile.CanPurchaseCardUnlock(cardId), Is.True);
            Assert.That(profile.TryPurchaseCardUnlock(cardId), Is.True);
            Assert.That(profile.IsCardUnlocked(cardId), Is.True);
            Assert.That(profile.SoulShards, Is.Zero);
            Assert.That(profile.TotalSoulShardsEarned, Is.EqualTo(cost));
            profile.AddSoulShards(cost);
            Assert.That(profile.CanPurchaseCardUnlock(cardId), Is.False);
            Assert.That(profile.TryPurchaseCardUnlock(cardId), Is.False);
            Assert.That(profile.SoulShards, Is.EqualTo(cost));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("base_card")]
        [TestCase("VERDICT_ECHO")]
        [TestCase("verdict_echo ")]
        public void CardsOutsideCatalog_AreAvailableButCannotBePurchased(string cardId)
        {
            var profile = new MetaProfileData();
            profile.AddSoulShards(1000);
            Assert.That(UnlockableCardCatalog.IsUnlockableCard(cardId), Is.False);
            Assert.That(UnlockableCardCatalog.GetUnlockCost(cardId), Is.EqualTo(-1));
            Assert.That(profile.IsCardUnlocked(cardId), Is.True);
            Assert.That(profile.CanPurchaseCardUnlock(cardId), Is.False);
            Assert.That(profile.TryPurchaseCardUnlock(cardId), Is.False);
            Assert.That(profile.SoulShards, Is.EqualTo(1000));
        }

        [TestCase(WeaponRuneId.ArbalestPiercing, 1, 0, 120, "arbalest_piercing")]
        [TestCase(WeaponRuneId.ArbalestEmberFan, 2, 0, 180, "arbalest_ember_fan")]
        [TestCase(WeaponRuneId.BladeWideSunder, 3, 1, 120, "blade_wide_sunder")]
        [TestCase(WeaponRuneId.BladeAerialHarvest, 4, 1, 180, "blade_aerial_harvest")]
        [TestCase(WeaponRuneId.ShotgunSunderHook, 5, 2, 130, "shotgun_sunder_hook")]
        [TestCase(WeaponRuneId.ShotgunRecoilBoost, 6, 2, 190, "shotgun_recoil_boost")]
        public void RuneUnlock_ChargesOnceAndOnlyEquipsItsWeaponSlot(WeaponRuneId rune, int persistedId,
            int slot, int cost, string key)
        {
            var profile = new MetaProfileData();
            Assert.That((int)rune, Is.EqualTo(persistedId));
            Assert.That(WeaponRuneCatalog.AllUnlockableRunes.Length, Is.EqualTo(6));
            Assert.That(WeaponRuneCatalog.WeaponSlotCount, Is.EqualTo(3));
            Assert.That(WeaponRuneCatalog.GetWeaponSlotIndex(rune), Is.EqualTo(slot));
            Assert.That(WeaponRuneCatalog.GetCost(rune), Is.EqualTo(cost));
            Assert.That(WeaponRuneCatalog.GetNameKey(rune), Is.EqualTo("meta.rune." + key + ".name"));
            Assert.That(WeaponRuneCatalog.GetDescKey(rune), Is.EqualTo("meta.rune." + key + ".desc"));
            Assert.That(profile.TryEquipRune(slot, rune), Is.False);
            profile.AddSoulShards(cost - 1);
            Assert.That(profile.CanPurchaseRune(rune), Is.False);
            Assert.That(profile.TryPurchaseRune(rune), Is.False);
            Assert.That(profile.SoulShards, Is.EqualTo(cost - 1));
            profile.AddSoulShards(1);
            Assert.That(profile.CanPurchaseRune(rune), Is.True);
            Assert.That(profile.TryPurchaseRune(rune), Is.True);
            Assert.That(profile.IsRuneUnlocked(rune), Is.True);
            Assert.That(profile.SoulShards, Is.Zero);
            Assert.That(profile.TotalSoulShardsEarned, Is.EqualTo(cost));
            Assert.That(profile.IsRuneEquipped(rune), Is.False);
            for (int i = 0; i < WeaponRuneCatalog.WeaponSlotCount; i++)
            {
                if (i == slot) continue;
                Assert.That(profile.TryEquipRune(i, rune), Is.False);
                Assert.That(profile.GetEquippedRune(i), Is.EqualTo(WeaponRuneId.None));
            }
            Assert.That(profile.TryEquipRune(slot, rune), Is.True);
            Assert.That(profile.GetEquippedRune(slot), Is.EqualTo(rune));
            Assert.That(profile.IsRuneEquipped(rune), Is.True);
            Assert.That(profile.TryEquipRune(slot, WeaponRuneId.None), Is.True);
            Assert.That(profile.GetEquippedRune(slot), Is.EqualTo(WeaponRuneId.None));
            Assert.That(profile.IsRuneEquipped(rune), Is.False);
            Assert.That(profile.IsRuneEquipped(WeaponRuneId.None), Is.False);
            profile.AddSoulShards(cost);
            Assert.That(profile.CanPurchaseRune(rune), Is.False);
            Assert.That(profile.TryPurchaseRune(rune), Is.False);
            Assert.That(profile.SoulShards, Is.EqualTo(cost));
        }

        [TestCase(-1)]
        [TestCase(0)]
        [TestCase(7)]
        [TestCase(int.MinValue)]
        [TestCase(int.MaxValue)]
        public void InvalidRunes_CannotBeUnlockedOrEquipped(int id)
        {
            WeaponRuneId rune = (WeaponRuneId)id;
            var profile = new MetaProfileData();
            profile.AddSoulShards(1000);
            Assert.That(WeaponRuneCatalog.GetWeaponSlotIndex(rune), Is.EqualTo(-1));
            Assert.That(WeaponRuneCatalog.GetCost(rune), Is.EqualTo(-1));
            Assert.That(WeaponRuneCatalog.GetNameKey(rune), Is.Empty);
            Assert.That(WeaponRuneCatalog.GetDescKey(rune), Is.Empty);
            Assert.That(profile.IsRuneUnlocked(rune), Is.False);
            Assert.That(profile.CanPurchaseRune(rune), Is.False);
            Assert.That(profile.TryPurchaseRune(rune), Is.False);
            Assert.That(profile.IsRuneEquipped(rune), Is.False);
            Assert.That(profile.TryEquipRune(0, rune), Is.EqualTo(rune == WeaponRuneId.None));
            Assert.That(profile.SoulShards, Is.EqualTo(1000));
        }

        [TestCase(-1)]
        [TestCase(3)]
        [TestCase(int.MinValue)]
        [TestCase(int.MaxValue)]
        public void InvalidSlots_RejectEquipAndUnequip(int slot)
        {
            var profile = new MetaProfileData();
            profile.AddSoulShards(120);
            profile.TryPurchaseRune(WeaponRuneId.ArbalestPiercing);
            Assert.That(profile.GetEquippedRune(slot), Is.EqualTo(WeaponRuneId.None));
            Assert.That(profile.TryEquipRune(slot, WeaponRuneId.None), Is.False);
            Assert.That(profile.TryEquipRune(slot, WeaponRuneId.ArbalestPiercing), Is.False);
        }

        [Test]
        public void EquippingAnotherRune_ReplacesOnlyTheMatchingSlot()
        {
            var profile = new MetaProfileData();
            profile.AddSoulShards(1000);
            for (int i = 0; i < WeaponRuneCatalog.AllUnlockableRunes.Length; i++)
            {
                WeaponRuneId rune = WeaponRuneCatalog.AllUnlockableRunes[i];
                Assert.That(profile.TryPurchaseRune(rune), Is.True);
                Assert.That(profile.TryEquipRune(WeaponRuneCatalog.GetWeaponSlotIndex(rune), rune), Is.True);
            }
            Assert.That(profile.GetEquippedRune(0), Is.EqualTo(WeaponRuneId.ArbalestEmberFan));
            Assert.That(profile.GetEquippedRune(1), Is.EqualTo(WeaponRuneId.BladeAerialHarvest));
            Assert.That(profile.GetEquippedRune(2), Is.EqualTo(WeaponRuneId.ShotgunRecoilBoost));
            Assert.That(profile.IsRuneEquipped(WeaponRuneId.ArbalestPiercing), Is.False);
            Assert.That(profile.TryEquipRune(0, WeaponRuneId.BladeWideSunder), Is.False);
            Assert.That(profile.GetEquippedRune(0), Is.EqualTo(WeaponRuneId.ArbalestEmberFan));
        }

        [TestCase(MetaBountyId.FirstBlood, 0, 50, 15)]
        [TestCase(MetaBountyId.ParryInitiate, 1, 8, 20)]
        [TestCase(MetaBountyId.ParryMaster, 2, 25, 35)]
        [TestCase(MetaBountyId.SunderExecutioner, 3, 12, 25)]
        [TestCase(MetaBountyId.SlamBreaker, 4, 5, 25)]
        [TestCase(MetaBountyId.BladeReaper, 5, 35, 20)]
        [TestCase(MetaBountyId.CriticalEye, 6, 30, 20)]
        [TestCase(MetaBountyId.RoomSweeper, 7, 6, 20)]
        [TestCase(MetaBountyId.ArafSurvivor, 8, 1, 25)]
        [TestCase(MetaBountyId.SealBreaker, 9, 3, 20)]
        [TestCase(MetaBountyId.JudgeVanquisher, 10, 1, 40)]
        [TestCase(MetaBountyId.ReflectKiller, 11, 5, 30)]
        public void BountyCompletion_PaysExactRewardOnce(MetaBountyId id, int persistedId, int target, int expectedReward)
        {
            var profile = new MetaProfileData();
            Assert.That((int)id, Is.EqualTo(persistedId));
            Assert.That(MetaBountyCatalog.Count, Is.EqualTo(12));
            Assert.That(MetaBountyCatalog.GetTargetCount(id), Is.EqualTo(target));
            Assert.That(MetaBountyCatalog.GetReward(id), Is.EqualTo(expectedReward));
            Assert.That(profile.IsBountyCompleted(id), Is.False);
            Assert.That(profile.TryCompleteBounty(id, out int reward), Is.True);
            Assert.That(reward, Is.EqualTo(expectedReward));
            Assert.That(profile.IsBountyCompleted(id), Is.True);
            Assert.That(profile.SoulShards, Is.EqualTo(expectedReward));
            Assert.That(profile.TotalSoulShardsEarned, Is.EqualTo(expectedReward));
            Assert.That(profile.TryCompleteBounty(id, out reward), Is.False);
            Assert.That(reward, Is.Zero);
            profile.EnsureValid();
            Assert.That(profile.TryCompleteBounty(id, out reward), Is.False);
            Assert.That(reward, Is.Zero);
            Assert.That(profile.SoulShards, Is.EqualTo(expectedReward));
        }

        [TestCase(-1)]
        [TestCase(12)]
        [TestCase(int.MinValue)]
        [TestCase(int.MaxValue)]
        public void InvalidBounties_DoNotAwardShards(int value)
        {
            var profile = new MetaProfileData();
            MetaBountyId id = (MetaBountyId)value;
            Assert.That(MetaBountyCatalog.GetReward(id), Is.EqualTo(-1));
            Assert.That(MetaBountyCatalog.GetTargetCount(id), Is.EqualTo(-1));
            Assert.That(profile.IsBountyCompleted(id), Is.False);
            Assert.That(profile.TryCompleteBounty(id, out int reward), Is.False);
            Assert.That(reward, Is.Zero);
            Assert.That(profile.SoulShards, Is.Zero);
            Assert.That(profile.TotalSoulShardsEarned, Is.Zero);
        }

        [Test]
        public void AllBounties_TotalFiveHundredTwentyShardsAndSaturateSafely()
        {
            var profile = new MetaProfileData();
            for (int i = 0; i < MetaBountyCatalog.Count; i++)
                Assert.That(profile.TryCompleteBounty((MetaBountyId)i, out _), Is.True);
            Assert.That(profile.SoulShards, Is.EqualTo(520));
            Assert.That(profile.TotalSoulShardsEarned, Is.EqualTo(520));
            for (int i = 0; i < MetaBountyCatalog.Count; i++)
                Assert.That(profile.TryCompleteBounty((MetaBountyId)i, out _), Is.False);
            Assert.That(profile.SoulShards, Is.EqualTo(520));

            profile = new MetaProfileData();
            profile.AddSoulShards(int.MaxValue - 1);
            Assert.That(profile.TryCompleteBounty(MetaBountyId.FirstBlood, out int reward), Is.True);
            Assert.That(reward, Is.EqualTo(30));
            Assert.That(profile.SoulShards, Is.EqualTo(int.MaxValue));
            Assert.That(profile.TotalSoulShardsEarned, Is.EqualTo(int.MaxValue));
        }

        [Test]
        public void JsonAndDiskRoundTrips_PreserveAllUnlocksEquipmentAndCompletedBounties()
        {
            MetaProfileData profile = FullyUnlockedProfile();
            string json = JsonUtility.ToJson(profile);
            MetaProfileData restored = JsonUtility.FromJson<MetaProfileData>(json);
            AssertFullyUnlocked(restored);
            Assert.That(restored.SoulShards, Is.EqualTo(4500));
            Assert.That(restored.TotalSoulShardsEarned, Is.EqualTo(5520));
            Assert.That(ReadField<string[]>(restored, "unlockedCardIds").Length, Is.EqualTo(6));
            Assert.That(ReadField<int[]>(restored, "unlockedRunes").Length, Is.EqualTo(6));
            Assert.That(ReadField<int[]>(restored, "completedBounties").Length, Is.EqualTo(12));
            string directory = Path.Combine(Path.GetTempPath(), "RetroFPS.S1." + Guid.NewGuid().ToString("N"));
            try
            {
                string path = Path.Combine(directory, "profile.json");
                var service = new MetaProfileService(path);
                service.Save(restored);
                AssertFullyUnlocked(service.Load());
                restored.TryEquipRune(0, WeaponRuneId.None);
                service.Save(restored);
                MetaProfileData diskProfile = service.Load();
                Assert.That(diskProfile.GetEquippedRune(0), Is.EqualTo(WeaponRuneId.None));
                Assert.That(diskProfile.IsRuneUnlocked(WeaponRuneId.ArbalestPiercing), Is.True);
                Assert.That(diskProfile.TryCompleteBounty(MetaBountyId.FirstBlood, out int reward), Is.False);
                Assert.That(reward, Is.Zero);
                Assert.That(diskProfile.SoulShards, Is.EqualTo(4500));
                Assert.That(File.Exists(path + ".tmp"), Is.False);
            }
            finally
            {
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
        }

        [Test]
        public void RuntimeHelpers_SaveOnlyOnSuccessAndRaiseBountyEventAfterSave()
        {
            var profile = new MetaProfileData();
            profile.AddSoulShards(120);
            MetaRuntime.SetForTesting(profile);
            int saves = 0;
            int bountyEvents = 0;
            MetaRuntime.OnProfileChanged += () => saves++;
            MetaRuntime.OnBountyCompleted += (id, amount) =>
            {
                Assert.That(saves, Is.EqualTo(5));
                Assert.That(id, Is.EqualTo(MetaBountyId.FirstBlood));
                Assert.That(amount, Is.EqualTo(30));
                Assert.That(profile.IsBountyCompleted(id), Is.True);
                Assert.That(profile.SoulShards, Is.EqualTo(30));
                bountyEvents++;
            };
            Assert.That(MetaRuntime.TryEquipRune(0, WeaponRuneId.ArbalestPiercing), Is.False);
            Assert.That(MetaRuntime.TryPurchaseCardUnlock("verdict_echo"), Is.True);
            Assert.That(MetaRuntime.TryPurchaseCardUnlock("verdict_echo"), Is.False);
            Assert.That(MetaRuntime.TryPurchaseRune(WeaponRuneId.ArbalestPiercing), Is.True);
            Assert.That(MetaRuntime.TryPurchaseRune(WeaponRuneId.ArbalestPiercing), Is.False);
            Assert.That(MetaRuntime.TryPurchaseRune(WeaponRuneId.BladeWideSunder), Is.False);
            Assert.That(MetaRuntime.TryEquipRune(1, WeaponRuneId.ArbalestPiercing), Is.False);
            Assert.That(MetaRuntime.TryEquipRune(0, WeaponRuneId.ArbalestPiercing), Is.True);
            Assert.That(MetaRuntime.TryEquipRune(0, WeaponRuneId.None), Is.True);
            Assert.That(MetaRuntime.TryCompleteBounty((MetaBountyId)12, out int reward), Is.False);
            Assert.That(reward, Is.Zero);
            Assert.That(MetaRuntime.TryCompleteBounty(MetaBountyId.FirstBlood, out reward), Is.True);
            Assert.That(reward, Is.EqualTo(30));
            Assert.That(MetaRuntime.TryCompleteBounty(MetaBountyId.FirstBlood, out reward), Is.False);
            Assert.That(reward, Is.Zero);
            Assert.That(saves, Is.EqualTo(5));
            Assert.That(bountyEvents, Is.EqualTo(1));
        }

        [Test]
        public void RuntimeReset_ClearsBountyAndProfileSubscribers()
        {
            int calls = 0;
            MetaRuntime.OnProfileChanged += () => calls++;
            MetaRuntime.OnBountyCompleted += (_, __) => calls++;
            MetaRuntime.ResetForTesting();
            MetaRuntime.SetForTesting(new MetaProfileData());
            Assert.That(MetaRuntime.TryCompleteBounty(MetaBountyId.FirstBlood, out _), Is.True);
            Assert.That(calls, Is.Zero);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Queries_AllocateZeroBytesForPendingAndSerializedOwnership(bool serialize)
        {
            MetaProfileData profile = FullyUnlockedProfile();
            if (serialize) profile = JsonUtility.FromJson<MetaProfileData>(JsonUtility.ToJson(profile));
            for (int i = 0; i < 10; i++) ReadQueries(profile);
            long before = GC.GetAllocatedBytesForCurrentThread();
            int checksum = 0;
            for (int i = 0; i < 1000; i++) checksum += ReadQueries(profile);
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.That(allocated, Is.Zero);
            Assert.That(checksum, Is.GreaterThan(0));
        }

        [Test]
        public void ProfilePurchasesEquipmentAndCompletions_AllocateZeroBytes()
        {
            // Warm every mutation before measuring a fresh profile's successful purchases.
            FullyUnlockedProfile();
            var profile = new MetaProfileData();
            profile.AddSoulShards(5000);
            long before = GC.GetAllocatedBytesForCurrentThread();
            int successes = UnlockEverything(profile);
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.That(allocated, Is.Zero);
            Assert.That(successes, Is.EqualTo(30));
            AssertFullyUnlocked(profile);
        }

        private static int ReadQueries(MetaProfileData profile)
        {
            int sum = 0;
            for (int i = 0; i < UnlockableCardCatalog.AllUnlockableCardIds.Length; i++)
            {
                string cardId = UnlockableCardCatalog.AllUnlockableCardIds[i];
                sum += profile.IsCardUnlocked(cardId) ? 1 : 0;
                sum += profile.CanPurchaseCardUnlock(cardId) ? 1 : 0;
                sum += UnlockableCardCatalog.GetUnlockCost(cardId);
            }
            for (int i = 0; i < WeaponRuneCatalog.AllUnlockableRunes.Length; i++)
            {
                WeaponRuneId rune = WeaponRuneCatalog.AllUnlockableRunes[i];
                sum += profile.IsRuneUnlocked(rune) ? 1 : 0;
                sum += profile.IsRuneEquipped(rune) ? 1 : 0;
                sum += profile.CanPurchaseRune(rune) ? 1 : 0;
                sum += (int)profile.GetEquippedRune(WeaponRuneCatalog.GetWeaponSlotIndex(rune));
                sum += WeaponRuneCatalog.GetCost(rune);
                sum += WeaponRuneCatalog.GetNameKey(rune).Length + WeaponRuneCatalog.GetDescKey(rune).Length;
            }
            for (int i = 0; i < MetaBountyCatalog.Count; i++)
            {
                MetaBountyId id = (MetaBountyId)i;
                sum += profile.IsBountyCompleted(id) ? 1 : 0;
                sum += MetaBountyCatalog.GetReward(id) + MetaBountyCatalog.GetTargetCount(id);
            }
            sum += profile.IsCardUnlocked("base_card") ? 1 : 0;
            sum += profile.IsRuneUnlocked((WeaponRuneId)99) ? 1 : 0;
            sum += profile.IsRuneEquipped(WeaponRuneId.None) ? 1 : 0;
            sum += profile.IsBountyCompleted((MetaBountyId)(-1)) ? 1 : 0;
            return sum;
        }

        private static MetaProfileData FullyUnlockedProfile()
        {
            var profile = new MetaProfileData();
            profile.AddSoulShards(5000);
            UnlockEverything(profile);
            return profile;
        }

        private static int UnlockEverything(MetaProfileData profile)
        {
            int successes = 0;
            for (int i = 0; i < UnlockableCardCatalog.AllUnlockableCardIds.Length; i++)
                if (profile.TryPurchaseCardUnlock(UnlockableCardCatalog.AllUnlockableCardIds[i])) successes++;
            for (int i = 0; i < WeaponRuneCatalog.AllUnlockableRunes.Length; i++)
            {
                WeaponRuneId rune = WeaponRuneCatalog.AllUnlockableRunes[i];
                if (profile.TryPurchaseRune(rune)) successes++;
                if (profile.TryEquipRune(WeaponRuneCatalog.GetWeaponSlotIndex(rune), rune)) successes++;
            }
            for (int i = 0; i < MetaBountyCatalog.Count; i++)
                if (profile.TryCompleteBounty((MetaBountyId)i, out _)) successes++;
            return successes;
        }

        private static void AssertFullyUnlocked(MetaProfileData profile)
        {
            for (int i = 0; i < UnlockableCardCatalog.AllUnlockableCardIds.Length; i++)
                Assert.That(profile.IsCardUnlocked(UnlockableCardCatalog.AllUnlockableCardIds[i]), Is.True);
            for (int i = 0; i < WeaponRuneCatalog.AllUnlockableRunes.Length; i++)
                Assert.That(profile.IsRuneUnlocked(WeaponRuneCatalog.AllUnlockableRunes[i]), Is.True);
            for (int i = 0; i < MetaBountyCatalog.Count; i++)
                Assert.That(profile.IsBountyCompleted((MetaBountyId)i), Is.True);
            Assert.That(profile.GetEquippedRune(0), Is.EqualTo(WeaponRuneId.ArbalestEmberFan));
            Assert.That(profile.GetEquippedRune(1), Is.EqualTo(WeaponRuneId.BladeAerialHarvest));
            Assert.That(profile.GetEquippedRune(2), Is.EqualTo(WeaponRuneId.ShotgunRecoilBoost));
        }

        private static void AssertEmptyExpansion(MetaProfileData profile)
        {
            Assert.That(ReadField<string[]>(profile, "unlockedCardIds"), Is.Empty);
            Assert.That(ReadField<int[]>(profile, "unlockedRunes"), Is.Empty);
            Assert.That(ReadField<int[]>(profile, "completedBounties"), Is.Empty);
            CollectionAssert.AreEqual(new[] { 0, 0, 0 }, ReadField<int[]>(profile, "equippedRunes"));
            for (int i = 0; i < UnlockableCardCatalog.AllUnlockableCardIds.Length; i++)
                Assert.That(profile.IsCardUnlocked(UnlockableCardCatalog.AllUnlockableCardIds[i]), Is.False);
            for (int i = 0; i < MetaBountyCatalog.Count; i++)
                Assert.That(profile.IsBountyCompleted((MetaBountyId)i), Is.False);
        }

        private static T ReadField<T>(MetaProfileData profile, string name) =>
            (T)typeof(MetaProfileData).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(profile);
    }
}
