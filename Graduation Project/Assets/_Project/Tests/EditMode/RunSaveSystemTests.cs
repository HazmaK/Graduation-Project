using System;
using System.IO;
using NUnit.Framework;
using RetroFPS.Meta;
using RetroFPS.Relics;
using RetroFPS.Player;
using RetroFPS.Weapons;
using RetroFPS.Run;
using RetroFPS.Run.Cards;
using RetroFPS.Run.Meta;
using RetroFPS.Save;
using RetroFPS.Stats;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RetroFPS.Tests.EditMode
{
    /// <summary>Checkpoint persistence, recovery, handoff and deterministic reconstruction.</summary>
    public sealed class RunSaveSystemTests
    {
        private string _path;

        /// <summary>Isolates profile and checkpoint operations from the player's files.</summary>
        [SetUp]
        public void SetUp()
        {
            _path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "run.json");
            RunSaveRuntime.SetForTesting();
            MetaRuntime.SetForTesting(new MetaProfileData());
        }

        /// <summary>Releases runtime references and removes temporary generations.</summary>
        [TearDown]
        public void TearDown()
        {
            RunEvents.SetCurrentRun(null);
            RunSaveRuntime.ResetForTesting();
            MetaRuntime.ResetForTesting();
            SaveFileIO.DeleteWithBackup(_path);
            string directory = Path.GetDirectoryName(_path);
            if (Directory.Exists(directory)) Directory.Delete(directory);
        }

        /// <summary>Exercises invalid, missing and malformed primary generations.</summary>
        [Test]
        public void AtomicWriteRecoversAndDeletesAllGenerations()
        {
            Assert.IsTrue(SaveFileIO.WriteAtomicWithBackup(_path, "17"));
            Assert.IsTrue(SaveFileIO.WriteAtomicWithBackup(_path, "23"));
            Assert.AreEqual("17", File.ReadAllText(_path + ".bak"));
            Assert.IsFalse(File.Exists(_path + ".tmp"));
            bool Read(out int value) => SaveFileIO.TryReadWithBackup<int>(_path, int.Parse, n => n > 0, out value);
            Assert.IsTrue(Read(out int current));
            Assert.AreEqual(23, current);
            File.Delete(_path);
            Assert.IsTrue(Read(out current));
            Assert.AreEqual(17, current);
            foreach (string invalid in new[] { "-1", "broken" })
            {
                File.WriteAllText(_path, invalid);
                Assert.IsTrue(Read(out current));
                Assert.AreEqual(17, current);
            }
            File.WriteAllText(_path + ".bak", "broken");
            Assert.IsFalse(Read(out _));
            File.WriteAllText(_path + ".tmp", "partial");
            SaveFileIO.DeleteWithBackup(_path);
            Assert.IsFalse(File.Exists(_path) || File.Exists(_path + ".bak") || File.Exists(_path + ".tmp"));
        }

        /// <summary>Checks backward-compatible profile recovery.</summary>
        [Test]
        public void CorruptProfileRecoversPreviousBalance()
        {
            var service = new MetaProfileService(_path);
            var profile = new MetaProfileData();
            profile.AddSoulShards(13);
            service.Save(profile);
            profile.AddSoulShards(7);
            service.Save(profile);
            File.WriteAllText(_path, "{");
            Assert.AreEqual(13, service.Load().SoulShards);
        }

        /// <summary>Repairs arrays and counters while retaining signed seeds and unsigned stream words.</summary>
        [Test]
        public void SnapshotRepairsAndPreviewsJson()
        {
            var data = JsonUtility.FromJson<RunSaveData>(
                @"{""schemaVersion"":1,""sceneName"":""Tower"",""floorIndex"":4,""phase"":2,""seed"":-3,
                ""boneKeys"":-1,""cardIds"":[""a"",""b""],""cardPurified"":[true],""cardEmpowered"":null,
                ""streamStates"":[4294967295],""bountyCounts"":[-5],""elapsedSeconds"":12.5,""savedAtUtcTicks"":42}");
            data.EnsureValid();
            Assert.IsTrue(data.IsStructurallyValid());
            Assert.AreEqual(0, data.BoneKeys);
            Assert.AreEqual(0, data.BountyCounts[0]);
            Assert.AreEqual(44, data.StreamStates.Length);
            Assert.AreEqual(uint.MaxValue, data.StreamStates[0]);
            Assert.AreEqual(-3, data.Seed);
            CollectionAssert.AreEqual(new[] { true, false }, data.CardPurified);
            Assert.AreEqual(2, data.CardEmpowered.Length);
            var summary = JsonUtility.FromJson<RunSaveData>(JsonUtility.ToJson(data)).ToSummary();
            Assert.IsTrue(summary.HasSave && summary.IsInAraf);
            Assert.AreEqual(5, summary.FloorNumber);
            Assert.AreEqual(2, summary.CardCount);
            Assert.AreEqual("Tower", summary.SceneName);
            Assert.AreEqual(12.5f, summary.ElapsedSeconds);
            Assert.AreEqual(42L, summary.SavedAtUtcTicks);
        }

        /// <summary>Checks non-finite fields without relying on a JSON parser accepting nonstandard numbers.</summary>
        [Test]
        public void NonFiniteVitalsAreRepaired()
        {
            var data = Capture(new RunState(7));
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic;
            typeof(RunSaveData).GetField("elapsedSeconds", flags).SetValue(data, float.NaN);
            typeof(RunSaveData).GetField("playerHealth", flags).SetValue(data, float.PositiveInfinity);
            data.EnsureValid();
            Assert.AreEqual(0f, data.ElapsedSeconds);
            Assert.AreEqual(0f, data.PlayerHealth);
        }

        /// <summary>Checks separate overheal, ammunition and empty Will after JSON reload.</summary>
        [Test]
        public void PlayerResourcesRoundTrip()
        {
            var root = new GameObject("Checkpoint test");
            try
            {
                var health = root.AddComponent<PlayerHealth>();
                var ammo = root.AddComponent<PlayerAmmoInventory>();
                var energy = root.AddComponent<PlayerEnergy>();
                health.ApplySavedSnapshot(health.MaxHealth, 9f);
                ammo.ApplySavedSnapshot(15, 3);
                energy.ApplySavedSnapshot(0);
                RunSaveRuntime.Save(RunSaveMapper.Capture(new RunState(3), "Tower", health, ammo, energy, null));
                health.ApplySavedSnapshot(1f, 0f);
                ammo.ApplySavedSnapshot(0, 0);
                energy.RestoreAll();
                var data = RunSaveRuntime.Load();
                Assert.AreEqual(9f, data.PlayerOverheal);
                RunSaveMapper.ApplyPlayerSnapshot(data, health, ammo, energy, null);
                Assert.AreEqual(health.MaxHealth + 9f, health.CurrentHealth);
                Assert.AreEqual(15, ammo.CurrentBolts);
                Assert.AreEqual(3, ammo.CurrentShells);
                Assert.AreEqual(0, energy.Current);
            }
            finally { Object.DestroyImmediate(root); }
        }

        /// <summary>Invalid headers must not become resumable through deserialization.</summary>
        [TestCase(0, 0, "Tower")]
        [TestCase(2, 0, "Tower")]
        [TestCase(1, -1, "Tower")]
        [TestCase(1, 0, "")]
        public void InvalidHeaderFallsBack(int version, int floor, string scene)
        {
            var service = new RunSaveService(_path);
            var good = Capture(new RunState(82));
            service.Save(good);
            service.Save(Capture(new RunState(83)));
            string json = $"{{\"schemaVersion\":{version},\"sceneName\":\"{scene}\",\"floorIndex\":{floor}}}";
            Assert.IsFalse(JsonUtility.FromJson<RunSaveData>(json).IsStructurallyValid());
            File.WriteAllText(_path, json);
            Assert.IsTrue(service.HasValidSave());
            Assert.AreEqual(82, service.Load().Seed);
            service.Delete();
            Assert.IsNull(service.Load());
        }

        /// <summary>Checks next-floor capture, isolated reads and one-shot resume semantics.</summary>
        [Test]
        public void PendingResumeIsConsumedOnce()
        {
            var state = new RunState(3);
            var data = RunSaveMapper.Capture(state, "Tower", null, null, null, null, 1);
            Assert.AreEqual(0, state.FloorIndex);
            Assert.IsFalse(RunSaveRuntime.HasValidSave);
            RunSaveRuntime.Save(data);
            Assert.IsTrue(RunSaveRuntime.HasValidSave);
            Assert.AreEqual(2, RunSaveRuntime.PeekSummary().FloorNumber);
            var loaded = RunSaveRuntime.Load();
            Assert.AreNotSame(data, loaded);
            RunSaveRuntime.SetPendingResume(loaded);
            Assert.IsTrue(RunSaveRuntime.HasPendingResume);
            Assert.AreSame(loaded, RunSaveRuntime.ConsumePendingResume());
            Assert.IsNull(RunSaveRuntime.ConsumePendingResume());
            RunSaveRuntime.SetForTesting(data);
            RunSaveRuntime.SetPendingResume(data);
            RunSaveRuntime.Delete();
            Assert.IsFalse(RunSaveRuntime.HasPendingResume || RunSaveRuntime.PeekSummary().HasSave);
        }

        /// <summary>Checks continuation from a noninitial generator position.</summary>
        [Test]
        public void RestoredGeneratorContinuesSequence()
        {
            var source = new RunRandom(123);
            source.NextUInt();
            source.GetState(out uint a, out uint b, out uint c, out uint d);
            var target = new RunRandom(456);
            target.RestoreState(a, b, c, d);
            for (int i = 0; i < 128; i++) Assert.AreEqual(source.NextUInt(), target.NextUInt());
        }

        private static RunSaveData Capture(RunState state) =>
            RunSaveMapper.Capture(state, "Tower", null, null, null, null);

        /// <summary>Replays upgrades, sets, offers, counters and every independent stream.</summary>
        [Test]
        public void FullRunRoundTripsThroughJsonAndPublication()
        {
            var catalog = ScriptableObject.CreateInstance<CardCatalog>();
            var cards = new CurseBlessingDefinition[6];
            try
            {
                for (int i = 0; i < cards.Length; i++)
                {
                    cards[i] = ScriptableObject.CreateInstance<CurseBlessingDefinition>();
                    cards[i].Configure("card" + i, "", "", "", "", Color.white, new[]
                    {
                        new StatModifier(StatId.DamageDealt, StatOp.AddPercent, 0.1f),
                        new StatModifier(StatId.MoveSpeed, StatOp.AddFlat, -1f)
                    });
                }
                catalog.Configure(cards);
                var state = new RunState(-321);
                RunEvents.SetCurrentRun(state);
                MetaRuntime.Profile.ApplyStatModifiers(state.Stats);
                state.ConfigureMeta(2, 3);
                state.TryConsumeReroll();
                state.TryConsumeRefuse();
                state.AdvanceFloor();
                state.ConsumeArafCharge();
                state.SetPhase(RunPhase.InAraf);
                state.AdvanceElapsedTime(17.5f);
                state.AddBoneKeys(4);
                state.ActiveRelic.Equip(ActiveRelicId.BellOfPenance, false);
                state.ActiveRelic.AddCharge(3);
                Assert.IsTrue(state.Cards.TryAcquire(cards[0]));
                Assert.IsTrue(state.Cards.TryAcquire(cards[1]));
                Assert.IsTrue(state.Cards.TryPurifyCurse(0));
                Assert.IsTrue(state.Cards.TryEmpowerCard(1));
                state.CardOffers.ConfigureVisit(5);
                Assert.IsTrue(state.CardOffers.TryRoll(catalog, state.Cards, out _));
                state.Record.RecordRoomCleared();
                state.Record.RecordSealBroken();
                state.Record.RecordBossDefeated();
                state.Record.RecordKill(true, true, false);
                state.Record.RecordKill(false, false, true);
                state.Record.RecordDamage(9.5f);
                state.Record.SetLastShardsAwarded(14);
                for (int i = 0; i < 11; i++) state.GetStream((RunStream)i).NextUInt();
                var before = Capture(state);
                RunSaveRuntime.Save(before);
                RunEvents.SetCurrentRun(null);
                var restored = RunSaveMapper.RestoreRunState(RunSaveRuntime.Load(), catalog, MetaRuntime.Profile);
                RunEvents.SetCurrentRun(restored);
                Assert.AreEqual(1, RunBountyTracker.GetProgress(MetaBountyId.RoomSweeper));
                Assert.IsTrue(restored.Cards.IsPurified(0) && restored.Cards.IsEmpowered(1));
                Assert.AreSame(cards[1], restored.Cards.Get(1));
                Assert.AreEqual(state.Stats.Evaluate(StatId.DamageDealt, 100f),
                    restored.Stats.Evaluate(StatId.DamageDealt, 100f));
                Assert.AreEqual(3, restored.ActiveRelic.Charge);
                Assert.AreEqual(4, restored.BoneKeys);
                Assert.AreEqual(2, restored.Record.TotalKills);
                Assert.AreEqual(1, restored.CardOffers.OffersMade);
                Assert.AreEqual(1, before.ConsecutiveCommonOnlyOffers);
                var after = Capture(restored);
                string WithoutTime(RunSaveData data) => JsonUtility.ToJson(data).Replace(
                    "\"savedAtUtcTicks\":" + data.SavedAtUtcTicks, "\"savedAtUtcTicks\":0");
                Assert.AreEqual(WithoutTime(before), WithoutTime(after));
                for (int i = 0; i < 11; i++)
                    Assert.AreEqual(state.GetStream((RunStream)i).NextUInt(), restored.GetStream((RunStream)i).NextUInt());
            }
            finally
            {
                foreach (var card in cards) if (card != null) Object.DestroyImmediate(card);
                Object.DestroyImmediate(catalog);
            }
        }
    }
}
