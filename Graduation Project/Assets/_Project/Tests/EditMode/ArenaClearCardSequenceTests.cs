using System.Reflection;
using NUnit.Framework;
using RetroFPS.Run;
using RetroFPS.Run.Cards;
using RetroFPS.Tests.EditMode;
using UnityEngine;

namespace RetroFPS.Tests
{
    /// <summary>Verifies arena reward timing and direct delivery without a scene altar.</summary>
    public sealed class ArenaClearCardSequenceTests : CardTestFixture
    {
        /// <summary>Checks symmetric smoothstep easing and proportional physics away from unit speed.</summary>
        [Test]
        public void SlowMoRampEasesTimeScaleAndScalesFixedDeltaTime()
        {
            var state = new ArenaClearOfferSequenceState();
            Assert.That(state.TryBegin(0.8f, 0.016f, false), Is.True);
            Assert.That(state.TryBegin(1f, 0.02f, true), Is.False);
            var step = state.Tick(1.075f);
            Assert.That(state.PhaseNormalizedProgress, Is.EqualTo(0.5f).Within(1e-6f));
            Assert.That(step.ApplyTimeScale, Is.True);
            // Midpoint of smoothstep(0.5) = 0.5 -> ratio = 1 - (1 - 0.03) * 0.5 = 0.515 -> 0.8 * 0.515 = 0.412.
            Assert.That(step.TimeScale, Is.EqualTo(0.412f).Within(1e-6f));
            Assert.That(step.FixedDeltaTime, Is.EqualTo(0.00824f).Within(1e-7f));
            Assert.That(state.CurrentTimeScale, Is.EqualTo(step.TimeScale));
        }

        /// <summary>The view must snapshot the original clock and receive the offer only once.</summary>
        [Test]
        public void FreezeBeatHoldsZeroAndRestoresBaselineBeforeOpeningOffer()
        {
            var state = new ArenaClearOfferSequenceState();
            state.TryBegin(0.75f, 0.015f, false);
            var freeze = state.Tick(2.15f);
            Assert.That(freeze.EnteredFreezeBeat, Is.True);
            Assert.That(freeze.TimeScale, Is.Zero);
            Assert.That(freeze.FixedDeltaTime, Is.EqualTo(0.015f));
            var hold = state.Tick(0.17f);
            Assert.That(hold.EnteredFreezeBeat || hold.ReadyToOpenOffer, Is.False);
            Assert.That(hold.TimeScale, Is.Zero);
            var open = state.Tick(0.17f);
            Assert.That(open.ReadyToOpenOffer && open.ApplyTimeScale, Is.True);
            Assert.That(open.TimeScale, Is.EqualTo(0.75f));
            Assert.That(open.FixedDeltaTime, Is.EqualTo(0.015f));
            Assert.That(state.Phase, Is.EqualTo(ArenaClearSequencePhase.AwaitingOfferClose));
            var waiting = state.Tick(10f);
            Assert.That(waiting.ApplyTimeScale || waiting.ReadyToOpenOffer, Is.False);
            Assert.That(state.NotifyOfferClosed(false).Completed, Is.True);
            Assert.That(state.IsActive, Is.False);
        }

        /// <summary>Checks symmetric resume speed matching the slow-mo floor, midpoint and exact restoration.</summary>
        [Test]
        public void NotifyOfferClosedRampsSymmetricallyToBaseline()
        {
            var state = new ArenaClearOfferSequenceState();
            state.TryBegin(0.8f, 0.016f, false);
            state.Tick(2.15f);
            state.Tick(0.34f);
            var start = state.NotifyOfferClosed(true);
            Assert.That(start.EnteredResumeRamp && start.ApplyTimeScale, Is.True);
            Assert.That(start.TimeScale, Is.EqualTo(0.024f).Within(1e-6f));
            Assert.That(start.FixedDeltaTime, Is.EqualTo(0.00048f).Within(1e-7f));
            Assert.That(state.Tick(1.075f).TimeScale, Is.EqualTo(0.412f).Within(1e-6f));
            var end = state.Tick(1.075f);
            Assert.That(end.Completed && end.ApplyTimeScale, Is.True);
            Assert.That(end.TimeScale, Is.EqualTo(0.8f));
            Assert.That(end.FixedDeltaTime, Is.EqualTo(0.016f));
            Assert.That(state.IsActive, Is.False);
        }

        /// <summary>Checks the reduced profile across all three timed stages.</summary>
        [Test]
        public void ReduceMotionShortensDurationsAndRaisesFloor()
        {
            var state = new ArenaClearOfferSequenceState();
            state.TryBegin(1f, 0.02f, true);
            // Midpoint of 0.30s smoothstep with 0.30 floor -> ratio = 0.65.
            Assert.That(state.Tick(0.15f).TimeScale, Is.EqualTo(0.65f).Within(1e-6f));
            Assert.That(state.Tick(0.15f).EnteredFreezeBeat, Is.True);
            Assert.That(state.Tick(0.08f).ReadyToOpenOffer, Is.True);
            state.NotifyOfferClosed(true);
            Assert.That(state.Tick(0.30f).Completed, Is.True);
        }

        /// <summary>Cancellation restores both captured values once, even mid-freeze.</summary>
        [Test]
        public void CancelRestoresExactBaselineTimeScale()
        {
            var state = new ArenaClearOfferSequenceState();
            state.TryBegin(0.63f, 0.0123f, false);
            state.Tick(1f);
            var reset = state.Cancel();
            Assert.That(reset.ApplyTimeScale, Is.True);
            Assert.That(reset.TimeScale, Is.EqualTo(0.63f));
            Assert.That(reset.FixedDeltaTime, Is.EqualTo(0.0123f));
            Assert.That(state.Phase, Is.EqualTo(ArenaClearSequencePhase.Idle));
            Assert.That(state.Cancel().ApplyTimeScale, Is.False);
        }

        /// <summary>Completing a Tower room delivers one synchronous offer without any altar wiring.</summary>
        [Test]
        public void TowerRoomCardAltarSpawner_DeliversDirectOfferWithoutAltarPrefab()
        {
            RunEvents.SetCurrentRun(new RunState(42));
            var card = CreateCard("tower_reward");
            var host = new GameObject("Tower reward test");
            try
            {
                var spawner = host.AddComponent<TowerRoomCardAltarSpawner>();
                spawner.Configure(null, CreateCatalog(card), null);
                var complete = typeof(TowerRoomCardAltarSpawner).GetMethod("HandleEncounterCompleted",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(complete, Is.Not.Null);
                complete.Invoke(spawner, null);
                Assert.That(RunEvents.IsCardOfferOpen, Is.True);
                Assert.That(RunEvents.CurrentCardOffer.Contains(card), Is.True);
                RunEvents.CancelCardOffer();
                complete.Invoke(spawner, null);
                Assert.That(RunEvents.IsCardOfferOpen, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }
    }
}
