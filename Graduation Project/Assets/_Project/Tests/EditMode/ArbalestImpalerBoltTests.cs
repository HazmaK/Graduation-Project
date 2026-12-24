using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using RetroFPS.Combat;
using RetroFPS.Meta;
using RetroFPS.Pause;
using RetroFPS.Dev;
using RetroFPS.Weapons;
using UnityEngine;

namespace RetroFPS.Tests.EditMode
{
    /// <summary>Records the order and magnitude of blast effects on a shielded target.</summary>
    public sealed class ImpalerGuardProbe : MonoBehaviour, IDamageable, IGuardBreakable, IStunnable
    {
        internal float Guard { get; private set; }
        internal float Damage { get; private set; }
        internal float StunTime { get; private set; }
        internal bool OpenOnHit { get; private set; }

        /// <inheritdoc/>
        public void BreakGuard(float duration) => Guard = duration;

        /// <inheritdoc/>
        public void Stun(float duration, Vector3 knockbackDir) => StunTime = duration;

        /// <inheritdoc/>
        public void TakeDamage(float amount, Vector3 hitPoint, Vector3 hitNormal, bool isCritical = false)
        {
            OpenOnHit = Guard > 0f;
            Damage += amount;
        }
    }

    /// <summary>Exercises the real alt-fire ray, stake pool and physics overlaps in isolation.</summary>
    public sealed class ArbalestImpalerBoltTests : CardTestFixture
    {
        private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic;
        private const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic;
        private readonly Dictionary<FieldInfo, object> _feedback = new Dictionary<FieldInfo, object>();
        private readonly List<GameObject> _objects = new List<GameObject>();
        private readonly Vector3 _origin = Vector3.one * 14300f;
        private GameObject _player;
        private Camera _camera;
        private RepeaterArbalestWeapon _bow;
        private ArbalestImpalerBolt[] _stakes;
        private PlayerAmmoInventory _ammo;
        private Random.State _random;
        private IPauseService _pause;
        private bool _infiniteAmmo;

        private static object Invoke(object obj, string method, params object[] args) =>
            obj.GetType().GetMethod(method, Instance).Invoke(obj, args);

        internal static RepeaterArbalestWeapon CreateBow(GameObject player, Camera camera, PlayerAmmoInventory ammo)
        {
            var bow = player.AddComponent<RepeaterArbalestWeapon>();
            typeof(WeaponBase).GetField("_cam", Instance).SetValue(bow, camera);
            typeof(WeaponBase).GetField("_ammoInventory", Instance).SetValue(bow, ammo);
            Invoke(bow, "SetupBoltMaterial");
            Invoke(bow, "SetupImpalerPool");
            return bow;
        }

        private void Isolate(System.Type type, string name, object value)
        {
            FieldInfo field = type.GetField(name, Static);
            _feedback.Add(field, field.GetValue(null));
            field.SetValue(null, value);
        }

        /// <summary>Isolates singleton feedback and prewarms the pool outside the scene under test.</summary>
        [SetUp]
        public void SetUp()
        {
            _random = Random.state;
            _pause = GamePause.Service;
            GamePause.SetService(null);
            _infiniteAmmo = DevCheatsState.InfiniteAmmo;
            DevCheatsState.InfiniteAmmo = false;
            MetaRuntime.SetForTesting(new MetaProfileData());
            foreach (var type in new[] { typeof(CombatAudio), typeof(CombatVFXManager), typeof(DamageNumberSystem) })
            {
                Isolate(type, "_instance", null);
                Isolate(type, "_isQuitting", true);
            }
            Isolate(typeof(HitstopManager), "<Instance>k__BackingField", null);
            _player = new GameObject("Impaler test player");
            _objects.Add(_player);
            _player.transform.position = _origin;
            _camera = _player.AddComponent<Camera>();
            _ammo = _player.AddComponent<PlayerAmmoInventory>();
            typeof(PlayerAmmoInventory).GetField("_currentBolts", Instance).SetValue(_ammo, 40);
            _bow = CreateBow(_player, _camera, _ammo);
            _stakes = (ArbalestImpalerBolt[])typeof(RepeaterArbalestWeapon).GetField("_stakes", Instance).GetValue(_bow);
        }

