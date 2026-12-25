using NUnit.Framework;
using RetroFPS.Relics;
using RetroFPS.Run;

namespace RetroFPS.Tests.EditMode
{
    /// <summary>Pure slot, inventory and loot stream contracts.</summary>
    public sealed class ActiveRelicStateTests
    {
        /// <summary>Checks every definition and localization stem.</summary>
        [TestCase(ActiveRelicId.BellOfPenance, 6, "bell_of_penance")]
        [TestCase(ActiveRelicId.BloodChalice, 7, "blood_chalice")]
        [TestCase(ActiveRelicId.CinderFlask, 5, "cinder_flask")]
        [TestCase(ActiveRelicId.PurgatoryMirror, 6, "purgatory_mirror")]
        [TestCase(ActiveRelicId.BoneMagnet, 5, "bone_magnet")]
        public void CatalogMatchesContract(ActiveRelicId id, int max, string stem)
        {
            Assert.AreEqual(5, ActiveRelicCatalog.Count);
            ActiveRelicSpec spec = ActiveRelicCatalog.Get(id);
            Assert.AreEqual(id, spec.Id);
            Assert.AreEqual(max, spec.MaxCharge);
            Assert.AreEqual("hud.relic." + stem + ".name", spec.NameKey);
            Assert.AreEqual("hud.relic." + stem + ".desc", spec.DescKey);
            Assert.AreEqual(1f, spec.AccentColor.a);
        }

        /// <summary>Checks full pickup, replacement and reset.</summary>
        [Test]
        public void SwapReturnsPreviousAndClearEmptiesSlot()
        {
            var slot = new ActiveRelicState();
            Assert.IsFalse(slot.TryConsumeCharge());
            Assert.AreEqual(ActiveRelicId.None, slot.Equip(ActiveRelicId.BellOfPenance));
            Assert.IsTrue(slot.IsReady);
            Assert.AreEqual(ActiveRelicId.BellOfPenance, slot.Equip(ActiveRelicId.BloodChalice));
            Assert.AreEqual(7, slot.Charge);
            slot.Clear();
            Assert.IsFalse(slot.HasRelic);
            Assert.IsFalse(slot.IsReady);
            Assert.AreEqual(0, slot.MaxCharge);
            Assert.AreEqual(0f, slot.ChargeNormalized);
        }

        /// <summary>Kill and parry rewards saturate without duplicate notifications.</summary>
        [Test]
        public void ChargeClampsAndConsumesOnce()
        {
            var slot = new ActiveRelicState();
            int changes = 0;
            slot.OnChanged += (id, current, max) =>
            {
                Assert.AreEqual(slot.Equipped, id);
                Assert.AreEqual(slot.Charge, current);
                Assert.AreEqual(slot.MaxCharge, max);
                changes++;
            };
            slot.AddCharge(1);
            slot.Equip(ActiveRelicId.BellOfPenance, false);
            slot.AddCharge(1);
            slot.AddCharge(2);
            Assert.AreEqual(0.5f, slot.ChargeNormalized);
            Assert.IsFalse(slot.TryConsumeCharge());
            slot.AddCharge(int.MaxValue);
            slot.AddCharge(2);
            Assert.AreEqual(6, slot.Charge);
            Assert.IsTrue(slot.TryConsumeCharge());
            Assert.IsFalse(slot.TryConsumeCharge());
            Assert.AreEqual(0, slot.Charge);
            Assert.AreEqual(5, changes);
        }

        /// <summary>Keys cannot underflow or carry between runs.</summary>
        [Test]
        public void BoneKeysOnlyPublishTransactions()
        {
            var run = new RunState(7);
            int changes = 0;
            run.OnBoneKeysChanged += count => { Assert.AreEqual(run.BoneKeys, count); changes++; };
            run.AddBoneKeys(-1);
            Assert.IsFalse(run.TryConsumeBoneKey());
            run.AddBoneKeys();
            run.AddBoneKeys(2);
            Assert.IsTrue(run.TryConsumeBoneKey());
            Assert.AreEqual(2, run.BoneKeys);
            Assert.AreEqual(3, changes);
            Assert.AreEqual(0, new RunState(7).BoneKeys);
        }

        /// <summary>Run switches publish fresh snapshots and detach old event sources.</summary>
        [Test]
        public void RunChangesForwardOnlyCurrentInventory()
        {
            RunState previous = RunEvents.CurrentRun;
            var first = new RunState(1);
            var second = new RunState(2);
            second.ActiveRelic.Equip(ActiveRelicId.BoneMagnet);
            second.AddBoneKeys(2);
            int keys = -1;
            int charge = -1;
            int hidden = 0;
            void OnKeys(int value) => keys = value;
            void OnSlot(ActiveRelicId id, int current, int max) => charge = current;
            void OnPrompt(bool visible, string prompt, string subject)
            {
                if (!visible) hidden++;
            }
            RunEvents.OnBoneKeysChanged += OnKeys;
            RunEvents.OnActiveRelicChanged += OnSlot;
            RunEvents.OnWorldPromptChanged += OnPrompt;
            try
            {
                RunEvents.SetCurrentRun(first);
                RunEvents.SetCurrentRun(second);
                first.AddBoneKeys();
                first.ActiveRelic.Equip(ActiveRelicId.BloodChalice);
                Assert.AreEqual(2, keys);
                Assert.AreEqual(5, charge);
                Assert.AreEqual(2, hidden);
                second.TryConsumeBoneKey();
                second.ActiveRelic.TryConsumeCharge();
                Assert.AreEqual(1, keys);
                Assert.AreEqual(0, charge);
                RunEvents.SetCurrentRun(null);
                Assert.AreEqual(0, keys);
                Assert.AreEqual(0, charge);
            }
            finally
            {
                RunEvents.OnBoneKeysChanged -= OnKeys;
                RunEvents.OnActiveRelicChanged -= OnSlot;
                RunEvents.OnWorldPromptChanged -= OnPrompt;
                RunEvents.SetCurrentRun(previous);
            }
        }

        /// <summary>Other streams cannot affect rolls or bypass exclusions.</summary>
        [Test]
        public void LootIsIndependentAndRepeatable()
        {
            var a = new RunState(42);
            var b = new RunState(42);
            Assert.AreEqual(10, (int)RunStream.RelicLoot);
            for (int i = 0; i < 120; i++)
            {
                a.GetStream(RunStream.Encounter).NextUInt();
                var excluded = (ActiveRelicId)(i % 6);
                ActiveRelicId roll = ActiveRelicCatalog.RollRandom(a.GetStream(RunStream.RelicLoot), excluded);
                Assert.AreEqual(ActiveRelicCatalog.RollRandom(b.GetStream(RunStream.RelicLoot), excluded), roll);
                Assert.AreNotEqual(excluded, roll);
                Assert.That((int)roll, Is.InRange(1, 5));
            }
        }
    }
}
