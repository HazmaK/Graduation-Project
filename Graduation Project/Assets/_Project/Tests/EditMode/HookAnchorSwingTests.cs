using NUnit.Framework;
using RetroFPS.Player;
using RetroFPS.Run.Tower;
using RetroFPS.Weapons;
using UnityEngine;

namespace RetroFPS.Tests.EditMode
{
    /// <summary>Anchor swing physics, detach semantics and enemy pull regression checks.</summary>
    public sealed class HookAnchorSwingTests
    {
        private static readonly Vector3 Anchor = new Vector3(0f, 6.5f, 8f);
        private const float Frame = 1f / 60f;

        /// <summary>Standstill entry supplies lift and clamps both rope extremes.</summary>
        [Test]
        public void SwingBegin_LiftsPlayerAndPreservesForwardArcFromStandstill()
        {
            var config = GrappleSwingConfig.Default;
            var state = GrappleSwingSolver.Begin(Vector3.up, Anchor, Vector3.right, Vector3.zero,
                config, out Vector3 velocity);
            Assert.That(velocity.y, Is.AtLeast(config.EntryUpwardLift));
            Assert.That(velocity.z, Is.AtLeast(config.EntryMinSpeed));
            Assert.That(state.RopeLength, Is.EqualTo(Vector3.Distance(Vector3.up, Anchor)).Within(0.001f));
            state = GrappleSwingSolver.Begin(Vector3.zero, Vector3.up, Vector3.right, Vector3.zero, config, out _);
            Assert.That(state.RopeLength, Is.EqualTo(config.MinRopeLength));
            Assert.That(state.SwingForward, Is.EqualTo(Vector3.right));
            state = GrappleSwingSolver.Begin(Vector3.zero, Vector3.up * 50f, Vector3.up, Vector3.zero, config, out _);
            Assert.That(state.RopeLength, Is.EqualTo(config.MaxRopeLength));
            Assert.That(state.SwingForward, Is.EqualTo(Vector3.forward));
        }

        /// <summary>The reference arc clears the floor and releases on the climb before timeout.</summary>
        [Test]
        public void SwingStep_CurvesUnderAnchorAndAutoReleasesPastApexWithHighMomentum()
        {
            var config = GrappleSwingConfig.Default;
            Vector3 center = Vector3.up;
            var state = GrappleSwingSolver.Begin(center, Anchor, Vector3.forward, Vector3.zero,
                config, out Vector3 velocity);
            bool descended = false;
            for (int i = 0; i < 132; i++)
            {
                var step = GrappleSwingSolver.Step(ref state, center, Anchor, velocity, Vector3.forward, Frame, config);
                velocity = step.Velocity;
                Assert.That(velocity.z, Is.GreaterThan(0f));
                Assert.That(velocity.magnitude, Is.AtMost(config.MaxSwingSpeed + 0.001f));
                descended |= velocity.y < 0f;
                if (step.ShouldAutoRelease)
                {
                    Assert.That(descended, Is.True);
                    Assert.That(state.Elapsed, Is.InRange(config.MinSwingDuration, config.MaxSwingDuration - Frame));
                    Assert.That(center.z - Anchor.z, Is.AtLeast(config.ApexPastAnchorDistance));
                    Assert.That(velocity.y, Is.AtLeast(config.ApexMinUpwardVelocity));
                    Assert.That(step.AutoReleaseVelocity.z, Is.InRange(config.ApexReleaseMinHorizSpeed, config.ApexReleaseMaxHorizSpeed));
                    Assert.That(step.AutoReleaseVelocity.y, Is.InRange(4.0f, 7.5f));
                    return;
                }
                center += velocity * Frame;
                Assert.That(center.y, Is.GreaterThan(1f), "Feet touched the floor");
                Assert.That(center.y + 1f, Is.LessThan(Anchor.y));
            }
            Assert.Fail("Swing never released");
        }

