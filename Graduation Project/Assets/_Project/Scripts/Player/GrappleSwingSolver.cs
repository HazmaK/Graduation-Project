using UnityEngine;

namespace RetroFPS.Player
{
    /// <summary>Movement selected by the hook target.</summary>
    public enum GrappleMode
    {
        /// <summary>Straight pull toward an enemy.</summary>
        Pull = 0,
        /// <summary>Steerable arc around a level anchor.</summary>
        Swing = 1
    }

    /// <summary>Swing tuning in metres and seconds.</summary>
    public struct GrappleSwingConfig
    {
        /// <summary>Minimum reeled length in metres.</summary>
        public float MinRopeLength { get; private set; }
        /// <summary>Maximum initial rope length in metres.</summary>
        public float MaxRopeLength { get; private set; }
        /// <summary>Metres reeled in per second.</summary>
        public float ReelInRate { get; private set; }
        /// <summary>Downward acceleration.</summary>
        public float SwingGravity { get; private set; }
        /// <summary>Steering acceleration along the arc.</summary>
        public float TangentialAccel { get; private set; }
        /// <summary>Inward acceleration per metre of stretch.</summary>
        public float RadialCorrectionStrength { get; private set; }
        /// <summary>Minimum forward latch speed.</summary>
        public float EntryMinSpeed { get; private set; }
        /// <summary>Minimum upward latch speed.</summary>
        public float EntryUpwardLift { get; private set; }
        /// <summary>Speed limit while attached.</summary>
        public float MaxSwingSpeed { get; private set; }
        /// <summary>Grace period before automatic release.</summary>
        public float MinSwingDuration { get; private set; }
        /// <summary>Safety timeout in seconds.</summary>
        public float MaxSwingDuration { get; private set; }
        /// <summary>Forward distance past the anchor for release.</summary>
        public float ApexPastAnchorDistance { get; private set; }
        /// <summary>Minimum climb speed for normal release.</summary>
        public float ApexMinUpwardVelocity { get; private set; }
        /// <summary>Minimum horizontal exit speed.</summary>
        public float ApexReleaseMinHorizSpeed { get; private set; }
        /// <summary>Maximum horizontal exit speed.</summary>
        public float ApexReleaseMaxHorizSpeed { get; private set; }
        /// <summary>Upward speed added on automatic release.</summary>
        public float ApexReleaseUpwardBoost { get; private set; }
        /// <summary>Horizontal speed limit on detach.</summary>
        public float ManualReleaseMaxHorizSpeed { get; private set; }
        /// <summary>Minimum upward speed on detach.</summary>
        public float ManualReleaseMinUpward { get; private set; }
        /// <summary>Minimum horizontal slingshot speed.</summary>
        public float JumpCancelSpeed { get; private set; }
        /// <summary>Jump force multiplier for a slingshot.</summary>
        public float JumpCancelUpwardBoost { get; private set; }
        /// <summary>Distance at which upward motion redirects forward.</summary>
        public float CloseAnchorDampDistance { get; private set; }

        /// <summary>Settings tuned for compact arenas with 7.5–10.5 metre ceilings.</summary>
        public static GrappleSwingConfig Default { get; } = new GrappleSwingConfig
        {
            MinRopeLength = 3.2f,
            MaxRopeLength = 32f,
            ReelInRate = 6.0f,
            SwingGravity = 13.5f,
            TangentialAccel = 20f,
            RadialCorrectionStrength = 10f,
            EntryMinSpeed = 11.5f,
            EntryUpwardLift = 4.5f,
            MaxSwingSpeed = 17.5f,
            MinSwingDuration = 0.22f,
            MaxSwingDuration = 2.2f,
            ApexPastAnchorDistance = 1.5f,
            ApexMinUpwardVelocity = 1.2f,
            ApexReleaseMinHorizSpeed = 12.5f,
            ApexReleaseMaxHorizSpeed = 16.0f,
            ApexReleaseUpwardBoost = 2.2f,
            ManualReleaseMaxHorizSpeed = 16.5f,
            ManualReleaseMinUpward = 2.0f,
            JumpCancelSpeed = 16.5f,
            JumpCancelUpwardBoost = 0.95f,
            CloseAnchorDampDistance = 2.2f
        };
    }

