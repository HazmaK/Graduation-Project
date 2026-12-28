using UnityEngine;
using UnityEngine.SceneManagement;

namespace RetroFPS.Combat
{
    /// <summary>Tracks eligible gun misses and the last melee payout across enemies.</summary>
    public struct AmmoDropState
    {
        /// <summary>Eligible gun kills since the last payout.</summary>
        public int GunDryStreak { get; internal set; }
        /// <summary>Whether a melee payout has started a cooldown.</summary>
        public bool HasMeleeDrop { get; internal set; }
        /// <summary>Game time of the last regular melee payout.</summary>
        public float LastMeleeDropTime { get; internal set; }
    }

    /// <summary>Determines ammo rewards from inventory ratios, game time and an explicit roll.</summary>
    public static class AmmoDropPolicy
    {
        /// <summary>Gun chance before inventory and card modifiers.</summary>
        public const float DefaultBaseDropChance = 0.12f;
        /// <summary>Minimum fill that suspends gun drops and pity progress.</summary>
        public const float HighAmmoSuppressRatio = 0.70f;
        /// <summary>Fill below which the critical multiplier applies.</summary>
        public const float CriticalAmmoRatio = 0.20f;
        /// <summary>Fill required in both pools to suppress melee rewards.</summary>
        public const float MeleeFullSuppressRatio = 0.90f;
        /// <summary>Eligible gun kill that guarantees a payout.</summary>
        public const int HardPityGunKills = 7;
        /// <summary>Seconds between regular melee rewards.</summary>
        public const float DefaultMeleeDropCooldown = 4f;
        /// <summary>Default fill that suppresses wave rewards.</summary>
        public const float DefaultWaveRewardMaxFillRatio = 0.60f;
        /// <summary>Fill below which waves can award two pickups.</summary>
        public const float WaveRewardCriticalRatio = 0.25f;

        private static AmmoDropState _global;

        /// <summary>Snapshot of the shared enemy drop state.</summary>
        public static AmmoDropState Global => _global;

        /// <summary>Clears pity and cooldown on subsystem boot and scene transitions.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetGlobalState()
        {
            _global = default;
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode) => _global = default;

        /// <summary>Computes gun drop probability using the less stocked ammo pool.</summary>
        public static float ComputeAdaptiveGunDropChance(float effectiveBaseChance, float minAmmoRatio)
        {
            effectiveBaseChance = Mathf.Clamp01(effectiveBaseChance);
            minAmmoRatio = Mathf.Clamp01(minAmmoRatio);
            if (effectiveBaseChance <= 0f || minAmmoRatio >= HighAmmoSuppressRatio) return 0f;
            if (minAmmoRatio < CriticalAmmoRatio) return Mathf.Clamp01(effectiveBaseChance * 1.85f);

            float t = (HighAmmoSuppressRatio - minAmmoRatio) / (HighAmmoSuppressRatio - CriticalAmmoRatio);
            return Mathf.Clamp01(effectiveBaseChance * Mathf.Lerp(0.45f, 1.25f, t));
        }

        /// <summary>Evaluates an enemy kill against the shared state.</summary>
        public static bool EvaluateGlobalDrop(float effectiveBaseChance, float minAmmoRatio, float maxAmmoRatio,
            bool guaranteedDrop, bool isMeleeKill, float now, float roll01,
            float meleeCooldown = DefaultMeleeDropCooldown, int hardPityKills = HardPityGunKills) =>
            EvaluateDrop(ref _global, effectiveBaseChance, minAmmoRatio, maxAmmoRatio, guaranteedDrop,
                isMeleeKill, now, roll01, meleeCooldown, hardPityKills);

        /// <summary>Updates the supplied state and returns whether this kill awards ammo.</summary>
        public static bool EvaluateDrop(ref AmmoDropState state, float effectiveBaseChance, float minAmmoRatio,
            float maxAmmoRatio, bool guaranteedDrop, bool isMeleeKill, float now, float roll01,
            float meleeCooldown = DefaultMeleeDropCooldown, int hardPityKills = HardPityGunKills)
        {
            if (guaranteedDrop)
            {
                state.GunDryStreak = 0;
                return true;
            }

            if (isMeleeKill)
            {
                if (minAmmoRatio >= MeleeFullSuppressRatio && maxAmmoRatio >= MeleeFullSuppressRatio) return false;
                float elapsed = now - state.LastMeleeDropTime;
                if (state.HasMeleeDrop && elapsed >= 0f && elapsed < meleeCooldown) return false;
                state.HasMeleeDrop = true;
                state.LastMeleeDropTime = now;
            }
            else
            {
                float chance = ComputeAdaptiveGunDropChance(effectiveBaseChance, minAmmoRatio);
                if (minAmmoRatio >= HighAmmoSuppressRatio) return false;
                bool pity = hardPityKills > 0 && state.GunDryStreak + 1 >= hardPityKills;
                if (!pity && !(chance > 0f && roll01 <= chance))
                {
                    state.GunDryStreak++;
                    return false;
                }
            }

            state.GunDryStreak = 0;
            return true;
        }

        /// <summary>Caps wave pickups according to the least stocked ammo pool.</summary>
        public static int EvaluateWaveRewardCount(int configuredPickups, float minAmmoRatio,
            float maxFillThreshold = DefaultWaveRewardMaxFillRatio)
        {
            if (configuredPickups <= 0 || minAmmoRatio >= maxFillThreshold) return 0;
            return minAmmoRatio < WaveRewardCriticalRatio ? Mathf.Min(configuredPickups, 2) : 1;
        }
    }
}