        /// <summary>Restores feedback services, profile and physics state.</summary>
        [TearDown]
        public void TearDown()
        {
            SunderMarks.Clear();
            MetaRuntime.ResetForTesting();
            if (_bow != null) Invoke(_bow, "OnDestroy");
            foreach (GameObject obj in _objects) Object.DestroyImmediate(obj);
            _objects.Clear();
            foreach (var entry in _feedback) entry.Key.SetValue(null, entry.Value);
            _feedback.Clear();
            GamePause.SetService(_pause);
            DevCheatsState.InfiniteAmmo = _infiniteAmmo;
            Random.state = _random;
            Physics.SyncTransforms();
        }

        private GameObject Box(float x, float z = 5f)
        {
            var obj = new GameObject("Impaler target");
            _objects.Add(obj);
            obj.transform.position = _origin + new Vector3(x, 0f, z);
            obj.AddComponent<BoxCollider>();
            return obj;
        }

        private EyeProjectileEnemyProbe Enemy(float x)
        {
            GameObject obj = Box(x);
            obj.layer = GameLayers.Enemy;
            return obj.AddComponent<EyeProjectileEnemyProbe>();
        }

        private void Fire(float x = 0f)
        {
            _camera.transform.position = _origin + Vector3.right * x;
            _bow.TickHolstered(0.5f);
            Physics.SyncTransforms();
            _bow.FireAlt();
            Physics.SyncTransforms();
        }

        private int Active => (int)typeof(RepeaterArbalestWeapon).GetProperty("ActiveImpalerCount", Instance).GetValue(_bow);

        /// <summary>Auto blasts have a short radius and never refund ammo.</summary>
        [Test]
        public void WallStakeWaitsForFuseThenAutoDetonates()
        {
            Box(0);
            var near = Box(2).AddComponent<ImpalerGuardProbe>();
            var far = Enemy(5);
            Fire();
            Assert.That(Active, Is.EqualTo(1));
            Assert.That(_stakes[0].transform.position.z, Is.EqualTo(_origin.z + 4.5f));
            Invoke(_stakes[0], "TickStake", 2.59f);
            Assert.That(near.Damage, Is.Zero);
            Invoke(_stakes[0], "TickStake", 0.02f);
            Assert.That(Active, Is.Zero);
            Assert.That(near.Damage, Is.EqualTo(65f));
            Assert.That(near.StunTime, Is.EqualTo(0.6f));
            Assert.That(near.Guard, Is.Zero);
            Assert.That(far.DamageCalls, Is.Zero);
            Assert.That(_ammo.CurrentBolts, Is.EqualTo(37));
        }

        /// <summary>A shot opens guard before damage and refunds exactly once across duplicate colliders.</summary>
        [Test]
        public void SuperBreaksGuardStunsAndRefunds()
        {
            Box(0);
            var guard = Box(5).AddComponent<ImpalerGuardProbe>();
            guard.gameObject.AddComponent<SphereCollider>();
            var outside = Enemy(6);
            Fire();
            _stakes[0].TakeDamage(1f, Vector3.zero, Vector3.up);
            _stakes[0].TakeDamage(1f, Vector3.zero, Vector3.up);
            Assert.That(guard.OpenOnHit, Is.True);
            Assert.That(guard.Guard, Is.EqualTo(2.2f));
            Assert.That(guard.Damage, Is.EqualTo(120f));
            Assert.That(guard.StunTime, Is.EqualTo(1.4f));
            Assert.That(outside.DamageCalls, Is.Zero);
            Assert.That(_ammo.CurrentBolts, Is.EqualTo(40));
        }

