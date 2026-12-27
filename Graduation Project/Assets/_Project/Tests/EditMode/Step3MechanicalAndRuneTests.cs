using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using RetroFPS.Combat;
using RetroFPS.Meta;
using RetroFPS.Run;
using RetroFPS.Run.Cards;
using RetroFPS.Run.Meta;
using RetroFPS.Weapons;
using UnityEditor;
using UnityEngine;

namespace RetroFPS.Tests.EditMode
{
    /// <summary>Exercises the shipped unlocks and combat hooks against an isolated in-memory profile.</summary>
    public sealed class Step3MechanicalAndRuneTests : CardTestFixture
    {
        private const BindingFlags Instance = BindingFlags.NonPublic | BindingFlags.Instance;
        private const BindingFlags Static = BindingFlags.NonPublic | BindingFlags.Static;
        private readonly Dictionary<FieldInfo, object> _feedback = new Dictionary<FieldInfo, object>();
        private readonly List<GameObject> _objects = new List<GameObject>();
        private GameObject _player;
        private Camera _camera;
        private RepeaterArbalestWeapon _impalerBow;
        private RunState _run;
        private Random.State _random;

        [SetUp]
        public void SetUp()
        {
            _random = Random.state;
            MetaRuntime.SetForTesting(new MetaProfileData());
            // CardTestFixture clears all RunEvents delegates. Repeat the runtime subscription.
            typeof(RunBountyTracker).GetMethod("Subscribe", Static).Invoke(null, null);
            _run = new RunState(426);
            RunEvents.SetCurrentRun(_run);
            _player = Spawn("Player", new Vector3(11000f, 11000f, 11000f));
            _camera = new GameObject("Aim").AddComponent<Camera>();
            _camera.transform.SetParent(_player.transform, false);
            foreach (var type in new[] { typeof(CombatAudio), typeof(CombatVFXManager), typeof(DamageNumberSystem) })
            {
                Isolate(type, "_instance", null);
                Isolate(type, "_isQuitting", true);
            }
            Isolate(typeof(HitstopManager), "<Instance>k__BackingField", null);
        }

        [TearDown]
        public void TearDown()
        {
            SunderMarks.Clear();
            RunEvents.SetCurrentRun(null);
            WeaponController.NotifyWeaponSwitchedForTesting(99f);
            MetaRuntime.ResetForTesting();
            if (_impalerBow != null) Invoke(_impalerBow, "OnDestroy");
            foreach (GameObject obj in _objects) Object.DestroyImmediate(obj);
            _objects.Clear();
            foreach (var entry in _feedback) entry.Key.SetValue(null, entry.Value);
            _feedback.Clear();
            Random.state = _random;
            Physics.SyncTransforms();
        }

        private void Isolate(System.Type type, string name, object value)
        {
            FieldInfo field = type.GetField(name, Static);
            _feedback.Add(field, field.GetValue(null));
            field.SetValue(null, value);
        }

        private GameObject Spawn(string name, Vector3 position)
        {
            var obj = new GameObject(name);
            _objects.Add(obj);
            obj.transform.position = position;
            return obj;
        }

        private EyeProjectileEnemyProbe Enemy(Vector3 offset)
        {
            GameObject obj = Spawn("Enemy", _player.transform.position + offset);
            obj.layer = GameLayers.Enemy;
            obj.AddComponent<BoxCollider>();
            return obj.AddComponent<EyeProjectileEnemyProbe>();
        }

        private static object Invoke(object target, string name, params object[] args) =>
            target.GetType().GetMethod(name, Instance).Invoke(target, args);

        private static T Get<T>(object target, string name) =>
            (T)target.GetType().GetField(name, Instance).GetValue(target);

        private static void Set(object target, string name, object value) =>
            target.GetType().GetField(name, Instance).SetValue(target, value);

        private static CurseBlessingDefinition Card(string id) =>
            AssetDatabase.LoadAssetAtPath<CurseBlessingDefinition>("Assets/_Project/Data/Araf/Cards/Card_" + id + ".asset");

        private void Acquire(string id) => Assert.That(_run.Cards.TryAcquire(Card(id)), Is.True, id);

