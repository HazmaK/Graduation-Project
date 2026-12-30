using System.Reflection;
using NUnit.Framework;
using RetroFPS.Combat;
using UnityEngine;

namespace RetroFPS.Tests.EditMode
{
    /// <summary>Regression coverage for crouch clearance, enemy perception and capsule targeting.</summary>
    public sealed class PlayerCrouchAndEnemySightTests
    {
        private GameObject _player;
        private GameObject _ceiling;
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

        /// <summary>Removes test colliders even when an assertion fails.</summary>
        [TearDown]
        public void TearDown()
        {
            if (_ceiling != null) Object.DestroyImmediate(_ceiling);
            if (_player != null) Object.DestroyImmediate(_player);
            Physics.SyncTransforms();
        }

        /// <summary>Only unalerted enemies lose range, with proximity as a lower bound.</summary>
        [TestCase(true, false, 2.8f, 6.3f)]
        [TestCase(true, false, 7f, 7f)]
        [TestCase(true, true, 2.8f, 18f)]
        [TestCase(false, false, 2.8f, 18f)]
        public void DetectionRange(bool crouched, bool alerted, float proximity, float expected)
        {
            Assert.That(EnemySightUtility.GetEffectiveDetectionRange(18f, proximity, crouched, alerted),
                Is.EqualTo(expected).Within(0.0001f));
        }

        /// <summary>Proximity bypasses the angle check while distant and rear targets stay hidden.</summary>
        [TestCase(12f, false)]
        [TestCase(5.5f, true)]
        [TestCase(-2.5f, true)]
        [TestCase(-5f, false)]
        public void CrouchedVisionCone(float z, bool expected)
        {
            float range = EnemySightUtility.GetEffectiveDetectionRange(18f, 2.8f, true, false);
            Assert.AreEqual(expected, EnemySightUtility.IsWithinVisionCone(Vector3.forward,
                Vector3.forward * z, Mathf.Abs(z), range, 2.8f, 110f));
        }

        private CharacterController CreatePlayer()
        {
            _player = new GameObject("Crouch test player") { layer = GameLayers.Player };
            _player.transform.position = new Vector3(200f, 0f, 200f);
            CharacterController controller = _player.AddComponent<CharacterController>();
            controller.radius = 0.35f;
            controller.height = 2f;
            controller.center = Vector3.up;
            return controller;
        }

        /// <summary>Releasing crouch under a ceiling must preserve the short capsule until clear.</summary>
        [Test]
        public void StopCrouch_RequiresStandingClearance()
        {
            CharacterController controller = CreatePlayer();
            PlayerMovement movement = _player.AddComponent<PlayerMovement>();
            typeof(PlayerMovement).GetField("_controller", PrivateInstance).SetValue(movement, controller);
            MethodInfo stop = typeof(PlayerMovement).GetMethod("StopCrouch", PrivateInstance);
            Assert.AreEqual(1.10f, movement.BodyCenterHeight, 0.001f);
            typeof(PlayerMovement).GetMethod("StartCrouch", PrivateInstance).Invoke(movement, null);
            Assert.AreEqual(0.55f, movement.BodyCenterHeight, 0.001f);
            Assert.IsTrue(movement.IsStealthCrouched);

            _ceiling = new GameObject("Low ceiling");
            _ceiling.transform.position = _player.transform.position + Vector3.up * 1.55f;
            _ceiling.AddComponent<BoxCollider>().size = new Vector3(3f, 0.2f, 3f);
            Physics.SyncTransforms();
            Assert.IsFalse(movement.CanStandUp());
            stop.Invoke(movement, null);
            Assert.IsTrue(movement.IsCrouching);
            Assert.AreEqual(1f, controller.height, 0.001f);

            Object.DestroyImmediate(_ceiling);
            Physics.SyncTransforms();
            Assert.IsTrue(movement.CanStandUp());
            stop.Invoke(movement, null);
            Assert.IsFalse(movement.IsCrouching);
            Assert.AreEqual(2f, controller.height, 0.001f);
        }

        /// <summary>Both grounded and flying eye rays intersect the actual crouched controller.</summary>
        [TestCase(1.70f)]
        [TestCase(2.60f)]
        public void SightRay_HitsCrouchedCapsule(float eyeHeight)
        {
            CharacterController controller = CreatePlayer();
            controller.height = 1f;
            controller.center = Vector3.up * 0.5f;
            PlayerMovement movement = _player.AddComponent<PlayerMovement>();
            typeof(PlayerMovement).GetField("_controller", PrivateInstance).SetValue(movement, controller);
            Physics.SyncTransforms();
            float height = EnemySightUtility.GetTargetHeight(movement);
            Assert.AreEqual(0.55f, height, 0.001f);
            Vector3 feet = _player.transform.position;
            Vector3 eye = feet + Vector3.back * 5f + Vector3.up * eyeHeight;
            Vector3 ray = feet + Vector3.up * height - eye;
            RaycastHit[] hits = new RaycastHit[4];
            int count = Physics.RaycastNonAlloc(eye, ray.normalized, hits, ray.magnitude,
                1 << GameLayers.Player, QueryTriggerInteraction.Ignore);
            Assert.That(count, Is.GreaterThan(0));
            Assert.AreSame(controller, hits[0].collider);
        }
    }
}
