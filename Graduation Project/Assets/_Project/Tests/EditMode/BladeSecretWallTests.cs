using System.Reflection;
using NUnit.Framework;
using RetroFPS.Combat;
using RetroFPS.Player;
using RetroFPS.Weapons;
using UnityEngine;

namespace RetroFPS.Tests.EditMode
{
    public sealed class BladeSecretWallTests
    {
        private GameObject _player;
        private GameObject _room;
        private GameObject _reward;
        private BladeSecretWall _wall;
        private ExecutionerBladeWeapon _blade;
        private PlayerMovement _movement;

        [SetUp]
        public void SetUp()
        {
            _room = new GameObject("Hidden chamber");
            _room.transform.position = new Vector3(2050, 100, 500);
            _player = new GameObject("Blade wielder");
            _player.transform.position = _room.transform.position;
            _movement = _player.AddComponent<PlayerMovement>();
            _player.AddComponent<PlayerEnergy>().GrantInfiniteEnergy(5f);
            _blade = _player.AddComponent<ExecutionerBladeWeapon>();
            _blade.Initialize(null, _player.AddComponent<Camera>());

            _reward = new GameObject("Hidden chest");
            _reward.transform.SetParent(_room.transform, false);
            _wall = Panel(2).AddComponent<BladeSecretWall>();
            _wall.Configure(_reward);
            // EditMode tests drive ordinary MonoBehaviour lifecycle callbacks explicitly.
            Invoke(_wall, "OnEnable");
            Physics.SyncTransforms();
        }

        [TearDown]
        public void TearDown()
        {
            if (_wall != null) Invoke(_wall, "OnDisable");
            Object.DestroyImmediate(_room);
            Object.DestroyImmediate(_player);
        }

        [TestCase(false, false)]
        [TestCase(false, true)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        public void Special_RequiresClearPathAndRevealsChestOnlyOnImpact(bool slam, bool obstructed)
        {
            if (obstructed) Panel(1);
            if (slam) _player.transform.rotation = Quaternion.Euler(75, 0, 0);
            Physics.SyncTransforms();
            Assert.IsFalse(_reward.activeSelf);
            _blade.FireAlt();
            if (slam)
            {
                Assert.IsTrue(_movement.IsMeteorSlamming);
                Assert.IsFalse(_reward.activeSelf);
                Invoke(_blade, "OnMeteorSlamLanded");
            }
            else Assert.IsTrue(_movement.IsLunging);
            Assert.AreEqual(obstructed, _wall.gameObject.activeSelf);
            Assert.AreEqual(!obstructed, _reward.activeInHierarchy);
        }

        [Test]
        public void OrdinaryDamageAndQuickSwipe_CannotRevealChest()
        {
            Assert.IsNull(_wall.GetComponent<IDamageable>());
            _blade.QuickSwipe();
            Assert.IsTrue(_wall.gameObject.activeSelf);
            Assert.IsFalse(_reward.activeSelf);
        }

        private GameObject Panel(float distance)
        {
            var panel = new GameObject("Wall");
            panel.transform.SetParent(_room.transform, false);
            panel.transform.localPosition = new Vector3(0, 1, distance);
            panel.AddComponent<BoxCollider>().size = new Vector3(4, 4, .4f);
            return panel;
        }

        private static void Invoke(MonoBehaviour behaviour, string name)
            => behaviour.GetType().GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(behaviour, null);
    }
}
