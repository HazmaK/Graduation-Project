using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using RetroFPS.Combat;
using RetroFPS.Core.Energy;
using RetroFPS.Dev;
using RetroFPS.Meta;
using RetroFPS.Pause;
using RetroFPS.Player;
using RetroFPS.Run.Cards;
using RetroFPS.Stats;
using RetroFPS.Weapons;
using UnityEngine;

namespace RetroFPS.Tests.EditMode
{
    public sealed class WillEnergySystemTests
    {
        [Test]
        public void SpendingIsAtomicAndRechargeCarriesTimeBetweenPips()
        {
            var pool = new EnergyPool();
            Assert.That(pool.Current, Is.EqualTo(3));
            Assert.That(pool.TryConsume(2), Is.True);
            Assert.That(pool.HasEnergy(2), Is.False);
            Assert.That(pool.TryConsume(2), Is.False);
            Assert.That(pool.Current, Is.EqualTo(1));
            Assert.That(pool.Tick(0.5f, 1f), Is.False);
            Assert.That(pool.TryConsume(), Is.True);
            Assert.That(pool.TryConsume(), Is.False);
            Assert.That(pool.Tick(0.75f, 1f), Is.True);
            Assert.That(pool.Current, Is.EqualTo(1));
            Assert.That(pool.GetRechargeNormalized(1f), Is.EqualTo(0.25f));
            Assert.That(pool.Tick(2f, 1f), Is.True);
            Assert.That(pool.Current, Is.EqualTo(3));
            Assert.That(pool.RechargeTimer, Is.Zero);
            Assert.That(pool.Tick(1f, 1f), Is.False);
        }

        [Test]
        public void RefundsPreserveProgressUntilFull()
        {
            var pool = new EnergyPool();
            pool.TryConsume(3);
            pool.Tick(0.5f, 2f);
            pool.Restore();
            Assert.That(pool.Current, Is.EqualTo(1));
            Assert.That(pool.RechargeTimer, Is.EqualTo(0.5f));
            pool.Restore(int.MaxValue);
            Assert.That(pool.Current, Is.EqualTo(pool.Max));
            Assert.That(pool.RechargeTimer, Is.Zero);
            pool.TryConsume(2);
            pool.Tick(0.5f, 2f);
            pool.RestoreAll();
            Assert.That(pool.Current, Is.EqualTo(pool.Max));
            Assert.That(pool.GetRechargeNormalized(2f), Is.EqualTo(1f));
            Assert.That(pool.RechargeTimer, Is.Zero);
        }

        [Test]
        public void CapacityChangesGrantOnlyNewPipsAndRespectBothBounds()
        {
            var pool = new EnergyPool(-1);
            Assert.That(pool.Max, Is.EqualTo(2));
            pool.TryConsume(2);
            pool.Tick(0.5f, 2f);
            pool.SyncMax(4);
            pool.SyncMax(4);
            Assert.That(pool.Current, Is.EqualTo(2));
            Assert.That(pool.RechargeTimer, Is.EqualTo(0.5f));
            pool.SyncMax(int.MaxValue);
            Assert.That(pool.Max, Is.EqualTo(6));
            Assert.That(pool.Current, Is.EqualTo(4));
            pool.SyncMax(0);
            Assert.That(pool.Current, Is.EqualTo(2));
            Assert.That(pool.RechargeTimer, Is.Zero);
        }

        [Test]
        public void PoolOperationsAllocateNothingAfterWarmup()
        {
            var pool = new EnergyPool();
            ExercisePool(pool);
            long before = System.GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++) ExercisePool(pool);
            long allocated = System.GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.That(allocated, Is.Zero);
        }

        private static void ExercisePool(EnergyPool pool)
        {
            pool.TryConsume(3);
            pool.Tick(2f, 1.7f);
            pool.Restore();
            pool.SyncMax(4);
            pool.GetRechargeNormalized(1.7f);
            pool.SyncMax(3);
            pool.RestoreAll();
        }