        /// <summary>Long-range anchors within hookRange clear the floor and release cleanly.</summary>
        [TestCase(16f)]
        [TestCase(26f)]
        public void SwingStep_LongRangeAnchor_ClearsFloorAndReleasesWithMomentum(float zDistance)
        {
            var config = GrappleSwingConfig.Default;
            Vector3 anchor = new Vector3(0f, 6.5f, zDistance);
            Vector3 center = Vector3.up;
            var state = GrappleSwingSolver.Begin(center, anchor, Vector3.forward, Vector3.zero,
                config, out Vector3 velocity);
            for (int i = 0; i < 140; i++)
            {
                var step = GrappleSwingSolver.Step(ref state, center, anchor, velocity, Vector3.forward, Frame, config);
                velocity = step.Velocity;
                if (step.ShouldAutoRelease)
                {
                    Assert.That(step.AutoReleaseVelocity.z, Is.InRange(config.ApexReleaseMinHorizSpeed, config.ApexReleaseMaxHorizSpeed));
                    Assert.That(step.AutoReleaseVelocity.y, Is.InRange(4.0f, 7.5f));
                    return;
                }
                center += velocity * Frame;
                Assert.That(center.y, Is.GreaterThanOrEqualTo(1f), $"Feet dipped into floor at frame {i} (z={zDistance})");
            }
            Assert.Fail($"Long-range swing (z={zDistance}) never released");
        }

        /// <summary>Hooking a near-ceiling / same-height anchor scales lift down to avoid ceiling bonk.</summary>
        [Test]
        public void SwingBegin_LowHeadroom_ScalesLiftDown()
        {
            var config = GrappleSwingConfig.Default;
            Vector3 nearCeilingCenter = new Vector3(0f, 5.5f, 0f);
            Vector3 lowHeadroomAnchor = new Vector3(0f, 6.0f, 8f);
            GrappleSwingSolver.Begin(nearCeilingCenter, lowHeadroomAnchor, Vector3.forward, Vector3.zero,
                config, out Vector3 velocity);
            Assert.That(velocity.y, Is.LessThan(3.5f));
            Assert.That(velocity.z, Is.AtLeast(config.EntryMinSpeed));
        }

        /// <summary>Holding back / looking backward does not stall the swing until timeout.</summary>
        [Test]
        public void SwingStep_BackwardSteer_StillProgressesAndAutoReleasesBeforeTimeout()
        {
            var config = GrappleSwingConfig.Default;
            Vector3 center = Vector3.up;
            var state = GrappleSwingSolver.Begin(center, Anchor, Vector3.forward, Vector3.zero,
                config, out Vector3 velocity);
            for (int i = 0; i < 132; i++)
            {
                var step = GrappleSwingSolver.Step(ref state, center, Anchor, velocity, Vector3.back, Frame, config);
                velocity = step.Velocity;
                if (step.ShouldAutoRelease)
                {
                    Assert.That(state.Elapsed, Is.LessThan(config.MaxSwingDuration - Frame));
                    Assert.That(step.AutoReleaseVelocity.z, Is.AtLeast(config.ApexReleaseMinHorizSpeed));
                    return;
                }
                center += velocity * Frame;
            }
            Assert.Fail("Backward-steered swing stalled until timeout");
        }

        /// <summary>Both strafe directions steer laterally while outward speed is constrained.</summary>
        [TestCase(-1f)]
        [TestCase(1f)]
        public void SwingStep_SteeringLeftOrRightCarvesLateralArc(float sign)
        {
            var config = GrappleSwingConfig.Default;
            var state = GrappleSwingSolver.Begin(Vector3.up, Anchor, Vector3.forward, Vector3.zero, config, out _);
            Vector3 inward = (Anchor - Vector3.up).normalized;
            var step = GrappleSwingSolver.Step(ref state, Vector3.up, Anchor, -inward * 10f,
                Vector3.right * sign, Frame, config);
            Assert.That(sign * step.Velocity.x, Is.GreaterThan(0.25f));
            Assert.That(Vector3.Dot(step.Velocity, inward), Is.GreaterThan(0f));
            Assert.That(state.RopeLength, Is.LessThan(Vector3.Distance(Vector3.up, Anchor)));
        }

