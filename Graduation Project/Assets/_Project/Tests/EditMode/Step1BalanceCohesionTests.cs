using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using RetroFPS.Combat;
using RetroFPS.Pause;
using RetroFPS.Run;
using RetroFPS.Run.Cards;
using RetroFPS.Stats;
using RetroFPS.Weapons;
using UnityEditor;
using UnityEngine;

namespace RetroFPS.Tests.EditMode
{
    /// <summary>Regression coverage for Tower rewards, healing and quick swaps.</summary>
    public sealed class Step1BalanceCohesionTests
    {
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        private GameObject _root;
        private StatSheet _previousStats;
        private IPauseService _previousPause;
        private float _previousDelta;

        [SetUp]
        public void SetUp()
        {
            _previousStats = PlayerStats.Current;
            _previousPause = GamePause.Service;
            _previousDelta = GamePause.UnscaledDeltaTime;
            PlayerStats.SetCurrent(null);
            GamePause.SetService(null);
            _root = new GameObject("Balance test");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
            PlayerStats.SetCurrent(_previousStats);
            GamePause.SetService(_previousPause);
            typeof(GamePause).GetField("unscaledDeltaTime", BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(null, _previousDelta);
        }

        [TestCase(100f, 106f)]
        [TestCase(123f, 125f)]
        [TestCase(95f, 100f)]
        public void StandardOrb_UsesFortyPercentOnlyWhenAlreadyFull(float start, float expected)
        {
            HealthOrb orb = CreateOrb(start, out PlayerHealth health);
            Invoke(orb, "UpdateHovering", 0.02f);
            Assert.That(Get<OrbState>(orb, "_state"), Is.EqualTo(OrbState.Vacuuming));
            PlayerParryControllerTests.WithIsolatedFeedback(() => Invoke(orb, "Collect"));
            Assert.That(health.CurrentHealth, Is.EqualTo(expected).Within(0.001f));
            Assert.That(orb.IsActive, Is.False);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Orb_StopsAtModifiedCapAndSurvivesHealingDuringFlight(bool allowOverheal)
        {
            var stats = new StatSheet();
            Assert.That(stats.Add(1, new StatModifier(StatId.OverhealCap, StatOp.AddFlat, 15f)), Is.True);
            PlayerStats.SetCurrent(stats);
            HealthOrb orb = CreateOrb(125f, out PlayerHealth health);
            Set(orb, "allowOverheal", allowOverheal);
            Invoke(orb, "UpdateHovering", 0.02f);
            Assert.That(Get<OrbState>(orb, "_state"), Is.EqualTo(OrbState.Vacuuming));
            Assert.That(health.Heal(15f, true), Is.True);
            Invoke(orb, "Collect");
            Assert.That(health.CurrentHealth, Is.EqualTo(140f));
            Assert.That(Get<OrbState>(orb, "_state"), Is.EqualTo(OrbState.Hovering));
            Invoke(orb, "UpdateHovering", 0.02f);
            Assert.That(Get<OrbState>(orb, "_state"), Is.EqualTo(OrbState.Hovering));
            Assert.That(orb.gameObject.activeSelf, Is.True);
        }

        [Test]
        public void StandardOrb_ZeroRatioDisablesFullHealthPickup()
        {
            HealthOrb orb = CreateOrb(100f, out _);
            Set(orb, "fullHealthOverhealRatio", 0f);
            Invoke(orb, "UpdateHovering", 0.02f);
            Assert.That(Get<OrbState>(orb, "_state"), Is.EqualTo(OrbState.Hovering));
        }

        [Test]
        public void SuccessfulProjectileParry_GrantsEightOverheal()
        {
            var health = _root.AddComponent<PlayerHealth>();
            Set(health, "_currentHealth", health.MaxHealth);
            var parry = _root.AddComponent<PlayerParryController>();
            Set(_root.GetComponent<PlayerLook>(), "playerCamera", _root.AddComponent<Camera>());
            var clip = AudioClip.Create("Parry test", 16, 1, 44100, false);
            try
            {
                Set(parry, "customParrySound", clip);
                Invoke(parry, "Awake");
                parry.NotifyProjectileParried();
                Assert.That(health.CurrentHealth, Is.EqualTo(100f));
                Assert.That(Get<CounterVerdictTimer>(parry, "_timer").TryStart(), Is.True);
                // One shockwave and twelve sparks use deferred collider destruction.
                PlayerParryControllerTests.WithIsolatedFeedback(parry.NotifyProjectileParried, 13);
                Assert.That(health.CurrentHealth, Is.EqualTo(108f));
            }
            finally
            {
                Object.DestroyImmediate(clip);
            }
        }

        [TestCase(typeof(RepeaterArbalestWeapon))]
        [TestCase(typeof(GothicShotgunWeapon))]
        public void HolsteredWeapon_AdvancesAndClampsBothCooldowns(System.Type type)
        {
            var weapon = (WeaponBase)_root.AddComponent(type);
            Set(weapon, "_primaryCooldownTimer", 0.5f);
            Set(weapon, "_altCooldownTimer", 1f);
            weapon.TickHolstered(0.25f);
            Assert.That(Get<float>(weapon, "_primaryCooldownTimer"), Is.EqualTo(0.25f));
            Assert.That(Get<float>(weapon, "_altCooldownTimer"), Is.EqualTo(0.75f));
            weapon.TickHolstered(2f);
            Assert.That(Get<float>(weapon, "_primaryCooldownTimer"), Is.Zero);
            Assert.That(Get<float>(weapon, "_altCooldownTimer"), Is.Zero);
        }

        [Test]
        public void HolsteredArbalest_ExpiresTracerAndRecoversBloomAfterCooldown()
        {
            var weapon = _root.AddComponent<RepeaterArbalestWeapon>();
            var line = _root.AddComponent<LineRenderer>();
            Set(weapon, "_tracerLine", line);
            Set(weapon, "_tracerTimer", 0.08f);
            Set(weapon, "_primaryCooldownTimer", 0.2f);
            Set(weapon, "_bloom", 1f);
            weapon.TickHolstered(0.1f);
            Assert.That(line.enabled, Is.False);
            Assert.That(Get<float>(weapon, "_bloom"), Is.EqualTo(1f));
            weapon.TickHolstered(0.1f);
            Assert.That(Get<float>(weapon, "_bloom"), Is.EqualTo(0.55f).Within(0.001f));
            Set(weapon, "_tracerLine", null);
        }

        [Test]
        public void ShotgunUnequip_ReleasesHookWithMomentum()
        {
            var movement = _root.AddComponent<PlayerMovement>();
            var shotgun = _root.AddComponent<GothicShotgunWeapon>();
            Set(shotgun, "_movement", movement);
            movement.AddImpulse(Vector3.forward * 20f);
            movement.StartGrapple(Vector3.forward * 10f);
            Assert.That(movement.IsGrappling, Is.True);
            shotgun.OnUnequip();
            Assert.That(movement.IsGrappling, Is.False);
            Assert.That(movement.Velocity.z, Is.GreaterThan(0f));
        }

        [Test]
        public void TowerCompletion_GroundsOneInitializedAltarWithoutSpendingArafOffers()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CardCatalog>("Assets/_Project/Data/Araf/Cards/CardCatalog_Default.asset");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Araf/CardAltar.prefab")
                .GetComponent<ArafCardAltar>();
            var director = _root.AddComponent<WaveSpawnDirector>();
            var spawner = _root.AddComponent<TowerRoomCardAltarSpawner>();
            var anchor = Child("Anchor");
            anchor.position = new Vector3(3000f, 6f, 3000f);
            for (int i = 0; i < 2; i++)
            {
                Transform floor = Child("Floor");
                floor.position = anchor.position - Vector3.up * (2.5f + i * 3f);
                floor.gameObject.AddComponent<BoxCollider>();
            }
            Physics.SyncTransforms();

            RunState previous = RunEvents.CurrentRun;
            var run = new RunState(123);
            run.CardOffers.ConfigureVisit(0);
            var existing = new HashSet<ArafCardAltar>(Altars());
            try
            {
                RunEvents.SetCurrentRun(run);
                Invoke(spawner, "Awake");
                spawner.Configure(director, catalog, prefab, anchor);
                Invoke(spawner, "OnEnable");
                run.SetPhase(RunPhase.InAraf);
                Invoke(director, "CompleteEncounter");
                Assert.That(Altars().Length, Is.EqualTo(existing.Count));

                run.SetPhase(RunPhase.Tower);
                Invoke(spawner, "OnDisable");
                Invoke(director, "CompleteEncounter");
                Assert.That(Altars().Length, Is.EqualTo(existing.Count));
                Invoke(spawner, "OnEnable");
                Invoke(director, "CompleteEncounter");
                Invoke(spawner, "OnDisable");
                Invoke(spawner, "OnEnable");
                Invoke(director, "CompleteEncounter");
                var spawned = new List<ArafCardAltar>(Altars());
                spawned.RemoveAll(existing.Contains);
                Assert.That(spawned.Count, Is.EqualTo(1));
                Assert.That(spawned[0].transform.position, Is.EqualTo(new Vector3(3000f, 4f, 3000f)));
                Assert.That(Get<bool>(spawned[0], "_initialized"), Is.True);
                Assert.That(Get<CardOffer>(spawned[0], "_offer").Count, Is.GreaterThan(0));
                // StartEncounter itself is PlayMode-only. Raise its event for a fresh encounter.
                Get<System.Action>(director, "OnEncounterStarted").Invoke();
                Invoke(director, "CompleteEncounter");
                Assert.That(Altars().Length, Is.EqualTo(existing.Count + 2));
                Assert.That(run.CardOffers.OffersMade, Is.Zero);
            }
            finally
            {
                Invoke(spawner, "OnDisable");
                foreach (ArafCardAltar altar in Altars())
                    if (!existing.Contains(altar)) Object.DestroyImmediate(altar.gameObject);
                RunEvents.SetCurrentRun(previous);
            }
        }

        private HealthOrb CreateOrb(float current, out PlayerHealth health)
        {
            health = _root.AddComponent<PlayerHealth>();
            Set(health, "_currentHealth", current);
            var orb = Child("Orb").gameObject.AddComponent<HealthOrb>();
            Set(orb, "_playerHealth", health);
            Set(orb, "_playerTransform", health.transform);
            Set(orb, "_currentHealAmount", 15f);
            Set(orb, "_state", OrbState.Hovering);
            return orb;
        }

        private Transform Child(string name)
        {
            var child = new GameObject(name).transform;
            child.SetParent(_root.transform, false);
            return child;
        }

        private static ArafCardAltar[] Altars() =>
            Object.FindObjectsByType<ArafCardAltar>(FindObjectsInactive.Include);

        private static T Get<T>(object target, string name) =>
            (T)target.GetType().GetField(name, PrivateInstance).GetValue(target);

        private static void Set(object target, string name, object value) =>
            target.GetType().GetField(name, PrivateInstance).SetValue(target, value);

        private static void Invoke(object target, string name, params object[] args) =>
            target.GetType().GetMethod(name, PrivateInstance).Invoke(target, args);
    }
}
