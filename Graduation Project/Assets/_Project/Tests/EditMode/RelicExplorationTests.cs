using System.Reflection;
using NUnit.Framework;
using RetroFPS.Combat;
using RetroFPS.Meta;
using RetroFPS.Pause;
using RetroFPS.Player;
using RetroFPS.Relics;
using RetroFPS.Run;
using RetroFPS.Run.Relics;
using RetroFPS.Run.Tower;
using UnityEngine;

namespace RetroFPS.Tests.EditMode
{
    /// <summary>Records damage reflected by the mirror.</summary>
    public sealed class RelicDamageProbe : MonoBehaviour, IDamageable
    {
        /// <summary>Total reflected damage.</summary>
        public float Damage { get; private set; }

        /// <summary>Accumulates received hits.</summary>
        public void TakeDamage(float amount, Vector3 hitPoint, Vector3 hitNormal, bool isCritical = false)
            => Damage += amount;
    }

    /// <summary>Exercises player effects and prefab anchor configuration without simulation.</summary>
    public sealed class RelicExplorationTests
    {
        private GameObject _root;
        private PlayerHealth _health;
        private PlayerEnergy _energy;
        private IPauseService _pause;
        private const BindingFlags PrivateInstance = BindingFlags.NonPublic | BindingFlags.Instance;

        /// <summary>Creates an inactive player without starting presentation systems.</summary>
        [SetUp]
        public void SetUp()
        {
            _pause = GamePause.Service;
            GamePause.SetService(null);
            _root = new GameObject("Relic test");
            _root.SetActive(false);
            _energy = _root.AddComponent<PlayerEnergy>();
            _health = _root.AddComponent<PlayerHealth>();
            SetHealthField("_currentHealth", 120f);
            SetHealthField("_energy", _energy);
        }

        private void SetHealthField(string name, object value) =>
            typeof(PlayerHealth).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(_health, value);

        /// <summary>Restores the pause service and removes the fixture.</summary>
        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
            GamePause.SetService(_pause);
        }

        /// <summary>Unlimited Will bypasses even costs above capacity.</summary>
        [Test]
        public void InfiniteEnergyDoesNotDrain()
        {
            int before = _energy.Current;
            _energy.GrantInfiniteEnergy(0f);
            Assert.IsFalse(_energy.IsInfiniteEnergyActive);
            _energy.GrantInfiniteEnergy(4f);
            Assert.IsTrue(_energy.IsInfiniteEnergyActive);
            Assert.IsTrue(_energy.HasEnergy(99));
            Assert.IsTrue(_energy.TryConsume(99));
            Assert.AreEqual(before, _energy.Current);
        }

        /// <summary>Health spending respects the floor and reports only actual changes.</summary>
        [Test]
        public void SpendOverhealThenHealth()
        {
            int changes = 0;
            _health.OnHealthChanged += (hp, max) => { Assert.AreEqual(_health.CurrentHealth, hp); changes++; };
            Assert.AreEqual(15f, _health.ConsumeHealthOrOverheal(15f));
            Assert.AreEqual(105f, _health.CurrentHealth);
            Assert.AreEqual(100f, _health.ConsumeHealthOrOverheal(200f, 5f));
            Assert.AreEqual(4f, _health.ConsumeHealthOrOverheal(20f));
            Assert.AreEqual(0f, _health.ConsumeHealthOrOverheal(20f));
            Assert.AreEqual(1f, _health.CurrentHealth);
            Assert.AreEqual(3, changes);
        }

        /// <summary>One reflected hit protects health and refunds Will.</summary>
        [Test]
        public void MirrorReflectsAndDisarms()
        {
            var attacker = new GameObject("Attacker");
            // An attacker is an active, separate entity. The fixture's player is inactive.
            try
            {
                var probe = attacker.AddComponent<RelicDamageProbe>();
                Assert.IsTrue(_energy.TryConsume());
                int spent = _energy.Current;
                _health.GrantReflectShield(4f);
                Assert.IsTrue(_health.IsReflectShieldActive);
                _health.TakeDamage(12f, Vector3.zero, Vector3.up, attacker);
                Assert.IsFalse(_health.IsReflectShieldActive);
                Assert.AreEqual(120f, _health.CurrentHealth);
                Assert.AreEqual(36f, probe.Damage);
                Assert.AreEqual(spent + 1, _energy.Current);
            }
            finally { Object.DestroyImmediate(attacker); }
        }

        [Test]
        public void SolidWallBlocksTheSharedKeyAndChestSightCheck()
        {
            var access = typeof(BoneKeyPickup).Assembly.GetType("RetroFPS.Run.Relics.RelicAccess");
            var sight = access.GetMethod("HasSight", BindingFlags.Static | BindingFlags.NonPublic);
            Vector3 center = new Vector3(1300f, 1300f, 1300f);
            object[] ray = { center - Vector3.right, center + Vector3.right };
            var wall = new GameObject("Test barrier");
            try
            {
                wall.transform.position = center;
                var collider = wall.AddComponent<BoxCollider>();
                Physics.SyncTransforms();
                Assert.AreEqual(false, sight.Invoke(null, ray));
                collider.enabled = false;
                Physics.SyncTransforms();
                Assert.AreEqual(true, sight.Invoke(null, ray));
            }
            finally { Object.DestroyImmediate(wall); }
        }

