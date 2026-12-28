using System.Reflection;
using NUnit.Framework;
using RetroFPS.Meta;
using RetroFPS.Player;
using RetroFPS.Core.Energy;
using RetroFPS.Pause;
using RetroFPS.Run;
using RetroFPS.Run.Cards;
using RetroFPS.Stats;
using UnityEngine;

namespace RetroFPS.Tests.EditMode
{
    /// <summary>Integration between the in-memory profile, run lifetime, card offers and combat.</summary>
    public sealed class Step2GameplayMetaHooksTests : CardTestFixture
    {
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        private GameObject _root;
        private IPauseService _previousPause;
        private float _previousDelta;

        [SetUp]
        public void SetUp()
        {
            MetaRuntime.SetForTesting(new MetaProfileData());
            _previousPause = GamePause.Service;
            _previousDelta = GamePause.UnscaledDeltaTime;
            GamePause.SetService(null);
            _root = new GameObject("Gameplay meta test");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
            MetaRuntime.ResetForTesting();
            GamePause.SetService(_previousPause);
            typeof(GamePause).GetField("unscaledDeltaTime", BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(null, _previousDelta);
        }

        [Test]
        public void RunDefaultsAndClampsAreIndependentOfProfileUntilConfigured()
        {
            Upgrade(MetaUpgradeId.FateDice, 3);
            var run = new RunState(7);
            Assert.That(run.CardChoiceCount, Is.EqualTo(2));
            Assert.That(run.CardOffers.ChoiceCount, Is.EqualTo(2));
            Assert.That(run.RerollsRemaining, Is.EqualTo(RunState.DefaultRerollsPerRun));
            Assert.That(run.TryConsumeReroll(), Is.True);
            Assert.That(run.RerollsRemaining, Is.Zero);
            Assert.That(run.TryConsumeReroll(), Is.False);
            run.ConfigureMeta(-1, 0);
            Assert.That(run.RerollsRemaining, Is.Zero);
            Assert.That(run.CardChoiceCount, Is.EqualTo(2));
            run.ConfigureMeta(1, 4);
            Assert.That(run.CardChoiceCount, Is.EqualTo(3));
            Assert.That(run.CardOffers.ChoiceCount, Is.EqualTo(3));
        }

        [Test]
        public void OfferCompactsNullEntriesAndIncludesTheThirdChoice()
        {
            var a = CreateCard("a");
            var b = CreateCard("b");
            var c = CreateCard("c");
            var offer = new CardOffer(a, b, c);
            Assert.That(offer.Count, Is.EqualTo(3));
            Assert.That(offer.Get(2), Is.SameAs(c));
            Assert.That(offer.Contains(c), Is.True);
            Assert.That(offer.Contains(null), Is.False);
            Assert.That(new CardOffer(null, b, c).Get(0), Is.SameAs(b));
            Assert.That(new CardOffer(a, null, c).Get(1), Is.SameAs(c));
            var single = new CardOffer(null, null, c);
            Assert.That(single.Count, Is.EqualTo(1));
            Assert.That(single.Get(0), Is.SameAs(c));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => single.Get(1));
        }

        [Test]
        public void RerollDrawsThreeDistinctNewChoicesAfterArafBudgetRunsOut()
        {
            var run = new RunState(11);
            var owned = CreateCard("owned");
            Assert.That(run.Cards.TryAcquire(owned), Is.True);
            var catalog = CreateCatalog(owned, CreateCard("a"), CreateCard("b"), CreateCard("c"),
                CreateCard("d"), CreateCard("e"), CreateCard("f"), CreateCard("f"));
            var roller = run.CardOffers;
            roller.ConfigureChoiceCount(3);
            roller.ConfigureVisit(1);
            var rarity = CardRarityMultipliers.One;
            Assert.That(roller.TryRoll(catalog, run.Cards, in rarity, out CardOffer first), Is.True);
            Assert.That(roller.CanOffer, Is.False);
            Assert.That(roller.TryReroll(catalog, run.Cards, in rarity, out CardOffer next), Is.True);
            Assert.That(first.Count, Is.EqualTo(3));
            Assert.That(next.Count, Is.EqualTo(3));
            var seen = new System.Collections.Generic.HashSet<string> { owned.Id };
            for (int i = 0; i < 3; i++)
            {
                Assert.That(seen.Add(first.Get(i).Id), Is.True);
                Assert.That(seen.Add(next.Get(i).Id), Is.True);
            }
            Assert.That(roller.TryReroll(catalog, run.Cards, in rarity, out _), Is.False);
            Assert.That(roller.OffersMade, Is.EqualTo(1));
        }