        private static void Equip(WeaponRuneId rune)
        {
            MetaRuntime.Profile.AddSoulShards(WeaponRuneCatalog.GetCost(rune));
            Assert.That(MetaRuntime.Profile.TryPurchaseRune(rune), Is.True);
            Assert.That(MetaRuntime.Profile.TryEquipRune(WeaponRuneCatalog.GetWeaponSlotIndex(rune), rune), Is.True);
        }

        [Test]
        public void LockedCardsStayUnseenUntilPurchased()
        {
            foreach (string id in UnlockableCardCatalog.AllUnlockableCardIds)
            {
                var card = Card(id);
                var catalog = CreateCatalog(card);
                Assert.That(_run.CardOffers.TryRoll(catalog, _run.Cards, out _), Is.False, id);
                MetaRuntime.Profile.AddSoulShards(UnlockableCardCatalog.GetUnlockCost(id));
                Assert.That(MetaRuntime.Profile.TryPurchaseCardUnlock(id), Is.True);
                Assert.That(_run.CardOffers.TryRollTower(catalog, _run.Cards, CardRarityMultipliers.One,
                    out CardOffer offer), Is.True, id);
                Assert.That(offer.Get(0), Is.SameAs(card));
                Assert.That(_run.CardOffers.TryReroll(catalog, _run.Cards, CardRarityMultipliers.One, out _), Is.False);
            }
            Assert.That(_run.CardOffers.OffersMade, Is.Zero);
        }

        [TestCase(0f, 1.4f)]
        [TestCase(1.5f, 1.4f)]
        [TestCase(2f, 1f)]
        [TestCase(3f, 0.85f)]
        [TestCase(99f, 0.85f)]
        public void BriefEmberUsesGameplayTimeSinceSwap(float elapsed, float expected)
        {
            WeaponController.NotifyWeaponSwitchedForTesting(elapsed);
            Assert.That(WeaponController.GetBriefEmberMultiplier(), Is.EqualTo(1f));
            Acquire("brief_ember");
            Assert.That(WeaponController.GetBriefEmberMultiplier(), Is.EqualTo(expected));
        }

        [Test]
        public void VerdictEchoAddsRecoveryWithoutRestartingTheWindow()
        {
            Acquire("verdict_echo");
            var parry = _player.AddComponent<PlayerParryController>();
            var timer = new CounterVerdictTimer(0.25f, 0.35f);
            Set(parry, "_timer", timer);
            Assert.That(Invoke(parry, "TryStartCounter"), Is.True);
            timer.Tick(0.125f);
            Assert.That(Invoke(parry, "TryStartCounter"), Is.False);
            timer.Tick(0.125f);
            Assert.That(timer.RecoveryRemaining, Is.EqualTo(0.5f).Within(0.0001f));
            timer.SetWhiffRecovery(0.35f);
            Assert.That(timer.RecoveryRemaining, Is.EqualTo(0.5f).Within(0.0001f));
        }

        [Test]
        public void AshWakeShortensDashAndHitsEachRootOnceAtTheOriginalPosition()
        {
            Acquire("ash_wake");
            var target = Enemy(Vector3.right);
            target.gameObject.AddComponent<SphereCollider>();
            var movement = _player.AddComponent<PlayerMovement>();
            Invoke(movement, "Awake");
            Invoke(movement, "TryDash");
            Assert.That(Get<float>(movement, "_dashTimer"), Is.EqualTo(0.21f).Within(0.0001f));
            _player.transform.position += Vector3.forward * 10f;
            Physics.SyncTransforms();
            Invoke(movement, "TickAshBlasts", 0.59f);
            Assert.That(target.DamageCalls, Is.Zero);
            Invoke(movement, "TickAshBlasts", 0.02f);
            Assert.That(target.DamageCalls, Is.EqualTo(1));
            Assert.That(target.LastDamage, Is.EqualTo(55f));
        }

