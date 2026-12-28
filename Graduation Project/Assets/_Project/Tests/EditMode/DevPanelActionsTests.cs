#if UNITY_EDITOR || DEVELOPMENT_BUILD
using NUnit.Framework;
using RetroFPS.Dev;
using RetroFPS.Meta;
using RetroFPS.Pause;
using RetroFPS.Run;
using RetroFPS.Run.Cards;
using RetroFPS.Stats;
using RetroFPS.Weapons;
using UnityEngine;

namespace RetroFPS.Tests.EditMode
{
    public sealed class DevPanelActionsTests
    {
        private GameObject _playerObj;

        [SetUp]
        public void SetUp()
        {
            DevCheatsState.ResetAll();
            GamePause.SetServiceForTests(null);
            PlayerStats.SetCurrent(null);
            RunEvents.SetCurrentRun(null);
            MetaRuntime.SetForTesting(new MetaProfileData());
        }

        [TearDown]
        public void TearDown()
        {
            if (_playerObj != null)
            {
                Object.DestroyImmediate(_playerObj);
                _playerObj = null;
            }
            DevCheatsState.ResetAll();
            GamePause.SetServiceForTests(null);
            PlayerStats.SetCurrent(null);
            RunEvents.SetCurrentRun(null);
            MetaRuntime.ResetForTesting();
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }

        [Test]
        public void GodMode_BlocksIncomingDamage_AndDevHealWorksWhileFrozen()
        {
            _playerObj = new GameObject("TestPlayer");
            _playerObj.AddComponent<CharacterController>();
            PlayerHealth health = _playerObj.AddComponent<PlayerHealth>();

            // Damage player normally first
            health.DevApplyDamage(40f, bypassGodMode: true);
            Assert.AreEqual(60f, health.CurrentHealth, 0.01f);

            // Enable GodMode: normal TakeDamage and TakeUnparryableDamage must do nothing
            DevCheatsState.GodMode = true;
            health.TakeDamage(35f, Vector3.zero, Vector3.up);
            Assert.AreEqual(60f, health.CurrentHealth, 0.01f);
            Assert.IsFalse(health.TakeUnparryableDamage(35f, Vector3.zero, Vector3.up));
            Assert.AreEqual(60f, health.CurrentHealth, 0.01f);

            // Open DevPanelPauseOverlay with FreezeTimeWhenOpen = true (SimulationBlocked = true)
            DevCheatsState.FreezeTimeWhenOpen = true;
            var overlay = new DevPanelPauseOverlay();
            overlay.Open();
            Assert.IsTrue(GamePause.IsSimulationBlocked);
            Assert.IsTrue(GamePause.IsGameplayInputBlocked);

            // DevHeal still succeeds while frozen
            Assert.IsTrue(health.DevHeal(25f));
            Assert.AreEqual(85f, health.CurrentHealth, 0.01f);

            // Overheal works above MaxHealth
            Assert.IsTrue(health.DevHeal(50f, allowOverheal: true, overhealCap: 150f));
            Assert.AreEqual(135f, health.CurrentHealth, 0.01f);

            overlay.Close();
            Assert.IsFalse(DevCheatsState.IsPanelOpen);
            Assert.IsNull(GamePause.Service);
        }

        [Test]
        public void InfiniteAmmo_NeverConsumesBoltsOrShells()
        {
            _playerObj = new GameObject("TestAmmoPlayer");
            PlayerAmmoInventory ammo = _playerObj.AddComponent<PlayerAmmoInventory>();

            int initialBolts = ammo.CurrentBolts;
            int initialShells = ammo.CurrentShells;

            DevCheatsState.InfiniteAmmo = true;
            Assert.IsTrue(ammo.HasAmmo(AmmoType.Bolts, 999));
            Assert.IsTrue(ammo.TryConsumeAmmo(AmmoType.Bolts, 50));
            Assert.IsTrue(ammo.TryConsumeAmmo(AmmoType.Shells, 10));
            Assert.AreEqual(initialBolts, ammo.CurrentBolts);
            Assert.AreEqual(initialShells, ammo.CurrentShells);
        }