        [Test]
        public void ThreeChoiceTowerOffersFillTwelveSlotsWithoutRepeatingOrOverflowing()
        {
            var cards = new CurseBlessingDefinition[CardOfferRoller.MaxOffersCap * 3 + 1];
            for (int i = 0; i < cards.Length; i++) cards[i] = CreateCard("capacity_" + i);
            var catalog = CreateCatalog(cards);
            var roller = new RunState(31).CardOffers;
            roller.ConfigureChoiceCount(3);
            var rarity = CardRarityMultipliers.One;
            var seen = new System.Collections.Generic.HashSet<string>();
            for (int i = 0; i < CardOfferRoller.MaxOffersCap; i++)
            {
                Assert.That(roller.TryRollTower(catalog, null, in rarity, out CardOffer offer), Is.True);
                Assert.That(offer.Count, Is.EqualTo(3));
                for (int j = 0; j < offer.Count; j++) Assert.That(seen.Add(offer.Get(j).Id), Is.True);
            }
            Assert.That(roller.TryReroll(catalog, null, in rarity, out _), Is.False);
            Assert.That(roller.OffersMade, Is.Zero);
        }

        [Test]
        public void RerollCannotSpendFromAClosedOrReplacedRun()
        {
            var oldRun = new RunState(1);
            var newRun = new RunState(2);
            oldRun.ConfigureMeta(1, 2);
            newRun.ConfigureMeta(1, 2);
            var initial = new CardOffer(CreateCard("initial"), null);
            var replacement = new CardOffer(CreateCard("replacement"), null);
            RunEvents.SetCurrentRun(oldRun);
            RunEvents.RaiseCardOfferOpened(initial, (out CardOffer next) =>
            {
                RunEvents.SetCurrentRun(newRun);
                next = replacement;
                return true;
            });
            Assert.That(RunEvents.TryRerollCurrentOffer(), Is.False);
            Assert.That(oldRun.RerollsRemaining, Is.EqualTo(1));
            Assert.That(newRun.RerollsRemaining, Is.EqualTo(1));
            Assert.That(RunEvents.IsCardOfferOpen, Is.False);
            RunEvents.RaiseCardOfferOpened(initial);
            Assert.That(RunEvents.TryRerollCurrentOffer(), Is.False);
        }

        [Test]
        public void AltarRerollPublishesUpdatedOfferAndExhaustionPreservesLastChoiceAndCharge()
        {
            var run = new RunState(9);
            run.ConfigureMeta(2, 3);
            RunEvents.SetCurrentRun(run);
            var catalog = CreateCatalog(CreateCard("a"), CreateCard("b"), CreateCard("c"), CreateCard("d"));
            var rarity = CardRarityMultipliers.One;
            Assert.That(run.CardOffers.TryRollTower(catalog, run.Cards, in rarity, out CardOffer initial), Is.True);
            Assert.That(initial.Count, Is.EqualTo(3));
            var altar = _root.AddComponent<ArafCardAltar>();
            altar.Initialize(initial, catalog, in rarity);
            Set(altar, "_armedAt", 0f);
            var player = _root.AddComponent<PlayerHealth>();
            Invoke(altar, "TryOpen", player.GetComponent<SphereCollider>());
            int calls = 0;
            RunEvents.OnCardOfferRerolled += offer =>
            {
                calls++;
                Assert.That(run.RerollsRemaining, Is.EqualTo(1));
                Assert.That(offer.Count, Is.EqualTo(1));
                Assert.That(initial.Contains(offer.Get(0)), Is.False);
                Assert.That(RunEvents.CurrentCardOffer.Get(0), Is.SameAs(offer.Get(0)));
                Assert.That(Get<CardOffer>(altar, "_offer").Get(0), Is.SameAs(offer.Get(0)));
            };
            Assert.That(RunEvents.TryRerollCurrentOffer(), Is.True);
            var replacement = RunEvents.CurrentCardOffer.Get(0);
            Assert.That(RunEvents.TryRerollCurrentOffer(), Is.False);
            Assert.That(run.RerollsRemaining, Is.EqualTo(1));
            Assert.That(calls, Is.EqualTo(1));
            RunEvents.ResolveCardOffer(replacement);
            Assert.That(run.Cards.Has(replacement), Is.True);
            Assert.That(RunEvents.TryRerollCurrentOffer(), Is.False);
        }

        [Test]
        public void RestoreDashChargePreservesProgressUntilFullAndNotifiesHud()
        {
            var movement = _root.AddComponent<PlayerMovement>();
            Invoke(movement, "Awake");
            var energy = _root.GetComponent<PlayerEnergy>();
            Assert.That(energy.TryConsume(energy.Max), Is.True);
            var pool = Get<EnergyPool>(energy, "_pool");
            pool.Tick(0.5f, energy.BaseRechargeTime);
            int reported = -1;
            movement.OnDashChargesChanged += (current, max) => reported = current;
            movement.RestoreDashCharge(1);
            Assert.That(reported, Is.EqualTo(1));
            Assert.That(movement.CurrentDashCharges, Is.EqualTo(1));
            Assert.That(pool.RechargeTimer, Is.EqualTo(0.5f));
            movement.RestoreDashCharge(int.MaxValue);
            Assert.That(reported, Is.EqualTo(movement.MaxDashCharges));
            Assert.That(pool.RechargeTimer, Is.Zero);
        }