        [Test]
        public void BloodTempestHalvesRandomDropsAndRewardsDistinctSlamHits()
        {
            var dropper = _player.AddComponent<EnemyAmmoDropper>();
            var chance = typeof(EnemyAmmoDropper).GetProperty("EffectiveDropChance", Instance);
            float original = (float)chance.GetValue(dropper);
            Acquire("blood_tempest");
            Assert.That((float)chance.GetValue(dropper), Is.EqualTo(original * 0.5f));
            var health = _player.AddComponent<PlayerHealth>();
            Set(health, "_currentHealth", 50f);
            var inventory = _player.AddComponent<PlayerAmmoInventory>();
            var blade = _player.AddComponent<ExecutionerBladeWeapon>();
            blade.Initialize(null, _camera);
            Enemy(Vector3.right).gameObject.AddComponent<SphereCollider>();
            Enemy(Vector3.left);
            Physics.SyncTransforms();
            int before = inventory.CurrentShells;
            Invoke(blade, "OnMeteorSlamLanded");
            Assert.That(health.CurrentHealth, Is.EqualTo(74f));
            Assert.That(inventory.CurrentShells, Is.EqualTo(before + 4));
        }

        [Test]
        public void SunderHookMarksTheLatchAndExtendsCooldown()
        {
            Equip(WeaponRuneId.ShotgunSunderHook);
            _player.AddComponent<PlayerMovement>();
            var shotgun = _player.AddComponent<GothicShotgunWeapon>();
            shotgun.Initialize(null, _camera);
            var enemy = Enemy(Vector3.forward * 4f);
            Physics.SyncTransforms();
            shotgun.FireAlt();
            Assert.That(SunderMarks.GetMultiplier(enemy), Is.EqualTo(1.25f));
            Assert.That(Get<float>(shotgun, "_altCooldownTimer"), Is.EqualTo(0.60f).Within(0.0001f));
            Assert.That(shotgun.HookCooldownNormalized, Is.EqualTo(1f).Within(0.0001f));
        }

        [Test]
        public void RecoilBoostAmplifiesAirborneImpulse()
        {
            Equip(WeaponRuneId.ShotgunRecoilBoost);
            var movement = _player.AddComponent<PlayerMovement>();
            var shotgun = _player.AddComponent<GothicShotgunWeapon>();
            shotgun.Initialize(null, _camera);
            shotgun.FirePrimary();
            Assert.That(movement.Velocity.z, Is.EqualTo(-13.5f * 1.65f).Within(0.001f));
        }

        [Test]
        public void ShotgunGroundedFireAppliesLightHorizontalPushback()
        {
            var movement = _player.AddComponent<PlayerMovement>();
            Set(movement, "_isGrounded", true);
            var shotgun = _player.AddComponent<GothicShotgunWeapon>();
            shotgun.Initialize(null, _camera);
            shotgun.FirePrimary();
            Assert.That(movement.Velocity.z, Is.EqualTo(-5f).Within(0.001f));
            Assert.That(movement.Velocity.y, Is.EqualTo(0f).Within(0.001f));
        }

        [Test]
        public void ShotgunFallingDownwardShotCancelsFallAndLaunchesUpward()
        {
            var floor = Spawn("Floor", _player.transform.position + Vector3.down * 2f);
            floor.AddComponent<BoxCollider>().size = new Vector3(10f, 0.5f, 10f);
            Physics.SyncTransforms();

            var movement = _player.AddComponent<PlayerMovement>();
            Set(movement, "_isGrounded", false);
            Set(movement, "_velocity", new Vector3(0f, -18f, 0f));
            _camera.transform.rotation = Quaternion.Euler(45f, 0f, 0f);
            var shotgun = _player.AddComponent<GothicShotgunWeapon>();
            shotgun.Initialize(null, _camera);
            shotgun.FirePrimary();
            Assert.That(movement.Velocity.y, Is.EqualTo(8.5f).Within(0.001f));
            Assert.That(movement.Velocity.z, Is.LessThan(-9f));
        }

        [Test]
        public void ShotgunHighAboveGroundBlocksUpwardLaunch()
        {
            var floor = Spawn("Floor", _player.transform.position + Vector3.down * 6f);
            floor.AddComponent<BoxCollider>().size = new Vector3(10f, 0.5f, 10f);
            Physics.SyncTransforms();

            var movement = _player.AddComponent<PlayerMovement>();
            Set(movement, "_isGrounded", false);
            Set(movement, "_velocity", new Vector3(0f, -10f, 0f));
            _camera.transform.rotation = Quaternion.Euler(60f, 0f, 0f);
            var shotgun = _player.AddComponent<GothicShotgunWeapon>();
            shotgun.Initialize(null, _camera);
            shotgun.FirePrimary();
            Assert.That(movement.Velocity.y, Is.EqualTo(-10f).Within(0.001f));
            Assert.That(movement.Velocity.z, Is.LessThan(-6f));
        }

