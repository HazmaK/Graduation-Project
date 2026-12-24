#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;

namespace RetroFPS.Dev
{
    /// <summary>
    /// Shared development-only cheat flags and panel state.
    /// Completely compiled out of Release builds.
    /// </summary>
    public static class DevCheatsState
    {
        /// <summary>Dedicated StatSheet source id reserved for dev panel stat overrides.</summary>
        public const int DevStatSourceId = 9001;

        /// <summary>True while the F9 developer panel is visible.</summary>
        public static bool IsPanelOpen { get; set; }

        /// <summary>When true, the player ignores all incoming damage.</summary>
        public static bool GodMode { get; set; }

        /// <summary>When true, weapons never consume ammo and always report sufficient ammo.</summary>
        public static bool InfiniteAmmo { get; set; }

        /// <summary>When true, dash charges never deplete and immediately stay full.</summary>
        public static bool InstantDash { get; set; }

        /// <summary>When true, player hits on enemy hitboxes deal lethal damage.</summary>
        public static bool OneHitKill { get; set; }

        /// <summary>When true, opening the F9 panel freezes Time.timeScale to 0.</summary>
        public static bool FreezeTimeWhenOpen { get; set; } = true;

        /// <summary>Desired gameplay time scale when the panel is closed or unfrozen.</summary>
        public static float TimeScaleOverride { get; set; } = 1f;

        /// <summary>Player movement speed multiplier applied via StatSheet.</summary>
        public static float SpeedMultiplier { get; set; } = 1f;

        /// <summary>Resets all cheat flags to their defaults.</summary>
        public static void ResetAll()
        {
            IsPanelOpen = false;
            GodMode = false;
            InfiniteAmmo = false;
            InstantDash = false;
            OneHitKill = false;
            FreezeTimeWhenOpen = true;
            TimeScaleOverride = 1f;
            SpeedMultiplier = 1f;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            ResetAll();
        }
    }
}
#endif
