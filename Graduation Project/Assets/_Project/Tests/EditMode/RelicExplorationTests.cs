using System.Reflection;
using NUnit.Framework;
using RetroFPS.Pause;
using RetroFPS.Player;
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
            attacker.transform.SetParent(_root.transform);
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