        [Test]
        public void ShotgunFallingHorizontalShotDoesNotLaunchUpward()
        {
            var movement = _player.AddComponent<PlayerMovement>();
            Set(movement, "_isGrounded", false);
            Set(movement, "_velocity", new Vector3(0f, -12f, 0f));
            var shotgun = _player.AddComponent<GothicShotgunWeapon>();
            shotgun.Initialize(null, _camera);
            shotgun.FirePrimary();
            Assert.That(movement.Velocity.y, Is.EqualTo(-12f).Within(0.001f));
            Assert.That(movement.Velocity.z, Is.EqualTo(-13.5f).Within(0.001f));
        }

        /// <summary>A mark captured on impact primes the rune even if it expires before detonation.</summary>
        [Test]
        public void EmberFanCostsFourAndSpreadsSunderBeyondNormalSuperRadius()
        {
            var ammo = _player.AddComponent<PlayerAmmoInventory>();
            ammo.AddAmmo(AmmoType.Bolts, 10);
            int before = ammo.CurrentBolts;
            var bow = _impalerBow = ArbalestImpalerBoltTests.CreateBow(_player, _camera, ammo);
            Assert.That(bow.AltAmmoCost, Is.EqualTo(3));
            Equip(WeaponRuneId.ArbalestEmberFan);
            Assert.That(bow.AltAmmoCost, Is.EqualTo(4));
            var enemy = Enemy(Vector3.forward * 4f);
            var neighbour = Enemy(Vector3.forward * 4f + Vector3.right * 6.5f);
            SunderMarks.Apply(enemy, enemy.transform, 3f, 1.25f);
            Physics.SyncTransforms();
            bow.FireAlt();
            Assert.That(ammo.CurrentBolts, Is.EqualTo(before - 4));
            Assert.That(enemy.LastDamage, Is.EqualTo(35f));
            SunderMarks.Remove(enemy);
            Physics.SyncTransforms();
            var stake = Get<ArbalestImpalerBolt[]>(bow, "_stakes")[0];
            stake.TakeDamage(1f, stake.transform.position, Vector3.up);
            Assert.That(neighbour.LastDamage, Is.EqualTo(155f));
            Assert.That(SunderMarks.GetMultiplier(neighbour), Is.EqualTo(1.25f));
            Assert.That(SunderMarks.GetMultiplier(enemy), Is.EqualTo(1.25f));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void PiercingStopsAtWallsOrTheSecondDistinctEnemy(bool wall)
        {
            Equip(WeaponRuneId.ArbalestPiercing);
            var bow = _player.AddComponent<RepeaterArbalestWeapon>();
            typeof(WeaponBase).GetField("_cam", Instance).SetValue(bow, _camera);
            Set(bow, "primarySpread", 0f);
            var first = Enemy(Vector3.forward * 3f);
            first.gameObject.AddComponent<SphereCollider>();
            var second = Enemy(Vector3.forward * 7f);
            var third = Enemy(Vector3.forward * 9f);
            if (wall) Spawn("Wall", _player.transform.position + Vector3.forward * 5f).AddComponent<BoxCollider>();
            Physics.SyncTransforms();
            bow.FirePrimary();
            Assert.That(first.DamageCalls, Is.EqualTo(1));
            Assert.That(second.DamageCalls, Is.EqualTo(wall ? 0 : 1));
            Assert.That(third.DamageCalls, Is.Zero);
            Assert.That(Get<float>(bow, "_primaryCooldownTimer"), Is.EqualTo(0.12f * 1.12f).Within(0.0001f));
        }

        [Test]
        public void WideSunderReachesFiveMetresAtFortyFiveDegreesAndDelaysRecovery()
        {
            Equip(WeaponRuneId.BladeWideSunder);
            var blade = _player.AddComponent<ExecutionerBladeWeapon>();
            Invoke(blade, "InitializeState");
            var combo = Get<BladeComboState>(blade, "_combo");
            Assert.That(combo.Press(out _), Is.True);
            combo.Advance(0.23f);
            Assert.That(combo.Press(out _), Is.True);
            combo.Advance(0.23f);
            Assert.That(combo.Press(out int step), Is.True);
            Assert.That(step, Is.EqualTo(3));
            Assert.That(combo.CooldownRemaining, Is.EqualTo(0.54f).Within(0.0001f));
            var enemy = Enemy((Vector3.forward + Vector3.right).normalized * 5f);
            var outside = Enemy(Quaternion.Euler(0f, -55f, 0f) * Vector3.forward * 5f);
            Physics.SyncTransforms();
            Invoke(blade, "ExecuteSlashCone", _camera, 20f, step);
            Assert.That(SunderMarks.GetMultiplier(enemy), Is.EqualTo(1.25f));
            Assert.That(outside.DamageCalls, Is.Zero);
        }

        [Test]
        public void AerialHarvestHealsOnAnUnstunnedTargetAtReducedDamage()
        {
            Equip(WeaponRuneId.BladeAerialHarvest);
            _player.AddComponent<PlayerMovement>();
            var health = _player.AddComponent<PlayerHealth>();
            Set(health, "_currentHealth", 50f);
            var blade = _player.AddComponent<ExecutionerBladeWeapon>();
            blade.Initialize(null, _camera);
            Set(blade, "enableProjectileSlice", false);
            var enemy = Enemy(Vector3.forward * 4f);
            Physics.SyncTransforms();
            Invoke(blade, "ExecuteLungeAction", _camera);
            Assert.That(enemy.LastDamage, Is.EqualTo(75f));
            Assert.That(health.CurrentHealth, Is.EqualTo(70f));
            blade.ResetLungeCooldownImmediate();
            Assert.That(Get<BladeAltState>(blade, "_altState").LungeCooldownRemaining, Is.Zero);
        }

        [Test]
        public void BountiesResetPartialProgressAndAwardEveryMilestoneOnce()
        {
            var profile = MetaRuntime.Profile;
            int threshold = MetaBountyCatalog.GetTargetCount(MetaBountyId.FirstBlood);
            for (int i = 1; i < threshold; i++) RunBountyTracker.RecordKill(false, false);
            Assert.That(profile.SoulShards, Is.Zero);
            RunEvents.SetCurrentRun(new RunState(427));
            RunBountyTracker.RecordKill(false, false);
            Assert.That(profile.SoulShards, Is.Zero);
            for (int i = 1; i < threshold; i++) RunBountyTracker.RecordKill(false, false);
            Assert.That(profile.SoulShards, Is.EqualTo(MetaBountyCatalog.GetReward(MetaBountyId.FirstBlood)));
            Assert.That(profile.IsBountyCompleted(MetaBountyId.CriticalEye), Is.False);
            Assert.That(profile.IsBountyCompleted(MetaBountyId.BladeReaper), Is.False);

            int expected = 0;
            int maxTarget = 0;
            for (int i = 0; i < MetaBountyCatalog.Count; i++)
            {
                expected += MetaBountyCatalog.GetReward((MetaBountyId)i);
                maxTarget = Mathf.Max(maxTarget, MetaBountyCatalog.GetTargetCount((MetaBountyId)i));
            }
            for (int pass = 0; pass < 2; pass++)
            {
                var run = new RunState(428 + pass);
                RunEvents.SetCurrentRun(run);
                for (int i = 0; i < maxTarget; i++)
                {
                    RunBountyTracker.RecordKill(true, true);
                    RunBountyTracker.RecordParry();
                    RunBountyTracker.RecordSunderKill();
                    RunBountyTracker.RecordSlamGuardBreak();
                    RunBountyTracker.RecordReflectKill();
                    run.Record.RecordRoomCleared();
                    run.Record.RecordSealBroken();
                    run.Record.RecordBossDefeated();
                    RunBountyTracker.RecordArafEscaped();
                }
                for (int i = 0; i < MetaBountyCatalog.Count; i++)
                    Assert.That(profile.IsBountyCompleted((MetaBountyId)i), Is.True, ((MetaBountyId)i).ToString());
                Assert.That(profile.SoulShards, Is.EqualTo(expected));
            }
        }
    }
}
