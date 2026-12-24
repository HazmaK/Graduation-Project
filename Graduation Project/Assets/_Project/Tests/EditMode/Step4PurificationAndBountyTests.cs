using NUnit.Framework;
using RetroFPS.Meta;
using RetroFPS.Run;
using RetroFPS.Run.Cards;
using RetroFPS.Run.Meta;
using RetroFPS.Stats;
using UnityEngine;

namespace RetroFPS.Tests.EditMode
{
    public sealed class Step4PurificationAndBountyTests
    {
        private CurseBlessingDefinition _cardA;
        private CurseBlessingDefinition _cardB;

        [SetUp]
        public void SetUp()
        {
            MetaRuntime.ResetForTesting();
            MetaRuntime.SetForTesting(new MetaProfileData());
            RunEvents.SetCurrentRun(new RunState(42));
            _cardA = CreateCard("test_card_a",
                new StatModifier(StatId.DamageDealt, StatOp.AddPercent, 0.20f),
                new StatModifier(StatId.MaxHealth, StatOp.AddFlat, -20f));
            _cardB = CreateCard("brief_ember",
                new StatModifier(StatId.DamageTaken, StatOp.AddPercent, -0.15f),
                new StatModifier(StatId.DashRechargeTime, StatOp.AddPercent, 0.25f));
        }

        [TearDown]
        public void TearDown()
        {
            if (_cardA != null) Object.DestroyImmediate(_cardA);
            if (_cardB != null) Object.DestroyImmediate(_cardB);
            RunEvents.SetCurrentRun(null);
            MetaRuntime.ResetForTesting();
        }

        [Test]
        public void TryPurifyCurse_StripsOnlyCurseModifiers_AndDisablesMechanicalCurse()
        {
            RunState run = RunEvents.CurrentRun;
            Assert.IsTrue(run.Cards.TryAcquire(_cardA));
            Assert.IsTrue(run.Cards.TryAcquire(_cardB));

            Assert.That(run.Stats.Evaluate(StatId.DamageDealt, 100f), Is.EqualTo(120f).Within(0.01f));
            Assert.That(run.Stats.Evaluate(StatId.MaxHealth, 100f), Is.EqualTo(80f).Within(0.01f));
            Assert.That(run.Stats.Evaluate(StatId.DamageTaken, 100f), Is.EqualTo(85f).Within(0.01f));
            Assert.That(run.Stats.Evaluate(StatId.DashRechargeTime, 2f), Is.EqualTo(2.5f).Within(0.01f));
            Assert.IsTrue(MechanicalCardEffects.HasBriefEmberCurse);

            Assert.IsTrue(run.Cards.TryPurifyCurse(0));
            Assert.IsFalse(run.Cards.TryPurifyCurse(0)); // Idempotent guard
            Assert.That(run.Stats.Evaluate(StatId.DamageDealt, 100f), Is.EqualTo(120f).Within(0.01f));
            Assert.That(run.Stats.Evaluate(StatId.MaxHealth, 100f), Is.EqualTo(100f).Within(0.01f));

            Assert.IsTrue(run.Cards.TryPurifyCurse(1));
            Assert.That(run.Stats.Evaluate(StatId.DamageTaken, 100f), Is.EqualTo(85f).Within(0.01f));
            Assert.That(run.Stats.Evaluate(StatId.DashRechargeTime, 2f), Is.EqualTo(2f).Within(0.01f));
            Assert.IsFalse(MechanicalCardEffects.HasBriefEmberCurse);
            Assert.IsTrue(MechanicalCardEffects.HasBriefEmber);
        }

        [Test]
        public void TryEmpowerCard_AmplifiesBoonByFiftyPercent_WithoutAmplifyingCurse()
        {
            RunState run = RunEvents.CurrentRun;
            Assert.IsTrue(run.Cards.TryAcquire(_cardA));
            Assert.IsTrue(run.Cards.TryEmpowerCard(0));
            Assert.IsFalse(run.Cards.TryEmpowerCard(0));
            Assert.IsTrue(run.Cards.IsEmpowered(0));

            Assert.That(run.Stats.Evaluate(StatId.DamageDealt, 100f), Is.EqualTo(130f).Within(0.01f));
            Assert.That(run.Stats.Evaluate(StatId.MaxHealth, 100f), Is.EqualTo(80f).Within(0.01f));
        }

        [Test]
        public void TrySacrificeCard_RemovesModifiersAndCompactsStateArrays()
        {
            RunState run = RunEvents.CurrentRun;
            Assert.IsTrue(run.Cards.TryAcquire(_cardA));
            Assert.IsTrue(run.Cards.TryAcquire(_cardB));
            Assert.IsTrue(run.Cards.TryPurifyCurse(1));

            Assert.IsTrue(run.Cards.TrySacrificeCard(0, out CurseBlessingDefinition removed));
            Assert.AreSame(_cardA, removed);
            Assert.AreEqual(1, run.Cards.Count);
            Assert.AreSame(_cardB, run.Cards.Get(0));
            Assert.IsTrue(run.Cards.IsPurified(0));
            Assert.That(run.Stats.Evaluate(StatId.DamageDealt, 100f), Is.EqualTo(100f).Within(0.01f));
            Assert.That(run.Stats.Evaluate(StatId.MaxHealth, 100f), Is.EqualTo(100f).Within(0.01f));
        }

        [Test]
        public void MetaBountyCatalog_HasValidLocalizationKeys_AndProgressProviderTracksRun()
        {
            for (int i = 0; i < MetaBountyCatalog.Count; i++)
            {
                MetaBountyId id = (MetaBountyId)i;
                Assert.IsFalse(string.IsNullOrEmpty(MetaBountyCatalog.GetNameKey(id)));
                Assert.IsFalse(string.IsNullOrEmpty(MetaBountyCatalog.GetDescKey(id)));
            }

            MetaRuntime.SetBountyProgressProvider(RunBountyTracker.GetProgress);
            RunBountyTracker.RecordParry();
            RunBountyTracker.RecordParry();
            Assert.AreEqual(2, MetaRuntime.GetBountyProgress(MetaBountyId.ParryInitiate));
        }

        [Test]
        public void RunEvents_PurifyShrineLifecycle_InvokesConsumedOnceAndResets()
        {
            int opened = 0;
            int closed = 0;
            int consumed = 0;
            void HandleOpen() => opened++;
            void HandleClose() => closed++;
            RunEvents.OnPurifyShrineOpened += HandleOpen;
            RunEvents.OnPurifyShrineClosed += HandleClose;
            try
            {
                RunEvents.RaisePurifyShrineOpened(() => consumed++);
                Assert.IsTrue(RunEvents.IsPurifyShrineOpen);
                Assert.AreEqual(1, opened);

                RunEvents.NotifyPurifyShrineConsumed();
                RunEvents.NotifyPurifyShrineConsumed();
                Assert.AreEqual(1, consumed);

                RunEvents.RaisePurifyShrineClosed();
                Assert.IsFalse(RunEvents.IsPurifyShrineOpen);
                Assert.AreEqual(1, closed);
            }
            finally
            {
                RunEvents.OnPurifyShrineOpened -= HandleOpen;
                RunEvents.OnPurifyShrineClosed -= HandleClose;
            }
        }

        private static CurseBlessingDefinition CreateCard(string id, params StatModifier[] modifiers)
        {
            CurseBlessingDefinition card = ScriptableObject.CreateInstance<CurseBlessingDefinition>();
            var type = typeof(CurseBlessingDefinition);
            type.GetField("id", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(card, id);
            type.GetField("modifiers", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(card, modifiers);
            return card;
        }
    }
}
