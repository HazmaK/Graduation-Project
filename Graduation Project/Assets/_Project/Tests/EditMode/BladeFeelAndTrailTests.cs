using System.Reflection;
using NUnit.Framework;
using RetroFPS.Weapons;
using UnityEngine;

namespace RetroFPS.Tests.EditMode
{
    /// <summary>Deterministic spring, swing and ribbon lifecycle checks.</summary>
    public sealed class BladeFeelAndTrailTests
    {
        private GameObject _weapon;
        private GameObject _holder;

        /// <summary>Creates a fresh, unparented viewmodel.</summary>
        [SetUp]
        public void SetUp() => _weapon = new GameObject("Test blade") { layer = 6 };

        /// <summary>Destroys the weapon first so its sibling cleanup runs independently.</summary>
        [TearDown]
        public void TearDown()
        {
            if (_weapon != null) Object.DestroyImmediate(_weapon);
            if (_holder != null) Object.DestroyImmediate(_holder);
        }

        /// <summary>Only the roll overload adds tilt and both extremes saturate.</summary>
        [TestCase(2f)]
        [TestCase(100f)]
        [TestCase(-100f)]
        public void Punch_UsesClampedRoll(float roll)
        {
            var feel = _weapon.AddComponent<PlayerCameraFeel>();
            Invoke(feel, "OnValidate");
            feel.AddViewPunch(1f, 1f);
            Invoke(feel, "StepPunch", 0.02f);
            Assert.That(feel.RotationOffset.z, Is.Zero);
            feel.AddViewPunch(0f, 0f, roll);
            Invoke(feel, "StepPunch", 0.02f);
            Assert.That(feel.RotationOffset.z, Is.InRange(-6f, 6f));
            Assert.That(feel.RotationOffset.z * roll, Is.GreaterThan(0f));
            if (Mathf.Abs(roll) > 6f)
                Assert.That(feel.RotationOffset.z, Is.EqualTo(Mathf.Sign(roll) * 6f));
        }

        /// <summary>Contact moves the displayed pose and settles without resetting swing time.</summary>
        [TestCase(false)]
        [TestCase(true)]
        public void Contact_RecoilsAndRecoversDuringSwing(bool guarded)
        {
            var view = _weapon.AddComponent<ProceduralViewmodel>();
            Invoke(view, "Awake");
            view.TriggerMeleeSlash(0.2f);
            Assert.That(view.IsSlashing, Is.True);
            Invoke(view, "ExecuteSlashAnimation", 0.1f);
            Invoke(view, "ComposePose");
            Vector3 position = view.transform.localPosition;
            Quaternion rotation = view.transform.localRotation;
            if (guarded) view.AddMeleeGuardBounce();
            else view.AddMeleeImpactFeedback(Vector3.right + Vector3.back);
            Invoke(view, "ComposePose");
            Vector3 delta = view.transform.localPosition - position;
            Assert.That(delta.z, Is.LessThan(0f));
            Assert.That(guarded ? delta.y : delta.x, Is.GreaterThan(0f));
            Assert.That(Quaternion.Angle(rotation, view.transform.localRotation), Is.GreaterThan(1f));
            Assert.That(view.SlashProgress, Is.EqualTo(0.5f).Within(0.001f));
            for (int i = 0; i < 60; i++) Invoke(view, "HandleRecoilRecovery", 1f / 60f);
            Invoke(view, "ComposePose");
            Assert.That(Vector3.Distance(position, view.transform.localPosition), Is.LessThan(0.0001f));
            Assert.That(Quaternion.Angle(rotation, view.transform.localRotation), Is.LessThan(0.1f));
            Invoke(view, "ExecuteSlashAnimation", 0.1f);
            Assert.That(view.IsSlashing, Is.False);
            Assert.That(view.SlashProgress, Is.Zero);
        }

        /// <summary>Holder motion cannot stretch the ribbon. All transient resources are released.</summary>
        [TestCase(true)]
        [TestCase(false)]
        public void Trail_SamplesFadesClearsAndReleases(bool parented)
        {
            if (parented)
            {
                _holder = new GameObject("Holder");
                _weapon.transform.SetParent(_holder.transform, false);
            }
            var trail = _weapon.AddComponent<BladeSlashTrailView>();
            trail.TriggerTrail(0.1f, BladeTrailStyle.Finisher, 0.03f);
            Assert.That(trail.CurrentStyle, Is.EqualTo(BladeTrailStyle.Finisher));
            Assert.That(trail.IsEmitting, Is.True);
            var host = (GameObject)typeof(BladeSlashTrailView)
                .GetField("_host", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(trail);
            var renderer = host.GetComponent<MeshRenderer>();
            Mesh mesh = host.GetComponent<MeshFilter>().sharedMesh;
            Material material = renderer.sharedMaterial;
            Texture texture = material.mainTexture;
            Assert.That(host.transform.parent, Is.EqualTo(_weapon.transform.parent));
            Assert.That(host.layer, Is.EqualTo(_weapon.layer));
            Invoke(trail, "Advance", 0.01f);
            Assert.That(trail.ActiveSampleCount, Is.Zero);
            Invoke(trail, "Advance", 0.03f);
            if (parented) _holder.transform.position = Vector3.right * 30f;
            Invoke(trail, "Advance", 0.01f);
            Assert.That(trail.ActiveSampleCount, Is.EqualTo(1));
            _weapon.transform.localPosition = Vector3.left;
            Invoke(trail, "Advance", 0.01f);
            Assert.That(renderer.enabled, Is.True);
            Assert.That(mesh.GetIndexCount(0), Is.EqualTo(6));
            Invoke(trail, "Advance", 0.2f);
            Assert.That(trail.IsEmitting, Is.False);
            Assert.That(trail.ActiveSampleCount, Is.Zero);
            Assert.That(renderer.enabled, Is.False);
            trail.TriggerTrail(1f, BladeTrailStyle.Slam);
            Assert.That(trail.CurrentStyle, Is.EqualTo(BladeTrailStyle.Slam));
            for (int i = 0; i < 24; i++)
            {
                _weapon.transform.localPosition = Vector3.right * i;
                Invoke(trail, "Advance", 0.002f);
            }
            Assert.That(trail.ActiveSampleCount, Is.EqualTo(16));
            Assert.That(mesh.vertices[0].x, Is.EqualTo(8f).Within(0.001f));
            trail.Clear();
            Assert.That(trail.IsEmitting, Is.False);
            Assert.That(trail.ActiveSampleCount, Is.Zero);
            Assert.That(renderer.enabled, Is.False);
            Object.DestroyImmediate(_weapon);
            Assert.That(host == null && mesh == null && material == null && texture == null, Is.True);
        }

        private static void Invoke(Component target, string name, params object[] args)
            => target.GetType().GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(target, args);
    }
}