        [Test]
        public void PedestalRestoresStoredChargeInsteadOfRefillingOnSwap()
        {
            var run = new RunState(41);
            run.ActiveRelic.Equip(ActiveRelicId.BloodChalice, false);
            run.ActiveRelic.AddCharge(2);
            var pedestal = _root.AddComponent<RelicPedestalInteractable>();
            pedestal.Configure(ActiveRelicId.BellOfPenance);
            MethodInfo interact = pedestal.GetType().GetMethod("Interact", PrivateInstance);
            object[] args = { run, _root.transform };
            interact.Invoke(pedestal, args);
            Assert.IsTrue(run.ActiveRelic.TryConsumeCharge());
            interact.Invoke(pedestal, args);
            Assert.AreEqual(ActiveRelicId.BloodChalice, run.ActiveRelic.Equipped);
            Assert.AreEqual(2, run.ActiveRelic.Charge);
            interact.Invoke(pedestal, args);
            Assert.AreEqual(0, run.ActiveRelic.Charge);
        }

        [Test]
        public void SupplyChestShowsDifferentCostPromptAndStaysClosedWithoutKey()
        {
            var run = new RunState(7);
            var chest = _root.AddComponent<LockedReliquaryInteractable>();
            chest.ConfigureSupplies();
            MethodInfo prompt = chest.GetType().GetMethod("Prompt", PrivateInstance);
            Assert.AreEqual("hud.prompt.supplies_need_key", prompt.Invoke(chest, new object[] { run }));
            chest.GetType().GetMethod("Interact", PrivateInstance).Invoke(chest, new object[] { run, _root.transform });
            Assert.IsTrue(chest.enabled);
            run.AddBoneKeys();
            Assert.AreEqual("hud.prompt.supplies_open", prompt.Invoke(chest, new object[] { run }));
        }

        [Test]
        public void LockedVaultConsumesOneKeyAndAwardsOneRelic()
        {
            var run = new RunState(7);
            run.AddBoneKeys(2);
            var chest = _root.AddComponent<LockedReliquaryInteractable>();
            MetaRuntime.SetForTesting(new MetaProfileData());
            try
            {
                var interact = chest.GetType().GetMethod("Interact", PrivateInstance);
                interact.Invoke(chest, new object[] { run, _root.transform });
                Assert.IsFalse(chest.enabled);
                Assert.AreEqual(1, run.BoneKeys);
                Assert.AreEqual(8, MetaRuntime.Profile.SoulShards);
                Assert.IsNotNull(chest.GetComponentInChildren<RelicPedestalInteractable>(true));
            }
            finally { MetaRuntime.ResetForTesting(); }
        }

        [Test]
        public void SecretCacheOffersSuppliesWithoutRequestingAKey()
        {
            var run = new RunState(13);
            var chest = _root.AddComponent<LockedReliquaryInteractable>();
            MethodInfo prompt = chest.GetType().GetMethod("Prompt", PrivateInstance);
            Assert.AreEqual("hud.prompt.locked_need_key", prompt.Invoke(chest, new object[] { run }));
            chest.ConfigureSecret();
            Assert.AreEqual("hud.prompt.secret_open", prompt.Invoke(chest, new object[] { run }));
        }

        [Test]
        public void CursedVaultRequiresThreeDistinctDeathsAndPaysOnlyOnce()
        {
            var previous = RunEvents.CurrentRun;
            var run = new RunState(42);
            MetaRuntime.SetForTesting(new MetaProfileData());
            try
            {
                RunEvents.SetCurrentRun(run);
                var chest = _root.AddComponent<CursedReliquaryInteractable>();
                var type = chest.GetType();
                type.GetField("_trial", PrivateInstance).SetValue(chest, run);
                var tracked = (IEncounterEnemy[])type.GetField("_guardians", PrivateInstance).GetValue(chest);
                for (int i = 0; i < tracked.Length; i++)
                    tracked[i] = _root.AddComponent<EyeProjectileEnemyProbe>();
                var kills = (IEncounterEnemy[])tracked.Clone();
                MethodInfo defeat = type.GetMethod("GuardianDefeated", PrivateInstance);
                foreach (int i in new[] { 0, 0, 2 })
                    defeat.Invoke(chest, new object[] { kills[i] });
                Assert.AreEqual(0, MetaRuntime.Profile.SoulShards);
                Assert.IsNull(chest.GetComponentInChildren<RelicPedestalInteractable>(true));
                defeat.Invoke(chest, new object[] { kills[1] });
                defeat.Invoke(chest, new object[] { kills[1] });
                Assert.AreEqual(14, MetaRuntime.Profile.SoulShards);
                Assert.IsNotNull(chest.GetComponentInChildren<RelicPedestalInteractable>(true));
            }
            finally
            {
                RunEvents.SetCurrentRun(previous);
                MetaRuntime.ResetForTesting();
            }
        }

        /// <summary>Anchor assignment preserves socket identity and handles missing caches.</summary>
        [Test]
        public void TowerAnchorsRoundTrip()
        {
            var module = _root.AddComponent<TowerModule>();
            var chest = new GameObject("Chest").transform;
            chest.SetParent(_root.transform);
            var caches = new[] { chest, _root.transform };
            module.ConfigureRelicAnchors(_root.transform, chest, caches);
            Assert.AreSame(_root.transform, module.RelicPedestalAnchor);
            Assert.AreSame(chest, module.LockedReliquaryAnchor);
            CollectionAssert.AreEqual(caches, module.SecretCacheAnchors);
            module.ConfigureRelicAnchors(null, null, null);
            Assert.IsEmpty(module.SecretCacheAnchors);
        }
    }
}