        [Test]
        public void CardInventory_DevRemoveAndClear_RebuildsStatModifiersCleanly()
        {
            var run = new RunState(42);
            RunEvents.SetCurrentRun(run);
            PlayerStats.SetCurrent(run.Stats);

            var cardA = ScriptableObject.CreateInstance<CurseBlessingDefinition>();
            var cardB = ScriptableObject.CreateInstance<CurseBlessingDefinition>();
            try
            {
                cardA.Configure("dev_card_a", "a", "a", "a", "a", Color.white,
                    new[] { new StatModifier(StatId.MoveSpeed, StatOp.AddFlat, 2f) }, CardRarity.Common);
                cardB.Configure("dev_card_b", "b", "b", "b", "b", Color.white,
                    new[] { new StatModifier(StatId.MoveSpeed, StatOp.AddFlat, 3f) }, CardRarity.Rare);

                Assert.IsTrue(RunEvents.DevAcquireCard(cardA));
                Assert.IsTrue(RunEvents.DevAcquireCard(cardB));
                Assert.AreEqual(2, run.Cards.Count);
                Assert.AreEqual(15f, run.Stats.Evaluate(StatId.MoveSpeed, 10f), 0.01f);

                // Remove first card; second card's modifier must remain intact
                Assert.IsTrue(run.Cards.DevRemoveAt(0));
                Assert.AreEqual(1, run.Cards.Count);
                Assert.AreEqual("dev_card_b", run.Cards.Get(0).Id);
                Assert.AreEqual(13f, run.Stats.Evaluate(StatId.MoveSpeed, 10f), 0.01f);

                // Clear all cards
                run.Cards.DevClearAll();
                Assert.AreEqual(0, run.Cards.Count);
                Assert.AreEqual(10f, run.Stats.Evaluate(StatId.MoveSpeed, 10f), 0.01f);
            }
            finally
            {
                Object.DestroyImmediate(cardA);
                Object.DestroyImmediate(cardB);
            }
        }

        [Test]
        public void SpeedMultiplier_AppliesAndClearsUnderDedicatedDevSource()
        {
            var sheet = new StatSheet();
            PlayerStats.SetCurrent(sheet);

            DevPanelActions.ApplySpeedMultiplier(2f);
            Assert.AreEqual(20f, sheet.Evaluate(StatId.MoveSpeed, 10f), 0.01f);

            DevPanelActions.ApplySpeedMultiplier(1f);
            Assert.AreEqual(10f, sheet.Evaluate(StatId.MoveSpeed, 10f), 0.01f);
        }

        [Test]
        public void MetaDevHelpers_AddShards_MaxUpgrades_UnlockAll_AndReset()
        {
            DevPanelActions.AddSoulShards(750);
            Assert.AreEqual(750, MetaRuntime.Profile.SoulShards);

            DevPanelActions.MaxAllMetaUpgrades();
            Assert.AreEqual(MetaUpgradeCatalog.MaxUpgradeLevel, MetaRuntime.Profile.GetLevel(MetaUpgradeId.FateDice));
            Assert.AreEqual(MetaUpgradeCatalog.MaxUpgradeLevel, MetaRuntime.Profile.GetLevel(MetaUpgradeId.BloodVein));

            DevPanelActions.UnlockAllMetaCards();
            for (int i = 0; i < UnlockableCardCatalog.AllUnlockableCardIds.Length; i++)
            {
                Assert.IsTrue(MetaRuntime.Profile.IsCardUnlocked(UnlockableCardCatalog.AllUnlockableCardIds[i]));
            }

            DevPanelActions.UnlockAllWeaponRunes();
            Assert.IsTrue(MetaRuntime.Profile.IsRuneUnlocked(WeaponRuneId.ArbalestPiercing));
            Assert.IsTrue(MetaRuntime.Profile.IsRuneUnlocked(WeaponRuneId.ShotgunRecoilBoost));

            DevPanelActions.EquipWeaponRune(0, WeaponRuneId.ArbalestPiercing);
            Assert.AreEqual(WeaponRuneId.ArbalestPiercing, MetaRuntime.Profile.GetEquippedRune(0));

            DevPanelActions.ResetMetaProfile();
            Assert.AreEqual(0, MetaRuntime.Profile.SoulShards);
            Assert.AreEqual(0, MetaRuntime.Profile.GetLevel(MetaUpgradeId.FateDice));
            Assert.AreEqual(WeaponRuneId.None, MetaRuntime.Profile.GetEquippedRune(0));
        }

        [Test]
        public void PauseOverlay_TogglesSimulationBlockedWithFreezeSetting()
        {
            DevCheatsState.FreezeTimeWhenOpen = true;
            var overlay = new DevPanelPauseOverlay();
            overlay.Open();

            Assert.IsTrue(overlay.IsActive);
            Assert.IsTrue(overlay.SimulationBlocked);
            Assert.IsTrue(overlay.GameplayInputBlocked);
            Assert.AreEqual(0f, Time.timeScale, 0.001f);

            DevCheatsState.FreezeTimeWhenOpen = false;
            DevCheatsState.TimeScaleOverride = 0.5f;
            overlay.ApplyEnvironmentState();

            Assert.IsFalse(overlay.SimulationBlocked);
            Assert.IsTrue(overlay.GameplayInputBlocked);
            Assert.AreEqual(0.5f, Time.timeScale, 0.001f);

            overlay.Close();
            Assert.IsFalse(overlay.IsActive);
            Assert.AreEqual(0.5f, Time.timeScale, 0.001f);
        }