        /// <summary>Jump cancel follows the camera and retains greater horizontal momentum.</summary>
        [Test]
        public void JumpCancel_RedirectsAndBoosts()
        {
            var config = GrappleSwingConfig.Default;
            var launch = GrappleSwingSolver.ComputeJumpCancelVelocity(Vector3.forward * 24f,
                Vector3.right + Vector3.up, Vector3.forward, 8f, config);
            Assert.That(launch.x, Is.EqualTo(24f).Within(0.001f));
            Assert.That(launch.y, Is.EqualTo(8f * config.JumpCancelUpwardBoost).Within(0.001f));
            launch = GrappleSwingSolver.ComputeJumpCancelVelocity(Vector3.zero, Vector3.up, Vector3.forward, 8f, config);
            Assert.That(launch.z, Is.EqualTo(config.JumpCancelSpeed));
        }

        /// <summary>Detach preserves fast swing momentum and emits one end event.</summary>
        [Test]
        public void SwingManualRelease_PreservesHighMomentumAbovePullClamp()
        {
            var root = new GameObject("Swing");
            try
            {
                var movement = root.AddComponent<PlayerMovement>();
                int ended = 0;
                movement.OnGrappleEnded += () => ended++;
                movement.AddImpulse(Vector3.forward * 20f);
                movement.StartGrapple(Anchor, mode: GrappleMode.Swing);
                Assert.That(movement.IsSwingGrappling, Is.True);
                movement.StopGrapple(true);
                Assert.That(movement.IsSwingGrappling, Is.False);
                Assert.That(movement.Velocity.z, Is.EqualTo(GrappleSwingConfig.Default.ManualReleaseMaxHorizSpeed).Within(0.001f));
                Assert.That(ended, Is.EqualTo(1));
            }
            finally { Object.DestroyImmediate(root); }
        }

        /// <summary>Existing callers retain the walk-speed-based enemy pull cap.</summary>
        [Test]
        public void PullMode_StillCapsMomentumAndIsDefault()
        {
            var root = new GameObject("Pull");
            try
            {
                var movement = root.AddComponent<PlayerMovement>();
                movement.AddImpulse(Vector3.forward * 30f);
                movement.StartGrapple(Anchor);
                Assert.That(movement.IsGrappling, Is.True);
                Assert.That(movement.IsSwingGrappling, Is.False);
                movement.StopGrapple(true);
                Assert.That(movement.Velocity.z, Is.EqualTo(movement.WalkSpeed * 1.55f).Within(0.001f));
            }
            finally { Object.DestroyImmediate(root); }
        }

        /// <summary>Real hook targeting and repeat alt fire attach and detach without spending Will.</summary>
        [Test]
        public void GothicShotgun_AnchorLatchUsesSwingModeAndIsFree()
        {
            var root = new GameObject("Hook player");
            var ring = new GameObject("Ring");
            try
            {
                root.transform.position = Vector3.up * 500f;
                var movement = root.AddComponent<PlayerMovement>();
                var energy = root.AddComponent<PlayerEnergy>();
                energy.ConfigureBase(3, 5f);
                energy.RestoreAll();
                int before = energy.Current;
                Assert.That(before, Is.Positive);
                var camera = new GameObject("Aim").AddComponent<Camera>();
                camera.transform.SetParent(root.transform, false);
                camera.transform.localPosition = Vector3.up;
                ring.transform.position = root.transform.position + Anchor;
                ring.AddComponent<TowerHookAnchor>();
                ring.AddComponent<BoxCollider>();
                camera.transform.LookAt(ring.transform);
                var weapon = root.AddComponent<GothicShotgunWeapon>();
                weapon.Initialize(null, camera);
                Physics.SyncTransforms();
                movement.AddImpulse(Vector3.forward * 20f);
                weapon.FireAlt();
                Assert.That(movement.IsSwingGrappling, Is.True);
                Assert.That(movement.GrappleTargetPoint, Is.EqualTo(ring.transform.position));
                Assert.That(energy.Current, Is.EqualTo(before));
                weapon.FireAlt();
                Assert.That(movement.IsGrappling, Is.False);
                Assert.That(movement.Velocity.z, Is.GreaterThan(12.5f));
                Assert.That(energy.Current, Is.EqualTo(before));
            }
            finally
            {
                Object.DestroyImmediate(ring);
                Object.DestroyImmediate(root);
            }
        }
    }
}
