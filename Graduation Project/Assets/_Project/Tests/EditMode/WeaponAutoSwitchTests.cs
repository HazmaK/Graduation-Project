using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using RetroFPS.Dev;
using RetroFPS.Meta;
using RetroFPS.Player;
using RetroFPS.Weapons;
using UnityEngine;

namespace RetroFPS.Tests.EditMode
{
    /// <summary>
    /// Verifies automatic weapon switching when primary or alt fire depletes ammo,
    /// fallback priority (other armed firearm -> Executioner Blade), delay cancellation,
    /// and immediate switching on empty dry-fire trigger presses.
    /// </summary>
    public sealed class WeaponAutoSwitchTests
    {
        private readonly List<Object> _objects = new List<Object>();
        private GameObject _player;
        private WeaponController _controller;
        private PlayerAmmoInventory _ammo;
        private PlayerEnergy _energy;
        private bool _previousInfiniteAmmo;

        [SetUp]
        public void SetUp()
        {
            _previousInfiniteAmmo = DevCheatsState.InfiniteAmmo;
            DevCheatsState.InfiniteAmmo = false;
            MetaRuntime.ResetForTesting();

            _player = new GameObject("AutoSwitchTestPlayer");
            _objects.Add(_player);

            GameObject camObj = new GameObject("PlayerCam");
            camObj.transform.SetParent(_player.transform, false);
            Camera cam = camObj.AddComponent<Camera>();
            _objects.Add(camObj);

            PlayerLook look = _player.AddComponent<PlayerLook>();
            SetField(look, "playerCam", cam);

            _ammo = _player.AddComponent<PlayerAmmoInventory>();
            _energy = _player.AddComponent<PlayerEnergy>();

            GameObject crossbowVisual = new GameObject("Weapon_Crossbow");
            crossbowVisual.transform.SetParent(_player.transform, false);
            crossbowVisual.AddComponent<RepeaterArbalestWeapon>();

            GameObject bladeVisual = new GameObject("Weapon_Greatsword");
            bladeVisual.transform.SetParent(_player.transform, false);
            bladeVisual.AddComponent<ExecutionerBladeWeapon>();

            GameObject shotgunVisual = new GameObject("Weapon_Shotgun");
            shotgunVisual.transform.SetParent(_player.transform, false);
            shotgunVisual.AddComponent<GothicShotgunWeapon>();

            _controller = _player.AddComponent<WeaponController>();
            // Ensure Start/Awake wiring is complete in EditMode.
            Invoke(_controller, "Awake");
        }

        [TearDown]
        public void TearDown()
        {
            DevCheatsState.InfiniteAmmo = _previousInfiniteAmmo;
            MetaRuntime.ResetForTesting();

            DestroyNamed("Tracer_Arbalest_Bolt");
            DestroyNamed("Gothic_MeatHook_Chain");

            for (int i = _objects.Count - 1; i >= 0; i--)
            {
                if (_objects[i] != null) Object.DestroyImmediate(_objects[i]);
            }
            _objects.Clear();
        }

        [Test]
        public void LockedSlotsAreSkippedByEquipWheelAndDepletionWithoutRemovingWeapons()
        {
            SetAmmo(bolts: 1, shells: 4);
            var shotgun = _controller.RegisteredWeapon(WeaponSlot.GothicShotgun);
            _controller.SetSlotUnlocked(WeaponSlot.GothicShotgun, false);
            _controller.EquipWeapon(WeaponSlot.GothicShotgun);
            Assert.AreEqual(WeaponSlot.RepeaterArbalest, _controller.CurrentSlot);
            Invoke(_controller, "Cycle", -1);
            Assert.AreEqual(WeaponSlot.ExecutionerBlade, _controller.CurrentSlot);
            Invoke(_controller, "Cycle", 1);
            Assert.AreEqual(WeaponSlot.RepeaterArbalest, _controller.CurrentSlot);
            Invoke(_controller, "HandlePrimaryFireTrigger", true);
            Invoke(_controller, "TickPendingAutoSwitch", _controller.AutoSwitchDelay);
            Assert.AreEqual(WeaponSlot.ExecutionerBlade, _controller.CurrentSlot);
            _controller.UnlockAllSlots();
            _controller.EquipWeapon(WeaponSlot.GothicShotgun);
            Assert.AreSame(shotgun, _controller.ActiveWeapon);
        }

