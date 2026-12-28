using System.Reflection;
using NUnit.Framework;
using RetroFPS.Combat;
using RetroFPS.Run;
using RetroFPS.Weapons;
using UnityEngine;

namespace RetroFPS.Tests.EditMode
{
    /// <summary>Deterministic tests for enemy and wave rewards.</summary>
    public sealed class AmmoDropEconomyTests
    {
        /// <summary>Checks interpolation, critical boost, suppression and curse scaling.</summary>
        [TestCase(-1f, 0.222f)]
        [TestCase(0.199f, 0.222f)]
        [TestCase(0.20f, 0.15f)]
        [TestCase(0.45f, 0.102f)]
        [TestCase(0.699f, 0.054192f)]
        [TestCase(0.70f, 0f)]
        [TestCase(1.1f, 0f)]
        public void AdaptiveChance(float ratio, float expected)
        {
            Assert.That(AmmoDropPolicy.ComputeAdaptiveGunDropChance(0.12f, ratio), Is.EqualTo(expected).Within(0.000001f));
            Assert.That(AmmoDropPolicy.ComputeAdaptiveGunDropChance(0.06f, ratio), Is.EqualTo(expected / 2f).Within(0.000001f));
        }

        /// <summary>Bounds base chance before scaling and final probability after scaling.</summary>
        [Test]
        public void ClampsChance()
        {
            Assert.That(AmmoDropPolicy.ComputeAdaptiveGunDropChance(-1f, 0f), Is.Zero);
            Assert.That(AmmoDropPolicy.ComputeAdaptiveGunDropChance(2f, 0f), Is.EqualTo(1f));
            Assert.That(AmmoDropPolicy.ComputeAdaptiveGunDropChance(2f, 0.45f), Is.EqualTo(0.85f).Within(0.00001f));
        }

        /// <summary>Suppression pauses the count even with pity due.</summary>
        [Test]
        public void SeventhEligibleKillPays()
        {
            AmmoDropState state = default;
            for (int i = 1; i <= 6; i++)
            {
                Assert.False(AmmoDropPolicy.EvaluateDrop(ref state, 0.12f, 0.5f, 1f, false, false, i, 1f));
                Assert.That(state.GunDryStreak, Is.EqualTo(i));
            }
            Assert.False(AmmoDropPolicy.EvaluateDrop(ref state, 0.12f, 0.7f, 1f, false, false, 7f, 0f));
            Assert.That(state.GunDryStreak, Is.EqualTo(6));
            Assert.True(AmmoDropPolicy.EvaluateDrop(ref state, 0.12f, 0.5f, 1f, false, false, 8f, 1f));
            Assert.That(state.GunDryStreak, Is.Zero);
        }

        /// <summary>Zero chance cannot win a roll. Matching positive probability wins.</summary>
        [Test]
        public void GunSuccessClearsMisses()
        {
            AmmoDropState state = default;
            for (int i = 0; i < 8; i++)
                Assert.False(AmmoDropPolicy.EvaluateDrop(ref state, 0f, 0f, 1f, false, false, i, 0f, hardPityKills: 0));
            float roll = AmmoDropPolicy.ComputeAdaptiveGunDropChance(0.12f, 0.5f);
            Assert.True(AmmoDropPolicy.EvaluateDrop(ref state, 0.12f, 0.5f, 1f, false, false, 9f, roll, hardPityKills: 0));
            Assert.That(state.GunDryStreak, Is.Zero);
        }

        /// <summary>Only a paid melee kill starts the four-second timer.</summary>
        [Test]
        public void MeleeCooldownAndSuppression()
        {
            AmmoDropState state = default;
            Assert.False(AmmoDropPolicy.EvaluateDrop(ref state, 0f, 0.9f, 1f, false, true, 0f, 1f));
            Assert.False(state.HasMeleeDrop);
            Assert.False(AmmoDropPolicy.EvaluateDrop(ref state, 0f, 0f, 1f, false, false, 0f, 1f));
            Assert.True(AmmoDropPolicy.EvaluateDrop(ref state, 0f, 0.89f, 1f, false, true, 1f, 1f));
            Assert.That(state.GunDryStreak, Is.Zero);
            Assert.False(AmmoDropPolicy.EvaluateDrop(ref state, 0f, 0f, 1f, false, true, 4.99f, 1f));
            Assert.That(state.LastMeleeDropTime, Is.EqualTo(1f));
            Assert.True(AmmoDropPolicy.EvaluateDrop(ref state, 0f, 0f, 1f, false, true, 5f, 1f));
            // Clock reset (now < LastMeleeDropTime) must not permanently lock out melee drops.
            Assert.True(AmmoDropPolicy.EvaluateDrop(ref state, 0f, 0f, 1f, false, true, 0.5f, 1f));
            Assert.That(state.LastMeleeDropTime, Is.EqualTo(0.5f));
        }