    /// <summary>Persistent state of one anchor latch.</summary>
    public struct GrappleSwingState
    {
        /// <summary>Current reeled length in metres.</summary>
        public float RopeLength { get; internal set; }
        /// <summary>Seconds since attachment.</summary>
        public float Elapsed { get; internal set; }
        /// <summary>Initial horizontal approach used to measure progress.</summary>
        public Vector3 SwingForward { get; internal set; }
    }

    /// <summary>Attached motion and optional exit impulse for one step.</summary>
    public struct GrappleSwingStepResult
    {
        /// <summary>Constrained swing velocity.</summary>
        public Vector3 Velocity { get; internal set; }
        /// <summary>Whether to detach this frame.</summary>
        public bool ShouldAutoRelease { get; internal set; }
        /// <summary>Launch velocity when detaching automatically.</summary>
        public Vector3 AutoReleaseVelocity { get; internal set; }
    }

    /// <summary>Scene-independent velocity solver for level anchors.</summary>
    public static class GrappleSwingSolver
    {
        private static Vector3 Horizontal(Vector3 value)
        {
            value.y = 0f;
            return value;
        }

        private static Vector3 Heading(Vector3 direction, Vector3 fallback)
        {
            Vector3 flat = Horizontal(direction).normalized;
            if (flat != Vector3.zero) return flat;
            flat = Horizontal(fallback).normalized;
            return flat != Vector3.zero ? flat : Vector3.forward;
        }

        /// <summary>Starts an arc without discarding existing forward or lateral momentum.</summary>
        public static GrappleSwingState Begin(Vector3 playerCenter, Vector3 anchorPoint, Vector3 cameraForward,
            Vector3 currentVelocity, in GrappleSwingConfig config, out Vector3 initialVelocity)
        {
            Vector3 rope = anchorPoint - playerCenter;
            Vector3 forward = Heading(rope, cameraForward);
            float deficit = Mathf.Max(0f, config.EntryMinSpeed - Vector3.Dot(currentVelocity, forward));
            initialVelocity = currentVelocity + forward * deficit;
            float headroom = Mathf.Clamp01((anchorPoint.y - playerCenter.y) / 3f);
            float lift = Mathf.Lerp(1.5f, config.EntryUpwardLift, headroom);
            initialVelocity.y = Mathf.Max(initialVelocity.y, lift);
            return new GrappleSwingState
            {
                RopeLength = Mathf.Clamp(rope.magnitude, config.MinRopeLength, config.MaxRopeLength),
                SwingForward = forward
            };
        }