        [TestCase(1, false, 0)]
        [TestCase(2, true, 0)]
        [TestCase(3, true, 1)]
        public void WindStepGrantsEachBenefitOnce(int level, bool refund, int extra)
        {
            var profile = new MetaProfileData();
            profile.AddSoulShards(1000);
            for (int i = 0; i < level; i++) Assert.That(profile.TryPurchase(MetaUpgradeId.WindStep), Is.True);
            var sheet = new StatSheet();
            profile.ApplyStatModifiers(sheet);
            profile.ApplyStatModifiers(sheet);
            Assert.That(profile.ParryRefundsDash, Is.EqualTo(refund));
            Assert.That(profile.MaxEnergyBonus, Is.EqualTo(extra));
            Assert.That(sheet.Evaluate(StatId.DashRechargeTime, 1.7f), Is.EqualTo(1.496f).Within(0.0001f));
            Assert.That(sheet.Evaluate(StatId.MaxEnergy, 3f), Is.EqualTo(3 + extra));
        }
    }

    public sealed class PlayerWillIntegrationTests : CardTestFixture
    {
        private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic;
        private const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic;
        private readonly Dictionary<FieldInfo, object> _feedback = new Dictionary<FieldInfo, object>();
        private readonly List<GameObject> _objects = new List<GameObject>();
        private GameObject _player;
        private Camera _camera;
        private PlayerMovement _movement;
        private PlayerEnergy _energy;
        private IPauseService _pause;
        private bool _instantDash;
        private bool _infiniteAmmo;

        [SetUp]
        public void SetUp()
        {
            _pause = GamePause.Service;
            GamePause.SetService(null);
            _instantDash = DevCheatsState.InstantDash;
            _infiniteAmmo = DevCheatsState.InfiniteAmmo;
            DevCheatsState.InstantDash = DevCheatsState.InfiniteAmmo = false;
            MetaRuntime.SetForTesting(new MetaProfileData());
            foreach (var type in new[] { typeof(CombatAudio), typeof(CombatVFXManager), typeof(DamageNumberSystem) })
            {
                Isolate(type, "_instance", null);
                Isolate(type, "_isQuitting", true);
            }
            Isolate(typeof(HitstopManager), "<Instance>k__BackingField", null);
            _player = new GameObject("Will test player");
            _objects.Add(_player);
            _player.transform.position = Vector3.one * 12000f;
            _player.layer = GameLayers.Player;
            _player.AddComponent<PlayerLook>();
            _movement = _player.AddComponent<PlayerMovement>();
            Invoke(_movement, "Awake");
            _energy = _player.GetComponent<PlayerEnergy>();
            _camera = new GameObject("Aim").AddComponent<Camera>();
            _camera.transform.SetParent(_player.transform, false);
        }

        [TearDown]
        public void TearDown()
        {
            SunderMarks.Clear();
            foreach (var obj in _objects) Object.DestroyImmediate(obj);
            _objects.Clear();
            foreach (var pair in _feedback) pair.Key.SetValue(null, pair.Value);
            _feedback.Clear();
            MetaRuntime.ResetForTesting();
            DevCheatsState.InstantDash = _instantDash;
            DevCheatsState.InfiniteAmmo = _infiniteAmmo;
            GamePause.SetService(_pause);
            Physics.SyncTransforms();
        }

        [Test]
        public void SharedCapacityTracksCardsAndDashEvents()
        {
            var sheet = new StatSheet();
            PlayerStats.SetCurrent(sheet);
            var cards = new CardInventory(sheet);
            int current = -1, max = -1;
            _movement.OnDashChargesChanged += (value, capacity) => { current = value; max = capacity; };
            Invoke(_movement, "TryDash");
            Assert.That(_energy.Current, Is.EqualTo(2));
            Assert.That(cards.TryAcquire(CreateCard("will",
                new StatModifier(StatId.MaxEnergy, StatOp.AddFlat, 1f),
                new StatModifier(StatId.MaxEnergy, StatOp.Multiply, 0.6f))), Is.True);
            _energy.SyncStats();
            Assert.That(max, Is.EqualTo(2));
            Assert.That(cards.TryPurifyCurse(0), Is.True);
            _energy.SyncStats();
            Assert.That(max, Is.EqualTo(4));
            Assert.That(current, Is.EqualTo(4));
            _energy.TryConsume(4);
            Assert.That(_movement.CurrentDashCharges, Is.Zero);
            _movement.TeleportTo(_player.transform.position, Quaternion.identity);
            Assert.That(current, Is.EqualTo(4));
            Assert.That(_energy.BaseMaxEnergy, Is.EqualTo(3));
            Assert.That(_energy.BaseRechargeTime, Is.EqualTo(1.7f));
        }

        [Test]
        public void InstantDashBypassesSpendingAndRefillsOnUpdate()
        {
            _energy.TryConsume(3);
            DevCheatsState.InstantDash = true;
            Assert.That(_energy.HasEnergy(), Is.True);
            Assert.That(_energy.TryConsume(), Is.True);
            Assert.That(_energy.Current, Is.Zero);
            Invoke(_energy, "Update");
            Assert.That(_energy.Current, Is.EqualTo(3));
            Assert.That(_energy.TryConsume(), Is.True);
            Assert.That(_energy.Current, Is.EqualTo(3));
        }

        [TestCase(false, 3)]
        [TestCase(true, 4)]
        public void ArbalestRequiresBothResourcesAndPaysOnce(bool emberFan, int cost)
        {
            if (emberFan) Equip(WeaponRuneId.ArbalestEmberFan);
            var ammo = _player.AddComponent<PlayerAmmoInventory>();
            var bow = _player.AddComponent<RepeaterArbalestWeapon>();
            // Avoid initializing the presentation pool and its deferred Destroy calls in EditMode.
            Set(bow, "_cam", _camera);
            Set(bow, "_ammoInventory", ammo);
            Set(bow, "_energy", _energy);
            Set(bow, "spawnVisualArrow", false);
            Set(ammo, "_currentBolts", cost - 1);
            bow.FireAlt();
            Assert.That(_energy.Current, Is.EqualTo(3));
            bow.TickHolstered(0.31f);
            Set(ammo, "_currentBolts", 10);
            bow.FireAlt();
            bow.FireAlt();
            Assert.That(ammo.CurrentBolts, Is.EqualTo(10 - cost));
            Assert.That(_movement.CurrentDashCharges, Is.EqualTo(2));
            bow.TickHolstered(0.30f);
            Assert.That(bow.CanFireAlt, Is.True);
            _energy.TryConsume(2);
            Assert.That(bow.CanFireAlt, Is.False);
            bow.FireAlt();
            Assert.That(ammo.CurrentBolts, Is.EqualTo(10 - cost));
        }

        [Test]
        public void LungeAndMidLungeSlamEachSpendOneWithIndependentLockouts()
        {
            var blade = Blade();
            blade.FireAlt();
            Assert.That(_movement.IsLunging, Is.True);
            Assert.That(_energy.Current, Is.EqualTo(2));
            Assert.That(blade.CanFireAlt, Is.False);
            _camera.transform.rotation = Quaternion.Euler(80f, 0f, 0f);
            blade.FireAlt();
            Assert.That(_movement.IsMeteorSlamming, Is.True);
            Assert.That(_movement.IsLunging, Is.False);
            Assert.That(_energy.Current, Is.EqualTo(1));
            blade.ResetLungeCooldownImmediate();
            Assert.That(blade.CanFireAlt, Is.False);
            blade.TickHolstered(0.30f);
            Assert.That(blade.CanFireAlt, Is.True);
            Invoke(blade, "OnMeteorSlamLanded");
            blade.TickHolstered(0.29f);
            Assert.That(blade.CanFireAlt, Is.False);
            blade.TickHolstered(0.02f);
            Assert.That(blade.CanFireAlt, Is.True);
            _camera.transform.rotation = Quaternion.identity;
            Assert.That(blade.CanFireAlt, Is.True);
            _energy.TryConsume();
            blade.FireAlt();
            Assert.That(_movement.IsLunging, Is.False);
        }

        [Test]
        public void TwoLungeKillsRefundExactlyOneAndShortenLockout()
        {
            var blade = Blade();
            var first = Enemy<WillLethalProbe>(3f);
            var second = Enemy<WillLethalProbe>(5f);
            _energy.TryConsume();
            blade.FireAlt();
            Assert.That(first.IsAlive || second.IsAlive, Is.False);
            Assert.That(_energy.Current, Is.EqualTo(2));
            blade.TickHolstered(0.14f);
            Assert.That(blade.CanFireAlt, Is.False);
            blade.TickHolstered(0.02f);
            Assert.That(blade.CanFireAlt, Is.True);
            blade.FireAlt();
            Assert.That(_energy.Current, Is.EqualTo(1), "Dead enemies cannot refund a second time.");
            blade.TickHolstered(0.24f);
            Assert.That(blade.CanFireAlt, Is.False);
            blade.TickHolstered(0.02f);
            Assert.That(blade.CanFireAlt, Is.True);
        }

        [TestCase(false, 0.30f)]
        [TestCase(true, 0.60f)]
        public void HookMissAndDetachAreFreeEvenWhenLatchSpendsLastPip(bool sunder, float lockout)
        {
            if (sunder) Equip(WeaponRuneId.ShotgunSunderHook);
            var shotgun = _player.AddComponent<GothicShotgunWeapon>();
            shotgun.Initialize(null, _camera);
            _energy.TryConsume(2);
            shotgun.FireAlt();
            Assert.That(_energy.Current, Is.EqualTo(1));
            Assert.That(shotgun.CanFireAlt, Is.False);
            shotgun.TickHolstered(0.30f);
            Assert.That(shotgun.CanFireAlt, Is.True);
            Enemy<EyeProjectileEnemyProbe>(4f);
            shotgun.FireAlt();
            Assert.That(_movement.IsGrappling, Is.True);
            shotgun.TickHolstered(lockout * 0.5f);
            Assert.That(shotgun.HookCooldownNormalized, Is.EqualTo(0.5f).Within(0.0001f));
            Assert.That(_energy.Current, Is.Zero);
            Assert.That(shotgun.CanFireAlt, Is.True);
            shotgun.FireAlt();
            Assert.That(_movement.IsGrappling, Is.False);
            Assert.That(_energy.Current, Is.Zero);
            _energy.Restore();
            shotgun.TickHolstered(0.24f);
            Assert.That(shotgun.CanFireAlt, Is.False);
            shotgun.TickHolstered(0.02f);
            Assert.That(shotgun.CanFireAlt, Is.True);
        }

        private ExecutionerBladeWeapon Blade()
        {
            var blade = _player.AddComponent<ExecutionerBladeWeapon>();
            blade.Initialize(null, _camera);
            Set(blade, "_crosshairHUD", null);
            Set(blade, "enableProjectileSlice", false);
            return blade;
        }

        private T Enemy<T>(float distance) where T : EyeProjectileEnemyProbe
        {
            var obj = new GameObject("Will target");
            _objects.Add(obj);
            obj.layer = GameLayers.Enemy;
            obj.transform.position = _player.transform.position + Vector3.forward * distance;
            obj.AddComponent<BoxCollider>();
            var enemy = obj.AddComponent<T>();
            Physics.SyncTransforms();
            return enemy;
        }

        private static void Equip(WeaponRuneId rune)
        {
            MetaRuntime.Profile.AddSoulShards(WeaponRuneCatalog.GetCost(rune));
            Assert.That(MetaRuntime.Profile.TryPurchaseRune(rune), Is.True);
            Assert.That(MetaRuntime.Profile.TryEquipRune(WeaponRuneCatalog.GetWeaponSlotIndex(rune), rune), Is.True);
        }

        private void Isolate(System.Type type, string name, object value)
        {
            var field = type.GetField(name, Static);
            _feedback.Add(field, field.GetValue(null));
            field.SetValue(null, value);
        }

        private static void Invoke(object target, string name) =>
            target.GetType().GetMethod(name, Instance).Invoke(target, null);

        private static void Set(object target, string name, object value) =>
            target.GetType().GetField(name, Instance).SetValue(target, value);
    }

    public sealed class WillLethalProbe : EyeProjectileEnemyProbe, IDamageable
    {
        void IDamageable.TakeDamage(float amount, Vector3 hitPoint, Vector3 hitNormal, bool isCritical) => Die();
    }
}