        [Test]
        public void ArbalestDepletionSwitchesToShotgunAfterDelayWhenShotgunHasShells()
        {
            SetAmmo(bolts: 1, shells: 4);
            _controller.EquipWeapon(WeaponSlot.RepeaterArbalest);

            Invoke(_controller, "HandlePrimaryFireTrigger", true);

            Assert.That(_ammo.CurrentBolts, Is.Zero);
            Assert.That(_controller.HasPendingAutoSwitch, Is.True);
            Assert.That(_controller.CurrentSlot, Is.EqualTo(WeaponSlot.RepeaterArbalest));

            // Still waiting before delay expires.
            Invoke(_controller, "TickPendingAutoSwitch", _controller.AutoSwitchDelay * 0.5f);
            Assert.That(_controller.CurrentSlot, Is.EqualTo(WeaponSlot.RepeaterArbalest));

            // Switches once delay finishes.
            Invoke(_controller, "TickPendingAutoSwitch", _controller.AutoSwitchDelay);
            Assert.That(_controller.HasPendingAutoSwitch, Is.False);
            Assert.That(_controller.CurrentSlot, Is.EqualTo(WeaponSlot.GothicShotgun));
        }

        [Test]
        public void ArbalestDepletionFallsBackToBladeWhenShotgunLacksPrimaryAmmo()
        {
            // Shotgun needs 2 shells per blast, so 1 shell is not enough to fire.
            SetAmmo(bolts: 1, shells: 1);
            _controller.EquipWeapon(WeaponSlot.RepeaterArbalest);

            Invoke(_controller, "HandlePrimaryFireTrigger", true);
            Invoke(_controller, "TickPendingAutoSwitch", _controller.AutoSwitchDelay + 0.05f);

            Assert.That(_controller.CurrentSlot, Is.EqualTo(WeaponSlot.ExecutionerBlade));
        }

        [Test]
        public void ShotgunDepletionSwitchesToArbalestWhenBoltsAvailable()
        {
            SetAmmo(bolts: 5, shells: 2);
            _controller.EquipWeapon(WeaponSlot.GothicShotgun);

            Invoke(_controller, "HandlePrimaryFireTrigger", true);

            Assert.That(_ammo.CurrentShells, Is.Zero);
            Assert.That(_controller.HasPendingAutoSwitch, Is.True);
            Assert.That(_controller.CurrentSlot, Is.EqualTo(WeaponSlot.GothicShotgun));

            Invoke(_controller, "TickPendingAutoSwitch", _controller.AutoSwitchDelay + 0.01f);
            Assert.That(_controller.CurrentSlot, Is.EqualTo(WeaponSlot.RepeaterArbalest));
        }

        [Test]
        public void ShotgunDepletionFallsBackToBladeWhenArbalestIsEmpty()
        {
            SetAmmo(bolts: 0, shells: 2);
            _controller.EquipWeapon(WeaponSlot.GothicShotgun);

            Invoke(_controller, "HandlePrimaryFireTrigger", true);
            Invoke(_controller, "TickPendingAutoSwitch", _controller.AutoSwitchDelay + 0.01f);

            Assert.That(_controller.CurrentSlot, Is.EqualTo(WeaponSlot.ExecutionerBlade));
        }

        [Test]
        public void AmmoPickupDuringDelayCancelsPendingAutoSwitch()
        {
            SetAmmo(bolts: 1, shells: 4);
            _controller.EquipWeapon(WeaponSlot.RepeaterArbalest);

            Invoke(_controller, "HandlePrimaryFireTrigger", true);
            Assert.That(_controller.HasPendingAutoSwitch, Is.True);

            _ammo.AddAmmo(AmmoType.Bolts, 6);
            Invoke(_controller, "TickPendingAutoSwitch", _controller.AutoSwitchDelay + 0.05f);

            Assert.That(_controller.HasPendingAutoSwitch, Is.False);
            Assert.That(_controller.CurrentSlot, Is.EqualTo(WeaponSlot.RepeaterArbalest));
        }