        [Test]
        public void ParryExtendsWindowRefundsDashAndBoostsOverhealAndReflection()
        {
            Upgrade(MetaUpgradeId.WindStep, 2);
            Upgrade(MetaUpgradeId.KeenVerdict, 3);
            var health = _root.AddComponent<PlayerHealth>();
            Set(health, "_currentHealth", health.MaxHealth);
            var movement = _root.GetComponent<PlayerMovement>();
            Invoke(movement, "Awake");
            var energy = _root.GetComponent<PlayerEnergy>();
            Assert.That(energy.TryConsume(energy.Max), Is.True);
            var parry = _root.AddComponent<PlayerParryController>();
            Set(_root.GetComponent<PlayerLook>(), "playerCamera", _root.AddComponent<Camera>());
            var clip = AudioClip.Create("Meta test", 16, 1, 44100, false);
            try
            {
                Set(parry, "customParrySound", clip);
                Invoke(parry, "Awake");
                var timer = Get<CounterVerdictTimer>(parry, "_timer");
                Assert.That(timer.TryStart(), Is.True);
                timer.Tick(Get<float>(parry, "counterActiveWindow") + 0.01f);
                Assert.That(parry.IsParrying, Is.True);
                PlayerParryControllerTests.WithIsolatedFeedback(parry.NotifyProjectileParried, 13);
                Assert.That(movement.CurrentDashCharges, Is.EqualTo(1));
                Assert.That(health.CurrentHealth, Is.EqualTo(112f));
                Assert.That(parry.ReflectedDamageMultiplier, Is.EqualTo(3f));
                Assert.That(parry.ReflectedSpeedMultiplier, Is.EqualTo(1.7f));
            }
            finally
            {
                Object.DestroyImmediate(clip);
            }
        }

        [Test]
        public void BloodVeinFillsStartingHealthAndSlowsOverhealDecayWithoutCrossingMaximum()
        {
            Upgrade(MetaUpgradeId.BloodVein, 2);
            var health = _root.AddComponent<PlayerHealth>();
            Set(health, "_currentHealth", health.BaseMaxHealth);
            var stats = new StatSheet();
            MetaRuntime.Profile.ApplyStatModifiers(stats);
            PlayerStats.SetCurrent(stats);
            Invoke(health, "Start");
            Assert.That(health.CurrentHealth, Is.EqualTo(110f));
            Set(health, "_currentHealth", 120f);
            Invoke(health, "DecayOverheal", health.MaxHealth, 2f);
            Assert.That(health.CurrentHealth, Is.EqualTo(114.75f).Within(0.001f));
            Invoke(health, "DecayOverheal", health.MaxHealth, 10f);
            Assert.That(health.CurrentHealth, Is.EqualTo(health.MaxHealth));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void DirectorCreditsOnePayoutBeforeDeathListenersEvenAfterVictory(bool victory)
        {
            var director = _root.AddComponent<RunDirector>();
            var run = new RunState(123);
            Set(director, "_state", run);
            RunEvents.SetCurrentRun(run);
            Invoke(director, "OnEnable");
            run.Record.RecordRoomCleared();
            run.Record.RecordSealBroken();
            for (int i = 0; i < 5; i++) run.Record.RecordKill(false, false, false);
            int expected = SoulShardCalculator.Calculate(1, 1, victory ? 1 : 0, 5).Total;
            if (victory)
            {
                run.Record.RecordBossDefeated();
                RunEvents.RaiseFloorCleared();
                Assert.That(run.Record.LastShardsAwarded, Is.EqualTo(expected));
            }
            int displayed = -1;
            RunEvents.OnTrueDeath += () => displayed = run.Record.LastShardsAwarded;
            Invoke(director, "TrueDeath");
            Assert.That(displayed, Is.EqualTo(expected));
            Invoke(director, "TrueDeath");
            Assert.That(MetaRuntime.Profile.SoulShards, Is.EqualTo(expected));
            Assert.That(MetaRuntime.Profile.TotalRuns, Is.EqualTo(1));
            Assert.That(MetaRuntime.Profile.TotalVictories, Is.EqualTo(victory ? 1 : 0));
        }

        private static void Upgrade(MetaUpgradeId id, int levels)
        {
            MetaRuntime.Profile.AddSoulShards(10000);
            for (int i = 0; i < levels; i++) Assert.That(MetaRuntime.Profile.TryPurchase(id), Is.True);
        }

        private static T Get<T>(object target, string field) =>
            (T)target.GetType().GetField(field, PrivateInstance).GetValue(target);

        private static void Set(object target, string field, object value) =>
            target.GetType().GetField(field, PrivateInstance).SetValue(target, value);

        private static void Invoke(object target, string method, params object[] args) =>
            target.GetType().GetMethod(method, PrivateInstance).Invoke(target, args);
    }
}
