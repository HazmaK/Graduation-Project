using RetroFPS.Player;
using UnityEngine;

namespace RetroFPS.Combat
{
    /// <summary>Shared player targeting and sight checks before line-of-sight raycasts.</summary>
    public static class EnemySightUtility
    {
        /// <summary>Fraction of detection range retained against a stealth crouch.</summary>
        public const float DefaultCrouchDetectionMultiplier = 0.35f;
        /// <summary>Standing aim offset in metres.</summary>
        public const float DefaultStandingTargetHeight = 1.10f;
        /// <summary>Crouched aim offset in metres.</summary>
        public const float DefaultCrouchedTargetHeight = 0.55f;

        /// <summary>Returns the current aim offset above the player's feet.</summary>
        public static float GetTargetHeight(PlayerMovement playerMovement, float fallbackStandingHeight = DefaultStandingTargetHeight)
        {
            return playerMovement != null ? Mathf.Max(0.25f, playerMovement.BodyCenterHeight) : fallbackStandingHeight;
        }

        /// <summary>Reduces initial detection range while preserving close proximity detection.</summary>
        public static float GetEffectiveDetectionRange(float baseDetectionRange, float proximityRange,
            bool isPlayerStealthCrouched, bool isEnemyAlerted, float crouchMultiplier = DefaultCrouchDetectionMultiplier)
        {
            if (!isPlayerStealthCrouched || isEnemyAlerted) return baseDetectionRange;
            return Mathf.Max(proximityRange, baseDetectionRange * Mathf.Clamp01(crouchMultiplier));
        }

        /// <summary>Checks range and field of view. Nearby targets still require a clear sight ray.</summary>
        public static bool IsWithinVisionCone(Vector3 forward, Vector3 toTarget, float distance,
            float effectiveDetectionRange, float proximityRange, float fieldOfView, bool flattenAngles = false)
        {
            if (distance > effectiveDetectionRange) return false;
            if (distance <= proximityRange) return true;
            if (flattenAngles)
            {
                forward.y = 0f;
                toTarget.y = 0f;
            }
            if (forward.sqrMagnitude < 0.000001f || toTarget.sqrMagnitude < 0.000001f) return true;
            return Vector3.Angle(forward, toTarget) <= fieldOfView * 0.5f;
        }
    }
}