        [Test]
        public void ManualSwitchDuringDelayCancelsPendingAutoSwitch()
        {
            SetAmmo(bolts: 1, shells: 4);
            _controller.EquipWeapon(WeaponSlot.RepeaterArbalest);

            Invoke(_controller, "HandlePrimaryFireTrigger", true);
            Assert.That(_controller.HasPendingAutoSwitch, Is.True);

            _controller.EquipWeapon(WeaponSlot.ExecutionerBlade);
            Assert.That(_controller.HasPendingAutoSwitch, Is.False);

            Invoke(_controller, "TickPendingAutoSwitch", _controller.AutoSwitchDelay + 0.05f);
            Assert.That(_controller.CurrentSlot, Is.EqualTo(WeaponSlot.ExecutionerBlade));
        }

        [Test]
        public void PressingPrimaryOnAlreadyEmptyWeaponSwitchesImmediately()
        {
            SetAmmo(bolts: 0, shells: 4);
            _controller.EquipWeapon(WeaponSlot.RepeaterArbalest);

            bool continueFire = (bool)Invoke(_controller, "HandlePrimaryFireTrigger", true);

            Assert.That(continueFire, Is.False);
            Assert.That(_controller.HasPendingAutoSwitch, Is.False);
            Assert.That(_controller.CurrentSlot, Is.EqualTo(WeaponSlot.GothicShotgun));
        }

        [Test]
        public void ArbalestAltFireDepletingLastBoltsSchedulesAutoSwitch()
        {
            SetAmmo(bolts: 3, shells: 4);
            _controller.EquipWeapon(WeaponSlot.RepeaterArbalest);
            Assert.That(_energy.Current, Is.GreaterThanOrEqualTo(1));

            Invoke(_controller, "HandleAltFireTrigger");

            Assert.That(_ammo.CurrentBolts, Is.Zero);
            Assert.That(_controller.HasPendingAutoSwitch, Is.True);

            Invoke(_controller, "TickPendingAutoSwitch", _controller.AutoSwitchDelay + 0.01f);
            Assert.That(_controller.CurrentSlot, Is.EqualTo(WeaponSlot.GothicShotgun));
        }

        [Test]
        public void AutoSwitchDisabledKeepsEmptyWeaponEquipped()
        {
            SetField(_controller, "autoSwitchOnEmpty", false);
            SetAmmo(bolts: 1, shells: 4);
            _controller.EquipWeapon(WeaponSlot.RepeaterArbalest);

            Invoke(_controller, "HandlePrimaryFireTrigger", true);
            Invoke(_controller, "TickPendingAutoSwitch", _controller.AutoSwitchDelay + 0.1f);

            Assert.That(_controller.HasPendingAutoSwitch, Is.False);
            Assert.That(_controller.CurrentSlot, Is.EqualTo(WeaponSlot.RepeaterArbalest));
        }

        private void SetAmmo(int bolts, int shells)
        {
            SetField(_ammo, "_currentBolts", bolts);
            SetField(_ammo, "_currentShells", shells);
        }

        private static void SetField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(field, Is.Not.Null, $"Missing field '{fieldName}' on {target.GetType().Name}");
            field.SetValue(target, value);
        }

        private static object Invoke(object target, string methodName, params object[] args)
        {
            MethodInfo method = target.GetType().GetMethod(methodName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(method, Is.Not.Null, $"Missing method '{methodName}' on {target.GetType().Name}");
            return method.Invoke(target, args);
        }

        private static void DestroyNamed(string objectName)
        {
            GameObject found = GameObject.Find(objectName);
            if (found != null) Object.DestroyImmediate(found);
        }
    }
}