        /// <summary>Attachment follows local pose while the registered damage target stays independent.</summary>
        [Test]
        public void MovingHitboxDoesNotOwnStake()
        {
            var enemy = Enemy(0);
            enemy.gameObject.AddComponent<Hitbox>().Initialize(enemy);
            Fire();
            var stake = _stakes[0];
            Assert.That(enemy.LastDamage, Is.EqualTo(28f));
            Assert.That(stake.transform.IsChildOf(enemy.transform), Is.False);
            enemy.transform.position += Vector3.right * 2f;
            enemy.transform.rotation = Quaternion.Euler(0, 90, 0);
            Invoke(stake, "TickStake", 0.1f);
            Assert.That(Vector3.Distance(stake.transform.position, enemy.transform.position - Vector3.right * 0.5f), Is.LessThan(0.01f));
            var lookup = typeof(WeaponBase).Assembly.GetType("RetroFPS.Combat.CombatTargetLookup");
            var collider = stake.GetComponent<SphereCollider>();
            Assert.That(collider.isTrigger, Is.False);
            Assert.That(collider.radius, Is.EqualTo(0.28f));
            Assert.That(stake.gameObject.layer, Is.EqualTo(GameLayers.Projectile));
            object binding = lookup.GetMethod("Get", Static).Invoke(null, new object[] { collider });
            Assert.That(binding.GetType().GetProperty("Entity", Instance).GetValue(binding), Is.SameAs(stake));
            enemy.Die();
            Invoke(stake, "TickStake", 0.01f);
            Assert.That(Active, Is.Zero);
            Assert.That(_ammo.CurrentBolts, Is.EqualTo(37));
        }

        /// <summary>Both stakes explode once, including a target reachable only from the second.</summary>
        [Test]
        public void NearbyStakesChainWithoutRecursionBackToFirst()
        {
            Box(0);
            Box(4);
            var enemy = Enemy(8);
            Fire();
            Fire(4);
            Assert.That(Active, Is.EqualTo(2));
            _stakes[0].TakeDamage(1f, Vector3.zero, Vector3.up);
            Assert.That(Active, Is.Zero);
            Assert.That(enemy.LastDamage, Is.EqualTo(120f));
            Assert.That(enemy.DamageCalls, Is.EqualTo(1));
            Assert.That(_ammo.CurrentBolts, Is.EqualTo(40));
        }

        /// <summary>Overflow detonates the oldest stake and reuses its object at the new wall.</summary>
        [Test]
        public void SeventhShotReusesOldest()
        {
            var enemy = Enemy(2);
            for (int i = 0; i < 7; i++)
            {
                Box(i * 8);
                Fire(i * 8);
            }
            Assert.That(Active, Is.EqualTo(6));
            Assert.That(enemy.LastDamage, Is.EqualTo(65f));
            Assert.That(_stakes[0].transform.position.x, Is.EqualTo(_origin.x + 48f));
            Assert.That(_ammo.CurrentBolts, Is.EqualTo(19));
        }

        /// <summary>A stake cannot serve as a Meat Hook enemy or anchor.</summary>
        [Test]
        public void MeatHookRejectsStake()
        {
            Box(0);
            Fire();
            var shotgun = _player.AddComponent<GothicShotgunWeapon>();
            Assert.That(Invoke(shotgun, "TryValidateEnemy", _stakes[0].GetComponent<Collider>(),
                null, null, null, null), Is.False);
        }

        /// <summary>A new mark inside the blast spreads to survivors at the rune's extended range.</summary>
        [Test]
        public void RuneDetectsMarkAcquiredAfterStick()
        {
            var profile = MetaRuntime.Profile;
            const WeaponRuneId rune = WeaponRuneId.ArbalestEmberFan;
            profile.AddSoulShards(WeaponRuneCatalog.GetCost(rune));
            Assert.That(profile.TryPurchaseRune(rune), Is.True);
            Assert.That(profile.TryEquipRune(WeaponRuneCatalog.GetWeaponSlotIndex(rune), rune), Is.True);
            Box(0);
            var marked = Enemy(2);
            var far = Enemy(6.5f);
            var outside = Enemy(7.5f);
            Fire();
            SunderMarks.Apply(marked, marked.transform, 4f, 1.25f);
            Fire();
            Assert.That(Active, Is.Zero);
            Assert.That(marked.LastDamage, Is.EqualTo(193.75f));
            Assert.That(far.LastDamage, Is.EqualTo(155f));
            Assert.That(SunderMarks.GetMultiplier(far), Is.EqualTo(1.25f));
            Assert.That(outside.DamageCalls, Is.Zero);
            Assert.That(_ammo.CurrentBolts, Is.EqualTo(35));
        }
    }
}
