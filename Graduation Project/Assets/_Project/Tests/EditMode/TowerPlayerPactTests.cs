using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using RetroFPS.Player;
using RetroFPS.Run.Cards;
using RetroFPS.Stats;
using RetroFPS.Weapons;
using UnityEditor;
using UnityEngine;
using Kind = RetroFPS.Run.Tower.TowerRoomModifierKind;

namespace RetroFPS.Run.Tower.Tests
{
    public sealed class TowerPlayerPactTests
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private GameObject _root;
        private PlayerHealth _hp;
        private StatSheet _previous, _stats;
        private TowerPlayerPact _pact;
        private WeaponBase _blade, _bow, _gun;

        [SetUp]
        public void SetUp()
        {
            _previous = PlayerStats.Current;
            _stats = new StatSheet();
            PlayerStats.SetCurrent(_stats);
            _root = new GameObject("Pact player");
            _root.SetActive(false);
            _hp = _root.AddComponent<PlayerHealth>();
            _hp.DevHeal(40);
            _stats.SetContext(_hp);
            var controller = _root.AddComponent<WeaponController>();
            var map = (Dictionary<WeaponSlot, WeaponBase>)typeof(WeaponController)
                .GetField("_weaponMap", Private).GetValue(controller);
            _blade = map[WeaponSlot.ExecutionerBlade] = _root.AddComponent<ExecutionerBladeWeapon>();
            _bow = map[WeaponSlot.RepeaterArbalest] = _root.AddComponent<RepeaterArbalestWeapon>();
            _gun = map[WeaponSlot.GothicShotgun] = _root.AddComponent<GothicShotgunWeapon>();
            _pact = new TowerPlayerPact();
        }

        [TearDown]
        public void TearDown()
        {
            _pact.Stop();
            PlayerStats.SetCurrent(_previous);
            Object.DestroyImmediate(_root);
        }

        private static void Hit(WeaponBase weapon, bool crit = false) =>
            typeof(WeaponBase).GetMethod("NotifyHit", Private).Invoke(weapon, new object[] { crit });

        [Test]
        public void BladeCountsOnlyBladeHitsAndRestartsOnRetry()
        {
            _pact.Start(Kind.BladeTithe, _stats, _hp);
            Hit(_blade);
            _pact.Start(Kind.BladeTithe, _stats, _hp);
            Hit(_blade);
            Hit(_bow);
            Hit(_blade);
            Assert.AreEqual(40, _hp.CurrentHealth);
            Hit(_blade);
            Assert.AreEqual(45, _hp.CurrentHealth);
            Assert.AreEqual(112, _stats.Evaluate(StatId.DamageTaken, 100), .001);
        }

        [Test]
        public void RelayRequiresTwoChangesOfHitSource()
        {
            _pact.Start(Kind.Relay, _stats, _hp);
            Hit(_gun);
            Hit(_bow);
            Hit(_bow);
            Assert.AreEqual(40, _hp.CurrentHealth);
            Hit(_blade);
            Assert.AreEqual(45, _hp.CurrentHealth);
            _pact.Stop();
            Hit(_gun);
            Hit(_bow);
            Hit(_blade);
            Assert.AreEqual(45, _hp.CurrentHealth);
        }

        [Test]
        public void CrossfeedAwardsOnlyOppositeAmmo()
        {
            var ammo = _root.AddComponent<PlayerAmmoInventory>();
            ammo.ApplySavedSnapshot(0, 0);
            _pact.Start(Kind.Crossfeed, _stats, _hp);
            Hit(_gun);
            for (int i = 0; i < 4; i++) Hit(_bow);
            Assert.AreEqual(2, ammo.GetCurrentAmmo(AmmoType.Bolts));
            Assert.AreEqual(0, ammo.GetCurrentAmmo(AmmoType.Shells));
            Hit(_bow);
            Assert.AreEqual(1, ammo.GetCurrentAmmo(AmmoType.Shells));
        }

        [Test]
        public void FocusCountsCriticalsAcrossWeapons()
        {
            var will = _root.AddComponent<PlayerEnergy>();
            will.ConfigureBase(3, 3);
            will.ApplySavedSnapshot(1);
            _pact.Start(Kind.Focus, _stats, _hp);
            Hit(_bow, true);
            Hit(_gun);
            Assert.AreEqual(1, will.Current);
            Hit(_gun, true);
            Assert.AreEqual(2, will.Current);
        }

        [Test]
        public void DashDoesNotStackOrRemoveCardDamage()
        {
            _stats.Add(17, new StatModifier(StatId.DamageDealt, StatOp.AddPercent, .1f));
            _pact.Start(Kind.Aftershock, _stats, _hp);
            var prime = typeof(TowerPlayerPact).GetMethod("Prime", Private);
            prime.Invoke(_pact, null);
            prime.Invoke(_pact, null);
            Assert.AreEqual(143, _stats.Evaluate(StatId.DamageDealt, 100), .001);
            Hit(_bow);
            Assert.AreEqual(110, _stats.Evaluate(StatId.DamageDealt, 100), .001);
            prime.Invoke(_pact, null);
            _pact.Stop();
            Assert.AreEqual(1, _stats.Count);
        }

        [Test]
        public void LastStandRechecksHealthAtHalf()
        {
            _pact.Start(Kind.LastStand, _stats, _hp);
            Assert.AreEqual(125, _stats.Evaluate(StatId.DamageDealt, 100), .001);
            _hp.DevHeal(_hp.MaxHealth / 2 - _hp.CurrentHealth);
            Assert.AreEqual(100, _stats.Evaluate(StatId.DamageDealt, 100), .001);
            Assert.AreEqual(85, _stats.Evaluate(StatId.HealReceived, 100), .001);
            _pact.Stop();
            Assert.AreEqual(0, _stats.Count);
        }

        [Test]
        public void LeavingTowerClearsPactButPreservesSetEffects()
        {
            CardSetBonusCatalog.ApplySetBonuses(_stats, new[] { 0, 3, 0, 0 });
            _pact.Start(Kind.Focus, _stats, _hp);
            Assert.AreEqual(106.25, _stats.Evaluate(StatId.DashRechargeTime, 100), .001);
            RunEvents.RaisePhaseChanged(RunPhase.FallingToAraf);
            Assert.AreEqual(85, _stats.Evaluate(StatId.DashRechargeTime, 100), .001);
        }

        [Test]
        public void RelayHintOnlyMentionsOwnedCard()
        {
            var cards = new CardInventory(_stats);
            var offer = typeof(TowerOathFork).GetMethod("Offer", BindingFlags.Static | BindingFlags.NonPublic);
            var args = new object[] { TowerRoomModifierCatalog.GetSpec(Kind.Relay), cards, null };
            StringAssert.DoesNotContain("Kısa Ömürlü Kor", (string)offer.Invoke(null, args));
            Assert.IsTrue(cards.TryAcquire(AssetDatabase.LoadAssetAtPath<CurseBlessingDefinition>(
                "Assets/_Project/Data/Araf/Cards/Card_brief_ember.asset")));
            StringAssert.Contains("Kısa Ömürlü Kor", (string)offer.Invoke(null, args));
        }
    }
}