        /// <summary>Reels, steers and constrains velocity before checking the release window.</summary>
        public static GrappleSwingStepResult Step(ref GrappleSwingState state, Vector3 playerCenter,
            Vector3 anchorPoint, Vector3 currentVelocity, Vector3 steerDirection, float deltaTime,
            in GrappleSwingConfig config)
        {
            state.Elapsed += deltaTime;
            Vector3 rope = anchorPoint - playerCenter;
            float distance = rope.magnitude;
            Vector3 radial = distance > 0.0001f ? rope / distance : Vector3.up;
            // Take up slack as the player closes in, then reel down to MinRopeLength.
            float effectiveRope = Mathf.Min(state.RopeLength, distance);
            state.RopeLength = Mathf.Max(config.MinRopeLength, effectiveRope - config.ReelInRate * deltaTime);

            float longRangeBlend = Mathf.Clamp01((distance - 10.5f) / 14f);
            float effectiveGravity = config.SwingGravity * Mathf.Lerp(1f, 0.35f, longRangeBlend);
            Vector3 velocity = currentVelocity - Vector3.up * (effectiveGravity * deltaTime);
            if (steerDirection.sqrMagnitude < 0.0001f) steerDirection = state.SwingForward;
            else steerDirection.Normalize();

            // Prevent holding back / looking backward from stalling the swing indefinitely.
            float forwardDot = Vector3.Dot(steerDirection, state.SwingForward);
            if (forwardDot < 0.25f)
            {
                steerDirection = (steerDirection + state.SwingForward * (0.25f - forwardDot)).normalized;
            }

            float pastAnchor = Vector3.Dot(-rope, state.SwingForward);
            Vector3 tangent = Vector3.ProjectOnPlane(steerDirection, radial);
            // Never let forward steering drive the player downward into the floor on approach.
            if (pastAnchor < 0f && tangent.y < 0f) tangent.y = 0f;
            tangent = tangent.sqrMagnitude > 0.0001f ? tangent.normalized : state.SwingForward;
            velocity += tangent * (config.TangentialAccel * deltaTime);

            if (distance >= state.RopeLength)
            {
                float radialSpeed = Vector3.Dot(velocity, radial);
                if (radialSpeed < 0f) velocity -= radial * radialSpeed;
                float longRangeFactor = 0.9f + Mathf.Clamp01((distance - 10.5f) / 12f) * 1.6f;
                float reelTension = distance > config.MinRopeLength ? config.ReelInRate * longRangeFactor : 0f;
                velocity += radial * (((distance - state.RopeLength) * config.RadialCorrectionStrength + reelTension) * deltaTime);
                if (velocity.y < -2.2f) velocity.y = -2.2f;
            }
            if (distance < config.CloseAnchorDampDistance && velocity.y > 0f)
            {
                float redirect = velocity.y * Mathf.Clamp01(10f * deltaTime);
                velocity += (state.SwingForward - Vector3.up) * redirect;
            }

            velocity = Vector3.ClampMagnitude(velocity, config.MaxSwingSpeed);
            bool release = state.Elapsed >= config.MinSwingDuration &&
                ((pastAnchor >= config.ApexPastAnchorDistance && velocity.y >= config.ApexMinUpwardVelocity)
                 || pastAnchor >= 4f || state.Elapsed >= config.MaxSwingDuration);
            Vector3 launch = Vector3.zero;
            if (release)
            {
                float speed = Mathf.Clamp(Horizontal(velocity).magnitude,
                    config.ApexReleaseMinHorizSpeed, config.ApexReleaseMaxHorizSpeed);
                launch = Heading(velocity, state.SwingForward) * speed;
                launch.y = Mathf.Clamp(velocity.y + config.ApexReleaseUpwardBoost, 4.0f, 7.5f);
            }
            return new GrappleSwingStepResult
            {
                Velocity = velocity, ShouldAutoRelease = release, AutoReleaseVelocity = launch
            };
        }

        /// <summary>Retains momentum on shotgun fire or manual detach.</summary>
        public static Vector3 ComputeManualReleaseVelocity(Vector3 currentVelocity, in GrappleSwingConfig config)
        {
            Vector3 launch = Vector3.ClampMagnitude(Horizontal(currentVelocity), config.ManualReleaseMaxHorizSpeed);
            launch.y = Mathf.Max(currentVelocity.y, config.ManualReleaseMinUpward);
            return launch;
        }

        /// <summary>Redirects a jump cancel along the camera heading.</summary>
        public static Vector3 ComputeJumpCancelVelocity(Vector3 currentVelocity, Vector3 cameraForward,
            Vector3 fallbackForward, float jumpForce, in GrappleSwingConfig config)
        {
            float speed = Mathf.Max(Horizontal(currentVelocity).magnitude, config.JumpCancelSpeed);
            Vector3 launch = Heading(cameraForward, fallbackForward) * speed;
            launch.y = Mathf.Max(currentVelocity.y, jumpForce * config.JumpCancelUpwardBoost);
            return launch;
        }
    }
}