        private sealed class FakeNormalEnemy : MonoBehaviour, RetroFPS.Combat.IEncounterEnemy, IDamageable
        {
            public event System.Action<RetroFPS.Combat.IEncounterEnemy> OnEnemyDeath;
            public bool IsAlive { get; private set; } = true;
            public Transform EnemyTransform => transform;
            public GameObject EnemyGameObject => gameObject;
            public void OnSpawnFromDirector(Vector3 position, Quaternion rotation) => IsAlive = true;
            public void OnDespawnToDirector() => IsAlive = false;
            public void TakeDamage(float amount, Vector3 hitPoint, Vector3 hitNormal, bool isCritical = false)
            {
                if (!IsAlive) return;
                IsAlive = false;
                OnEnemyDeath?.Invoke(this);
            }
        }

        [Test]
        public void KillAllEnemies_KillsOnlyActiveNormalEnemies_SkipsUnspawned()
        {
            GameObject activeEnemyGo = new GameObject("ActiveNormalEnemy");
            GameObject inactiveEnemyGo = new GameObject("UnspawnedEnemy");
            GameObject poolContainer = new GameObject("Encounter_ObjectPool_Container");
            GameObject activePooledEnemyGo = new GameObject("ActivePooledWaveEnemy");
            GameObject inactivePooledEnemyGo = new GameObject("InactivePooledEnemy");
            try
            {
                FakeNormalEnemy activeEnemy = activeEnemyGo.AddComponent<FakeNormalEnemy>();
                FakeNormalEnemy inactiveEnemy = inactiveEnemyGo.AddComponent<FakeNormalEnemy>();
                inactiveEnemyGo.SetActive(false);

                // WaveSpawnDirector keeps spawned enemies under Encounter_ObjectPool_Container with SetActive(true)
                activePooledEnemyGo.transform.SetParent(poolContainer.transform);
                FakeNormalEnemy activePooledEnemy = activePooledEnemyGo.AddComponent<FakeNormalEnemy>();

                inactivePooledEnemyGo.transform.SetParent(poolContainer.transform);
                FakeNormalEnemy inactivePooledEnemy = inactivePooledEnemyGo.AddComponent<FakeNormalEnemy>();
                inactivePooledEnemyGo.SetActive(false);

                DevPanelActions.KillAllEnemies();

                Assert.IsFalse(activeEnemy.IsAlive, "Active normal enemy should be killed.");
                Assert.IsFalse(activePooledEnemy.IsAlive, "Active wave-spawned enemy under pool container should be killed.");
                Assert.IsTrue(inactiveEnemy.IsAlive, "Inactive/unspawned enemy must NOT be killed.");
                Assert.IsTrue(inactivePooledEnemy.IsAlive, "Inactive pooled enemy must NOT be killed.");
            }
            finally
            {
                Object.DestroyImmediate(activeEnemyGo);
                Object.DestroyImmediate(inactiveEnemyGo);
                Object.DestroyImmediate(activePooledEnemyGo);
                Object.DestroyImmediate(inactivePooledEnemyGo);
                Object.DestroyImmediate(poolContainer);
            }
        }

        [Test]
        public void TeleportToPurificationShrine_ReturnsMessage_WhenNoShrineExists()
        {
            string message = DevPanelActions.TeleportToPurificationShrine();
            Assert.IsTrue(message.Contains("bulunamadı"), message);
        }

        [Test]
        public void TeleportToPurificationShrine_PrefersUnspentShrine_AndPositionsPlayerInFront()
        {
            _playerObj = new GameObject("TestTeleportPlayer");
            _playerObj.AddComponent<CharacterController>();
            _playerObj.AddComponent<PlayerMovement>();
            _playerObj.transform.position = Vector3.zero;

            GameObject spentShrineGo = new GameObject("SpentShrine");
            GameObject freshShrineGo = new GameObject("FreshShrine");
            try
            {
                spentShrineGo.transform.position = new Vector3(10f, 0f, 0f);
                PurificationShrineInteractable spentShrine = spentShrineGo.AddComponent<PurificationShrineInteractable>();
                typeof(PurificationShrineInteractable)
                    .GetMethod("MarkSpent", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                    ?.Invoke(spentShrine, null);

                freshShrineGo.transform.position = new Vector3(40f, 0f, 20f);
                freshShrineGo.transform.rotation = Quaternion.identity;
                freshShrineGo.AddComponent<PurificationShrineInteractable>();

                string message = DevPanelActions.TeleportToPurificationShrine();

                Assert.IsTrue(message.Contains("Arındırma Sunağı"), message);
                Assert.IsFalse(message.Contains("Kullanılmış"), message);

                Vector3 delta = _playerObj.transform.position - freshShrineGo.transform.position;
                delta.y = 0f;
                Assert.AreEqual(2.5f, delta.magnitude, 0.1f);
            }
            finally
            {
                Object.DestroyImmediate(spentShrineGo);
                Object.DestroyImmediate(freshShrineGo);
            }
        }
    }
}
#endif