        /// <summary>Guaranteed drops ignore fill, roll and cooldown without restarting the timer.</summary>
        [Test]
        public void GuaranteedDropOverridesLimits()
        {
            AmmoDropState state = default;
            Assert.True(AmmoDropPolicy.EvaluateDrop(ref state, 0f, 0f, 1f, false, true, 1f, 1f));
            Assert.False(AmmoDropPolicy.EvaluateDrop(ref state, 0f, 0f, 1f, false, false, 2f, 1f));
            Assert.True(AmmoDropPolicy.EvaluateDrop(ref state, 0f, 1f, 1f, true, true, 3f, 1f));
            Assert.That(state.GunDryStreak, Is.Zero);
            Assert.That(state.LastMeleeDropTime, Is.EqualTo(1f));
            Assert.True(AmmoDropPolicy.EvaluateDrop(ref state, 0f, 1f, 1f, true, false, 4f, 1f));
        }

        /// <summary>Shared cooldown and streak clear on subsystem reset.</summary>
        [Test]
        public void GlobalReset()
        {
            AmmoDropPolicy.ResetGlobalState();
            try
            {
                Assert.True(AmmoDropPolicy.EvaluateGlobalDrop(0f, 0f, 1f, false, true, 1f, 1f));
                Assert.False(AmmoDropPolicy.EvaluateGlobalDrop(0f, 0f, 1f, false, true, 2f, 1f));
                Assert.False(AmmoDropPolicy.EvaluateGlobalDrop(0f, 0f, 1f, false, false, 3f, 1f));
                Assert.That(AmmoDropPolicy.Global.GunDryStreak, Is.EqualTo(1));
            }
            finally { AmmoDropPolicy.ResetGlobalState(); }
            Assert.False(AmmoDropPolicy.Global.HasMeleeDrop);
            Assert.That(AmmoDropPolicy.Global.GunDryStreak, Is.Zero);
        }

        /// <summary>Wave payouts respect configuration and both fill boundaries.</summary>
        [TestCase(-1, 0f, 0)]
        [TestCase(0, 0f, 0)]
        [TestCase(1, 0f, 1)]
        [TestCase(4, 0.249f, 2)]
        [TestCase(4, 0.25f, 1)]
        [TestCase(4, 0.599f, 1)]
        [TestCase(4, 0.6f, 0)]
        [TestCase(4, 1f, 0)]
        public void WaveCount(int configured, float ratio, int expected) =>
            Assert.That(AmmoDropPolicy.EvaluateWaveRewardCount(configured, ratio), Is.EqualTo(expected));
    }

    /// <summary>Checks component defaults and the live card modifier.</summary>
    public sealed class AmmoDropComponentTests : CardTestFixture
    {
        private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic;

        private static object Field(Component target, string name) =>
            target.GetType().GetField(name, Instance).GetValue(target);

        /// <summary>Checks initial reserves, drop amounts and Blood Tempest scaling.</summary>
        [Test]
        public void DefaultsAndBloodTempest()
        {
            var player = new GameObject("Ammo economy test");
            try
            {
                var inventory = player.AddComponent<PlayerAmmoInventory>();
                Assert.That(inventory.MaxBolts, Is.EqualTo(75));
                Assert.That(inventory.MaxShells, Is.EqualTo(20));
                Assert.That(Field(inventory, "startingBolts"), Is.EqualTo(35));
                Assert.That(Field(inventory, "startingShells"), Is.EqualTo(10));
                var dropper = player.AddComponent<EnemyAmmoDropper>();
                Assert.That(Field(dropper, "dropChance"), Is.EqualTo(0.12f));
                Assert.That(Field(dropper, "gunKillShells"), Is.EqualTo(2));
                Assert.That(Field(dropper, "gunKillBolts"), Is.EqualTo(4));
                Assert.That(Field(dropper, "meleeKillShells"), Is.EqualTo(4));
                Assert.That(Field(dropper, "meleeKillBolts"), Is.EqualTo(10));
                Assert.That(Field(dropper, "meleeDropCooldown"), Is.EqualTo(4f));
                var chance = typeof(EnemyAmmoDropper).GetProperty("EffectiveDropChance", Instance);
                Assert.That(chance.GetValue(dropper), Is.EqualTo(0.12f));
                var run = new RunState(426);
                RunEvents.SetCurrentRun(run);
                Assert.True(run.Cards.TryAcquire(CreateCard("blood_tempest")));
                Assert.That(chance.GetValue(dropper), Is.EqualTo(0.06f));
            }
            finally
            {
                RunEvents.SetCurrentRun(null);
                Object.DestroyImmediate(player);
            }
        }
    }
}
